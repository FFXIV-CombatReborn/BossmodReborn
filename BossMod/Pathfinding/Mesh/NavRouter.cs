using System.Diagnostics;
using System.Threading;

namespace BossMod.Pathfinding.Mesh;

public sealed class NavRouter
{
    public readonly uint Territory;
    public readonly CompactHeightfield Grid;
    public readonly Vector3 BoundsMin;
    public readonly Vector3 BoundsMax;
    public readonly double BuildMs;
    public int WallPenaltyCells = 4;
    public float WallPenaltyPerCell = 0.25f;
    public int MaxExpansions = 8_000_000;

    private readonly NavBakeSettings _settings;
    private readonly Lock _lock = new();
    private float[] _g = [];
    private int[] _parent = [];
    private int[] _state = [];
    private int _stamp;

    private NavRouter(uint territory, CompactHeightfield grid, Vector3 boundsMin, Vector3 boundsMax, NavBakeSettings settings, double buildMs)
    {
        Territory = territory;
        Grid = grid;
        BoundsMin = boundsMin;
        BoundsMax = boundsMax;
        _settings = settings;
        BuildMs = buildMs;
    }

    public static NavRouter Build(uint territory, Vector3 boundsMin, Vector3 boundsMax, NavBakeSettings? settings = null, Lumina.GameData? data = null)
    {
        settings ??= new();
        data ??= Service.LuminaGameData;
        var columns = (long)((boundsMax.X - boundsMin.X) / settings.CellSize) * (long)((boundsMax.Z - boundsMin.Z) / settings.CellSize);
        if (columns > settings.RouterMaxColumnsAtFullResolution)
        {
            settings = settings with { CellSize = Math.Max(settings.CellSize * 2f, 1f) };
        }
        var sw = Stopwatch.StartNew();
        var scene = CollisionScene.Build(data, territory, boundsMin, boundsMax, settings.Scene, settings.AssetCache);
        if (scene.Triangles.Count == 0)
        {
            throw new InvalidOperationException($"No collision geometry found for territory {territory} in the given bounds");
        }
        var hf = NavBitmapBaker.BuildHeightfield(scene.Triangles, boundsMin, boundsMax, settings);
        var grid = new CompactHeightfield(hf, settings.WalkableHeightCells, settings.WalkableClimbCells);
        grid.Erode(settings.AgentRadiusCells);
        return new(territory, grid, boundsMin, boundsMax, settings, sw.Elapsed.TotalMilliseconds);
    }

    public static NavRouter BuildAround(uint territory, IReadOnlyList<Vector3> points, float margin = 40f, NavBakeSettings? settings = null, Lumina.GameData? data = null)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var p in points)
        {
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        return Build(territory, new(min.X - margin, min.Y - 30f, min.Z - margin), new(max.X + margin, max.Y + 30f, max.Z + margin), settings, data);
    }

    public bool Covers(Vector3 p) => p.X > BoundsMin.X && p.X < BoundsMax.X && p.Z > BoundsMin.Z && p.Z < BoundsMax.Z && p.Y > BoundsMin.Y && p.Y < BoundsMax.Y;

    public List<Vector3>? FindPath(Vector3 from, Vector3 to)
    {
        lock (_lock)
        {
            var start = Grid.FindSpan(from, _settings.SeedSearchHeight, _settings.SeedSearchCells);
            var goal = Grid.FindSpan(to, _settings.SeedSearchHeight, _settings.SeedSearchCells);
            if (start == CompactHeightfield.NotConnected || goal == CompactHeightfield.NotConnected)
            {
                return null;
            }
            var cells = Search(start, goal);
            if (cells == null)
            {
                return null;
            }
            var smoothed = Smooth(cells);
            var result = new List<Vector3>(smoothed.Count);
            for (var i = 1; i < smoothed.Count; ++i)
            {
                result.Add(Grid.SpanPosition(smoothed[i]));
            }
            var target = Grid.FindSpan(to, _settings.SeedSearchHeight, 0, true);
            if (target == goal)
            {
                if (result.Count > 0)
                {
                    result.RemoveAt(result.Count - 1);
                }
                result.Add(to);
            }
            else if (target != CompactHeightfield.NotConnected && LineOfSight(goal, target, true))
            {
                result.Add(to);
            }
            else if (result.Count == 0)
            {
                result.Add(Grid.SpanPosition(goal));
            }
            return result;
        }
    }

    private void EnsureScratch()
    {
        var n = Grid.Count;
        if (_g.Length != n)
        {
            _g = new float[n];
            _parent = new int[n];
            _state = new int[n];
            _stamp = 0;
        }
        if (++_stamp >= int.MaxValue / 2)
        {
            Array.Clear(_state);
            _stamp = 1;
        }
    }

    private bool IsOpen(int span) => _state[span] >> 1 == _stamp;
    private bool IsClosed(int span) => _state[span] == (_stamp << 1 | 1);
    private void MarkOpen(int span) => _state[span] = _stamp << 1;
    private void MarkClosed(int span) => _state[span] = _stamp << 1 | 1;

    public void ReleaseScratch()
    {
        lock (_lock)
        {
            _g = [];
            _parent = [];
            _state = [];
        }
    }

    private float StepPenalty(int span)
    {
        if (Grid.Distance is not { } dist)
        {
            return 0f;
        }
        var cells = dist[span] >> 1;
        return cells >= WallPenaltyCells ? 0f : (WallPenaltyCells - cells) * WallPenaltyPerCell;
    }

    private float Heuristic(int span, int gx, int gz)
    {
        var c = Grid.Column[span];
        var dx = Math.Abs(c % Grid.Width - gx);
        var dz = Math.Abs(c / Grid.Width - gz);
        return Math.Max(dx, dz) + 0.41421356f * Math.Min(dx, dz);
    }

    private bool Usable(int span) => span != CompactHeightfield.NotConnected && !Grid.Removed[span];

    private List<int>? Search(int start, int goal)
    {
        EnsureScratch();
        var gx = Grid.Column[goal] % Grid.Width;
        var gz = Grid.Column[goal] / Grid.Width;
        var open = new PriorityQueue<int, float>();
        _g[start] = 0;
        _parent[start] = -1;
        MarkOpen(start);
        open.Enqueue(start, Heuristic(start, gx, gz));
        var expansions = 0;
        while (open.TryDequeue(out var s, out _))
        {
            if (IsClosed(s))
            {
                continue;
            }
            MarkClosed(s);
            if (s == goal)
            {
                var path = new List<int>();
                for (var p = goal; p != -1; p = _parent[p])
                {
                    path.Add(p);
                }
                path.Reverse();
                return path;
            }
            if (++expansions > MaxExpansions)
            {
                return null;
            }
            for (var dir = 0; dir < 4; ++dir)
            {
                var n = Grid.Neighbor(s, dir);
                if (Usable(n))
                {
                    Relax(open, s, n, 1f, gx, gz);
                }
                var dir2 = (dir + 1) & 3;
                var m = Grid.Neighbor(s, dir2);
                if (Usable(n) && Usable(m))
                {
                    var d1 = Grid.Neighbor(n, dir2);
                    var d2 = Grid.Neighbor(m, dir);
                    if (d1 == d2 && Usable(d1))
                    {
                        Relax(open, s, d1, 1.41421356f, gx, gz);
                    }
                }
            }
        }
        return null;
    }

    private void Relax(PriorityQueue<int, float> open, int from, int to, float cost, int gx, int gz)
    {
        if (IsClosed(to))
        {
            return;
        }
        var g = _g[from] + cost * (1f + StepPenalty(to));
        if (IsOpen(to) && g >= _g[to])
        {
            return;
        }
        MarkOpen(to);
        _g[to] = g;
        _parent[to] = from;
        open.Enqueue(to, g + Heuristic(to, gx, gz));
    }

    private List<int> Smooth(List<int> path)
    {
        var result = new List<int> { path[0] };
        var i = 0;
        while (i < path.Count - 1)
        {
            var j = i + 1;
            while (j + 1 < path.Count && LineOfSight(path[i], path[j + 1]))
            {
                ++j;
            }
            result.Add(path[j]);
            i = j;
        }
        return result;
    }

    public bool LineOfSight(int from, int to, bool allowEroded = false)
    {
        bool passable(int span) => allowEroded ? span != CompactHeightfield.NotConnected : Usable(span);
        var w = Grid.Width;
        int x0 = Grid.Column[from] % w, z0 = Grid.Column[from] / w;
        int x1 = Grid.Column[to] % w, z1 = Grid.Column[to] / w;
        int dx = Math.Abs(x1 - x0), dz = Math.Abs(z1 - z0);
        var dirX = x1 > x0 ? 2 : 0;
        var dirZ = z1 > z0 ? 1 : 3;
        var cur = from;
        var err = dx - dz;
        var steps = dx + dz;
        for (var k = 0; k < steps && cur != to; ++k)
        {
            var e2 = 2 * err;
            int next;
            if (e2 > -dz && e2 < dx)
            {
                var a = Grid.Neighbor(cur, dirX);
                var b = Grid.Neighbor(cur, dirZ);
                if (!passable(a) || !passable(b))
                {
                    return false;
                }
                var da = Grid.Neighbor(a, dirZ);
                if (da != Grid.Neighbor(b, dirX) || !passable(da))
                {
                    return false;
                }
                next = da;
                err += dx - dz;
                ++k;
            }
            else if (e2 > -dz)
            {
                next = Grid.Neighbor(cur, dirX);
                err -= dz;
            }
            else
            {
                next = Grid.Neighbor(cur, dirZ);
                err += dx;
            }
            if (!passable(next) || !allowEroded && StepPenalty(next) > StepPenalty(from) + StepPenalty(to) + WallPenaltyPerCell)
            {
                return false;
            }
            cur = next;
        }
        return cur == to;
    }
}

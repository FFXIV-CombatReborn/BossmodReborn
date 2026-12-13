using System.Diagnostics;

namespace BossMod.Pathfinding.Mesh;

public sealed record class NavBakeSettings
{
    public float CellSize = 0.5f;
    public float CellHeight = 0.25f;
    public float AgentHeight = 2f;
    public float AgentRadius = 0.5f;
    public float AgentMaxClimb = 0.75f;
    public float AgentMaxSlopeDeg = 55f;
    public float SeedSearchHeight = 4f;
    public int SeedSearchCells = 6;
    public bool FilterLowHangingObstacles = true;
    public bool FilterLedgeSpans = true;
    public bool FilterLowHeightSpans = true;
    public long MaxColumns = 40_000_000;
    public CollisionSceneSettings Scene = new();
    public CollisionAssetCache? AssetCache;
    public long RouterMaxColumnsAtFullResolution = 4_000_000;

    public int WalkableHeightCells => (int)MathF.Ceiling(AgentHeight / CellHeight);
    public int WalkableClimbCells => (int)MathF.Floor(AgentMaxClimb / CellHeight);
    public int AgentRadiusCells => (int)MathF.Ceiling(AgentRadius / CellSize);
}

public sealed record class NavBakeResult(Bitmap Bitmap, Vector3 Min, Vector3 Max, int SeedsFound, int Triangles, int Spans, int WalkableSpans, int ReachedSpans, double SceneMs, double RasterMs, double FloodMs);

public sealed class CompactHeightfield
{
    public const int NotConnected = -1;

    public readonly int Width;
    public readonly int Depth;
    public readonly float CellSize;
    public readonly float CellHeight;
    public readonly Vector3 Origin;
    public const ushort OpenCeiling = ushort.MaxValue;
    private const byte NoLayer = byte.MaxValue;

    public readonly int[] CellStart;
    public readonly ushort[] Floor;
    public readonly ushort[] Ceiling;
    public readonly int[] Column;
    public readonly byte[] NeighborLayers;
    public readonly bool[] Removed;
    public int Count => Floor.Length;

    public CompactHeightfield(Heightfield hf, int walkableHeight, int walkableClimb)
    {
        Width = hf.Width;
        Depth = hf.Depth;
        CellSize = hf.CellSize;
        CellHeight = hf.CellHeight;
        Origin = hf.Origin;
        var columns = hf.Width * hf.Depth;
        CellStart = new int[columns + 1];
        var total = 0;
        for (var c = 0; c < columns; ++c)
        {
            for (var s = hf.Heads[c]; s != Heightfield.NoSpan; s = hf.SpanNext[s])
            {
                if (hf.SpanWalkable[s])
                {
                    ++total;
                }
            }
        }
        Floor = new ushort[total];
        Ceiling = new ushort[total];
        Column = new int[total];
        NeighborLayers = new byte[total * 4];
        Removed = new bool[total];
        var idx = 0;
        for (var c = 0; c < columns; ++c)
        {
            CellStart[c] = idx;
            for (var s = hf.Heads[c]; s != Heightfield.NoSpan; s = hf.SpanNext[s])
            {
                if (!hf.SpanWalkable[s])
                {
                    continue;
                }
                var next = hf.SpanNext[s];
                Floor[idx] = hf.SpanMax[s];
                Ceiling[idx] = next != Heightfield.NoSpan ? hf.SpanMin[next] : OpenCeiling;
                Column[idx] = c;
                ++idx;
            }
        }
        CellStart[columns] = idx;

        Array.Fill(NeighborLayers, NoLayer);
        for (var z = 0; z < Depth; ++z)
        {
            for (var x = 0; x < Width; ++x)
            {
                var c = ColumnIndex(x, z);
                for (int i = CellStart[c], e = CellStart[c + 1]; i < e; ++i)
                {
                    int floor = Floor[i];
                    var ceiling = CeilingOf(i);
                    for (var dir = 0; dir < 4; ++dir)
                    {
                        var nx = x + Heightfield.DirX[dir];
                        var nz = z + Heightfield.DirZ[dir];
                        if (nx < 0 || nz < 0 || nx >= Width || nz >= Depth)
                        {
                            continue;
                        }
                        var nc = ColumnIndex(nx, nz);
                        var start = CellStart[nc];
                        for (int k = start, ke = CellStart[nc + 1]; k < ke && k - start < NoLayer; ++k)
                        {
                            var bot = Math.Max(floor, Floor[k]);
                            var top = Math.Min(ceiling, CeilingOf(k));
                            if (top - bot >= walkableHeight && Math.Abs(Floor[k] - floor) <= walkableClimb)
                            {
                                NeighborLayers[i * 4 + dir] = (byte)(k - start);
                                break;
                            }
                        }
                    }
                }
            }
        }
    }

    public int CeilingOf(int span) => Ceiling[span] == OpenCeiling ? int.MaxValue : Ceiling[span];

    public int Neighbor(int span, int dir)
    {
        var layer = NeighborLayers[span * 4 + dir];
        if (layer == NoLayer)
        {
            return NotConnected;
        }
        var c = Column[span];
        var nc = dir switch
        {
            0 => c - 1,
            1 => c + Width,
            2 => c + 1,
            _ => c - Width
        };
        return CellStart[nc] + layer;
    }

    public int ColumnIndex(int x, int z) => z * Width + x;
    public Vector3 SpanPosition(int span) => new(Origin.X + (Column[span] % Width + 0.5f) * CellSize, Origin.Y + Floor[span] * CellHeight, Origin.Z + (Column[span] / Width + 0.5f) * CellSize);
    public long MemoryBytes => (long)CellStart.Length * 4 + (long)Count * (2 + 2 + 4 + 4 + 1 + 1);

    public byte[]? Distance { get; private set; }

    public void Erode(int radiusCells)
    {
        var n = Count;
        var dist = new int[n];
        Array.Fill(dist, int.MaxValue / 2);
        for (var i = 0; i < n; ++i)
        {
            var connected = 0;
            for (var dir = 0; dir < 4; ++dir)
            {
                if (Neighbor(i, dir) != NotConnected)
                {
                    ++connected;
                }
            }
            if (connected != 4)
            {
                dist[i] = 0;
            }
        }

        for (var i = 0; i < n; ++i)
        {
            var a = Neighbor(i, 0);
            if (a != NotConnected)
            {
                dist[i] = Math.Min(dist[i], dist[a] + 2);
                var aa = Neighbor(a, 3);
                if (aa != NotConnected)
                {
                    dist[i] = Math.Min(dist[i], dist[aa] + 3);
                }
            }
            var b = Neighbor(i, 3);
            if (b != NotConnected)
            {
                dist[i] = Math.Min(dist[i], dist[b] + 2);
                var bb = Neighbor(b, 2);
                if (bb != NotConnected)
                {
                    dist[i] = Math.Min(dist[i], dist[bb] + 3);
                }
            }
        }

        for (var i = n - 1; i >= 0; --i)
        {
            var a = Neighbor(i, 2);
            if (a != NotConnected)
            {
                dist[i] = Math.Min(dist[i], dist[a] + 2);
                var aa = Neighbor(a, 1);
                if (aa != NotConnected)
                {
                    dist[i] = Math.Min(dist[i], dist[aa] + 3);
                }
            }
            var b = Neighbor(i, 1);
            if (b != NotConnected)
            {
                dist[i] = Math.Min(dist[i], dist[b] + 2);
                var bb = Neighbor(b, 0);
                if (bb != NotConnected)
                {
                    dist[i] = Math.Min(dist[i], dist[bb] + 3);
                }
            }
        }

        var threshold = radiusCells * 2;
        Distance = new byte[n];
        for (var i = 0; i < n; ++i)
        {
            if (dist[i] < threshold)
            {
                Removed[i] = true;
            }
            Distance[i] = (byte)Math.Min(dist[i], 255);
        }
    }

    public int FindSpan(Vector3 pos, float searchHeight, int searchCells)
    {
        var hf = this;
        var cx = (int)MathF.Floor((pos.X - hf.Origin.X) / hf.CellSize);
        var cz = (int)MathF.Floor((pos.Z - hf.Origin.Z) / hf.CellSize);
        var targetH = (pos.Y - hf.Origin.Y) / hf.CellHeight;
        var maxDiff = searchHeight / hf.CellHeight;
        var best = NotConnected;
        var bestScore = float.MaxValue;
        for (var r = 0; r <= searchCells && best == NotConnected; ++r)
        {
            for (var dz = -r; dz <= r; ++dz)
            {
                for (var dx = -r; dx <= r; ++dx)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r)
                    {
                        continue;
                    }
                    var x = cx + dx;
                    var z = cz + dz;
                    if (x < 0 || z < 0 || x >= hf.Width || z >= hf.Depth)
                    {
                        continue;
                    }
                    var c = hf.ColumnIndex(x, z);
                    for (int i = CellStart[c], e = CellStart[c + 1]; i < e; ++i)
                    {
                        if (Removed[i])
                        {
                            continue;
                        }
                        var diff = Math.Abs(Floor[i] - targetH);
                        if (diff > maxDiff)
                        {
                            continue;
                        }
                        var score = diff + (dx * dx + dz * dz);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            best = i;
                        }
                    }
                }
            }
        }
        return best;
    }

    public bool[] Flood(ReadOnlySpan<int> seeds)
    {
        var reached = new bool[Count];
        var queue = new Queue<int>();
        foreach (var s in seeds)
        {
            if (s != NotConnected && !Removed[s] && !reached[s])
            {
                reached[s] = true;
                queue.Enqueue(s);
            }
        }
        while (queue.Count > 0)
        {
            var s = queue.Dequeue();
            for (var dir = 0; dir < 4; ++dir)
            {
                var n = Neighbor(s, dir);
                if (n != NotConnected && !Removed[n] && !reached[n])
                {
                    reached[n] = true;
                    queue.Enqueue(n);
                }
            }
        }
        return reached;
    }
}

public static class NavBitmapBaker
{
    public static readonly Color FreeColor = Color.FromARGB(0x00000000);
    public static readonly Color BlockedColor = Color.FromARGB(0xFFFF7F00);

    public static NavBakeResult Bake(uint territory, IReadOnlyList<Vector3> seeds, Vector3 minBounds, Vector3 maxBounds, NavBakeSettings? settings = null, Lumina.GameData? data = null)
    {
        settings ??= new();
        data ??= Service.LuminaGameData;
        var sw = Stopwatch.StartNew();
        var scene = CollisionScene.Build(data, territory, minBounds, maxBounds, settings.Scene, settings.AssetCache);
        var sceneMs = sw.Elapsed.TotalMilliseconds;
        if (scene.Triangles.Count == 0)
        {
            throw new InvalidOperationException($"No collision geometry found for territory {territory} in the given bounds");
        }
        return Bake(scene.Triangles, seeds, minBounds, maxBounds, settings, sceneMs);
    }

    public static NavBakeResult Bake(IReadOnlyList<CollisionTriangle> triangles, IReadOnlyList<Vector3> seeds, Vector3 minBounds, Vector3 maxBounds, NavBakeSettings settings, double sceneMs = 0)
    {
        var sw = Stopwatch.StartNew();
        var hf = BuildHeightfield(triangles, minBounds, maxBounds, settings);
        var walkableHeight = (int)MathF.Ceiling(settings.AgentHeight / settings.CellHeight);
        var walkableClimb = (int)MathF.Floor(settings.AgentMaxClimb / settings.CellHeight);
        var rasterMs = sw.Elapsed.TotalMilliseconds;

        sw.Restart();
        var chf = new CompactHeightfield(hf, walkableHeight, walkableClimb);
        chf.Erode((int)MathF.Ceiling(settings.AgentRadius / settings.CellSize));
        var seedSpans = new int[seeds.Count];
        var seedsFound = 0;
        for (var i = 0; i < seeds.Count; ++i)
        {
            seedSpans[i] = chf.FindSpan(seeds[i], settings.SeedSearchHeight, settings.SeedSearchCells);
            if (seedSpans[i] != CompactHeightfield.NotConnected)
            {
                ++seedsFound;
            }
        }
        if (seedsFound == 0)
        {
            throw new InvalidOperationException("No walkable surface found near any starting position");
        }
        var reached = chf.Flood(seedSpans);
        var sceneTriangles = triangles.Count;
        return BuildResult(hf, chf, reached, seedsFound, sceneTriangles, sceneMs, rasterMs, sw, settings);
    }

    public static Heightfield BuildHeightfield(IReadOnlyList<CollisionTriangle> triangles, Vector3 minBounds, Vector3 maxBounds, NavBakeSettings settings)
    {
        var geomMin = new Vector3(float.MaxValue);
        var geomMax = new Vector3(float.MinValue);
        foreach (var t in triangles)
        {
            geomMin = Vector3.Min(geomMin, Vector3.Min(t.A, Vector3.Min(t.B, t.C)));
            geomMax = Vector3.Max(geomMax, Vector3.Max(t.A, Vector3.Max(t.B, t.C)));
        }
        var gridMin = Vector3.Max(minBounds, geomMin);
        var gridMax = Vector3.Min(maxBounds, geomMax);
        gridMin = new(MathF.Floor(gridMin.X / settings.CellSize) * settings.CellSize, gridMin.Y - settings.CellHeight, MathF.Floor(gridMin.Z / settings.CellSize) * settings.CellSize);
        var columns = (long)MathF.Ceiling((gridMax.X - gridMin.X) / settings.CellSize) * (long)MathF.Ceiling((gridMax.Z - gridMin.Z) / settings.CellSize);
        if (columns > settings.MaxColumns)
        {
            throw new InvalidOperationException($"Bake area too large: {columns} columns, limit {settings.MaxColumns}; use smaller bounds");
        }
        if ((gridMax.Y - gridMin.Y) / settings.CellHeight >= Heightfield.MaxHeight)
        {
            gridMax.Y = gridMin.Y + (Heightfield.MaxHeight - 1) * settings.CellHeight;
        }

        var hf = new Heightfield(gridMin, gridMax, settings.CellSize, settings.CellHeight);
        var walkableHeight = (int)MathF.Ceiling(settings.AgentHeight / settings.CellHeight);
        var walkableClimb = (int)MathF.Floor(settings.AgentMaxClimb / settings.CellHeight);
        var minNormalY = MathF.Cos(settings.AgentMaxSlopeDeg * MathF.PI / 180f);
        foreach (var t in triangles)
        {
            var n = Vector3.Cross(t.B - t.A, t.C - t.A);
            var len = n.Length();
            var walkable = len > 1e-9f && MathF.Abs(n.Y) / len >= minNormalY;
            hf.RasterizeTriangle(t.A, t.B, t.C, walkable, walkableClimb);
        }
        if (settings.FilterLowHangingObstacles)
        {
            hf.FilterLowHangingWalkableObstacles(walkableClimb);
        }
        if (settings.FilterLedgeSpans)
        {
            hf.FilterLedgeSpans(walkableHeight, walkableClimb);
        }
        if (settings.FilterLowHeightSpans)
        {
            hf.FilterWalkableLowHeightSpans(walkableHeight);
        }
        return hf;
    }

    private static NavBakeResult BuildResult(Heightfield hf, CompactHeightfield chf, bool[] reached, int seedsFound, int sceneTriangles, double sceneMs, double rasterMs, Stopwatch sw, NavBakeSettings settings)
    {
        int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue, minH = int.MaxValue, maxH = int.MinValue;
        var reachedCount = 0;
        for (var i = 0; i < chf.Count; ++i)
        {
            if (!reached[i])
            {
                continue;
            }
            ++reachedCount;
            var c = chf.Column[i];
            var x = c % hf.Width;
            var z = c / hf.Width;
            minX = Math.Min(minX, x);
            maxX = Math.Max(maxX, x);
            minZ = Math.Min(minZ, z);
            maxZ = Math.Max(maxZ, z);
            minH = Math.Min(minH, chf.Floor[i]);
            maxH = Math.Max(maxH, chf.Floor[i]);
        }
        minX = Math.Max(minX - 1, 0);
        minZ = Math.Max(minZ - 1, 0);
        maxX = Math.Min(maxX + 1, hf.Width - 1);
        maxZ = Math.Min(maxZ + 1, hf.Depth - 1);

        var width = maxX - minX + 1;
        var height = maxZ - minZ + 1;
        var resolution = (int)MathF.Round(1024f / settings.CellSize);
        var bitmap = new Bitmap(width, height, FreeColor, BlockedColor, resolution);
        Array.Fill(bitmap.Pixels, (byte)0xFF);
        for (var i = 0; i < chf.Count; ++i)
        {
            if (reached[i])
            {
                var c = chf.Column[i];
                bitmap[c % hf.Width - minX, c / hf.Width - minZ] = false;
            }
        }
        var floodMs = sw.Elapsed.TotalMilliseconds;

        var walkableCount = 0;
        for (var i = 0; i < chf.Count; ++i)
        {
            if (!chf.Removed[i])
            {
                ++walkableCount;
            }
        }

        var min = new Vector3(hf.WorldX(minX), hf.WorldY(minH), hf.WorldZ(minZ));
        var max = new Vector3(hf.WorldX(maxX + 1), hf.WorldY(maxH), hf.WorldZ(maxZ + 1));
        return new(bitmap, min, max, seedsFound, sceneTriangles, hf.SpanCount, walkableCount, reachedCount, sceneMs, rasterMs, floodMs);
    }
}

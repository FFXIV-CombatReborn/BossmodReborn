namespace BossMod.Pathfinding.Mesh;

public sealed class Heightfield
{
    public const int NoSpan = -1;
    public const int MaxHeight = ushort.MaxValue;

    public readonly int Width;
    public readonly int Depth;
    public readonly float CellSize;
    public readonly float CellHeight;
    public readonly Vector3 Origin;
    public readonly int[] Heads;

    public ushort[] SpanMin = new ushort[1024];
    public ushort[] SpanMax = new ushort[1024];
    public bool[] SpanWalkable = new bool[1024];
    public int[] SpanNext = new int[1024];
    public int SpanCount => _allocated - _freed;
    private int _allocated;
    private int _freed;
    private int _freeList = NoSpan;

    public Heightfield(Vector3 min, Vector3 max, float cellSize, float cellHeight)
    {
        CellSize = cellSize;
        CellHeight = cellHeight;
        Origin = min;
        Width = Math.Max(1, (int)MathF.Ceiling((max.X - min.X) / cellSize));
        Depth = Math.Max(1, (int)MathF.Ceiling((max.Z - min.Z) / cellSize));
        Heads = new int[Width * Depth];
        Array.Fill(Heads, NoSpan);
    }

    public float WorldX(int x) => Origin.X + x * CellSize;
    public float WorldZ(int z) => Origin.Z + z * CellSize;
    public float WorldY(int h) => Origin.Y + h * CellHeight;
    public int ColumnIndex(int x, int z) => z * Width + x;

    private int AllocSpan()
    {
        if (_freeList != NoSpan)
        {
            var s = _freeList;
            _freeList = SpanNext[s];
            --_freed;
            return s;
        }
        if (_allocated == SpanMin.Length)
        {
            var size = SpanMin.Length * 2;
            Array.Resize(ref SpanMin, size);
            Array.Resize(ref SpanMax, size);
            Array.Resize(ref SpanWalkable, size);
            Array.Resize(ref SpanNext, size);
        }
        return _allocated++;
    }

    private void FreeSpan(int s)
    {
        SpanNext[s] = _freeList;
        _freeList = s;
        ++_freed;
    }

    public void AddSpan(int x, int z, int smin, int smax, bool walkable, int mergeThreshold)
    {
        var column = ColumnIndex(x, z);
        var prev = NoSpan;
        var cur = Heads[column];
        while (cur != NoSpan && SpanMin[cur] <= smax)
        {
            if (SpanMax[cur] < smin)
            {
                prev = cur;
                cur = SpanNext[cur];
                continue;
            }
            if (SpanMin[cur] < smin)
            {
                smin = SpanMin[cur];
            }
            if (SpanMax[cur] > smax)
            {
                smax = SpanMax[cur];
            }
            if (Math.Abs(smax - SpanMax[cur]) <= mergeThreshold)
            {
                walkable |= SpanWalkable[cur];
            }
            var next = SpanNext[cur];
            FreeSpan(cur);
            if (prev == NoSpan)
            {
                Heads[column] = next;
            }
            else
            {
                SpanNext[prev] = next;
            }
            cur = next;
        }

        var s = AllocSpan();
        SpanMin[s] = (ushort)smin;
        SpanMax[s] = (ushort)smax;
        SpanWalkable[s] = walkable;
        if (prev == NoSpan)
        {
            SpanNext[s] = Heads[column];
            Heads[column] = s;
        }
        else
        {
            SpanNext[s] = SpanNext[prev];
            SpanNext[prev] = s;
        }
    }

    public void RasterizeTriangle(Vector3 a, Vector3 b, Vector3 c, bool walkable, int mergeThreshold)
    {
        var bmin = Vector3.Min(a, Vector3.Min(b, c));
        var bmax = Vector3.Max(a, Vector3.Max(b, c));
        var maxX = Origin.X + Width * CellSize;
        var maxZ = Origin.Z + Depth * CellSize;
        if (bmax.X < Origin.X || bmin.X > maxX || bmax.Z < Origin.Z || bmin.Z > maxZ || bmax.Y < Origin.Y)
        {
            return;
        }

        var inv = 1f / CellSize;
        var invH = 1f / CellHeight;
        var z0 = Math.Max((int)MathF.Floor((bmin.Z - Origin.Z) * inv), -1);
        var z1 = Math.Min((int)MathF.Floor((bmax.Z - Origin.Z) * inv), Depth - 1);

        Span<Vector3> bufIn = stackalloc Vector3[12];
        Span<Vector3> bufRow = stackalloc Vector3[12];
        Span<Vector3> bufRest = stackalloc Vector3[12];
        Span<Vector3> bufCell = stackalloc Vector3[12];
        Span<Vector3> bufRowRest = stackalloc Vector3[12];
        bufIn[0] = a;
        bufIn[1] = b;
        bufIn[2] = c;
        var nIn = 3;

        for (var z = z0; z <= z1; ++z)
        {
            var cz = Origin.Z + (z + 1) * CellSize;
            DividePolygon(bufIn[..nIn], bufRow, out var nRow, bufRest, out var nRest, cz, 2);
            bufRest[..nRest].CopyTo(bufIn);
            nIn = nRest;
            if (nRow < 3 || z < 0)
            {
                if (nIn < 3)
                {
                    break;
                }
                continue;
            }

            var rminX = bufRow[0].X;
            var rmaxX = bufRow[0].X;
            for (var i = 1; i < nRow; ++i)
            {
                rminX = Math.Min(rminX, bufRow[i].X);
                rmaxX = Math.Max(rmaxX, bufRow[i].X);
            }
            var x0 = Math.Max((int)MathF.Floor((rminX - Origin.X) * inv), -1);
            var x1 = Math.Min((int)MathF.Floor((rmaxX - Origin.X) * inv), Width - 1);
            if (x1 < 0 || x0 >= Width)
            {
                continue;
            }

            var nRowIn = nRow;
            for (var x = x0; x <= x1; ++x)
            {
                var cx = Origin.X + (x + 1) * CellSize;
                DividePolygon(bufRow[..nRowIn], bufCell, out var nCell, bufRowRest, out var nRowRest, cx, 0);
                bufRowRest[..nRowRest].CopyTo(bufRow);
                nRowIn = nRowRest;
                if (nCell < 3 || x < 0)
                {
                    if (nRowIn < 3)
                    {
                        break;
                    }
                    continue;
                }

                var smin = bufCell[0].Y;
                var smax = bufCell[0].Y;
                for (var i = 1; i < nCell; ++i)
                {
                    smin = Math.Min(smin, bufCell[i].Y);
                    smax = Math.Max(smax, bufCell[i].Y);
                }
                smin -= Origin.Y;
                smax -= Origin.Y;
                if (smax < 0)
                {
                    continue;
                }
                var ismin = Math.Clamp((int)MathF.Floor(smin * invH), 0, MaxHeight);
                var ismax = Math.Clamp((int)MathF.Ceiling(smax * invH), ismin + 1, MaxHeight);
                if (ismin >= MaxHeight)
                {
                    continue;
                }
                AddSpan(x, z, ismin, ismax, walkable, mergeThreshold);

                if (nRowIn < 3)
                {
                    break;
                }
            }
        }
    }

    private static void DividePolygon(ReadOnlySpan<Vector3> input, Span<Vector3> below, out int nBelow, Span<Vector3> above, out int nAbove, float plane, int axis)
    {
        nBelow = 0;
        nAbove = 0;
        var n = input.Length;
        if (n == 0)
        {
            return;
        }
        Span<float> d = stackalloc float[12];
        for (var i = 0; i < n; ++i)
        {
            d[i] = plane - (axis == 0 ? input[i].X : input[i].Z);
        }
        for (int i = 0, j = n - 1; i < n; j = i, ++i)
        {
            var ina = d[j] >= 0;
            var inb = d[i] >= 0;
            if (ina != inb)
            {
                var s = d[j] / (d[j] - d[i]);
                var p = input[j] + (input[i] - input[j]) * s;
                if (nBelow < below.Length)
                {
                    below[nBelow++] = p;
                }
                if (nAbove < above.Length)
                {
                    above[nAbove++] = p;
                }
                if (d[i] > 0)
                {
                    if (nBelow < below.Length)
                    {
                        below[nBelow++] = input[i];
                    }
                }
                else if (d[i] < 0)
                {
                    if (nAbove < above.Length)
                    {
                        above[nAbove++] = input[i];
                    }
                }
            }
            else
            {
                if (d[i] >= 0)
                {
                    if (nBelow < below.Length)
                    {
                        below[nBelow++] = input[i];
                    }
                    if (d[i] != 0)
                    {
                        continue;
                    }
                }
                if (nAbove < above.Length)
                {
                    above[nAbove++] = input[i];
                }
            }
        }
    }

    public void FilterLowHangingWalkableObstacles(int walkableClimb)
    {
        for (var c = 0; c < Heads.Length; ++c)
        {
            var prevWalkable = false;
            var prevMax = 0;
            for (var s = Heads[c]; s != NoSpan; s = SpanNext[s])
            {
                var walkable = SpanWalkable[s];
                if (!walkable && prevWalkable && SpanMax[s] - prevMax <= walkableClimb)
                {
                    SpanWalkable[s] = true;
                }
                prevWalkable = walkable;
                prevMax = SpanMax[s];
            }
        }
    }

    public void FilterLedgeSpans(int walkableHeight, int walkableClimb)
    {
        var toClear = new List<int>();
        for (var z = 0; z < Depth; ++z)
        {
            for (var x = 0; x < Width; ++x)
            {
                for (var s = Heads[ColumnIndex(x, z)]; s != NoSpan; s = SpanNext[s])
                {
                    if (!SpanWalkable[s])
                    {
                        continue;
                    }
                    int bot = SpanMax[s];
                    var top = SpanNext[s] != NoSpan ? SpanMin[SpanNext[s]] : int.MaxValue;
                    var minh = int.MaxValue;
                    var asmin = bot;
                    var asmax = bot;
                    for (var dir = 0; dir < 4; ++dir)
                    {
                        var nx = x + DirX[dir];
                        var nz = z + DirZ[dir];
                        if (nx < 0 || nz < 0 || nx >= Width || nz >= Depth)
                        {
                            minh = Math.Min(minh, -walkableClimb - bot);
                            continue;
                        }
                        var ns = Heads[ColumnIndex(nx, nz)];
                        var nbot = -walkableClimb;
                        var ntop = ns != NoSpan ? SpanMin[ns] : int.MaxValue;
                        if (Math.Min(top, ntop) - Math.Max(bot, nbot) > walkableHeight)
                        {
                            minh = Math.Min(minh, nbot - bot);
                        }
                        for (; ns != NoSpan; ns = SpanNext[ns])
                        {
                            nbot = SpanMax[ns];
                            ntop = SpanNext[ns] != NoSpan ? SpanMin[SpanNext[ns]] : int.MaxValue;
                            if (Math.Min(top, ntop) - Math.Max(bot, nbot) > walkableHeight)
                            {
                                minh = Math.Min(minh, nbot - bot);
                                if (Math.Abs(nbot - bot) <= walkableClimb)
                                {
                                    asmin = Math.Min(asmin, nbot);
                                    asmax = Math.Max(asmax, nbot);
                                }
                            }
                        }
                    }
                    if (minh < -walkableClimb || asmax - asmin > walkableClimb)
                    {
                        toClear.Add(s);
                    }
                }
            }
        }
        foreach (var s in toClear)
        {
            SpanWalkable[s] = false;
        }
    }

    public void FilterWalkableLowHeightSpans(int walkableHeight)
    {
        for (var c = 0; c < Heads.Length; ++c)
        {
            for (var s = Heads[c]; s != NoSpan; s = SpanNext[s])
            {
                var next = SpanNext[s];
                var top = next != NoSpan ? SpanMin[next] : int.MaxValue;
                if (top - SpanMax[s] < walkableHeight)
                {
                    SpanWalkable[s] = false;
                }
            }
        }
    }

    public static readonly int[] DirX = [-1, 0, 1, 0];
    public static readonly int[] DirZ = [0, 1, 0, -1];
}

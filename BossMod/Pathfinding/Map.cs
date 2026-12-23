namespace BossMod.Pathfinding;

// 'map' used for running pathfinding algorithms
// this is essentially a square grid representing an arena (or immediate neighbourhood of the player) where we rasterize forbidden/desired zones
// area covered by each pixel can be in one of the following states:
// - default: safe to traverse but non-goal
// - danger: unsafe to traverse after X seconds (X >= 0); instead of X, we store max 'g' value (distance travelled assuming constant speed) for which pixel is still considered unblocked
// - goal: destination with X priority (X > 0); 'default' is considered a goal with priority 0
// - goal and danger are mutually exclusive, 'danger' overriding 'goal' state
// typically we try to find a path to goal with highest priority; if that fails, try lower priorities; if no paths can be found (e.g. we're currently inside an imminent aoe) we find direct path to closest safe pixel

public sealed class Map
{
    public readonly struct TeleEdge(int destIndex, float useTime, float notBeforeG)
    {
        public readonly int DestIndex = destIndex;
        public readonly float UseTime = useTime;
        public readonly float NotBeforeG = notBeforeG;
    }

    private int[] _teleEdgeOffsets = [];
    private TeleEdge[] _teleEdges = [];
    private int _teleCellCount;
    private readonly List<(int cell, TeleEdge edge)> _teleSeats = [];
    private readonly List<int> _teleEntrances = [];
    private bool[] _teleShadow = []; // cells that partially intersect a teleporter
    public bool HasTeleporters;

    public float Resolution; // pixel size, in world units
    public int Width;
    public int Height;
    public float[] PixelMaxG = []; // == MaxValue if not dangerous (TODO: consider changing to a byte per pixel?), < 0 if impassable
    public float[] PixelPriority = [];

    public WPos Center; // position of map center in world units
    public Angle Rotation; // rotation relative to world space (=> ToDirection() is equal to direction of local 'height' axis in world space)
    public WDir LocalZDivRes;

    public float MaxG; // maximal 'maxG' value of all blocked pixels
    public float MaxPriority; // maximal 'priority' value of all goal pixels

    public Map() { }

    // Initialize an explicitly sized grid. Width/height may be odd; Center follows the existing grid-origin
    // convention used by WorldToGrid/GridToWorld (for an odd dimension, the geometric midpoint is half a cellin the positive local axis from Center)
    public void InitGrid(float resolution, WPos center, int width, int height, Angle rotation = default)
    {
        Resolution = resolution;
        Width = width;
        Height = height;

        var numPixels = Width * Height;
        if (PixelMaxG.Length < numPixels)
        {
            PixelMaxG = new float[numPixels];
        }
        new Span<float>(PixelMaxG, 0, numPixels).Fill(float.MaxValue); // fill is unconditional, can we avoid it by changing storage?..
        if (PixelPriority.Length < numPixels)
        {
            PixelPriority = new float[numPixels];
        }
        else
        {
            new Span<float>(PixelPriority, 0, numPixels).Clear();
        }

        Center = center;
        Rotation = rotation;
        LocalZDivRes = rotation.ToDirection() / Resolution;

        MaxG = 0f;
        MaxPriority = 0f;

        HasTeleporters = false;
        _teleCellCount = 0;
    }

    public void Init(Map source, WPos center)
    {
        Resolution = source.Resolution;
        Width = source.Width;
        Height = source.Height;

        var numPixels = Width * Height;
        if (PixelMaxG.Length < numPixels)
        {
            PixelMaxG = new float[numPixels];
        }
        Array.Copy(source.PixelMaxG, PixelMaxG, numPixels);
        if (PixelPriority.Length < numPixels)
        {
            PixelPriority = new float[numPixels];
        }
        Array.Copy(source.PixelPriority, PixelPriority, numPixels);

        Center = center;
        Rotation = source.Rotation;
        LocalZDivRes = source.LocalZDivRes;

        MaxG = source.MaxG;
        MaxPriority = source.MaxPriority;

        HasTeleporters = false;
        _teleCellCount = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2 WorldToGridFrac(WPos world)
    {
        var offset = world - Center;
        var x = offset.Dot(LocalZDivRes.OrthoL());
        var y = offset.Dot(LocalZDivRes);
        return new((Width >> 1) + x, (Height >> 1) + y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GridToIndex(int x, int y) => y * Width + x;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GridToIndex((int x, int y) p) => GridToIndex(p.x, p.y);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (int x, int y) IndexToGrid(int index) => (index % Width, index / Width);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (int x, int y) FracToGrid(Vector2 frac) => ((int)MathF.Floor(frac.X), (int)MathF.Floor(frac.Y));
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (int x, int y) WorldToGrid(WPos world) => FracToGrid(WorldToGridFrac(world));
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (int x, int y) ClampToGrid((int x, int y) pos) => (Math.Clamp(pos.x, 0, Width - 1), Math.Clamp(pos.y, 0, Height - 1));
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WPos GridToWorld(int gx, int gy, float fx, float fy)
    {
        var rsq = Resolution * Resolution; // since we then multiply by _localZDivRes, end result is same as * res * rotation.ToDir()
        var ax = (gx - (Width >> 1) + fx) * rsq;
        var az = (gy - (Height >> 1) + fy) * rsq;
        return Center + ax * LocalZDivRes.OrthoL() + az * LocalZDivRes;
    }

    public void CellBasis(out WPos topLeft, out WDir dx, out WDir dy)
    {
        dy = LocalZDivRes * Resolution * Resolution;
        dx = dy.OrthoL();
        topLeft = Center - (Width >> 1) * dx - (Height >> 1) * dy;
    }

    // block all pixels for which function returns value smaller than threshold ('inside' shape + extra cushion)
    public void BlockPixelsInside(ShapeDistance shape, float maxG, float threshold)
    {
        MaxG = Math.Max(MaxG, maxG);
        var width = Width;
        var height = Height;
        var resolution = Resolution;
        var dir = Rotation.ToDirection();
        var dx = dir.OrthoL() * resolution;
        var dy = dir * resolution;
        var startPos = Center - ((width >> 1) - 0.5f) * dx - ((height >> 1) - 0.5f) * dy;

        for (var y = 0; y < height; ++y)
        {
            var posY = startPos + y * dy;
            var rowBaseIndex = y * width;
            for (var x = 0; x < width; ++x)
            {
                var pos = posY + x * dx;
                if (shape.Distance(pos) <= threshold)
                {
                    ref var pixel = ref PixelMaxG[rowBaseIndex + x];
                    pixel = Math.Min(pixel, maxG);
                }
            }
        }
    }

    // enumerate pixels along line starting from (x1, y1) to (x2, y2); first is not returned, last is returned
    public (int x, int y)[] EnumeratePixelsInLine(int x1, int y1, int x2, int y2)
    {
        var absDx = Math.Abs(x2 - x1);
        var absDy = Math.Abs(y2 - y1);
        var estimatedLength = Math.Max(absDx, absDy);

        var result = new (int x, int y)[estimatedLength];

        int dx = absDx, sx = x1 < x2 ? 1 : -1;
        int dy = -absDy, sy = y1 < y2 ? 1 : -1;
        int err = dx + dy, e2;

        for (var i = 0; i < estimatedLength; ++i)
        {
            e2 = 2 * err;
            if (e2 >= dy)
            {
                err += dy;
                x1 += sx;
            }
            if (e2 <= dx)
            {
                err += dx;
                y1 += sy;
            }

            result[i] = (x1, y1);
        }

        return result;
    }

    public void BuildTeleporterEdges(Teleporter[] teleporters)
    {
        var w = Width;
        var h = Height;
        var cellCount = w * h;

        _teleCellCount = cellCount;
        if (_teleEdgeOffsets.Length < cellCount + 1)
        {
            _teleEdgeOffsets = new int[cellCount + 1];
        }
        else
        {
            Array.Clear(_teleEdgeOffsets, 0, cellCount + 1);
        }
        if (_teleShadow.Length < cellCount)
        {
            _teleShadow = new bool[cellCount];
        }
        else
        {
            Array.Clear(_teleShadow, 0, cellCount);
        }

        _teleSeats.Clear();
        _teleEntrances.Clear();
        HasTeleporters = false;

        var pxMaxG = PixelMaxG;
        var len = teleporters.Length;
        var radToPix = 1f / Resolution;
        CellBasis(out var topLeft, out var dx, out var dy);

        for (var i = 0; i < len; ++i)
        {
            ref readonly var tp = ref teleporters[i];
            var searchRadius = Math.Max(1, (int)MathF.Ceiling(tp.Radius * radToPix));
            AddPad(tp.Entrance, tp.Radius, new(SnapToPassableIndex(tp.Exit, searchRadius), tp.UseTime, tp.NotBeforeG));
            if (tp.Bidirectional)
            {
                AddPad(tp.Exit, tp.Radius, new(SnapToPassableIndex(tp.Entrance, searchRadius), tp.UseTime, tp.NotBeforeG));
            }
        }

        var seats = CollectionsMarshal.AsSpan(_teleSeats);
        var total = seats.Length;
        if (total == 0)
        {
            return;
        }

        HasTeleporters = true;
        if (_teleEdges.Length < total)
        {
            _teleEdges = new TeleEdge[total];
        }

        var offs = _teleEdgeOffsets;
        for (var i = 0; i < total; ++i)
        {
            ++offs[seats[i].cell];
        }

        var end = 0;
        for (var i = 0; i < cellCount; ++i)
        {
            if (offs[i] != 0)
            {
                _teleEntrances.Add(i);
                end += offs[i];
            }
            offs[i] = end;
        }
        offs[cellCount] = end;

        for (var i = total - 1; i >= 0; --i)
        {
            ref readonly var seat = ref seats[i];
            _teleEdges[--offs[seat.cell]] = seat.edge;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Dist2ToSegment(in WPos p, in WPos a, in WPos b)
        {
            var ab = b - a;
            var ap = p - a;
            var denom = ab.Dot(ab);
            var t = denom > 1e-12f ? Math.Clamp(ap.Dot(ab) / denom, 0f, 1f) : 0f;
            return (p - (a + t * ab)).LengthSq();
        }

        void ClassifyCell(int x, int y, in WPos center, float r2, out bool fullyInside, out bool intersects)
        {
            var tl = topLeft + y * dy + x * dx;
            var tr = tl + dx;
            var bl = tl + dy;
            var br = tr + dy;

            var itl = (tl - center).LengthSq() <= r2;
            var itr = (tr - center).LengthSq() <= r2;
            var ibl = (bl - center).LengthSq() <= r2;
            var ibr = (br - center).LengthSq() <= r2;

            fullyInside = itl && itr && ibl && ibr;
            intersects = itl || itr || ibl || ibr ||
                Dist2ToSegment(center, tl, tr) <= r2 ||
                Dist2ToSegment(center, tr, br) <= r2 ||
                Dist2ToSegment(center, br, bl) <= r2 ||
                Dist2ToSegment(center, bl, tl) <= r2;
        }

        int SnapToPassableIndex(WPos p, int searchRadius)
        {
            var frac = WorldToGridFrac(p);
            var (gx, gy) = FracToGrid(frac);
            if (InBounds(gx, gy) && pxMaxG[GridToIndex(gx, gy)] >= 0f)
            {
                return GridToIndex(gx, gy);
            }

            var best = -1;
            var bestDist = float.MaxValue;
            var x2 = Math.Min(w - 1, gx + searchRadius);
            var y2 = Math.Min(h - 1, gy + searchRadius);
            for (var y = Math.Max(0, gy - searchRadius); y <= y2; ++y)
            {
                for (var x = Math.Max(0, gx - searchRadius); x <= x2; ++x)
                {
                    var idx = GridToIndex(x, y);
                    var dist = (new Vector2(x + 0.5f, y + 0.5f) - frac).LengthSquared();
                    if (dist < bestDist && pxMaxG[idx] >= 0f)
                    {
                        best = idx;
                        bestDist = dist;
                    }
                }
            }
            return best;
        }

        void AddPad(WPos center, float radius, TeleEdge edge)
        {
            var frac = WorldToGridFrac(center);
            var radG = radius * radToPix;
            var r2 = radius * radius;
            var hasExit = edge.DestIndex >= 0;
            var hasSeat = false;

            var xMin = Math.Max(0, (int)MathF.Floor(frac.X - radG) - 1);
            var xMax = Math.Min(w - 1, (int)MathF.Ceiling(frac.X + radG) + 1);
            var yMin = Math.Max(0, (int)MathF.Floor(frac.Y - radG) - 1);
            var yMax = Math.Min(h - 1, (int)MathF.Ceiling(frac.Y + radG) + 1);

            for (var y = yMin; y <= yMax; ++y)
            {
                for (var x = xMin; x <= xMax; ++x)
                {
                    var idx = GridToIndex(x, y);
                    if (pxMaxG[idx] < 0f)
                    {
                        continue;
                    }

                    ClassifyCell(x, y, center, r2, out var fullyInside, out var intersects);
                    if (fullyInside && hasExit)
                    {
                        _teleSeats.Add((idx, edge));
                        hasSeat = true;
                    }
                    else if (intersects)
                    {
                        _teleShadow[idx] = true;
                        HasTeleporters = true;
                    }
                }
            }

            if (hasExit && !hasSeat)
            {
                var (cx, cy) = FracToGrid(frac);
                if (InBounds(cx, cy) && pxMaxG[GridToIndex(cx, cy)] >= 0f)
                {
                    var idx = GridToIndex(cx, cy);
                    _teleShadow[idx] = false;
                    _teleSeats.Add((idx, edge));
                }
            }
        }
    }

    public ReadOnlySpan<int> TeleEntrances => CollectionsMarshal.AsSpan(_teleEntrances);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasTeleEdges(int index)
    {
        var offs = _teleEdgeOffsets;
        return (uint)index < (uint)_teleCellCount && offs[index] != offs[index + 1];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<TeleEdge> TeleEdgesForIndex(int index)
    {
        if ((uint)index >= (uint)_teleCellCount)
        {
            return [];
        }
        var off = _teleEdgeOffsets;
        var start = off[index];
        var count = off[index + 1] - start;
        return new(_teleEdges, start, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTeleShadow(int index) => (uint)index < (uint)_teleCellCount && _teleShadow[index];
}

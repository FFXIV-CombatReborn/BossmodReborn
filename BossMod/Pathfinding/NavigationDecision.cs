using System.Buffers;
using System.Diagnostics;
using System.Threading;

namespace BossMod.Pathfinding;

// utility for selecting player's navigation target
// there are several goals that navigation has to meet, in following rough priority
// 1. stay away from aoes; tricky thing is that sometimes it is ok to temporarily enter aoe, if we're sure we'll exit it in time
// 2. maintain uptime - this is represented by being in specified range of specified target, and not moving to interrupt casts unless needed
// 3. execute positionals - this is strictly less important than points above, we only do that if we can meet other conditions
// 4. be in range of healers - even less important, but still nice to do

public struct NavigationDecision
{
    // context that allows reusing large memory allocations
    public sealed class Context
    {
        public Map Map = new();
        public ThetaStar ThetaStar = new();
        public uint LastProcessedVersion = uint.MaxValue;
        public float LastCushion;

        public void Invalidate() => LastProcessedVersion = uint.MaxValue;
    }

    public WPos? Destination;
    public WPos? NextWaypoint;
    public float LeewaySeconds; // can be used for finishing casts / slidecasting etc.
    public float TimeToGoal;

    public long RasterizeTime;
    public long PathfindTime;

    public const float ActivationTimeCushion = 1f; // reduce time between now and activation by this value in seconds; increase for more conservativeness

    public static NavigationDecision Build(Context ctx, DateTime currentTime, AIHints hints, Actor player, float playerSpeed = 6f, float forbiddenZoneCushion = default)
    {
        var startTime = Stopwatch.GetTimestamp();

        var pos = player.Position;
        if (ctx.LastProcessedVersion != hints.Version || ctx.LastCushion != forbiddenZoneCushion)
        {
            hints.InitPathfindMap(ctx.Map);
            // make local copies of forbidden zones and goals to ensure no race conditions during async pathfinding
            if (hints.TemporaryObstacles.Count != 0)
            {
                RasterizeVoidzones(ctx.Map, hints.TemporaryObstacles.ToArray());
            }
            if (hints.ForbiddenZones.Count != 0)
            {
                RasterizeForbiddenZones(ctx.Map, hints.ForbiddenZones.ToArray(), currentTime);
            }
            if (hints.GoalZonesEnabled && player.CastInfo == null) // don't rasterize goal zones if casting or if inside a very dangerous pixel
            {
                var gridPos = ctx.Map.WorldToGrid(pos);
                var inBounds = ctx.Map.InBounds(gridPos.x, gridPos.y);
                if (!inBounds || ctx.Map.PixelMaxG[ctx.Map.GridToIndex(gridPos)] >= 1f) // prioritize safety over uptime
                {
                    if (hints.GoalZones.Count != 0)
                    {
                        RasterizeGoalZones(ctx.Map, hints.GoalZones.ToArray());
                    }
                    if (forbiddenZoneCushion > 0f)
                    {
                        AvoidForbiddenZone(ctx.Map, forbiddenZoneCushion);
                    }
                }
            }
            ctx.LastProcessedVersion = hints.Version;
            ctx.LastCushion = forbiddenZoneCushion;
        }

        if (hints.Teleporters.Count != 0)
        {
            ctx.Map.BuildTeleporterEdges([.. hints.Teleporters]);
        }

        var rasterFinish = Stopwatch.GetTimestamp();

        var startGrid = ctx.Map.WorldToGrid(pos);
        if (ctx.Map.InBounds(startGrid.x, startGrid.y))
        {
            var startIdx = ctx.Map.GridToIndex(startGrid.x, startGrid.y);
            if (ctx.Map.PixelMaxG[startIdx] == float.MaxValue && ctx.Map.PixelPriority[startIdx] == ctx.Map.MaxPriority)
            {
                ctx.ThetaStar.StartNodeIndex = startIdx;
                return new NavigationDecision() { LeewaySeconds = float.MaxValue, TimeToGoal = 0f, PathfindTime = Stopwatch.GetTimestamp() - rasterFinish, RasterizeTime = rasterFinish - startTime };
            }
        }
        else
        {
            ctx.Invalidate();
        }

        // execute pathfinding
        ctx.ThetaStar.Start(ctx.Map, pos, 1f / playerSpeed);
        var bestNodeIndex = ctx.ThetaStar.Execute();
        ref var bestNode = ref ctx.ThetaStar.NodeByIndex(bestNodeIndex);
        var waypoints = GetFirstWaypoints(ctx.ThetaStar, ctx.Map, bestNodeIndex, pos);
        var finishTime = Stopwatch.GetTimestamp();
        return new NavigationDecision() { Destination = waypoints.first, NextWaypoint = waypoints.second, LeewaySeconds = bestNode.PathLeeway, TimeToGoal = bestNode.GScore, PathfindTime = finishTime - rasterFinish, RasterizeTime = rasterFinish - startTime };
    }

    private static void AvoidForbiddenZone(Map map, float forbiddenZoneCushion)
    {
        var d = (int)(Math.Clamp(forbiddenZoneCushion, 0f, 3f) / map.Resolution);
        if (d <= 0)
        {
            return;
        }

        var width = map.Width;
        var height = map.Height;
        var pixelMaxG = map.PixelMaxG;
        var pixelPriority = map.PixelPriority;

        var nearInRow = ArrayPool<byte>.Shared.Rent(width * height);
        var nearInColumn = ArrayPool<int>.Shared.Rent(width);
        try
        {
            for (var y = 0; y < height; ++y)
            {
                var rowBase = y * width;
                var last = -d - 1;
                for (var x = 0; x < width; ++x)
                {
                    if (pixelMaxG[rowBase + x] != float.MaxValue)
                    {
                        last = x;
                    }
                    nearInRow[rowBase + x] = x - last <= d ? (byte)1 : (byte)0;
                }
                last = width + d;
                for (var x = width - 1; x >= 0; --x)
                {
                    if (pixelMaxG[rowBase + x] != float.MaxValue)
                    {
                        last = x;
                    }
                    if (last - x <= d)
                    {
                        nearInRow[rowBase + x] = 1;
                    }
                }
            }

            Array.Clear(nearInColumn, 0, width);
            for (var y = 0; y < Math.Min(d, height); ++y)
            {
                var rowBase = y * width;
                for (var x = 0; x < width; ++x)
                {
                    nearInColumn[x] += nearInRow[rowBase + x];
                }
            }

            var maxPriority = float.NegativeInfinity;
            for (var y = 0; y < height; ++y)
            {
                if (y + d < height)
                {
                    var addBase = (y + d) * width;
                    for (var x = 0; x < width; ++x)
                    {
                        nearInColumn[x] += nearInRow[addBase + x];
                    }
                }
                if (y - d > 0)
                {
                    var removeBase = (y - d - 1) * width;
                    for (var x = 0; x < width; ++x)
                    {
                        nearInColumn[x] -= nearInRow[removeBase + x];
                    }
                }

                var rowBase = y * width;
                for (var x = 0; x < width; ++x)
                {
                    var idx = rowBase + x;
                    if (nearInColumn[x] != 0 && pixelMaxG[idx] == float.MaxValue)
                    {
                        pixelPriority[idx] -= 0.125f;
                    }
                    maxPriority = Math.Max(maxPriority, pixelPriority[idx]);
                }
            }
            map.MaxPriority = maxPriority;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(nearInRow);
            ArrayPool<int>.Shared.Return(nearInColumn);
        }
    }

    private static void RasterizeForbiddenZones(Map map, (ShapeDistance shapeDistance, DateTime activation, ulong source)[] zones, DateTime current)
    {
        // very slight difference in activation times cause issues for pathfinding - cluster them together
        var lenZones = zones.Length;
        var zonesFixed = new ShapeDistance[lenZones];
        var gFixed = new float[lenZones];
        DateTime clusterEnd = default, globalEnd = current.AddSeconds(120d);
        float clusterG = default;

        for (var i = 0; i < lenZones; ++i)
        {
            ref var zone = ref zones[i];
            var activation = zone.activation.Clamp(current, globalEnd);
            if (activation > clusterEnd)
            {
                clusterG = ActivationToG(activation, current);
                clusterEnd = activation.AddSeconds(0.5d);
            }
            zonesFixed[i] = zone.shapeDistance;
            gFixed[i] = clusterG;
        }

        var width = map.Width;
        var pixelMaxG = map.PixelMaxG;
        var pixelPriority = map.PixelPriority;
        var height = map.Height;
        var lenPixelMaxG = width * height;

        var cushion = map.Resolution * 0.5f;
        map.MaxG = clusterG;

        map.CellBasis(out var topLeft, out var dx, out var dy);

        // Partition rows so each worker computes its own local 'top-edge' scratch for rows [ys..ye]
        var rangePartitioner = Partitioner.Create(0, height);

        Parallel.ForEach(rangePartitioner, range =>
        {
            var ys = range.Item1;
            var ye = range.Item2;
            var rowsToCompute = Math.Min(ye, height) - ys;
            // allocate local scratch for rowsToCompute + 1 (extra row if available)
            var scratchRows = rowsToCompute + 1; // the +1 may correspond to row ys+rowsToCompute (i.e., ye)
            var localScratch = ArrayPool<float>.Shared.Rent(scratchRows * width);
            Span<int> idxBuf0 = stackalloc int[lenZones];
            Span<int> idxBuf1 = stackalloc int[lenZones];
            var prevIdx = idxBuf0;
            var curIdx = idxBuf1;
            var prevCount = 0;
            var curCount = 0;

            try
            {
                // for r in [0..scratchRows), compute row r's scratch + active set,
                // then immediately process row (r-1) using prev active set and row r as bottom edge.
                for (var r = 0; r < scratchRows; ++r)
                {
                    var row = ys + r;

                    // build active set for current row (unless beyond bottom)
                    if (row < height)
                    {
                        var rowCenter = topLeft + (row + 0.5f) * dy;
                        curCount = 0;
                        for (var i = 0; i < lenZones; ++i)
                        {
                            if (zonesFixed[i].RowIntersectsShape(rowCenter, dx, width, cushion))
                            {
                                curIdx[curCount++] = i;
                            }
                        }
                    }
                    else
                    {
                        // past the arena bottom; no active shapes for this pseudo-row
                        curCount = 0;
                    }

                    // fill top-edge scratch for row r
                    {
                        var baseIndex = r * width;

                        if (row >= height || curCount == 0)
                        {
                            // either out of bounds or no zones affect this row
                            localScratch.AsSpan(baseIndex, width).Fill(float.MaxValue);
                        }
                        else
                        {
                            var slice = curIdx[..curCount];
                            var leftPos = topLeft + row * dy;
                            var leftG = CalculateMaxG(slice, zonesFixed, gFixed, leftPos);
                            var x = 0;

                            while (x < width)
                            {
                                var idx = row * width + x;
                                if (pixelMaxG[idx] < 0f && (r == 0 || pixelMaxG[idx - width] < 0f))
                                {
                                    // blocked run
                                    do
                                    {
                                        localScratch[baseIndex + x] = float.MaxValue;
                                        leftPos += dx;
                                        ++x;
                                        if (x >= width)
                                        {
                                            break;
                                        }
                                        idx = row * width + x;
                                    } while (pixelMaxG[idx] < 0f && (r == 0 || pixelMaxG[idx - width] < 0f));

                                    if (x < width)
                                    {
                                        leftG = CalculateMaxG(slice, zonesFixed, gFixed, leftPos); // advance boundary corner
                                    }
                                    continue;
                                }

                                // normal cell
                                var rightPos = leftPos + dx;
                                var rightG = CalculateMaxG(slice, zonesFixed, gFixed, rightPos);
                                localScratch[baseIndex + x] = Math.Min(leftG, rightG);
                                leftPos = rightPos;
                                leftG = rightG;
                                ++x;
                            }
                        }
                    }

                    // process previous real row (y = ys + r - 1) as soon as bottom edge (row r) is ready
                    if (r > 0)
                    {
                        var y = ys + r - 1;
                        if (y < height && (prevCount != 0 || curCount != 0 || y + 1 >= height))
                        {
                            var rowBase = (r - 1) * width; // top edge for row y
                            var nextRowBase = r * width; // bottom edge for row y
                            var slicePrev = prevIdx[..prevCount];
                            var minZoneG = prevCount > 0 ? gFixed[slicePrev[0]] : float.MaxValue;
                            var centerPos = topLeft + (y + 0.5f) * dy + 0.5f * dx;
                            var rowCellBase = y * width;

                            for (var x = 0; x < width; ++x, centerPos += dx)
                            {
                                var idx = rowCellBase + x;
                                if (pixelMaxG[idx] < 0f)
                                {
                                    continue;
                                }

                                var topG = localScratch[rowBase + x];

                                float bottomG;
                                if (y + 1 < height)
                                {
                                    bottomG = localScratch[nextRowBase + x];
                                }
                                else
                                {
                                    var cornerPos = topLeft + (y + 1) * dy + x * dx;
                                    bottomG = Math.Min(CalculateMaxG(slicePrev, zonesFixed, gFixed, cornerPos), CalculateMaxG(slicePrev, zonesFixed, gFixed, cornerPos + dx));
                                }

                                var cellEdgeG = Math.Min(Math.Min(topG, bottomG), pixelMaxG[idx]);
                                var finalG = prevCount > 0 && cellEdgeG > minZoneG
                                    ? Math.Min(cellEdgeG, CalculateMaxGCenter(slicePrev, zonesFixed, gFixed, centerPos, cushion, cellEdgeG))
                                    : cellEdgeG;

                                var oldVal = pixelMaxG[idx];
                                if (finalG < oldVal)
                                {
                                    pixelMaxG[idx] = finalG;
                                    if (oldVal == float.MaxValue)
                                    {
                                        pixelPriority[idx] = float.MinValue;
                                    }
                                }
                            }
                        }
                    }

                    // swap ring slots
                    var tmpIdx = prevIdx;
                    prevIdx = curIdx;
                    curIdx = tmpIdx;
                    (prevCount, curCount) = (curCount, prevCount);
                }
            }
            finally
            {
                ArrayPool<float>.Shared.Return(localScratch, clearArray: false);
            }
        });

        for (var i = 0; i < lenPixelMaxG; ++i)
        {
            if (pixelMaxG[i] == float.MaxValue)
            {
                return;
            }
        }
        // everything is dangerous, clear least dangerous so that pathfinding works reasonably
        // note that max value could be smaller than MaxG, if more dangerous stuff overlaps it
        var realMaxG = 0f;
        for (var iCell = 0; iCell < lenPixelMaxG; ++iCell)
        {
            realMaxG = Math.Max(realMaxG, pixelMaxG[iCell]);
        }
        for (var iCell = 0; iCell < lenPixelMaxG; ++iCell)
        {
            if (pixelMaxG[iCell] == realMaxG)
            {
                pixelMaxG[iCell] = float.MaxValue;
                pixelPriority[iCell] = default;
            }
        }

        static float CalculateMaxGCenter(ReadOnlySpan<int> idx, ShapeDistance[] shapeDistance, float[] g, in WPos p, float cushion, float cutoff)
        {
            var count = idx.Length;
            for (var i = 0; i < count; ++i)
            {
                var id = idx[i];
                if (g[id] >= cutoff)
                {
                    break;
                }
                if (shapeDistance[id].WithinDistance(p, cushion))
                {
                    return g[id];
                }
            }
            return float.MaxValue;
        }

        static float CalculateMaxG(ReadOnlySpan<int> idx, ShapeDistance[] shapeDistance, float[] g, in WPos p)
        {
            // pip test for corners
            var count = idx.Length;
            for (var i = 0; i < count; ++i)
            {
                var id = idx[i];
                if (shapeDistance[id].Contains(p))
                {
                    return g[id];
                }
            }
            return float.MaxValue;
        }
        static float ActivationToG(DateTime activation, DateTime current) => Math.Max(0f, (float)(activation - current).TotalSeconds - ActivationTimeCushion);
    }

    public static void RasterizeGoalZones(Map map, Func<WPos, float>[] goals)
    {
        var width = map.Width;
        var height = map.Height;
        map.CellBasis(out var topLeft, out var dx, out var dy);

        var globalMaxPriority = float.MinValue;
        var rangePartitioner = Partitioner.Create(0, height);
        var pixelMaxG = map.PixelMaxG;
        var pixelPriority = map.PixelPriority;

        Parallel.ForEach(rangePartitioner, static () => float.MinValue, (range, loopState, localMax) =>
            {
                var ys = range.Item1;
                var ye = range.Item2;

                var rows = Math.Max(0, Math.Min(ye, height) - ys);
                var scratchRows = rows + 1; // extra row for bottom corners
                var scratchLen = scratchRows * width;

                var localScratch = ArrayPool<float>.Shared.Rent(scratchLen);
                try
                {
                    // Fill corner mins for each scratch row
                    for (var r = 0; r < scratchRows; ++r)
                    {
                        var row = ys + r;
                        var baseIdx = r * width;
                        var hasAbove = r > 0;
                        var hasBelow = row < ye;
                        var aboveBase = (row - 1) * width;
                        var belowBase = row * width;

                        var leftP = 0f;
                        var haveLeft = false;
                        var leftPos = topLeft + row * dy;

                        for (var x = 0; x < width; ++x, leftPos += dx)
                        {
                            var needed = hasAbove && pixelMaxG[aboveBase + x] == float.MaxValue || hasBelow && pixelMaxG[belowBase + x] == float.MaxValue;
                            if (!needed)
                            {
                                haveLeft = false;
                                continue;
                            }
                            if (!haveLeft)
                            {
                                leftP = TotalPriority(goals, leftPos);
                                haveLeft = true;
                            }
                            var rightP = TotalPriority(goals, leftPos + dx);
                            localScratch[baseIdx + x] = Math.Min(leftP, rightP);
                            leftP = rightP;
                        }
                    }

                    // produce final cell priorities
                    for (var y = ys; y < ye; ++y)
                    {
                        var rowBase = (y - ys) * width;
                        var nextRowBase = rowBase + width;

                        var idx = y * width;
                        for (var x = 0; x < width; ++x, ++idx)
                        {
                            var topP = localScratch[rowBase + x];
                            var bottomP = localScratch[nextRowBase + x];

                            var cellP = (pixelMaxG[idx] == float.MaxValue) ? Math.Min(topP, bottomP) : float.MinValue;
                            if (cellP != float.MinValue)
                            {
                                pixelPriority[idx] = cellP;
                            }

                            if (cellP > localMax)
                            {
                                localMax = cellP;
                            }
                        }
                    }
                    return localMax;
                }
                finally
                {
                    ArrayPool<float>.Shared.Return(localScratch, clearArray: false);
                }
            },
            localMax =>
            {
                float initVal, newVal;
                do
                {
                    initVal = globalMaxPriority;
                    newVal = Math.Max(initVal, localMax);
                }
                while (initVal != Interlocked.CompareExchange(ref globalMaxPriority, newVal, initVal));
            });

        map.MaxPriority = globalMaxPriority;

        static float TotalPriority(Func<WPos, float>[] goals, WPos pos)
        {
            var total = 0f;
            var len = goals.Length;
            for (var i = 0; i < len; ++i)
            {
                total += goals[i](pos);
            }
            return total;
        }
    }

    public static void RasterizeVoidzones(Map map, ShapeDistance[] zones)
    {
        var len = zones.Length;
        var width = map.Width;
        var height = map.Height;

        var cushion = map.Resolution * 0.5f;

        map.CellBasis(out var topLeft, out var dx, out var dy);
        var halfdxdy = dx * 0.5f + dy * 0.5f;

        var partitioner = Partitioner.Create(0, height);
        var pixelMaxG = map.PixelMaxG;
        var pixelPriority = map.PixelPriority;

        Parallel.ForEach(partitioner, range =>
        {
            var ys = range.Item1;
            var ye = range.Item2;

            Span<int> activeIdx = stackalloc int[len];
            for (var y = ys; y < ye; ++y)
            {
                var rowCenter = topLeft + (y + 0.5f) * dy;
                var count = 0;
                for (var i = 0; i < len; ++i)
                {
                    if (zones[i].RowIntersectsShape(rowCenter, dx, width, cushion))
                    {
                        activeIdx[count++] = i;
                    }
                }

                if (count == 0)
                {
                    continue;
                }
                var rowBaseIndex = y * width;
                var rowTopLeft = topLeft + y * dy;

                for (var x = 0; x < width; ++x)
                {
                    var idx = rowBaseIndex + x;

                    if (pixelMaxG[idx] < 0f)
                    {
                        continue; // arena bounds already blocked
                    }

                    var tl = rowTopLeft + x * dx;
                    var tr = tl + dx;
                    var bl = tl + dy;
                    var br = tr + dy;
                    var center = tl + halfdxdy;

                    for (var j = 0; j < count; ++j)
                    {
                        ref var shape = ref zones[activeIdx[j]];

                        // center with cushion, corners without
                        if (shape.WithinDistance(center, cushion) || shape.Contains(tl) || shape.Contains(br) || shape.Contains(tr) || shape.Contains(bl))
                        {
                            pixelMaxG[idx] = -1f;
                            pixelPriority[idx] = float.MinValue;
                            break;
                        }
                    }
                }
            }
        });
    }

    private static (WPos? first, WPos? second) GetFirstWaypoints(ThetaStar pf, Map map, int cell, WPos startingPos)
    {
        ref var startingNode = ref pf.NodeByIndex(cell);

        if (cell == pf.StartNodeIndex && startingNode.PathMinG == float.MaxValue)
        {
            return default; // we're already in safe zone
        }

        var nextCell = cell;
        var iterations = 0; // iteration counter to prevent rare cases of infinite loops
        var maxIterations = map.Width * map.Height;
        do
        {
            ref var node = ref pf.NodeByIndex(cell);
            if (node.ParentIndex == pf.StartNodeIndex || ++iterations == maxIterations)
            {
                if (cell != pf.StartNodeIndex && map.HasTeleporters)
                {
                    foreach (ref readonly var edge in map.TeleEdgesForIndex(pf.StartNodeIndex))
                    {
                        if (edge.DestIndex == cell)
                        {
                            return default;
                        }
                    }
                }
                if (map.IndexToGrid(cell) == map.WorldToGrid(startingPos))
                {
                    return default;
                }
                return (pf.CellCenter(cell), pf.CellCenter(nextCell));
            }
            nextCell = cell;
            cell = node.ParentIndex;
        }
        while (true);
    }
}

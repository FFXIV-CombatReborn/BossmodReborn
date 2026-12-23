using System.Buffers;

namespace BossMod.Pathfinding;

public sealed class ThetaStar
{
    public enum Score
    {
        JustBad, // the path is unsafe (there are cells along the path with negative leeway, and some cells have lower max-g than starting cell), destination is unsafe and has same or lower max-g than starting cell
        UltimatelyBetter, // the path is unsafe (there are cells along the path with negative leeway, and some cells have lower max-g than starting cell), destination is unsafe but has larger max-g than starting cell
        UltimatelySafe, // the path is unsafe (there are cells along the path with negative leeway, and some cells have lower max-g than starting cell), however destination is safe
        UnsafeAsStart, // the path is unsafe (there are cells along the path with negative leeway, but no max-g lower than starting cell), destination is unsafe with same max-g as starting cell (starting cell will have this score if its max-g is <= 0)
        SemiSafeAsStart, // the path is semi-safe (no cell along the path has negative leeway or max-g lower than starting cell), destination is unsafe with same max-g as starting cell (starting cell will have this score if its max-g is > 0)
        UnsafeImprove, // the path is unsafe (there are cells along the path with negative leeway, but no max-g lower than starting cell), destination is at least better than start
        SemiSafeImprove, // the path is semi-safe (no cell along the path has negative leeway or max-g lower than starting cell), destination is unsafe but better than start
        Safe, // the path reaches safe cell and is fully safe (no cell along the path has negative leeway) (starting cell will have this score if it's safe)
        SafeBetterPrio, // the path reaches safe cell with a higher goal priority than starting cell (but less than max) and is fully safe (no cell along the path has negative leeway)
        SafeMaxPrio // the path reaches safe cell with max goal priority and is fully safe (no cell along the path has negative leeway)
    }

    public struct Node
    {
        public float GScore;
        public float HScore;
        public float PathLeeway; // min diff along path between node's g-value and cell's g-value
        public float PathMinG; // minimum 'max g' value along path
        public int ParentIndex;
        public int OpenHeapIndex; // -1 if in closed list, 0 if not in any lists, otherwise (index+1)
        public Score Score;

        public readonly float FScore => GScore + HScore;
    }

    private Map _map = new();
    private Node[] _nodes = [];
    private readonly List<int> _openList = [];
    private float _deltaGSide;
    private float _deltaGDiag;

    public int StartNodeIndex;
    private float _startMaxG;
    private float _startPrio;
    private Score _startScore;

    private int _bestIndex; // node with best score
    private int _fallbackIndex; // best 'fallback' node: node that we don't necessarily want to go to, but might want to move closer to it (to the parent)

    // statistics
    public int NumSteps;
    public int NumReopens;
    private bool _hasTeleporters;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref Node NodeByIndex(int index) => ref _nodes[index];
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WPos CellCenter(int index) => _map.GridToWorld(index % _map.Width, index / _map.Width, 0.5f, 0.5f);

    // gMultiplier is typically inverse speed, which turns g-values into time
    public void Start(Map map, WPos startPos, float gMultiplier)
    {
        _map = map;
        var numPixels = map.Width * map.Height;
        if (_nodes.Length < numPixels)
        {
            _nodes = new Node[numPixels];
        }
        else
        {
            new Span<Node>(_nodes, 0, numPixels).Clear();
        }
        _openList.Clear();
        _deltaGSide = map.Resolution * gMultiplier;
        _deltaGDiag = _deltaGSide * 1.414214f;
        _hasTeleporters = map.HasTeleporters;

        var gridPos = map.WorldToGrid(startPos);
        var start = map.ClampToGrid(gridPos);
        StartNodeIndex = _bestIndex = _fallbackIndex = _map.GridToIndex(start.x, start.y);
        if (!map.InBounds(gridPos.x, gridPos.y)) // hack to make AI go back into arena bounds after failed knockbacks etc
        {
            _map.PixelPriority[StartNodeIndex] = float.MinValue;
        }

        PrefillH();

        _startMaxG = _map.PixelMaxG[StartNodeIndex];
        _startPrio = _map.PixelPriority[StartNodeIndex];
        _startScore = CalculateScore(_startMaxG, _startMaxG, _startMaxG, StartNodeIndex);

        NumSteps = NumReopens = 0;

        ref var startNode = ref _nodes[StartNodeIndex];
        startNode = new()
        {
            GScore = 0f,
            HScore = startNode.HScore,
            ParentIndex = StartNodeIndex, // start's parent is self
            PathLeeway = _startMaxG,
            PathMinG = _startMaxG,
            Score = _startScore,
        };
        AddToOpen(StartNodeIndex);
    }

    // returns whether search is to be terminated; on success, first node of the open list would contain found goal
    private static readonly int[] _dx = [0, -1, 1, -1, 1, 0, -1, 1];
    private static readonly int[] _dy = [-1, -1, -1, 0, 0, 1, 1, 1];
    private static readonly bool[] _diagonal = [false, true, true, false, false, false, true, true];

    public bool ExecuteStep()
    {
        if (_openList.Count == 0)
        {
            return false;
        }

        ++NumSteps;
        var pIdx = PopMinOpen();
        var width = _map.Width;
        var widthu = (uint)width;
        var height = (uint)_map.Height;
        var px = pIdx % width;
        var py = pIdx / width;

        ref var p = ref _nodes[pIdx];

        // update best & fallback
        if (CompareNodeScores(ref p, ref _nodes[_bestIndex]) < 0)
        {
            _bestIndex = pIdx;
        }
        if (p.Score == Score.UltimatelySafe && (_fallbackIndex == StartNodeIndex || CompareNodeScores(ref p, ref _nodes[_fallbackIndex]) < 0))
        {
            _fallbackIndex = pIdx;
        }

        var grandParentIndex = p.ParentIndex;
        var hasGrandParent = _nodes[grandParentIndex].PathMinG >= p.PathMinG;
        int gx = 0, gy = 0;
        if (hasGrandParent)
        {
            (gx, gy) = _map.IndexToGrid(grandParentIndex);
        }
        var parentPixG = _map.PixelMaxG[pIdx];

        // neighbor loop with bounds checks and packed cost
        for (var i = 0; i < 8; ++i)
        {
            var dx = _dx[i];
            var dy = _dy[i];
            var nx = px + dx;
            var ny = py + dy;
            if ((uint)nx >= widthu || (uint)ny >= height)
            {
                continue;
            }

            var nIdx = ny * width + nx;
            VisitNeighbour(pIdx, nx, ny, nIdx, !_diagonal[i] ? _deltaGSide : _deltaGDiag, dx, dy, parentPixG, hasGrandParent, grandParentIndex, gx, gy);
        }

        if (_hasTeleporters)
        {
            if (!_map.HasTeleEdges(pIdx) && !_map.IsTeleShadow(pIdx) && TryCommitDirectApproachToNearestEntrance(pIdx))
            {
                return true;
            }
            var edges = _map.TeleEdgesForIndex(pIdx);
            var len = edges.Length;
            for (var i = 0; i < len; ++i)
            {
                VisitTeleporterEdge(pIdx, edges[i]);
            }
        }
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Execute()
    {
        var pixelMaxG = _map.PixelMaxG;
        while (_fallbackIndex == StartNodeIndex && ExecuteStep())
        {
            ref var nd = ref _nodes[_bestIndex]; // instead of only looking for the perfect cell we search for a cell that is reasonably better
            var isLeeWayOverZero = nd.PathLeeway > 0f;
            if (isLeeWayOverZero && nd.Score >= Score.SafeMaxPrio || !isLeeWayOverZero && nd.Score > _startScore && pixelMaxG[_bestIndex] > pixelMaxG[StartNodeIndex] + 2f || _map.PixelPriority[_bestIndex] == _map.MaxPriority)
            {
                break;
            }
        }
        return BestIndex();
    }

    public int BestIndex()
    {
        ref var nd = ref _nodes[_bestIndex];
        if (nd.Score > _startScore)
        {
            return _bestIndex; // we've found something better than start
        }

        if (_fallbackIndex != StartNodeIndex)
        {
            // find first parent of best-among-worst that is at least as good as start
            var destIndex = _fallbackIndex;
            var parentIndex = _nodes[destIndex].ParentIndex;

            ref var current = ref _nodes[parentIndex];
            while (current.Score < _startScore)
            {
                destIndex = parentIndex;
                parentIndex = current.ParentIndex;
                current = ref _nodes[parentIndex];
            }

            var (x2, y2) = _map.IndexToGrid(destIndex);
            var (x1, y1) = _map.IndexToGrid(parentIndex);
            var dx = Math.Abs(x2 - x1);
            var dy = Math.Abs(y2 - y1);
            var indexDeltaX = x2 > x1 ? 1 : -1;
            var indexDeltaY = y2 > y1 ? _map.Width : -_map.Width;
            long nextX = dy;
            long nextY = dx;

            while (parentIndex != destIndex)
            {
                var stepX = nextX <= nextY;
                var stepY = nextY <= nextX;
                var nextIndex = parentIndex;
                if (stepX)
                {
                    nextX += 2 * dy;
                    nextIndex += indexDeltaX;
                }
                if (stepY)
                {
                    nextY += 2 * dx;
                    nextIndex += indexDeltaY;
                }

                ref var next = ref _nodes[nextIndex];
                if (next.Score < _startScore)
                {
                    return parentIndex;
                }
                parentIndex = nextIndex;
            }
        }

        return _bestIndex;
    }

    public Score CalculateScore(float pixMaxG, float pathMinG, float pathLeeway, int pixelIndex)
    {
        var destSafe = pixMaxG == float.MaxValue;
        var pathSafe = pathLeeway > 0f;
        var destBetter = pixMaxG > _startMaxG;

        if (destSafe && pathSafe)
        {
            var prio = _map.PixelPriority[pixelIndex];
            return prio == _map.MaxPriority ? Score.SafeMaxPrio : prio > _startPrio ? Score.SafeBetterPrio : Score.Safe;
        }

        if (pathMinG == _startMaxG) // TODO: some small threshold? should be solved by preprocessing...
        {
            return pathSafe
                ? (destBetter ? Score.SemiSafeImprove : Score.SemiSafeAsStart) // note: if pix.MaxG is < _startMaxG, then PathMinG will be < too
                : (destBetter ? Score.UnsafeImprove : Score.UnsafeAsStart);
        }

        return destSafe ? Score.UltimatelySafe : destBetter ? Score.UltimatelyBetter : Score.JustBad;
    }

    // return a 'score' difference: 0 if identical, -1 if left is somewhat better, -2 if left is significantly better, +1/+2 when right is better
    public static int CompareNodeScores(ref Node nodeL, ref Node nodeR)
    {
        if (nodeL.Score != nodeR.Score)
        {
            return nodeL.Score > nodeR.Score ? -2 : +2;
        }

        const float Eps = 1e-5f;
        // TODO: should we use leeway here or distance?..
        var gl = nodeL.GScore;
        var gr = nodeR.GScore;
        var fl = gl + nodeL.HScore;
        var fr = gr + nodeR.HScore;
        if (fl + Eps < fr)
        {
            return -1;
        }
        if (fr + Eps < fl)
        {
            return +1;
        }
        if (gl != gr)
        {
            return gl > gr ? -1 : 1; // tie-break towards larger g-values
        }
        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float BestTeleHeuristicForEntrance(int entranceIdx)
    {
        var edges = _map.TeleEdgesForIndex(entranceIdx);
        ref var entrance = ref _nodes[entranceIdx];
        var best = entrance.HScore; // fallback to prefilled EDT
        var len = edges.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var e = ref edges[i];
            best = Math.Min(best, _nodes[e.DestIndex].HScore + Math.Max(0f, e.UseTime));
        }
        return best;
    }

    private bool TryCommitDirectApproachToNearestEntrance(int parentIndex)
    {
        const int MaxRadiusCells = 14;
        const int MaxCandidates = 3;

        var (px, py) = _map.IndexToGrid(parentIndex);
        var parentG = _nodes[parentIndex].GScore;

        Span<int> idxBuf = stackalloc int[MaxCandidates];
        Span<float> fEstBuf = stackalloc float[MaxCandidates];
        Span<float> distBuf = stackalloc float[MaxCandidates];
        Span<float> leewayBuf = stackalloc float[MaxCandidates];
        Span<float> minGBuf = stackalloc float[MaxCandidates];

        var candCount = 0;
        var entrances = _map.TeleEntrances;
        var numEntrances = entrances.Length;

        for (var i = 0; i < numEntrances; ++i)
        {
            var idx = entrances[i];
            var (x, y) = _map.IndexToGrid(idx);
            var dx = x - px;
            var dy = y - py;
            if (Math.Abs(dx) > MaxRadiusCells || Math.Abs(dy) > MaxRadiusCells)
            {
                continue;
            }

            var slot = candCount;
            var fEst = parentG + _deltaGSide * MathF.Sqrt(dx * dx + dy * dy) + BestTeleHeuristicForEntrance(idx);
            if (candCount == MaxCandidates)
            {
                slot = 0;
                for (var j = 1; j < MaxCandidates; ++j)
                {
                    if (fEstBuf[j] > fEstBuf[slot])
                    {
                        slot = j;
                    }
                }
                if (fEst >= fEstBuf[slot])
                {
                    continue;
                }
            }

            if (!TraceLine(px, py, x, y, parentG, false, out var leeway, out var dist, out var minG))
            {
                continue;
            }

            idxBuf[slot] = idx;
            fEstBuf[slot] = fEst;
            distBuf[slot] = dist;
            leewayBuf[slot] = leeway;
            minGBuf[slot] = minG;
            if (candCount < MaxCandidates)
            {
                ++candCount;
            }
        }

        if (candCount == 0)
        {
            return false;
        }

        var bestF = float.MaxValue;
        for (var i = 0; i < candCount; ++i)
        {
            bestF = Math.Min(bestF, fEstBuf[i]);
        }

        var eps = Math.Max(2f * _deltaGSide, 0.05f * bestF);
        for (var i = 0; i < candCount; ++i)
        {
            if (fEstBuf[i] <= bestF + eps)
            {
                VisitTeleporterViaEntrance(parentIndex, idxBuf[i], _deltaGSide * distBuf[i], leewayBuf[i], minGBuf[i]);
            }
        }
        return true;
    }

    public bool LineOfSight(int x0, int y0, int x1, int y1, float parentGScore, out float lineOfSightLeeway, out float lineOfSightDist, out float lineOfSightMinG)
    {
        var avoidShadow = false;
        if (_hasTeleporters && _map.InBounds(x0, y0) && _map.InBounds(x1, y1))
        {
            var startIdx = _map.GridToIndex(x0, y0);

            // walking LOS directly into an entrance from outside must not bypass the compound "step-into-entrance + teleport"
            if (!_map.HasTeleEdges(startIdx) && _map.HasTeleEdges(_map.GridToIndex(x1, y1)))
            {
                lineOfSightLeeway = lineOfSightMinG = float.MaxValue;
                lineOfSightDist = 0f;
                return false;
            }
            avoidShadow = !_map.IsTeleShadow(startIdx);
        }
        return TraceLine(x0, y0, x1, y1, parentGScore, avoidShadow, out lineOfSightLeeway, out lineOfSightDist, out lineOfSightMinG);
    }

    private bool TraceLine(int x0, int y0, int x1, int y1, float startG, bool avoidShadow, out float leeway, out float dist, out float minG)
    {
        leeway = float.MaxValue;
        minG = float.MaxValue;
        dist = 0f;

        if (!_map.InBounds(x0, y0) || !_map.InBounds(x1, y1))
        {
            return false;
        }

        var dx = Math.Abs(x1 - x0);
        var dy = Math.Abs(y1 - y0);
        var stepX = x1 > x0 ? 1 : -1;
        var stepY = y1 > y0 ? _map.Width : -_map.Width;

        // Exact center-to-center supercover DDA. Compare the next grid-boundary crossings: (2*crossedX+1)*dy versus (2*crossedY+1)*dx
        long nextX = dy;
        long nextY = dx;
        var deltaX = 2L * dy;
        var deltaY = 2L * dx;

        var length = MathF.Sqrt((float)dx * dx + (float)dy * dy);
        var deltaGX = dx != 0 ? _deltaGSide * length / dx : 0f;
        var deltaGY = dy != 0 ? _deltaGSide * length / dy : 0f;
        var crossGX = startG + 0.5f * deltaGX;
        var crossGY = startG + 0.5f * deltaGY;

        var pixG = _map.PixelMaxG;
        var index = _map.GridToIndex(x0, y0);
        var endIndex = _map.GridToIndex(x1, y1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool CheckCell(int idx, float gAtExit, ref float minMaxG, ref float minLeeway)
        {
            var maxG = pixG[idx];
            if (maxG < 0f || avoidShadow && _map.IsTeleShadow(idx))
            {
                return false;
            }
            minMaxG = Math.Min(minMaxG, maxG);
            minLeeway = Math.Min(minLeeway, maxG - gAtExit);
            return true;
        }

        while (index != endIndex)
        {
            if (nextX < nextY)
            {
                if (!CheckCell(index, crossGX, ref minG, ref leeway))
                {
                    return false;
                }
                nextX += deltaX;
                crossGX += deltaGX;
                index += stepX;
            }
            else if (nextY < nextX)
            {
                if (!CheckCell(index, crossGY, ref minG, ref leeway))
                {
                    return false;
                }
                nextY += deltaY;
                crossGY += deltaGY;
                index += stepY;
            }
            else
            {
                if (!CheckCell(index, crossGX, ref minG, ref leeway) || !CheckCell(index + stepX, crossGX, ref minG, ref leeway) || !CheckCell(index + stepY, crossGX, ref minG, ref leeway))
                {
                    return false;
                }
                nextX += deltaX;
                nextY += deltaY;
                crossGX += deltaGX;
                crossGY += deltaGY;
                index += stepX + stepY;
            }
        }

        if (!CheckCell(index, startG + _deltaGSide * length, ref minG, ref leeway))
        {
            return false;
        }
        dist = length;
        return true;
    }

    private void VisitNeighbour(int parentIndex, int nodeX, int nodeY, int nodeIndex, float deltaGrid, int dx, int dy, float parentPixG, bool hasGrandParent, int grandParentIndex, int gx, int gy)
    {
        ref var currentParentNode = ref _nodes[parentIndex];
        ref var destNode = ref _nodes[nodeIndex];

        if (destNode.OpenHeapIndex < 0 && destNode.Score >= Score.SemiSafeAsStart)
        {
            return;
        }

        var pixelMaxG = _map.PixelMaxG;
        var destPixG = pixelMaxG[nodeIndex];
        if (destPixG < 0f && parentPixG >= 0f || parentPixG == -1f && destPixG < -1f)
        {
            return; // impassable
        }

        // diagonal corner-cutting check
        if (dx != 0 && dy != 0)
        {
            var sideX = parentIndex + dx; // (px + sign(dx), py)
            var sideY = parentIndex + dy * _map.Width; // (px, py + sign(dy))
            if (!Passable(pixelMaxG, sideX) || !Passable(pixelMaxG, sideY))
            {
                return;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            static bool Passable(float[] g, int idx) => (uint)idx < (uint)g.Length && g[idx] >= 0f;
        }

        // avoid accidental teleports
        // if we are outside and the destination is an entrance → do no allow a plain walk-in
        // treat it as "approach via entrance then teleport" compound transitions
        // Outside → direct entrance neighbor → use compound teleport
        if (_hasTeleporters && !_map.HasTeleEdges(parentIndex))
        {
            // Neighbor is an entrance: do compound step
            if (_map.HasTeleEdges(nodeIndex))
            {
                var parentG = currentParentNode.GScore;
                VisitTeleporterViaEntrance(parentIndex, nodeIndex, deltaGrid, Math.Min(parentPixG - (parentG + 0.5f * deltaGrid), destPixG - (parentG + deltaGrid)), destPixG);
                return;
            }

            // Otherwise, block stepping into the shadow ring to avoid accidental walk-ins
            if (!_map.IsTeleShadow(parentIndex) && _map.IsTeleShadow(nodeIndex))
            {
                return;
            }
        }
        var stepCost = deltaGrid; // either _deltaGSide or _deltaGDiag
        var candidateG = currentParentNode.GScore + stepCost;

        var candidateLeeway = Math.Min(currentParentNode.PathLeeway, Math.Min(parentPixG - (currentParentNode.GScore + 0.5f * stepCost), destPixG - candidateG));
        var candidateMinG = Math.Min(currentParentNode.PathMinG, destPixG);

        var candidate = new Node
        {
            GScore = candidateG,
            HScore = destNode.HScore,
            ParentIndex = parentIndex,
            PathLeeway = candidateLeeway,
            PathMinG = candidateMinG,
            Score = CalculateScore(destPixG, candidateMinG, candidateLeeway, nodeIndex)
        };

        if (hasGrandParent && grandParentIndex != nodeIndex)
        {
            ref var grandparentnode = ref _nodes[grandParentIndex];
            if (LineOfSight(gx, gy, nodeX, nodeY, grandparentnode.GScore, out var losLeeway, out var losDist, out var losMinG))
            {
                losLeeway = Math.Min(losLeeway, grandparentnode.PathLeeway);
                losMinG = Math.Min(losMinG, grandparentnode.PathMinG);
                var losScore = CalculateScore(destPixG, losMinG, losLeeway, nodeIndex);
                if (losScore >= candidate.Score)
                {
                    candidate.GScore = grandparentnode.GScore + _deltaGSide * losDist;
                    candidate.ParentIndex = grandParentIndex;
                    candidate.PathLeeway = losLeeway;
                    candidate.PathMinG = losMinG;
                    candidate.Score = losScore;
                }
            }
        }

        VisitNode(nodeIndex, ref candidate);
    }

    private void VisitNode(int nodeIndex, ref Node candidate)
    {
        ref var node = ref _nodes[nodeIndex];
        var heapIndex = node.OpenHeapIndex;
        if (heapIndex != 0 && CompareNodeScores(ref candidate, ref node) >= (heapIndex < 0 ? -1 : 0))
        {
            return;
        }
        if (heapIndex < 0)
        {
            ++NumReopens;
        }
        candidate.OpenHeapIndex = heapIndex;
        node = candidate;
        AddToOpen(nodeIndex);
    }

    private void VisitTeleporterEdge(int parentIndex, in Map.TeleEdge edge)
    {
        ref var parent = ref _nodes[parentIndex];

        var pixelMaxG = _map.PixelMaxG;
        var parentPixG = pixelMaxG[parentIndex];
        var destPixG = pixelMaxG[edge.DestIndex];
        if (destPixG < 0f)
        {
            return; // blocked landing
        }

        // wait at entrance if cooldown not elapsed
        var wait = Math.Max(0f, edge.NotBeforeG - parent.GScore);
        var candidateG = parent.GScore + wait + Math.Max(0f, edge.UseTime);

        // ensure waiting at entrance is survivable, then ensure landing is survivable at candidate time
        var leewayAtWait = parentPixG - (parent.GScore + wait);
        var leewayAtDest = destPixG - candidateG;

        var candidateLeeway = Math.Min(parent.PathLeeway, Math.Min(leewayAtWait, leewayAtDest));
        var candidateMinG = Math.Min(parent.PathMinG, destPixG);

        var candidate = new Node
        {
            GScore = candidateG,
            HScore = _nodes[edge.DestIndex].HScore,
            ParentIndex = parentIndex,
            PathLeeway = candidateLeeway,
            PathMinG = candidateMinG,
            Score = CalculateScore(destPixG, candidateMinG, candidateLeeway, edge.DestIndex)
        };
        VisitNode(edge.DestIndex, ref candidate);
    }

    private void VisitTeleporterViaEntrance(int parentIndex, int viaEntranceIndex, float stepCostIntoEntrance, float approachLeeway, float approachMinG)
    {
        ref var parent = ref _nodes[parentIndex];

        var entrancePixG = _map.PixelMaxG[viaEntranceIndex];
        if (entrancePixG < 0f)
        {
            return;
        }

        var candidateLeeway = Math.Min(parent.PathLeeway, approachLeeway);
        var candidateMinG = Math.Min(parent.PathMinG, approachMinG);

        var candidate = new Node
        {
            GScore = parent.GScore + stepCostIntoEntrance,
            HScore = BestTeleHeuristicForEntrance(viaEntranceIndex),
            ParentIndex = parentIndex,
            PathLeeway = candidateLeeway,
            PathMinG = candidateMinG,
            Score = CalculateScore(entrancePixG, candidateMinG, candidateLeeway, viaEntranceIndex)
        };

        VisitNode(viaEntranceIndex, ref candidate);
    }

    private void PrefillH()
    {
        var width = _map.Width;
        var height = _map.Height;
        var maxPriority = _map.MaxPriority;

        var pixelPriority = _map.PixelPriority;
        var nodes = _nodes;

        const float INFf = 1e30f; // large but safe for float ops
        const double INFd = 1e300d; // keep far from finite s intersections

        var deltaGSide = _deltaGSide;

        var colDist = ArrayPool<float>.Shared.Rent(width * height);
        var dist = ArrayPool<int>.Shared.Rent(width);
        try
        {
            Array.Fill(dist, height, 0, width);
            for (var y = 0; y < height; ++y)
            {
                var rowBase = y * width;
                for (var x = 0; x < width; ++x)
                {
                    var d = pixelPriority[rowBase + x] == maxPriority ? 0 : dist[x] + 1;
                    dist[x] = d;
                    colDist[rowBase + x] = d;
                }
            }

            Array.Fill(dist, height, 0, width);
            for (var y = height - 1; y >= 0; --y)
            {
                var rowBase = y * width;
                for (var x = 0; x < width; ++x)
                {
                    var d = pixelPriority[rowBase + x] == maxPriority ? 0 : dist[x] + 1;
                    dist[x] = d;
                    var m = Math.Min((int)colDist[rowBase + x], d);
                    colDist[rowBase + x] = m >= height ? INFf : (float)(m * m);
                }
            }

            // 2) Row-wise 1D EDT from column results (parallel over rows)
            var partitioner = Partitioner.Create(0, height);
            Parallel.ForEach(partitioner, range =>
            {
                var y1 = range.Item1;
                var y2 = range.Item2;
                var n = width;
                Span<float> f = stackalloc float[n];
                Span<float> d = stackalloc float[n];
                Span<int> v = stackalloc int[n];
                Span<double> z = stackalloc double[n + 1];
                for (var y = y1; y < y2; ++y)
                {
                    var rowBase = y * width;
                    var allZero = true;
                    for (var x = 0; x < n; ++x)
                    {
                        var val = colDist[rowBase + x];
                        f[x] = val;
                        if (val != 0f)
                        {
                            allZero = false;
                        }
                    }

                    if (allZero)
                    {
                        continue;
                    }

                    DistanceTransform1D(f, d, v, z, n, INFd, INFf);

                    for (var x = 0; x < n; ++x)
                    {
                        var dx = d[x];
                        if (dx > 0f && dx < INFf && pixelPriority[rowBase + x] < maxPriority)
                        {
                            nodes[rowBase + x].HScore = MathF.Sqrt(dx) * deltaGSide;
                        }
                    }
                }
            });
        }
        finally
        {
            ArrayPool<int>.Shared.Return(dist, false);
            ArrayPool<float>.Shared.Return(colDist, false);
        }

        static void DistanceTransform1D(Span<float> f, Span<float> d, Span<int> v, Span<double> z, int n, double INF, float infF)
        {
            var k = -1;

            for (var q = 0; q < n; ++q)
            {
                if (f[q] >= infF)
                {
                    continue;
                }

                if (k < 0)
                {
                    k = 0;
                    v[0] = q;
                    z[0] = -INF;
                    z[1] = +INF;
                    continue;
                }

                var s = Intersection(f, q, v[k]);
                while (s <= z[k])
                {
                    --k;
                    if (k < 0)
                    {
                        k = 0;
                        break;
                    }
                    s = Intersection(f, q, v[k]);
                }

                ++k;
                v[k] = q;
                z[k] = s;
                z[k + 1] = +INF;
            }

            if (k < 0)
            {
                d.Fill(infF);
                return;
            }

            k = 0;
            for (var q = 0; q < n; ++q)
            {
                while (z[k + 1] < q)
                {
                    ++k;
                }
                var diff = q - v[k];
                d[q] = diff * diff + f[v[k]];
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            static double Intersection(Span<float> f, int q, int vk)
            {
                double fq = f[q];
                double fv = f[vk];
                return (fq + q * q - (fv + vk * vk)) / (2d * (q - vk));
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void AddToOpen(int nodeIndex)
    {
        ref var nd = ref _nodes[nodeIndex];

        if (nd.OpenHeapIndex <= 0)
        {
            _openList.Add(nodeIndex);
            nd.OpenHeapIndex = _openList.Count;
        }
        // update location
        PercolateUp(nd.OpenHeapIndex - 1);
    }

    // remove first (minimal) node from open heap and mark as closed
    private int PopMinOpen()
    {
        var nodeIndex = _openList[0];
        _openList[0] = _openList[^1];
        _nodes[nodeIndex].OpenHeapIndex = -1;
        _openList.RemoveAt(_openList.Count - 1);
        if (_openList.Count > 0)
        {
            _nodes[_openList[0]].OpenHeapIndex = 1;
            PercolateDown(0);
        }
        return nodeIndex;
    }

    private void PercolateUp(int heapIndex)
    {
        var openSpan = CollectionsMarshal.AsSpan(_openList);
        var nodeIndex = openSpan[heapIndex];
        ref var node = ref _nodes[nodeIndex];
        while (heapIndex > 0)
        {
            var parentHeapIndex = (heapIndex - 1) >> 1;
            ref var parentNodeIndex = ref openSpan[parentHeapIndex];
            ref var parent = ref _nodes[parentNodeIndex];
            if (CompareNodeScores(ref node, ref parent) >= 0)
            {
                break; // parent is 'less' (same/better), stop
            }

            openSpan[heapIndex] = parentNodeIndex;
            parent.OpenHeapIndex = heapIndex + 1;
            heapIndex = parentHeapIndex;
        }
        openSpan[heapIndex] = nodeIndex;
        node.OpenHeapIndex = heapIndex + 1;
    }

    private void PercolateDown(int heapIndex)
    {
        var openSpan = CollectionsMarshal.AsSpan(_openList);
        var nodeIndex = openSpan[heapIndex];
        ref var node = ref _nodes[nodeIndex];

        var maxSize = openSpan.Length;
        while (true)
        {
            // find 'better' child
            var childHeapIndex = (heapIndex << 1) + 1;
            if (childHeapIndex >= maxSize)
            {
                break; // node is already a leaf
            }

            var childNodeIndex = openSpan[childHeapIndex];
            ref var child = ref _nodes[childNodeIndex];
            var altChildHeapIndex = childHeapIndex + 1;
            if (altChildHeapIndex < maxSize)
            {
                var altChildNodeIndex = openSpan[altChildHeapIndex];
                ref var altChild = ref _nodes[altChildNodeIndex];
                if (CompareNodeScores(ref altChild, ref child) < 0)
                {
                    childHeapIndex = altChildHeapIndex;
                    childNodeIndex = altChildNodeIndex;
                    child = ref altChild;
                }
            }

            if (CompareNodeScores(ref node, ref child) < 0)
            {
                break; // node is better than best child, so should remain on top
            }

            openSpan[heapIndex] = childNodeIndex;
            child.OpenHeapIndex = heapIndex + 1;
            heapIndex = childHeapIndex;
        }
        openSpan[heapIndex] = nodeIndex;
        node.OpenHeapIndex = heapIndex + 1;
    }
}

public readonly struct Teleporter(WPos entrance, WPos exit, float radius, bool bidirectional, float useTime = 0f, float notBeforeG = 0f)
{
    public readonly WPos Entrance = entrance;
    public readonly WPos Exit = exit;
    public readonly float Radius = radius;
    public readonly bool Bidirectional = bidirectional;
    public readonly float UseTime = useTime;
    public readonly float NotBeforeG = notBeforeG;
}

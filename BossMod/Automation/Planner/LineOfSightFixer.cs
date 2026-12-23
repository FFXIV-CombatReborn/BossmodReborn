using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;

namespace BossMod.Autorotation;

public sealed class LineOfSightFixer : IDisposable
{
    private const float MaxSearchRadius = 25f;
    private readonly WorldState WorldState;
    private readonly AIHints Hints;
    private readonly Func<int> playerSlot;
    private readonly Func<bool> wanted;
    private readonly EventSubscriptions _subscriptions;

    public LineOfSightFix? Fix { get; private set; }

    private Actor? Player => WorldState.Party[playerSlot()];

    public LineOfSightFixer(WorldState ws, AIHints hints, Func<int> playerSlot, Func<bool> wanted)
    {
        WorldState = ws;
        Hints = hints;
        this.playerSlot = playerSlot;
        this.wanted = wanted;
        _subscriptions = new
        (
            ws.Client.ActionFailedLoS.Subscribe(OnLoSFailed),
            ws.Actors.CastEvent.Subscribe((actor, _) =>
            {
                if (actor.InstanceID == ws.Party.Members[playerSlot()].InstanceId)
                {
                    Fix = null;
                }
            })
        );
    }

    public void Dispose() => _subscriptions.Dispose();

    private void OnLoSFailed(ClientState.OpActionFailedLoS op)
    {
        if (!wanted())
        {
            Fix = null;
            return;
        }

        if (Hints.PathfindMapObstacles.Bitmap is null)
        {
            return;
        }

        // don't reevaluate if there's one fix for current target. Performance cost is huge
        if (Fix?.TargetID == op.TargetId)
        {
            return;
        }

        if (Player is null || WorldState.Actors.Find(op.TargetId) is not { } target)
        {
            Fix = null;
            return;
        }

        var dest = FindLosDestination(Hints.PathfindMapObstacles, Hints.PathfindMapCenter, Player, target, out var _);
        Fix = dest != null ? new(op.TargetId, Player.Position, dest.Value) : null;
    }

    private static WPos? FindLosDestination(Bitmap.Region obstacleRegion, WPos mapCenter, Actor player, Actor target, out string debug)
    {
        var map = obstacleRegion.Bitmap!;
        var w = map.Width;
        var h = map.Height;
        if (w <= 0 || h <= 0)
        {
            debug = $"invalid-map-size={w}x{h}";
            return null;
        }

        // clamp to nearest in-bounds cell
        var centerCellX = (obstacleRegion.Rect.Left + obstacleRegion.Rect.Right) * 0.5f;
        var centerCellY = (obstacleRegion.Rect.Top + obstacleRegion.Rect.Bottom) * 0.5f;
        var invRes = 1.0f / map.PixelSize;
        var delta = (player.Position - mapCenter) * invRes;
        var sx = (int)MathF.Floor(centerCellX + delta.X);
        var sy = (int)MathF.Floor(centerCellY + delta.Z);
        var maxCells = (int)MathF.Ceiling(MaxSearchRadius * invRes);
        var x0 = Math.Max(Math.Max(obstacleRegion.Rect.Left, 0), sx - maxCells);
        var y0 = Math.Max(Math.Max(obstacleRegion.Rect.Top, 0), sy - maxCells);
        var x1 = Math.Min(Math.Min(obstacleRegion.Rect.Right, w), sx + maxCells + 1);
        var y1 = Math.Min(Math.Min(obstacleRegion.Rect.Bottom, h), sy + maxCells + 1);
        if (x1 <= x0 || y1 <= y0)
        {
            debug = $"empty-window start=({sx},{sy})";
            return null;
        }
        sx = Math.Clamp(sx, x0, x1 - 1);
        sy = Math.Clamp(sy, y0, y1 - 1);
        var ww = x1 - x0;

        var visited = new bool[ww * (y1 - y0)];
        var q = new Queue<(int x, int y)>();
        var pass1Visited = 0;
        var pass1BitmapReject = 0;
        var pass1RayReject = 0;
        var pass2Visited = 0;
        var pass2RayReject = 0;
        var startPos = obstacleRegion.CellCenterToWorld(mapCenter, sx, sy);
        var startRayLoS = HasLineOfSightFrom(startPos, player.PosRot.Y, target);
        var startBitmapLoS = obstacleRegion.HasObstacleMapLineOfSight(mapCenter, startPos, target.Position);
        bool Passable(int x, int y) => x >= x0 && x < x1 && y >= y0 && y < y1 && !map[x, y];

        void Enqueue(int x, int y)
        {
            if (!Passable(x, y))
            {
                return;
            }

            ref var slot = ref visited[(y - y0) * ww + (x - x0)];
            if (slot)
            {
                return;
            }

            slot = true;
            q.Enqueue((x, y));
        }

        bool SeedFromNearestPassable(out int seededCount)
        {
            seededCount = 0;
            Enqueue(sx, sy);
            if (q.Count > 0)
            {
                seededCount = q.Count;
                return true;
            }

            // start can be blocked, grow until passable seed found
            var maxR = Math.Max(ww, y1 - y0);
            for (var r = 1; r < maxR; ++r)
            {
                var any = false;
                var xmin = sx - r;
                var xmax = sx + r;
                var ymin = sy - r;
                var ymax = sy + r;

                for (var x = xmin; x <= xmax; ++x)
                {
                    var before = q.Count;
                    Enqueue(x, ymin);
                    Enqueue(x, ymax);
                    any |= q.Count != before;
                }
                for (var y = ymin + 1; y < ymax; ++y)
                {
                    var before = q.Count;
                    Enqueue(xmin, y);
                    Enqueue(xmax, y);
                    any |= q.Count != before;
                }
                if (any)
                {
                    seededCount = q.Count;
                    return true;
                }
            }
            return false;
        }

        if (!SeedFromNearestPassable(out var seededPass1))
        {
            debug = $"seed-failed start=({sx},{sy}) start-passable={Passable(sx, sy)} start-ray={startRayLoS} start-bitmap={startBitmapLoS}";
            return null;
        }

        // check bitmap los + raycast los
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            ++pass1Visited;
            var wpos = obstacleRegion.CellCenterToWorld(mapCenter, x, y);
            var bitmapOK = obstacleRegion.HasObstacleMapLineOfSight(mapCenter, wpos, target.Position);
            var rayOK = bitmapOK && HasLineOfSightFrom(wpos, player.PosRot.Y, target);
            if (!bitmapOK)
            {
                ++pass1BitmapReject;
            }
            else if (!rayOK)
            {
                ++pass1RayReject;
            }

            if ((x != sx || y != sy) && bitmapOK && rayOK)
            {
                debug = $"ok-pass1 start=({sx},{sy}) seed1={seededPass1} p1v={pass1Visited} p1b-rej={pass1BitmapReject} p1r-rej={pass1RayReject}";
                return obstacleRegion.CellCenterToWorld(mapCenter, x, y);
            }

            Enqueue(x + 1, y);
            Enqueue(x - 1, y);
            Enqueue(x, y + 1);
            Enqueue(x, y - 1);
        }

        Array.Clear(visited, 0, visited.Length);
        q.Clear();
        if (!SeedFromNearestPassable(out var seededPass2))
        {
            debug = $"seed2-failed start=({sx},{sy}) pass1-visited={pass1Visited} b-reject={pass1BitmapReject} r-reject={pass1RayReject}";
            return null;
        }

        // in case the bitmap is shit, just do raycast only
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            ++pass2Visited;
            var wpos = obstacleRegion.CellCenterToWorld(mapCenter, x, y);
            var rayOK = HasLineOfSightFrom(wpos, player.PosRot.Y, target);
            if (!rayOK)
            {
                ++pass2RayReject;
            }

            if ((x != sx || y != sy) && rayOK)
            {
                debug = $"ok-pass2 start=({sx},{sy}) seed1={seededPass1} p1v={pass1Visited} p1b-rej={pass1BitmapReject} p1r-rej={pass1RayReject} seed2={seededPass2} p2v={pass2Visited} p2r-rej={pass2RayReject}";
                return obstacleRegion.CellCenterToWorld(mapCenter, x, y);
            }

            Enqueue(x + 1, y);
            Enqueue(x - 1, y);
            Enqueue(x, y + 1);
            Enqueue(x, y - 1);
        }

        debug = $"null start=({sx},{sy}) passable={Passable(sx, sy)} start-ray={startRayLoS} start-bitmap={startBitmapLoS} seed1={seededPass1} p1v={pass1Visited} p1b-rej={pass1BitmapReject} p1r-rej={pass1RayReject} seed2={seededPass2} p2v={pass2Visited} p2r-rej={pass2RayReject}";
        return null;
    }

    // FIXME: shouldn't be using ffi stuff in this module
    private static bool HasLineOfSightFrom(WPos from, float sourceY, Actor target)
    {
        var sourcePos = from.ToVec3(sourceY + 2);
        var targetPos = target.Position.ToVec3(target.PosRot.Y + 2);
        var offset = targetPos - sourcePos;
        var maxDist = offset.Length();
        if (maxDist <= 1e-3f)
        {
            return true;
        }

        var direction = offset / maxDist;
        return !BGCollisionModule.RaycastMaterialFilter(sourcePos, direction, out _, maxDist);
    }
}

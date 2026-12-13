using static BossMod.Components.GenericKnockback;

namespace BossMod.Components;

// generic knockback/attract component; it's a cast counter for convenience
public abstract class GenericKnockback(BossModule module, uint aid = default, int maxCasts = int.MaxValue, bool stopAtWall = false, bool stopAfterWall = false) : CastCounter(module, aid)
{
    public enum Kind
    {
        None,
        AwayFromOrigin, // standard knockback - specific distance along ray from origin to target
        TowardsOrigin, // standard pull - "knockback" to source -  specific distance along ray from origin to target + 180 degrees
        DirBackward, // standard pull - "knockback" to source - forward along source's direction + 180 degrees
        DirForward, // directional knockback - forward along source's direction
        DirLeft, // directional knockback - forward along source's direction + 90 degrees
        DirRight // directional knockback - forward along source's direction - 90 degrees
    }

    public readonly struct Knockback(
        WPos origin,
        float distance,
        DateTime activation = default,
        AOEShape? shape = null, // if null, assume it is unavoidable raidwide knockback/attract
        Angle direction = default, // irrelevant for non-directional knockback/attract
        Kind kind = Kind.AwayFromOrigin,
        float minDistance = default, // irrelevant for knockbacks
        IReadOnlyList<SafeWall>? safeWalls = null,
        ulong actorID = default,
        bool ignoreImmunes = false,
        int? arenaProjectionLayer = null,
        bool? restrictToArenaProjectionLayer = false
    )
    {
        public readonly WPos Origin = origin;
        public readonly float Distance = distance;
        public readonly DateTime Activation = activation;
        public readonly AOEShape? Shape = shape;
        public readonly Angle Direction = direction;
        public readonly Kind Kind = kind;
        public readonly float MinDistance = minDistance;
        public readonly SafeWall[] SafeWalls = safeWalls != null ? [.. safeWalls] : [];
        public readonly ulong ActorID = actorID;
        public readonly bool IgnoreImmunes = ignoreImmunes;
        public readonly int? ArenaProjectionLayer = arenaProjectionLayer;
        public readonly bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    }

    public readonly struct SafeWall(WPos vertex1, WPos vertex2)
    {
        public readonly WPos Vertex1 = vertex1;
        public readonly WPos Vertex2 = vertex2;
    }

    protected struct PlayerImmuneState
    {
        public DateTime RoleBuffExpire; // 0 if not active
        public DateTime JobBuffExpire; // 0 if not active
        public DateTime DutyBuffExpire; // 0 if not active

        public readonly bool ImmuneAt(DateTime time) => RoleBuffExpire > time || JobBuffExpire > time || DutyBuffExpire > time;
    }

    public bool StopAtWall = stopAtWall; // use if wall is solid rather than deadly
    public bool StopAfterWall = stopAfterWall; // use if the wall is a polygon where you need to check for intersections
    public readonly int MaxCasts = maxCasts; // use to limit number of drawn knockbacks
    private const float approxHitBoxRadius = 0.499f; // calculated because due to floating point errors this does not result in 0.001
    private const float maxIntersectionError = 0.5f - approxHitBoxRadius; // calculated because due to floating point errors this does not result in 0.001

    protected readonly PlayerImmuneState[] PlayerImmunes = new PlayerImmuneState[PartyState.MaxAllies];

    public bool IsImmune(int slot, DateTime time) => PlayerImmunes[slot].ImmuneAt(time);

    public static WPos AwayFromSource(WPos pos, WPos origin, float distance) => pos != origin ? pos + distance * (pos - origin).Normalized() : pos;
    public static WPos AwayFromSource(WPos pos, Actor? source, float distance) => source != null ? AwayFromSource(pos, source.Position, distance) : pos;

    public static void DrawKnockback(WPos from, WPos to, Angle rot, MiniArena arena)
    {
        if (from != to)
        {
            arena.ActorProjected(from, to, rot, Colors.Danger);
            arena.AddLine(from, to);
        }
    }
    public static void DrawKnockback(Actor actor, WPos adjPos, MiniArena arena) => DrawKnockback(actor.Position, adjPos, actor.Rotation, arena);

    // note: if implementation returns multiple sources, it is assumed they are applied sequentially (so they should be pre-sorted in activation order)
    public abstract ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor);

    // called to determine whether we need to show hint
    public virtual bool DestinationUnsafe(int slot, Actor actor, WPos pos) => !StopAtWall && !Arena.InBounds(pos);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var sources = MovementSources(slot, actor);
        if (sources.IsEmpty)
        {
            return;
        }

        var movements = CalculateMovements(slot, actor, sources, null);
        var count = movements.Count;
        for (var i = 0; i < count; ++i)
        {
            var movement = movements[i];
            if (DestinationUnsafe(slot, actor, movement.to))
            {
                hints.Add("About to be knocked into danger!");
                break;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var sources = MovementSources(pcSlot, pc);
        if (sources.IsEmpty)
        {
            return;
        }

        var projectionLayers = new List<(int? layer, bool? restrict)>();
        var movements = CalculateMovements(pcSlot, pc, sources, projectionLayers);
        var count = movements.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = movements[i];
            var layer = projectionLayers[i];
            using (Arena.WorldProjectionLayer(layer.layer, layer.restrict))
            {
                DrawKnockback(e.from, e.to, pc.Rotation, Arena);
            }
        }
    }

    enum ImmuneKind { None, Role, Job, Duty }

    private static ImmuneKind GetImmuneKind(uint id)
    => id switch
    {
        3054u // Guard (PvP)
        or (uint)WHM.SID.Surecast
        or (uint)WAR.SID.ArmsLength => ImmuneKind.Role,

        1722u // BLU Diamondback
        or (uint)WAR.SID.InnerStrength => ImmuneKind.Job,

        2345u  // Lost Manawall (Bozja)
            => ImmuneKind.Duty,

        _ => ImmuneKind.None
    };

    private void ApplyImmuneExpire(Actor actor, ImmuneKind kind, DateTime expireAt)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0)
        {
            return;
        }

        ref var p = ref PlayerImmunes[slot];
        SelectExpireRef(ref p, kind) = expireAt;
    }

    private static ref DateTime SelectExpireRef(ref PlayerImmuneState s, ImmuneKind kind)
    {
        switch (kind)
        {
            case ImmuneKind.Role:
                return ref s.RoleBuffExpire;
            case ImmuneKind.Job:
                return ref s.JobBuffExpire;
            case ImmuneKind.Duty:
                return ref s.DutyBuffExpire;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var kind = GetImmuneKind(status.ID);
        if (kind == ImmuneKind.None)
        {
            return;
        }
        ApplyImmuneExpire(actor, kind, status.ExpireAt);
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var kind = GetImmuneKind(status.ID);
        if (kind == ImmuneKind.None)
        {
            return;
        }
        ApplyImmuneExpire(actor, kind, default);
    }

    private ReadOnlySpan<Knockback> MovementSources(int slot, Actor actor) => MaxCasts > 0 ? ActiveKnockbacks(slot, actor) : [];

    public List<(WPos from, WPos to)> CalculateMovements(int slot, Actor actor) => CalculateMovements(slot, actor, MovementSources(slot, actor), null);

    private List<(WPos from, WPos to)> CalculateMovements(int slot, Actor actor, ReadOnlySpan<Knockback> activeKnockbacks, List<(int? layer, bool? restrict)>? projectionLayers)
    {
        var movements = new List<(WPos, WPos)>();
        var from = actor.Position;
        var count = 0;
        var len = activeKnockbacks.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var s = ref activeKnockbacks[i];
            if (!ArenaProjectionLayerParticipantApplies(actor, s.ArenaProjectionLayer, s.RestrictToArenaProjectionLayer))
            {
                continue;
            }
            if (!s.IgnoreImmunes && PlayerImmunes[slot].ImmuneAt(s.Activation))
            {
                continue; // this source won't affect player due to immunity
            }
            if (s.Shape != null && !s.Shape.Check(from, s.Origin, s.Direction))
            {
                continue; // this source won't affect player due to being out of aoe
            }

            var dir = s.Kind switch
            {
                Kind.AwayFromOrigin => from != s.Origin ? (from - s.Origin).Normalized() : default,
                Kind.TowardsOrigin => from != s.Origin ? (s.Origin - from).Normalized() : default,
                Kind.DirBackward => (s.Direction + 180f.Degrees()).ToDirection(),
                Kind.DirForward => s.Direction.ToDirection(),
                Kind.DirLeft => s.Direction.ToDirection().OrthoL(),
                Kind.DirRight => s.Direction.ToDirection().OrthoR(),
                _ => default
            };
            if (dir == default)
            {
                continue; // couldn't determine direction for some reason
            }

            var distance = s.Distance;
            if (s.Kind == Kind.TowardsOrigin)
            {
                distance = Math.Min(distance, (s.Origin - from).Length() - s.MinDistance);
            }

            if (s.Kind == Kind.DirBackward)
            {
                var perpendicularDir = s.Direction.ToDirection().OrthoL();
                var perpendicularDistance = Math.Abs((from - s.Origin).Cross(perpendicularDir) / perpendicularDir.Length());
                distance = Math.Min(distance, perpendicularDistance - s.MinDistance);
            }

            if (distance <= 0f)
            {
                continue; // this could happen if attract starts from < min distance
            }

            if (StopAtWall)
            {
                distance = Math.Min(distance, Arena.IntersectRayBounds(from, dir) - Math.Max(maxIntersectionError, actor.HitboxRadius - approxHitBoxRadius)); // hitbox radius can be != 0.5 if player is transformed/mounted, but normal arenas with walls should account for walkable arena in their shape already
            }

            if (StopAfterWall)
            {
                distance = Math.Min(distance, Arena.IntersectRayBounds(from, dir) + maxIntersectionError);
            }

            var walls = s.SafeWalls;
            var lenW = walls.Length;
            if (lenW != 0)
            {
                var distanceToWall = float.MaxValue;
                for (var j = 0; j < lenW; ++j)
                {
                    var wall = walls[j];
                    var t = Intersect.RaySegment(from, dir, wall.Vertex1, wall.Vertex2);
                    if (t < distanceToWall && t <= s.Distance)
                    {
                        distanceToWall = t;
                    }
                }
                var hitboxradius = actor.HitboxRadius < approxHitBoxRadius ? 0.5f : actor.HitboxRadius; // some NPCs have less than 0.5 radius and cause error while clamping
                distance = distanceToWall < float.MaxValue
                    ? Math.Min(distance, distanceToWall - Math.Max(maxIntersectionError, hitboxradius - approxHitBoxRadius))
                    : Math.Min(distance, Arena.IntersectRayBounds(from, dir) + maxIntersectionError);
            }

            var to = from + distance * dir;
            movements.Add((from, to));
            projectionLayers?.Add((s.ArenaProjectionLayer, s.RestrictToArenaProjectionLayer));
            from = to;

            if (++count == MaxCasts)
            {
                break;
            }
        }
        return movements;
    }
}

// generic 'knockback from/attract to cast target' component
// TODO: knockback is really applied when effectresult arrives rather than when actioneffect arrives, this is important for ai hints (they can reposition too early otherwise)
public class SimpleKnockbacks(BossModule module, uint aid, float distance, bool ignoreImmunes = false, int maxCasts = int.MaxValue, AOEShape? shape = null, Kind kind = Kind.AwayFromOrigin, float minDistance = default, bool minDistanceBetweenHitboxes = false, bool stopAtWall = false, bool stopAfterWall = false, float[]? arenaProjectionLayers = null, bool? restrictToArenaProjectionLayer = true, int? arenaProjectionLayer = null)
    : GenericKnockback(module, aid, maxCasts, stopAtWall, stopAfterWall)
{
    public readonly float Distance = distance;
    public readonly AOEShape? Shape = shape;
    public readonly Kind KnockbackKind = kind;
    public readonly float MinDistance = minDistance;
    public readonly bool IgnoreImmunes = ignoreImmunes;
    public readonly bool MinDistanceBetweenHitboxes = minDistanceBetweenHitboxes;
    public float[]? ArenaProjectionLayers = arenaProjectionLayers;
    public int? ArenaProjectionLayer = arenaProjectionLayer; // explicit ID takes precedence over height-based selection
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    public readonly List<Knockback> Casters = [];

    protected int? ResolveArenaProjectionLayer(float y)
        => !RestrictToArenaProjectionLayer.HasValue ? null : ArenaProjectionLayer
            ?? (ArenaProjectionLayers is { Length: > 0 } layers ? GenericAOEs.IndexOfClosestLayer(layers, y) : null);

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => CollectionsMarshal.AsSpan(Casters);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var minDist = KnockbackKind == Kind.TowardsOrigin ? (MinDistance + (MinDistanceBetweenHitboxes ? Raid.Player()!.HitboxRadius + caster.HitboxRadius : default)) : MinDistance;
            Casters.Add(new(spell.LocXZ, Distance, Module.CastFinishAt(spell), Shape, spell.Rotation, KnockbackKind, minDist, [], caster.InstanceID, IgnoreImmunes,
                ResolveArenaProjectionLayer(spell.Location.Y), RestrictToArenaProjectionLayer));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var count = Casters.Count;
            var id = caster.InstanceID;
            var kbs = CollectionsMarshal.AsSpan(Casters);
            for (var i = 0; i < count; ++i)
            {
                if (kbs[i].ActorID == id)
                {
                    Casters.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

public class SimpleKnockbackGroups(BossModule module, uint[] aids, float distance, bool ignoreImmunes = false, int maxCasts = int.MaxValue, AOEShape? shape = null, Kind kind = Kind.AwayFromOrigin, float minDistance = default, bool minDistanceBetweenHitboxes = false, bool stopAtWall = false, bool stopAfterWall = false, float[]? arenaProjectionLayers = null, bool? restrictToArenaProjectionLayer = true, int? arenaProjectionLayer = null) : SimpleKnockbacks(module, default, distance, ignoreImmunes, maxCasts, shape, kind, minDistance, minDistanceBetweenHitboxes, stopAtWall, stopAfterWall, arenaProjectionLayers, restrictToArenaProjectionLayer, arenaProjectionLayer)
{
    protected readonly uint[] AIDs = aids;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var len = AIDs.Length;
        var aid = spell.Action.ID;
        for (var i = 0; i < len; ++i)
        {
            if (aid == AIDs[i])
            {
                var minDist = KnockbackKind == Kind.TowardsOrigin ? (MinDistance + (MinDistanceBetweenHitboxes ? Raid.Player()!.HitboxRadius + caster.HitboxRadius : default)) : default;
                Casters.Add(new(spell.LocXZ, Distance, Module.CastFinishAt(spell), Shape, spell.Rotation, KnockbackKind, minDist, [], caster.InstanceID, IgnoreImmunes,
                    ResolveArenaProjectionLayer(spell.Location.Y), RestrictToArenaProjectionLayer));
                return;
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        // we probably dont need to check for AIDs here since actorID should already be unique to any active spell
        var count = Casters.Count;
        var id = caster.InstanceID;
        var kbs = CollectionsMarshal.AsSpan(Casters);
        for (var i = 0; i < count; ++i)
        {
            if (kbs[i].ActorID == id)
            {
                Casters.RemoveAt(i);
                return;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var len = AIDs.Length;
        var aid = spell.Action.ID;
        for (var i = 0; i < len; ++i)
        {
            if (aid == AIDs[i])
            {
                ++NumCasts;
                return;
            }
        }
    }
}

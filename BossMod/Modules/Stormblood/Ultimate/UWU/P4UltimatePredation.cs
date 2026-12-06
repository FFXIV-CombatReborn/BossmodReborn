namespace BossMod.Stormblood.Ultimate.UWU;

// select best safespot for all predation patterns
sealed class P4UltimatePredation(BossModule module) : BossComponent(module)
{
    public enum State { Inactive, Predicted, First, Second, Done }

    public State CurState;
    private readonly List<WPos> _hints = new(2);
    private readonly ArcList _first = new(new(), DodgeRadius);
    private readonly ArcList _second = new(new(), DodgeRadius);

    // actors that played the 'prepare' timeline; positions/rotations of these are what matters for the prediction
    private Actor? _predGaruda;
    private Actor? _predIfrit;
    private Actor? _predTitan;
    private Actor? _predUltima;

    private const float DodgeRadius = 19f;
    private static readonly Angle _dodgeCushion = 2.5f.Degrees();

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        var from = actor.Position;
        var color = Colors.Safe;
        var count = _hints.Count;
        for (var i = 0; i < count; ++i)
        {
            var to = _hints[i];
            movementHints.Add((from, to, color));
            from = to;
            color = Colors.Danger;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var from = pc.Position;
        var color = Colors.Safe;
        var count = _hints.Count;
        for (var i = 0; i < count; ++i)
        {
            var to = _hints[i];
            Arena.AddLine(from, to, color);
            from = to;
            color = Colors.Danger;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_hints.Count != 0)
        {
            // safe spots are right next to the edge, so pathfinding needs to see past the arena border
            hints.PathfindMapBounds = UWU.PathfindHugBorderBounds;
            hints.AddForbiddenZone(new SDPrecisePosition(_hints[0], new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f));
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (CurState != State.Inactive || id != 0x1E43)
        {
            return;
        }

        switch (actor.OID)
        {
            case (uint)OID.Garuda:
                _predGaruda = actor;
                break;
            case (uint)OID.Ifrit:
                _predIfrit = actor;
                break;
            case (uint)OID.Titan:
                _predTitan = actor;
                break;
            case (uint)OID.UltimaWeapon:
                _predUltima = actor;
                break;
            default:
                return;
        }
        RecalculateHints();
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (CurState == State.Predicted && spell.Action.ID == (uint)AID.CrimsonCyclone)
        {
            CurState = State.First;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.CrimsonCyclone:
                if (CurState == State.First)
                {
                    CurState = State.Second;
                    if (_hints.Count != 0)
                    {
                        _hints.RemoveAt(0);
                    }
                }
                break;
            case (uint)AID.CrimsonCycloneCross:
                if (CurState == State.Second)
                {
                    CurState = State.Done;
                    _hints.Clear();
                }
                break;
        }
    }

    // only predict once all four participants have played their timeline - otherwise positions are stale
    private void RecalculateHints()
    {
        if (_predGaruda is not { } garuda || _predTitan is not { } titan || _predIfrit is not { } ifrit || _predUltima is not { } ultima)
        {
            return;
        }

        _first.Center = _second.Center = Arena.Center;
        _first.Forbidden.Clear();
        _second.Forbidden.Clear();
        _hints.Clear();

        _first.ForbidInfiniteRect(titan.Position, titan.Rotation, 3f);
        _first.ForbidInfiniteRect(titan.Position, titan.Rotation + 45f.Degrees(), 3f);
        _first.ForbidInfiniteRect(titan.Position, titan.Rotation - 45f.Degrees(), 3f);
        _second.ForbidInfiniteRect(titan.Position, titan.Rotation + 22.5f.Degrees(), 3f);
        _second.ForbidInfiniteRect(titan.Position, titan.Rotation - 22.5f.Degrees(), 3f);
        _second.ForbidInfiniteRect(titan.Position, titan.Rotation + 90f.Degrees(), 3f);
        _first.ForbidInfiniteRect(ifrit.Position, ifrit.Rotation, 9f);
        _second.ForbidInfiniteRect(Arena.Center - new WDir(Arena.Bounds.Radius, default), 90f.Degrees(), 5f);
        _second.ForbidInfiniteRect(Arena.Center - new WDir(default, Arena.Bounds.Radius), default, 5f);
        _first.ForbidCircle(garuda.Position, 20f);
        _second.ForbidCircle(garuda.Position, 20f);
        _second.ForbidCircle(ultima.Position, 14f);

        var found = false;
        (Angle, Angle) best = default;
        var bestDist = float.MaxValue;
        foreach (var candidate in EnumeratePotentialSafespots())
        {
            var dist = AngularDistance(candidate);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = candidate;
                found = true;
            }
        }
        CurState = State.Predicted; // advance even without a safespot, so that the state machine doesn't stall
        if (found)
        {
            _hints.Add(GetSafePositionAtAngle(best.Item1));
            _hints.Add(GetSafePositionAtAngle(best.Item2));
        }
    }

    private WPos GetSafePositionAtAngle(Angle angle) => Arena.Center + DodgeRadius * angle.ToDirection();

    private IEnumerable<(Angle, Angle)> EnumeratePotentialSafespots()
    {
        var safeFirst = _first.Allowed(_dodgeCushion);
        var safeSecond = _second.Allowed(_dodgeCushion);
        foreach (var (min1, max1) in safeFirst)
        {
            foreach (var (min2, max2) in safeSecond)
            {
                var intersectMin = Math.Max(min1.Rad, min2.Rad).Radians();
                var intersectMax = Math.Min(max1.Rad, max2.Rad).Radians();
                if (intersectMin.Rad < intersectMax.Rad)
                {
                    var midpoint = ((intersectMin + intersectMax) * 0.5f).Normalized();
                    yield return (midpoint, midpoint);
                }
                else
                {
                    yield return (max1.Normalized(), min2.Normalized());
                    yield return (min1.Normalized(), max2.Normalized());
                }
            }
        }
    }

    private static float AngularDistance((Angle, Angle) p)
    {
        var dist = Math.Abs(p.Item1.Rad - p.Item2.Rad);
        return dist < MathF.PI ? dist : Angle.DoublePI - dist;
    }
}

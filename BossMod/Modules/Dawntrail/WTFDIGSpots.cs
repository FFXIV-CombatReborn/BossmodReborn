namespace BossMod.Dawntrail;

abstract class WTFDIGSpots(BossModule module) : BossComponent(module)
{
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly List<WPos> _spots = [with(2)];
    private readonly List<Components.GenericAOEs.AOEInstance> _avoid = [];
    private readonly List<(ShapeDistance shape, float reach)> _danger = [];
    private readonly (DateTime time, WPos from, WPos to, int count, WPos result)[] _walks = new (DateTime, WPos, WPos, int, WPos)[PartyState.MaxPartySize];
    private static readonly WDir[] _directions = CircleDirections();

    public override bool KeepOnPhaseChange => true;

    protected abstract bool Enabled { get; }

    protected abstract string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var hint = UpdateSpots(slot, actor);
        if (hint.Length != 0)
        {
            hints.Add($"WTFDIG: {hint}", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        UpdateSpots(slot, actor);
        var count = _spots.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(_spots[i], 3f, 5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        UpdateSpots(pcSlot, pc);
        var count = _spots.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.ZoneCircleOutline(_spots[i], 1f, Colors.Safe);
        }
    }

    private string UpdateSpots(int slot, Actor actor)
    {
        _spots.Clear();
        if (!Enabled || slot is < 0 or >= PartyState.MaxPartySize || actor.IsDead)
        {
            return "";
        }
        var assignment = AssignmentOf(slot);
        return assignment < PartyRolesConfig.Assignment.Unassigned ? Resolve(slot, actor, assignment) : "";
    }

    protected void AddSpot(WPos position) => _spots.Add(Arena.InBounds(position) ? position : Arena.ClampToBounds(position));

    protected void AddSpot(WDir offset) => AddSpot(Arena.Center + offset);

    protected PartyRolesConfig.Assignment AssignmentOf(int slot) => _roles[Raid.Members[slot].ContentId];

    protected BitMask EveryoneExcept(params ReadOnlySpan<PartyRolesConfig.Assignment> soakers)
    {
        BitMask others = default;
        var found = 0;
        var count = soakers.Length;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var assignment = AssignmentOf(i);
            var soaks = false;
            for (var j = 0; j < count; ++j)
            {
                soaks |= soakers[j] == assignment;
            }
            if (soaks)
            {
                ++found;
            }
            else if (assignment < PartyRolesConfig.Assignment.Unassigned)
            {
                others.Set(i);
            }
        }
        return found == count ? others : default;
    }

    protected bool IsTethered(Actor actor, uint tetherID)
    {
        if (actor.Tether.ID == tetherID)
        {
            return true;
        }
        var party = Raid.WithoutSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var tether = party[i].Tether;
            if (tether.ID == tetherID && tether.Target == actor.InstanceID)
            {
                return true;
            }
        }
        return false;
    }

    protected bool IsSafe(WPos position, int slot, Actor actor, float margin, params ReadOnlySpan<Components.GenericAOEs?> sources)
    {
        CollectAOEs(slot, actor, DateTime.MaxValue, sources);
        return IsSafe(position, margin, CollectionsMarshal.AsSpan(_avoid));
    }

    protected WPos NearestSafe(WPos position, int slot, Actor actor, float margin, params ReadOnlySpan<Components.GenericAOEs?> sources)
    {
        CollectAOEs(slot, actor, DateTime.MaxValue, sources);
        return NearestSafe(position, margin, CollectionsMarshal.AsSpan(_avoid), 16);
    }

    protected WPos NearestSafe(WPos position, float margin, ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes, int rings = 40)
    {
        if (IsSafe(position, margin, aoes))
        {
            return position;
        }
        CollectDanger(aoes);
        return NearestClear(position, margin, rings);
    }

    protected WPos NextSafe(WPos position, int slot, Actor actor, DateTime deadline, params ReadOnlySpan<Components.GenericAOEs?> sources)
    {
        CollectAOEs(slot, actor, deadline, sources);
        var count = _avoid.Count;
        if (count == 0)
        {
            return position;
        }

        ref var last = ref _walks[slot];
        var now = WorldState.CurrentTime;
        var from = actor.Position;
        if (last.time == now && last.from == from && last.to == position && last.count == count)
        {
            return last.result;
        }

        CollectDanger(CollectionsMarshal.AsSpan(_avoid));
        var limit = float.MaxValue;
        for (var i = 0; i < count; ++i)
        {
            limit = Math.Min(limit, _danger[i].reach + 6f);
        }
        var result = position;
        if (!FindSafeWalk(from, ref result))
        {
            for (var i = count - 1; i >= 0; --i)
            {
                if (_danger[i].reach > limit)
                {
                    _danger.RemoveAt(i);
                }
            }
            if (_danger.Count == count || !FindSafeWalk(from, ref result))
            {
                result = NearestClear(from, 0.7f, 40);
            }
        }
        last = (now, from, position, count, result);
        return result;
    }

    private static WDir[] CircleDirections()
    {
        var directions = new WDir[32];
        for (var i = 0; i < 32; ++i)
        {
            directions[i] = (11.25f * i).Degrees().ToDirection();
        }
        return directions;
    }

    private static WPos Candidate(WPos position, int ring, int index) => position + (ring <= 16 ? 0.5f * ring : ring - 8f) * _directions[index];

    private WPos NearestClear(WPos position, float margin, int rings)
    {
        var danger = CollectionsMarshal.AsSpan(_danger);
        var len = danger.Length;
        for (var ring = 0; ring <= rings; ++ring)
        {
            var directions = ring == 0 ? 1 : 32;
            for (var i = 0; i < directions; ++i)
            {
                var candidate = Candidate(position, ring, i);
                var clear = Arena.InBounds(candidate);
                for (var j = 0; clear && j < len; ++j)
                {
                    clear = !danger[j].shape.WithinDistance(candidate, margin);
                }
                if (clear)
                {
                    return candidate;
                }
            }
        }
        return position;
    }

    private bool FindSafeWalk(WPos from, ref WPos position)
    {
        var danger = CollectionsMarshal.AsSpan(_danger);
        for (var ring = 0; ring <= 40; ++ring)
        {
            var directions = ring == 0 ? 1 : 32;
            for (var i = 0; i < directions; ++i)
            {
                var candidate = Candidate(position, ring, i);
                if (Arena.InBounds(candidate) && IsSafeWalk(from, candidate, danger))
                {
                    position = candidate;
                    return true;
                }
            }
        }
        return false;
    }

    private bool IsSafeWalk(WPos from, WPos to, ReadOnlySpan<(ShapeDistance shape, float reach)> danger)
    {
        var path = to - from;
        var distance = path.Length();
        var len = danger.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref danger[i];
            if (aoe.shape.WithinDistance(to, 0.7f) || aoe.reach < distance + 1.8f && (IsHit(aoe.shape, aoe.reach) || IsHit(aoe.shape, aoe.reach - 1.8f)))
            {
                return false;
            }
        }
        return true;

        bool IsHit(ShapeDistance shape, float walked)
        {
            var position = walked >= distance ? to : walked <= 0f ? from : from + walked / distance * path;
            return shape.WithinDistance(position, 0.7f) || !Arena.InBounds(position);
        }
    }

    private void CollectAOEs(int slot, Actor actor, DateTime deadline, ReadOnlySpan<Components.GenericAOEs?> sources)
    {
        _avoid.Clear();
        var count = sources.Length;
        for (var i = 0; i < count; ++i)
        {
            if (sources[i] is not { } source)
            {
                continue;
            }
            var active = source.ActiveAOEs(slot, actor);
            var len = active.Length;
            for (var j = 0; j < len; ++j)
            {
                ref readonly var aoe = ref active[j];
                if (aoe.Activation <= deadline)
                {
                    _avoid.Add(aoe);
                }
            }
        }
    }

    private void CollectDanger(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes)
    {
        _danger.Clear();
        var now = WorldState.CurrentTime;
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            _danger.Add((aoe.ShapeDistance ?? aoe.Shape.Distance(aoe.Origin, aoe.Rotation), 6f * Math.Max(0.5f, (float)(aoe.Activation - now).TotalSeconds)));
        }
    }

    protected static bool IsSafe(WPos position, float margin, ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes)
    {
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            var inside = aoe.Shape.InvertForbiddenZone;
            if (aoe.Check(position) != inside || aoe.Check(position + new WDir(margin, 0f)) != inside || aoe.Check(position - new WDir(margin, 0f)) != inside
                || aoe.Check(position + new WDir(0f, margin)) != inside || aoe.Check(position - new WDir(0f, margin)) != inside)
            {
                return false;
            }
        }
        return true;
    }

    protected static bool IsGroup1(PartyRolesConfig.Assignment assignment) => ((int)assignment & 1) == 0;

    protected static bool IsSupport(PartyRolesConfig.Assignment assignment) => assignment <= PartyRolesConfig.Assignment.H2;

    protected static bool IsTank(PartyRolesConfig.Assignment assignment) => assignment <= PartyRolesConfig.Assignment.OT;

    protected static bool IsMelee(PartyRolesConfig.Assignment assignment) => assignment is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;

    protected static WDir Side(PartyRolesConfig.Assignment assignment, float x, float z) => new(IsGroup1(assignment) ? -x : x, z);

    protected static WDir[] Mirror(WDir tank, WDir healer, WDir melee, WDir ranged)
        => [tank, new(-tank.X, tank.Z), healer, new(-healer.X, healer.Z), melee, new(-melee.X, melee.Z), ranged, new(-ranged.X, ranged.Z)];

    protected static string Direction(WDir offset) => ((int)MathF.Round(Angle.FromDirection(offset).Deg / 45f) & 7) switch
    {
        0 => "S",
        1 => "SE",
        2 => "E",
        3 => "NE",
        4 => "N",
        5 => "NW",
        6 => "W",
        _ => "SW"
    };
}

namespace BossMod.Dawntrail.Raid.M11NTheTyrant;

sealed class FlatlinerRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID._Weaponskill_FlatlinerKnockup, "Raidwide + knockback, arena splits");

sealed class FlatlinerKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID._Weaponskill_FlatlinerKnockup, 15f, true)
{
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => !ArenaChanges.SplitBounds.Contains(pos - ArenaChanges.ArenaCenter);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref var kb = ref Casters.Ref(0);
        hints.AddForbiddenZone(new SDIntersection([new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.WestCenter, kb.Origin, 15f, 9f, 19f),
            new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.EastCenter, kb.Origin, 15f, 9f, 19f)]), kb.Activation);
    }
}

sealed class ExplosionTowers(BossModule module) : Components.CastTowers(module, (uint)AID.ExplosionKnockUp, 4f, 1, 8)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (OnPlatform(actor) is { } tower)
        {
            var inside = tower.IsInside(actor);
            if (inside || tower.NumInside(Module) == 0)
            {
                hints.Add("Soak the tower!", !inside);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var len = towers.Length;
        if (len == 0)
        {
            return;
        }

        var activation = towers[0].Activation;
        var reach = 5f * ((float)(activation - WorldState.CurrentTime).TotalSeconds - 1.5f);
        var west = actor.Position.X < 100f;
        var party = Raid.WithSlot();
        var partyLen = party.Length;
        BitMask soakers = default;
        List<ShapeDistance> open = [with(len)];
        List<ShapeDistance> empty = [with(len)];
        var stay = false;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            var first = -1;
            for (var j = 0; j < partyLen; ++j)
            {
                var (otherSlot, other) = party[j];
                if (tower.IsInside(other))
                {
                    soakers.Set(otherSlot);
                    if (first < 0 || otherSlot < first)
                    {
                        first = otherSlot;
                    }
                }
            }
            if (tower.Position.X < 100f != west)
            {
                continue;
            }

            var inverted = new SDInvertedCircle(tower.Position, 4f);
            open.Add(inverted);
            if (first == slot)
            {
                stay = true;
            }
            else if (first < 0 && (tower.Position - actor.Position).Length() - 4f < reach)
            {
                empty.Add(inverted);
            }
        }

        var targets = !stay && empty.Count != 0 ? empty : open;
        if (targets.Count != 0)
        {
            hints.AddForbiddenZone(new SDIntersection([.. targets]), activation);
        }
        hints.AddPredictedDamage(soakers, activation);
    }

    public Tower? OnPlatform(Actor actor)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var len = towers.Length;
        var west = actor.Position.X < 100f;
        var closest = -1;
        var minDistance = float.MaxValue;
        for (var i = 0; i < len; ++i)
        {
            var position = towers[i].Position;
            var distance = (position - actor.Position).LengthSq();
            if (position.X < 100f == west && distance < minDistance)
            {
                minDistance = distance;
                closest = i;
            }
        }
        return closest < 0 ? null : towers[closest];
    }
}

sealed class ExplosionTowerKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private const float Distance = 25f;
    private static readonly AOEShapeCircle _circle = new(4f);
    private static readonly Angle _halfAngle = 15f.Degrees();
    private readonly ArenaChanges _arena = module.FindComponent<ArenaChanges>()!;
    private readonly ExplosionTowers _towers = module.FindComponent<ExplosionTowers>()!;
    private readonly Knockback[] _knockback = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        var towers = CollectionsMarshal.AsSpan(_towers.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.IsInside(actor))
            {
                _knockback[0] = new(tower.Position, Distance, tower.Activation, _circle, ignoreImmunes: true);
                return _knockback;
            }
        }
        return [];
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => !ArenaChanges.SplitBounds.Contains(pos - ArenaChanges.ArenaCenter) || _arena.SafeSide * (pos.X - 100f) < 0f;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_towers.OnPlatform(actor) is not { } tower)
        {
            return;
        }

        var inside = tower.IsInside(actor);
        if (Direction(tower) is not { } direction)
        {
            hints.Add("Wait for the boss to pick a platform!", false);
            return;
        }
        else if (OnDoomedPlatform(tower.Position))
        {
            hints.Add($"Use the tower to get knocked {Name(direction)}!", !inside || LandsUnsafe(slot, actor));
            return;
        }
        else if (inside)
        {
            hints.Add($"Get knocked {Name(direction)}!", false);
        }
        base.AddHints(slot, actor, hints);
    }

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        if (_towers.OnPlatform(actor) is { } tower && Direction(tower) is { } direction && (tower.IsInside(actor) || OnDoomedPlatform(tower.Position)))
        {
            movementHints.Add(actor.Position, tower.Position + 3f * direction.ToDirection(), Colors.Safe);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var towers = CollectionsMarshal.AsSpan(_towers.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            var circle = new SDCircle(tower.Position, 4f);
            var west = new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.WestCenter, tower.Position, Distance, 7.5f, 19f);
            var east = new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.EastCenter, tower.Position, Distance, 7.5f, 19f);
            hints.AddForbiddenZone(LandWest(tower.Position) is { } landWest ? new SDIntersection([circle, landWest ? west : east]) : new SDIntersection([circle, west, east]), tower.Activation);
            hints.AddForbiddenZone(new SDCircle(tower.Position, 1.5f), tower.Activation);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_towers.OnPlatform(pc) is { } tower && Direction(tower) is { } direction)
        {
            Arena.ZoneCone(tower.Position, 1f, 4f, direction, _halfAngle, Colors.SafeFromAOE);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (_towers.OnPlatform(pc) is not { } tower || Direction(tower) is not { } direction)
        {
            return;
        }

        var dir = direction.ToDirection();
        var start = tower.Position + 3f * dir;
        var end = start + Distance * dir;
        var side = 1.5f * dir.OrthoL();
        Arena.ZoneCircleOutline(start, 0.75f, Colors.Safe, 2f);
        Arena.AddLine(start, end, Colors.Safe, 2f);
        Arena.AddTriangleFilled(end, end - 2.5f * dir + side, end - 2.5f * dir - side, Colors.Safe);
    }

    private bool OnDoomedPlatform(WPos position) => _arena.SafeSide * (position.X - 100f) < 0f;

    private bool LandsUnsafe(int slot, Actor actor)
    {
        var movements = CalculateMovements(slot, actor);
        return movements.Count == 0 || DestinationUnsafe(slot, actor, movements[^1].to);
    }

    private bool? LandWest(WPos tower) => _arena.SafeSide != 0f ? _arena.SafeSide < 0f : _towers.Towers.Count >= 4 ? tower.X < 100f : null;

    private Angle? Direction(in Components.GenericTowers.Tower tower)
    {
        var west = tower.Position.X < 100f;
        return LandWest(tower.Position) is not { } landWest ? null : (landWest != west ? west ? 90f : -90f : tower.Position.Z < 100f ? 0f : 180f).Degrees();
    }

    private static string Name(Angle direction) => direction.ToDirection() switch
    {
        { X: > 0.5f } => "east",
        { X: < -0.5f } => "west",
        { Z: > 0.5f } => "south",
        _ => "north"
    };
}

sealed class MajesticMeteorain(BossModule module) : Components.GenericAOEs(module, (uint)AID._Spell_MajesticMeteorain)
{
    private static readonly AOEShapeRect _rect = new(60f, 5f);
    private readonly List<AOEInstance> _aoes = [with(4)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is < 0x02 or > 0x09)
        {
            return;
        }
        if (state == 0x00080004u)
        {
            _aoes.Clear();
        }
        else if (state == 0x00020001u)
        {
            WPos origin = index switch
            {
                0x02 => new(79f, 75f),
                0x03 => new(89f, 75f),
                0x04 => new(111f, 75f),
                0x05 => new(121f, 75f),
                0x06 => new(131f, 85f),
                0x07 => new(131f, 95f),
                0x08 => new(131f, 105f),
                _ => new(131f, 115f)
            };
            _aoes.Add(new(_rect, origin, index < 0x06 ? default : -90f.Degrees(), WorldState.FutureTime(10.1d), risky: false));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }
        var origin = spell.LocXZ;
        var activation = Module.CastFinishAt(spell);
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var aoe = ref aoes[i];
            if (aoe.Origin.AlmostEqual(origin, 1f))
            {
                aoe.Activation = activation;
                aoe.Risky = true;
                return;
            }
        }
        _aoes.Add(new(_rect, origin, spell.Rotation, activation));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoes.Clear();
        }
    }
}

sealed class MajesticMeteor(BossModule module) : Components.SimpleAOEs(module, (uint)AID._Spell_MajesticMeteor1, 6f);
sealed class MammothMeteor(BossModule module) : Components.ProximityAOEs(module, (uint)AID._Spell_MammothMeteor, 22f);
sealed class FireAndFury(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID._Weaponskill_FireAndFuryCone1, (uint)AID._Weaponskill_FireAndFuryCone2], new AOEShapeCone(60f, 45f.Degrees()));

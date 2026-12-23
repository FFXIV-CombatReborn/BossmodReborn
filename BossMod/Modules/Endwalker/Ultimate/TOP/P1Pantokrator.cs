namespace BossMod.Endwalker.Ultimate.TOP;

sealed class P1BallisticImpact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BallisticImpact, 5f);

sealed class P1FlameThrower(BossModule module) : Components.GenericAOEs(module)
{
    private readonly TOPConfig _config = Service.Config.Get<TOPConfig>();
    private readonly P1Pantokrator? _pantokrator = module.FindComponent<P1Pantokrator>();
    public readonly List<AOEInstance> AOEs = [];
    private readonly AOEShapeCone _shape = new(65f, 30f.Degrees());

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = AOEs.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(AOEs);
        var max = count > 2 ? 2 : count;
        var color = Colors.Danger;
        for (var i = 0; i < max; ++i)
        {
            ref var aoe = ref aoes[i];
            if (count > 2)
            {
                aoe.Color = color;
            }
            aoe.Risky = true;
        }
        return aoes;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (AOEs.Count == 0 || NumCasts > 0)
        {
            return;
        }

        var group = _pantokrator != null ? _pantokrator.PlayerStates[pcSlot].Group : 0;
        if (group > 0)
        {
            var flame1Dir = AOEs.Ref(0).Rotation - Module.PrimaryActor.Rotation;
            // if ne/sw, set of safe cones is offset by 1 rotation
            if (_config.PantokratorNESW)
            {
                flame1Dir += 60f.Degrees();
            }

            var dir = flame1Dir.Normalized().Deg switch
            {
                > 15f and < 45f or > -165f and < -135f => -60f.Degrees(),
                > 45f and < 75f or > -135f and < -105f => -30f.Degrees(),
                > 75f and < 105f or > -105f and < -75f => default,
                > 105f and < 135f or > -75f and < -45f => 30f.Degrees(),
                > 135f and < 165f or > -45f and < -15f => 60f.Degrees(),
                _ => -90f.Degrees(), // assume groups go CW
            };
            // undo direction adjustment to correct target safe spot
            if (_config.PantokratorNESW)
            {
                dir -= 60f.Degrees();
            }

            var offset = 12f * (Module.PrimaryActor.Rotation + dir).ToDirection();
            var pos = group == 1 ? Arena.Center + offset : Arena.Center - offset;
            Arena.ZoneCircleOutline(pos, 1f, Colors.Safe);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FlameThrowerFirst or (uint)AID.FlameThrowerRest)
        {
            AOEs.Add(new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), risky: false));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FlameThrowerFirst or (uint)AID.FlameThrowerRest)
        {
            ++NumCasts;
            if (AOEs.Count != 0)
            {
                AOEs.RemoveAt(0);
            }
        }
    }
}

sealed class P1Pantokrator(BossModule module) : P1CommonAssignments(module)
{
    public int NumSpreadsDone;
    public int NumStacksDone;

    private DateTime _activation = module.WorldState.FutureTime(12.1d);

    private const float _spreadRadius = 5f;
    private readonly AOEShapeRect _stackShape = new(50f, 3f);

    protected override (GroupAssignmentUnique assignment, bool global) Assignments()
    {
        var config = Service.Config.Get<TOPConfig>();
        return (config.PantokratorAssignments, config.PantokratorGlobalPriority);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        var ps = PlayerStates[slot];
        if (ps.Order == 0)
        {
            return;
        }

        var stackOrder = NextStackOrder();
        if (ps.Order == NextSpreadOrder())
        {
            hints.Add("Spread!", Raid.WithoutSlot(false, true, true).AnyInRadiusExcluding(actor, _spreadRadius));
        }
        else if (ps.Order != stackOrder)
        {
            var stackTargetSlot = Array.FindIndex(PlayerStates, s => s.Order == stackOrder && s.Group == ps.Group);
            var stackTarget = Raid[stackTargetSlot];
            if (stackTarget != null && !_stackShape.Check(actor.Position, Module.PrimaryActor.Position, Angle.FromDirection(stackTarget.Position - Module.PrimaryActor.Position)))
            {
                hints.Add("Stack!");
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spreadOrder = NextSpreadOrder();
        if (spreadOrder == 0)
        {
            return;
        }

        BitMask spreads = default;
        BitMask stacks = default;
        foreach (var (i, _) in Raid.WithSlot(false, true, true))
        {
            var order = PlayerStates[i].Order;
            if (order == spreadOrder)
            {
                spreads.Set(i);
            }
            else if (order != 0)
            {
                stacks.Set(i);
            }
        }

        if (spreads.Any())
        {
            hints.AddPredictedDamage(spreads, _activation);
        }

        if (stacks.Any())
        {
            hints.AddPredictedDamage(stacks, _activation, AIHints.PredictedDamageType.Shared);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var spreadOrder = NextSpreadOrder();
        var stackOrder = NextStackOrder();

        foreach (var (i, p) in Raid.WithSlot(true, true, true))
        {
            var order = PlayerStates[i].Order;
            if (order == spreadOrder)
            {
                Arena.ZoneCircleOutline(p.Position, _spreadRadius, i == pcSlot ? Colors.Safe : Colors.Danger);
            }
            else if (order == stackOrder)
            {
                _stackShape.Outline(Arena, Module.PrimaryActor.Position, Angle.FromDirection(p.Position - Module.PrimaryActor.Position), i == pcSlot ? Colors.Safe : 0);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GuidedMissileKyrios:
                ++NumSpreadsDone;
                break;
            case (uint)AID.CondensedWaveCannonKyrios:
                ++NumStacksDone;
                break;
            default:
                return;
        }

        if (_activation < WorldState.FutureTime(1d))
        {
            _activation = WorldState.FutureTime(6d);
        }
    }

    private int NextSpreadOrder(int skip = 0)
    {
        var index = NumSpreadsDone + skip * 2;
        return index < 8 ? (index >> 1) + 1 : 0;
    }

    private int NextStackOrder(int skip = 0)
    {
        var index = NumStacksDone + skip * 2;
        return index < 8 ? (index >> 1) + (index < 4 ? 3 : -1) : 0;
    }
}

sealed class P1DiffuseWaveCannonKyrios : Components.GenericBaitAway
{
    private readonly TOPConfig _config = Service.Config.Get<TOPConfig>();
    private readonly AOEShape _shape = new AOEShapeCone(60f, 60f.Degrees());
    private DateTime _activation;

    public P1DiffuseWaveCannonKyrios(BossModule module) : base(module, (uint)AID.DiffuseWaveCannonKyrios, damageType: AIHints.PredictedDamageType.Tankbuster)
    {
        _activation = WorldState.FutureTime(6.7d);
        ForbiddenPlayers = Raid.WithSlot(false, true, true).WhereActor(a => a.Role != Role.Tank).Mask();
    }

    private bool Stacking(Actor actor) => _config.UseNAUR && actor.Role == Role.Tank;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Stacking(actor))
        {
            base.AddHints(slot, actor, hints);
            return;
        }

        hints.Add("Stack with the other tank and use invulnerability!", !IsBaitTarget(actor));
        foreach (ref var bait in CollectionsMarshal.AsSpan(CurrentBaits))
        {
            if (bait.Target == actor && PlayersClippedBy(ref bait).Exists(p => p.Role != Role.Tank))
                hints.Add(BaitAwayHint);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Stacking(actor))
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }

        var boss = Module.PrimaryActor;
        foreach (var p in Raid.WithoutSlot(false, true, true))
        {
            if (p.Role != Role.Tank)
                hints.AddForbiddenZone(_shape, boss.Position, boss.AngleTo(p), _activation);
        }

        hints.AddPredictedDamage(Raid.WithSlot(false, true, true).MaskByRole(Role.Tank), _activation, AIHints.PredictedDamageType.Tankbuster);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction && _activation < WorldState.FutureTime(1d))
        {
            _activation = WorldState.FutureTime(2d);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (!Stacking(pc))
            base.DrawArenaBackground(pcSlot, pc);
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        var party = Raid.WithoutSlot(false, true, true);
        Array.Sort(party, (a, b) =>
            {
                var center = Arena.Center;
                var distA = (a.Position - center).LengthSq();
                var distB = (b.Position - center).LengthSq();
                return distA.CompareTo(distB);
            });
        var len = party.Length;
        for (var i = Math.Max(0, len - 2); i < len; ++i)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, party[i], _shape, _activation));
        }
    }
}

sealed class P1WaveCannonKyrios(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private readonly AOEShapeRect _shape = new(50f, 3f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.WaveCannonKyrios)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.WaveCannonKyrios)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, actor, _shape, WorldState.FutureTime(5.2d)));
        }
    }
}

sealed class P1WaveCannonKyriosSpots(BossModule module) : BossComponent(module)
{
    private readonly TOPConfig _config = Service.Config.Get<TOPConfig>();
    private const float TankDistance = 14f;
    private const float ArcRadius = 10.5f;
    private Angle? _tankDir;

    private Angle TankDir()
    {
        if (_tankDir is { } dir)
        {
            return dir;
        }

        var center = Arena.Center;
        var sum = new WDir();
        var count = 0;
        foreach (var p in Raid.WithoutSlot(false, true, true))
        {
            if (p.Role == Role.Tank && (p.Position - center).LengthSq() > 64f)
            {
                sum += (p.Position - center).Normalized();
                ++count;
            }
        }
        return count > 0 ? Angle.FromDirection(sum) : 180f.Degrees();
    }

    private WPos? Spot(Actor actor)
    {
        if (!_config.UseNAUR)
            return null;

        var center = Arena.Center;
        var tankDir = TankDir();
        if (actor.Role == Role.Tank)
        {
            return center + TankDistance * tankDir.ToDirection();
        }

        var away = tankDir + 180f.Degrees();
        var others = new List<(Actor actor, float rel)>();
        foreach (var p in Raid.WithoutSlot(false, true, true))
        {
            if (p.Role != Role.Tank)
            {
                others.Add((p, (Angle.FromDirection(p.Position - center) - away).Normalized().Deg));
            }
        }
        if (others.Count == 0)
        {
            return null;
        }

        others.Sort((a, b) => a.rel.CompareTo(b.rel));
        var index = others.FindIndex(o => o.actor == actor);
        if (index < 0)
        {
            return null;
        }

        var step = others.Count > 1 ? 180f / (others.Count - 1) : 0f;
        var offset = others.Count > 1 ? -90f + step * index : 0f;
        return center + ArcRadius * (away + offset.Degrees()).ToDirection();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(actor) is { } spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pc) is { } spot)
        {
            Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DiffuseWaveCannonKyrios && _tankDir == null)
        {
            _tankDir = TankDir();
        }
    }
}

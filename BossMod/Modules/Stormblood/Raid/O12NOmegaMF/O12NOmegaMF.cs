namespace BossMod.Stormblood.Raid.O12NOmegaMF;

public enum OID : uint
{
    Boss = 0x247B, // R3.000, Omega-M
    OmegaF = 0x247C, // R3.000, Omega-F
    Helper = 0x233C, // R0.500
    OpticalUnit = 0x18D6, // R0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    AutoAttack2 = 13094, // Boss/Omega->player, no cast, single-target

    SolarRay = 13071, // Boss->player, 5.0s cast, single-target
    SolarRayF = 13072, // Boss/Omega->player, 5.0s cast, single-target
    ProgramAlpha = 13064, // Boss->self, 3.0s cast, single-target
    Floodlight = 13065, // Helper->location, 3.0s cast, range 6 circle
    Spotlight = 13066, // Helper->player, 5.0s cast, range 6 circle
    EfficientBladework = 13055, // Boss->self, 4.0s cast, range 10 circle

    SubjectSimulationF = 13041, // Boss->self, 2.0s cast, single-target
    DischargerTransform = 13050, // Boss/Omega->self, no cast, single-target, sets model state 5
    Discharger = 13046, // Boss/Omega->self, no cast, knockback

    OptimizedFireIII = 13069, // Boss/Omega->self, 3.0s cast, single-target
    OptimizedFireIIISpread = 13070, // Helper->player, 5.0s cast, range 5 circle
    OptimizedBlizzardIII = 13059, // Boss/Omega->self, 3.0s cast, range 40 width 10 cross
    LaserShowerF = 13074, // Boss/Omega->self, 4.0s cast, range 100 circle
    LaserShowerM = 13073, // Boss->self, 4.0s cast, range 100 circle

    SyntheticBlades = 13057, // Boss/Omega->self, 2.0s cast, single-target
    SuperliminalSteel = 13061, // Boss/Omega->self, 3.0s cast, single-target
    SuperliminalSteel1 = 13063, // Helper->self, 3.0s cast, range 80 width 36 rect
    SuperliminalSteel2 = 13062, // Helper->self, 3.0s cast, range 80 width 36 rect

    SubjectSimulationM = 13044, // Boss->self, 2.0s cast, single-target
    EfficientBladeworkTransform = 13048, // Boss/Omega->self, no cast, single-target, sets model state 6
    EfficientBladeworkInstant = 13043, // Boss->self, no cast, range 10 circle
    SyntheticShield = 13053, // Boss->self, 2.0s cast, single-target
    BeyondStrength = 13056, // Boss->self, 4.0s cast, range 5-40 donut

    GroundZero = 13076, // Boss->location, no cast, range 6 circle
    ElectricSlide = 13075, // Omega->location, no cast, range 6 circle
    OptimizedPassageOfArms = 13078, // Boss->self, no cast, single-target
    LaserShowerEnrage = 13079, // Omega->self, 55.0s cast, range 100 circle

    FirewallM = 13202, // Boss->self, 3.0s cast, range 100 circle
    FirewallF = 13203, // Omega->self, 3.0s cast, range 100 circle
    SpotlightDuo = 13082, // Helper->player, 5.0s cast, range 6 circle

    CosmoMemoryM = 13083, // Boss->self, 5.0s cast, single-target
    CosmoMemoryF = 13084, // Omega->self, 5.0s cast, single-target
    CosmoMemory = 13085, // OpticalUnit->self, 1.2s cast, range 100 circle
    ResonanceM = 13204, // Boss->self, 3.0s cast, single-target
    ResonanceF = 13205, // Omega->self, 3.0s cast, single-target
    SuppressionM = 13086, // Boss->self, 3.0s cast, single-target
    SuppressionF = 13087, // Omega->self, 3.0s cast, single-target
    OpticalLaser = 13088, // OpticalUnit->self, 5.0s cast, range 100 width 16 rect

    OptimizedMeteor = 13093, // Helper->player, 5.0s cast, range 100 circle
    OptimizedSagittariusArrow = 13091, // Boss->self, 5.0s cast, range 100 width 10 rect
    OptimizedMeteorVisual = 13092, // Omega->self, 5.0s cast, single-target
    OptimizedBladedanceM = 13089, // Boss->player, 5.0s cast, single-target
    OptimizedBladedanceF = 13090, // Omega->player, 5.0s cast, single-target
}

public enum IconID : uint
{
    Stack = 62, // spotlight and electric slide
    FireSpread = 96, // player->self
    GroundZero = 139, // player->self
    Meteor = 87, // player->self
}

public enum SID : uint
{
    PacketFilterM = 1660, // attack Omega-F
    PacketFilterF = 1661, // attack Omega-M
    LocalResonance = 1662, // none->Boss/OmegaF, extra=0x0
}

sealed class Tankbusters(BossModule module) : Components.SingleTargetCasts(module, [(uint)AID.SolarRay, (uint)AID.SolarRayF, (uint)AID.OptimizedBladedanceM, (uint)AID.OptimizedBladedanceF]);

sealed class Floodlight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Floodlight, 6);
sealed class Spotlight(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Spotlight, 6);
sealed class SpotlightDuo(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.SpotlightDuo, 6);
sealed class EfficientBladework(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EfficientBladework, 10);
sealed class OptimizedFireIII(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.OptimizedFireIIISpread, 5);
sealed class OptimizedBlizzardIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OptimizedBlizzardIII, new AOEShapeCross(40, 5));
sealed class SuperliminalSteel(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SuperliminalSteel1, (uint)AID.SuperliminalSteel2], new AOEShapeRect(80, 18));
sealed class BeyondStrength(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BeyondStrength, new AOEShapeDonut(5, 40));
sealed class OpticalLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OpticalLaser, new AOEShapeRect(100, 8));
sealed class OptimizedSagittariusArrow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OptimizedSagittariusArrow, new AOEShapeRect(100, 5));

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.LaserShowerM, (uint)AID.LaserShowerF, (uint)AID.LaserShowerEnrage, (uint)AID.FirewallM,
(uint)AID.FirewallF, (uint)AID.CosmoMemoryM, (uint)AID.CosmoMemoryF, (uint)AID.CosmoMemory]);

sealed class Passage(BossModule module) : Components.CastHint(module, (uint)AID.LaserShowerEnrage, "Kill Omega-M!");

sealed class SpawnBladework(BossModule module) : Components.GenericAOEs(module, (uint)AID.EfficientBladeworkInstant)
{
    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    private static readonly AOEShapeCircle _shape = new(10f);
    private Actor? _source;
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => _source != null ? _oneAOEInstance.Single(new(_shape, _source.Position, activation: _activation)) : [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.EfficientBladeworkTransform)
        {
            _source = caster;
            _activation = WorldState.FutureTime(6.2f);
        }
        else if (spell.Action.ID == (uint)AID.EfficientBladeworkInstant)
        {
            _source = null;
            NumCasts++;
        }
    }

    public override void Update()
    {
        if (_source != null && _activation.AddSeconds(1) < WorldState.CurrentTime)
        {
            _source = null;
        }
    }
}

sealed class Discharger(BossModule module) : Components.GenericKnockback(module, (uint)AID.Discharger)
{
    private readonly Knockback[] _oneKnockback = new Knockback[1];
    private const float Distance = 15f;
    private Actor? _source;
    private DateTime _activation;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
        => _source != null ? _oneKnockback.Single(new(_source.Position, Distance, _activation)) : [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DischargerTransform)
        {
            _source = caster;
            _activation = WorldState.FutureTime(6.2f);
        }
        else if (spell.Action.ID == (uint)AID.Discharger)
        {
            _source = null;
            NumCasts++;
        }
    }

    public override void Update()
    {
        if (_source != null && _activation.AddSeconds(1) < WorldState.CurrentTime)
        {
            _source = null;
        }
    }
}

sealed class GroundZero(BossModule module) : Components.UniformStackSpread(module, 6f, 6f)
{
    private readonly List<Actor> _pendingStacks = [];
    private DateTime _pendingUntil;
    private DateTime _gooUntil;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.GroundZero)
        {
            _gooUntil = WorldState.FutureTime(2);
            AddSpread(actor, WorldState.FutureTime(5.2f));
            var activation = WorldState.FutureTime(5.2d);
            for (var i = 0; i < _pendingStacks.Count; ++i)
            {
                AddStack(_pendingStacks[i], activation);
            }

            _pendingStacks.Clear();
        }
        else if (iconID == (uint)IconID.Stack)
        {
            if (WorldState.CurrentTime < _gooUntil)
            {
                AddStack(actor, WorldState.FutureTime(5.2f));
            }
            else
            {
                _pendingStacks.Add(actor);
                _pendingUntil = WorldState.FutureTime(1);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.GroundZero)
        {
            Spreads.Clear();
        }
        else if (spell.Action.ID == (uint)AID.ElectricSlide)
        {
            Stacks.Clear();
        }
    }

    public override void Update()
    {
        if (_pendingStacks.Count > 0 && WorldState.CurrentTime > _pendingUntil)
        {
            _pendingStacks.Clear();
        }
    }
}

sealed class OptimizedMeteor(BossModule module) : Components.BaitAwayCast(module, (uint)AID.OptimizedMeteor, new AOEShapeCircle(10), true)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (ActiveBaitsOn(actor).Count != 0)
        {
            if ((actor.Position - Arena.Center).LengthSq() < 16 * 16)
            {
                hints.Add("Bait meteor to the edge!");
            }
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var baits = ActiveBaitsOn(actor);
        for (var i = 0; i < baits.Count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 16f), baits[i].Activation);
        }
    }
}

sealed class PacketFilter(BossModule module) : BossComponent(module)
{
    private enum Attack { None, M, F }
    private Attack _attack;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (actor != Raid.Player())
        {
            return;
        }

        if (status.ID == (uint)SID.PacketFilterF)
        {
            _attack = Attack.M;
        }
        else if (status.ID == (uint)SID.PacketFilterM)
        {
            _attack = Attack.F;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (actor == Raid.Player() && status.ID is (uint)SID.PacketFilterF or (uint)SID.PacketFilterM)
        {
            _attack = Attack.None;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_attack == Attack.M)
        {
            hints.Add("Attack Omega-M!");
        }
        else if (_attack == Attack.F)
        {
            hints.Add("Attack Omega-F!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var oid = _attack == Attack.M ? (uint)OID.Boss : _attack == Attack.F ? (uint)OID.OmegaF : 0;
        if (oid != 0 && hints.FindEnemy(O12NOmegaMF.FirstAlive(Module, oid)) is AIHints.Enemy enemy)
        {
            enemy.ShouldBeTargeted = true;
        }
    }
}

sealed class LocalResonance(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active)
        {
            hints.Add("Move bosses apart!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Active)
        {
            return;
        }

        var player = Raid.Player();
        if (player == null)
        {
            return;
        }

        var avoid = player.FindStatus((uint)SID.PacketFilterM) != null ? Alive((uint)OID.Boss) : player.FindStatus((uint)SID.PacketFilterF) != null ? Alive((uint)OID.OmegaF) : null;
        if (avoid != null)
        {
            hints.AddForbiddenZone(new SDCircle(avoid.Position, 15f), WorldState.CurrentTime);
        }
    }

    private bool Active => Alive((uint)OID.Boss)?.FindStatus((uint)SID.LocalResonance) != null || Alive((uint)OID.OmegaF)?.FindStatus((uint)SID.LocalResonance) != null;
    private Actor? Alive(uint oid) => O12NOmegaMF.FirstAlive(Module, oid);
}

sealed class O12NOmegaMFStates : StateMachineBuilder
{
    public O12NOmegaMFStates(BossModule module) : base(module)
    {
        SimplePhase(0, SinglePhase, "Boss death")
            .Raw.Update = () =>
            {
                if (!Dead(module.PrimaryActor))
                {
                    return false;
                }

                var f = module.Enemies((uint)OID.OmegaF);
                for (var i = 0; i < f.Count; ++i)
                {
                    if (!Dead(f[i]))
                    {
                        return false;
                    }
                }
                return true;
            };
    }

    private static bool Dead(Actor actor) => actor.IsDeadOrDestroyed || actor.HPMP.CurHP == 0;

    private void SinglePhase(uint id)
    {
        SimpleState(id + 0xFF0000, 10000, "Omega")
            .ActivateOnEnter<Tankbusters>()
            .ActivateOnEnter<Floodlight>()
            .ActivateOnEnter<Spotlight>()
            .ActivateOnEnter<SpotlightDuo>()
            .ActivateOnEnter<EfficientBladework>()
            .ActivateOnEnter<SpawnBladework>()
            .ActivateOnEnter<Discharger>()
            .ActivateOnEnter<OptimizedFireIII>()
            .ActivateOnEnter<OptimizedBlizzardIII>()
            .ActivateOnEnter<SuperliminalSteel>()
            .ActivateOnEnter<BeyondStrength>()
            .ActivateOnEnter<GroundZero>()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<Passage>()
            .ActivateOnEnter<PacketFilter>()
            .ActivateOnEnter<LocalResonance>()
            .ActivateOnEnter<OpticalLaser>()
            .ActivateOnEnter<OptimizedSagittariusArrow>()
            .ActivateOnEnter<OptimizedMeteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 590, NameID = 7633)]
public sealed class O12NOmegaMF(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    public static Actor? FirstAlive(BossModule module, uint oid)
    {
        var actors = module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (!actors[i].IsDead)
            {
                return actors[i];
            }
        }
        return null;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        var f = Enemies((uint)OID.OmegaF);
        for (var i = 0; i < f.Count; ++i)
        {
            var a = f[i];
            if (!a.IsDead && (a.IsTargetable || a.CastInfo != null))
            {
                Arena.Actor(a, allowDeadAndUntargetable: true);
            }
        }
    }
}

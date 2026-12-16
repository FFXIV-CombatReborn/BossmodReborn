namespace BossMod.RealmReborn.Extreme.Ex6Shiva;

public enum OID : uint
{
    Boss = 0xD01, // R=2.000
    IceBoulder = 0xD02, // R=2.160
    IceSoldier = 0xD03, // R=1.900
    IcicleHelper = 0xD04, // R=0.500
    HailstormHelper = 0xD05, // R=0.500
    FrozenEdgeHelper = 0xD06 // R=0.500
}

public enum AID : uint
{
    FrostBlade = 2451, // Boss->self, no cast, single-target
    Melt = 2452, // Boss->self, no cast, single-target
    FrostStaff = 2453, // Boss->self, no cast, single-target
    DiamondDust = 2466, // Boss->self, 9.0s cast, range 60+R circle
    DiamondDustHelper = 3094, // HailstormHelper->self, 9.0s cast, range 60+R circle
    DiamondDustFreeze = 2442, // Boss->player, no cast, range 60 circle
    HailstormVisual = 2455, // Boss->self, 3.0s cast, single-target
    DreamsOfIce = 3050, // Boss->self, no cast, single-target
    FrostBow = 3037, // Boss->self, no cast, single-target
    GlassDance = 3039, // Boss->self, no cast, range 30+R ?-degree cone
    Avalanche = 3040, // Boss->self, no cast, range 50+R width 4 rect
    Icebrand = 3041, // Boss->self, no cast, range 12+R ?-degree cone
    Hailstorm = 3042, // HailstormHelper->players, 3.0s cast, range 6 circle
    Permafrost = 3043, // Boss->location, 1.0s cast, range 20 circle
    AbsoluteZero = 3046, // Boss->self, no cast, range 60+R circle
    HeavenlyStrike = 3048, // Boss->self, no cast, range 20 circle
    GlacierBash = 3049, // Boss->self, 2.2s cast, range 8+R ?-degree cone
    IcicleImpact = 3051, // IcicleHelper->self, 5.0s cast, range 10 circle
    MeltBow = 3198, // Boss->self, no cast, single-target
    MeltStaff = 3199 // Boss->self, no cast, single-target
}

public enum SID : uint
{
    ThinIce = 604, // none->player, extra=0xC8
    DeepFreeze = 487 // Boss->player, extra=0x0
}

public enum IconID : uint
{
    Avalanche = 26 // player->self
}

sealed class IcicleImpact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IcicleImpact, 10f, 5);
sealed class Hailstorm(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Hailstorm, 6f);
sealed class GlacierBash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GlacierBash, new AOEShapeCone(10f, 60f.Degrees()));
sealed class DiamondDust(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiamondDust);
sealed class DiamondDustFreeze(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.DiamondDust, (uint)AID.DiamondDustFreeze, 4.9d);
sealed class PermafrostCast(BossModule module) : Components.CastHint(module, (uint)AID.Permafrost, "Thin ice incoming. Stop moving!");
sealed class ShivaAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.IceSoldier, (uint)OID.IceBoulder]);

sealed class Icebrand(BossModule module) : Components.CastCounter(module, (uint)AID.Icebrand)
{
    private static readonly AOEShapeCone _stack = new(14f, 60f.Degrees());
    private DateTime _activation;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.FrostBlade)
        {
            _activation = WorldState.FutureTime(5.7d);
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_activation != default)
        {
            hints.Add("Stack in front of Shiva to share Icebrand!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), _activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_activation != default)
        {
            var boss = Module.PrimaryActor;
            _stack.Outline(Arena, boss.Position, boss.Rotation, Colors.Safe);
        }
    }

    public override void Update()
    {
        if (_activation != default && _activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            _activation = default;
        }
    }
}

sealed class AbsoluteZero(BossModule module) : Components.CastCounter(module, (uint)AID.AbsoluteZero)
{
    private bool _afterDiamondDust;
    private int _staffRaidwides;
    private DateTime _activation;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch ((AID)spell.Action.ID)
        {
            case AID.DiamondDust:
                _afterDiamondDust = true;
                break;
            case AID.FrostStaff when _afterDiamondDust:
                _staffRaidwides = 0;
                _activation = WorldState.FutureTime(23.3d);
                break;
            case AID.AbsoluteZero:
                _activation = ++_staffRaidwides == 1 ? WorldState.FutureTime(11.6d) : default;
                break;
            case AID.Melt:
            case AID.MeltStaff:
            case AID.MeltBow:
            case AID.FrostBlade:
            case AID.FrostBow:
                _activation = default;
                break;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), _activation);
        }
    }

    public override void Update()
    {
        if (_activation != default && _activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            _activation = default;
        }
    }
}

sealed class HeavenlyStrike(BossModule module) : Components.GenericKnockback(module, (uint)AID.HeavenlyStrike)
{
    private readonly Knockback[] _knockback = new Knockback[1];
    private DateTime _activation;
    private bool _firstIcebrand = true;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        _knockback[0] = new(Module.PrimaryActor.Position, 10f, _activation);
        return _knockback;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch ((AID)spell.Action.ID)
        {
            case AID.Icebrand when _firstIcebrand:
                _firstIcebrand = false;
                _activation = WorldState.FutureTime(5.8d);
                break;
            case AID.GlacierBash:
                _activation = WorldState.FutureTime(9.7d);
                break;
            case AID.Melt:
            case AID.FrostBow:
            case AID.FrostStaff:
            case AID.HeavenlyStrike:
                _activation = default;
                break;
        }
    }

    public override void Update()
    {
        if (_activation != default && _activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            _activation = default;
        }
    }
}

sealed class GlassDance(BossModule module) : Components.GenericAOEs(module, (uint)AID.GlassDance, "Get behind Shiva!")
{
    private static readonly AOEShapeCone _shape = new(32f, 135f.Degrees());
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        var boss = Module.PrimaryActor;
        _aoe[0] = new(_shape, boss.Position, boss.Rotation, _activation);
        return _aoe;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.FrostBow)
        {
            _activation = WorldState.FutureTime(5.1d);
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
        }
    }

    public override void Update()
    {
        if (_activation != default && _activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            _activation = default;
        }
    }
}

sealed class Avalanche(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(52f, 2f), (uint)IconID.Avalanche, (uint)AID.Avalanche, 3.7d);

sealed class AvalancheKnockback(BossModule module) : Components.GenericKnockback(module, (uint)AID.Avalanche)
{
    private static readonly AOEShapeRect _line = new(52f, 2f);
    private readonly Avalanche _bait = module.FindComponent<Avalanche>()!;
    private readonly Knockback[] _knockback = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_bait.CurrentBaits.Count == 0)
        {
            return [];
        }

        var bait = _bait.CurrentBaits[0];
        _knockback[0] = new(bait.Source.Position, 25f, bait.Activation, _line, bait.Rotation, Kind.DirForward);
        return _knockback;
    }
}

sealed class Permafrost(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ThinIce)
        {
            var state = new PlayerState(Requirement.Stay2, WorldState.CurrentTime);
            SetState(Raid.FindSlot(actor.InstanceID), in state);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ThinIce)
        {
            ClearState(Raid.FindSlot(actor.InstanceID));
        }
    }
}

sealed class FrozenEdge(BossModule module) : Components.CastCounter(module, (uint)AID.DiamondDust)
{
    private static readonly ArenaBoundsCircle _frozenEdge = new(19f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            Arena.Bounds = _frozenEdge;
        }
    }
}

sealed class Ex6ShivaStates : StateMachineBuilder
{
    public Ex6ShivaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<IcicleImpact>()
            .ActivateOnEnter<Hailstorm>()
            .ActivateOnEnter<Icebrand>()
            .ActivateOnEnter<GlacierBash>()
            .ActivateOnEnter<HeavenlyStrike>()
            .ActivateOnEnter<DiamondDust>()
            .ActivateOnEnter<DiamondDustFreeze>()
            .ActivateOnEnter<FrozenEdge>()
            .ActivateOnEnter<AbsoluteZero>()
            .ActivateOnEnter<GlassDance>()
            .ActivateOnEnter<Avalanche>()
            .ActivateOnEnter<AvalancheKnockback>()
            .ActivateOnEnter<PermafrostCast>()
            .ActivateOnEnter<Permafrost>()
            .ActivateOnEnter<ShivaAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 80, NameID = 2994, PlanLevel = 50)]
public sealed class Ex6Shiva(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _adds = [(uint)OID.IceSoldier, (uint)OID.IceBoulder];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _adds);
    }
}

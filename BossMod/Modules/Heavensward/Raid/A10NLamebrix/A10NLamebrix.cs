namespace BossMod.Heavensward.Raid.A10NLamebrix;

public enum OID : uint
{
    Boss = 0x1802, // R1.750, x1
    Helper = 0x1807, // R0.500, x19 (spawn during fight), mixed types
    Actor1ea1a1 = 0x1EA1A1, // R0.500-2.000, x12, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Ingress = 0x1EA1AF, // R0.500, x1, EventObj type
    ExhaustVent = 0x1EA1AE, // R2.000, x1, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x1, EventObj type
    Exit = 0x1E9CDB, // R0.500, x1, EventObj type
    BlizzardArrow = 0x1804, // R3.800, x2
    Gobpress = 0x1803, // R9.000, x0 (spawn during fight)
    Actor1ea209 = 0x1EA209 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    GoblinRush = 6679, // Boss->players, no cast, single-target
    GobswayRumblerocks = 6864, // Boss->self, no cast, range 50 circle
    IlluminatiHandCannon = 6866, // Boss->self, 3.0s cast, range 50+R width 6 rect
    TrapFrostbite = 6833, // Boss->location, 2.8s cast, ???
    Jump = 6818, // Boss->location, no cast, ???
    Frostbite = 6855, // BlizzardArrow->self, no cast, range 50+R width 4 rect
    TrapImpact = 6832, // Boss->location, 2.8s cast, ???
    Impact = 6854, // Helper->location, no cast, range 4 circle
    CriticalWrathVisual = 6812, // Boss->self, no cast, single-target
    CriticalWrath = 6861, // Helper->players, no cast, range 4 circle
    SteamRollerVisual = 6857, // Gobpress->self, 14.0s cast, single-target
    SteamRollerCrush = 6836, // Helper->self, 14.7s cast, range 15+R width 20 rect
    SteamRollerPush = 6858, // Helper->self, no cast, range 23+R width 20 rect
    GobrushRushgob = 6863, // Boss->players, 5.0s cast, single-target
    Weaponskill1 = 6841, // Helper->self, no cast, single-target
    SingleCharge = 6807, // Boss->self, 4.3s cast, single-target
    GobspinWhooshdrops = 6860, // Boss->self, no cast, range 8 circle
    Weaponskill2 = 6840, // Helper->self, no cast, single-target
    GobswipeConklops = 6859, // Boss->self, no cast, range 50 circle
    Laceration = 6856, // Helper->self, no cast, range 10+R width 4 rect
    GobslashSlicetops = 6865, // Boss->self, no cast, range 50+R width 4 rect
    GobslashSlicetopsHit = 7629, // Helper->player, no cast, single-target
}

public enum SID : uint
{
    Frostbite = 268, // BlizzardArrow->player, extra=0x0
    VulnerabilityUp = 202, // Helper/Boss->player, extra=0x1/0x2/0x3
    Stun = 149, // none->player, extra=0x0
    Paralysis = 216, // none->player, extra=0x0
    Electrocution = 288, // none->player, extra=0x0
}

public enum IconID : uint
{
    CriticalWrath = 25, // player->self
    Prey = 23, // player->self
}
public enum TetherID : uint
{
    GobslashSlicetops = 57, // Boss->player
}

sealed class IlluminatiHandCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IlluminatiHandCannon, new AOEShapeRect(51.8f, 3f));
sealed class SteamRoller(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SteamRollerCrush, new AOEShapeRect(15.5f, 10f));
sealed class GobrushRushgob(BossModule module) : Components.SingleTargetCast(module, (uint)AID.GobrushRushgob);
sealed class CriticalWrath(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.CriticalWrath, (uint)AID.CriticalWrath, 4f, 5d);
sealed class Gobpress(BossModule module) : Components.Adds(module, (uint)OID.Gobpress, 1);

sealed class GobslashSlicetops(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(51.8f, 2f), (uint)TetherID.GobslashSlicetops, activationDelay: 6.4d)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (CurrentBaits.Count != 0 && actor.Role == Role.Tank && CurrentBaits.Ref(0).Target != actor)
        {
            hints.Add("Intercept the dash!", false);
        }
    }
}

sealed class SingleCharge(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _out = new(8f);
    private static readonly AOEShapeDonut _in = new(5f, 50f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnActorNpcYell(Actor actor, ushort id)
    {
        AOEShape? shape = id switch
        {
            4224 => _out,
            4225 => _in,
            _ => null
        };
        if (shape != null)
        {
            _aoe = [new(shape, actor.Position, default, WorldState.FutureTime(5.2d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.GobswipeConklops or (uint)AID.GobspinWhooshdrops)
        {
            _aoe = [];
        }
    }
}

sealed class Traps(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _arrow = new(53.8f, 2f);
    private static readonly AOEShapeCircle _impact = new(4f);
    private readonly List<AOEInstance> _arrows = [];
    private readonly List<AOEInstance> _impacts = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        _aoes.AddRange(_arrows);
        _aoes.AddRange(_impacts);
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.TrapFrostbite:
                _arrows.Clear();
                _arrows.Add(new(_arrow, new(6f, 25f), 180f.Degrees(), WorldState.FutureTime(5d)));
                _arrows.Add(new(_arrow, new(-6f, -25f), default, WorldState.FutureTime(5d)));
                break;
            case (uint)AID.TrapImpact:
                _impacts.Clear();
                for (var i = -1; i <= 1; ++i)
                {
                    _impacts.Add(new(_impact, new(0f, 12f * i), default, WorldState.FutureTime(5d)));
                }

                break;
            case (uint)AID.Frostbite:
                _arrows.Clear();
                break;
            case (uint)AID.Impact:
                _impacts.Clear();
                break;
        }
    }
}

sealed class Laceration(BossModule module) : Components.GenericAOEs(module, (uint)AID.Laceration)
{
    private static readonly AOEShapeRect _shape = new(10.5f, 2f);
    private readonly List<AOEInstance> _aoes = [];
    private int _waves;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.Laceration)
        {
            return;
        }

        if (NumCasts++ % 6 == 0)
        {
            _aoes.Clear();
            ++_waves;
        }
        if (_waves % 3 != 0)
        {
            _aoes.Add(new(_shape, caster.Position, caster.Rotation, WorldState.FutureTime(3d)));
        }
    }
}

sealed class A10NLamebrixStates : StateMachineBuilder
{
    public A10NLamebrixStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<IlluminatiHandCannon>()
            .ActivateOnEnter<SteamRoller>()
            .ActivateOnEnter<GobrushRushgob>()
            .ActivateOnEnter<CriticalWrath>()
            .ActivateOnEnter<Gobpress>()
            .ActivateOnEnter<GobslashSlicetops>()
            .ActivateOnEnter<SingleCharge>()
            .ActivateOnEnter<Traps>()
            .ActivateOnEnter<Laceration>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 187, NameID = 5180, SortOrder = 10)]
public sealed class A10NLamebrix(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsRect(9.5f, 19.5f));

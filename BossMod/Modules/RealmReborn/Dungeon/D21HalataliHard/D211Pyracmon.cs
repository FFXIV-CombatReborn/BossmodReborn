namespace BossMod.RealmReborn.Dungeon.D21HalataliHard.D211Pyracmon;

public enum OID : uint
{
    Boss = 0xAC5, // R=4.000
    MammetAdmirer = 0xAC8, // R=0.150
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    Microwall = 2074, // MammetAdmirer->self, 6.5s cast, range 6 circle
    ThousandTonzeSwing = 2075, // Boss->self, 16.0s cast, range 20+R circle
    PredatorialInstinct = 2076, // Boss->self, no cast, range 50+R circle
    PiercingGlower = 2077, // Boss->self, 2.3s cast, range 17+R width 7 rect
    HundredTonzeSwipe = 2079, // Boss->self, 2.5s cast, range 6+R ?-degree cone
    HundredTonzeSwing = 2080, // Boss->self, 4.0s cast, range 8+R circle
    EyeOfTheBeholder = 2081, // Boss->self, 1.0s cast, range 15+R ?-degree cone
    IronBall = 2141 // Helper->self, 0.7s cast, range 2+R circle
}

public enum SID : uint
{
    Manawall = 169 // An aetherial barrier is preventing damage.
}

public enum TetherID : uint
{
    Tether1 = 1, // Helper->MammetAdmirer
}

sealed class PredatorialInstinct(BossModule module) : Components.RaidwideCast(module, (uint)AID.PredatorialInstinct);
sealed class PiercingGlower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PiercingGlower, new AOEShapeRect(21f, 3.5f));
sealed class HundredTonzeSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HundredTonzeSwipe, new AOEShapeCone(10f, 60f.Degrees()));
sealed class HundredTonzeSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HundredTonzeSwing, 12f);
sealed class EyeOfTheBeholder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EyeOfTheBeholder, new AOEShapeDonutSector(8f, 19f, 135f.Degrees()));
sealed class IronBall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronBall, 2f);

sealed class ThousandTonzeSwing(BossModule module) : Components.GenericAOEs(module, (uint)AID.ThousandTonzeSwing)
{
    private static readonly AOEShapeCircle _shape = new(24f);
    private Actor? _caster;
    private Actor? _mammetCasting;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_caster == null || _mammetCasting != null || actor.FindStatus((uint)SID.Manawall) != null)
        {
            return [];
        }

        return new AOEInstance[] { new(_shape, _caster.Position, default, Module.CastFinishAt(_caster.CastInfo!)) };
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ThousandTonzeSwing)
        {
            _caster = caster;
        }
        else if (spell.Action.ID == (uint)AID.Microwall)
        {
            _mammetCasting = caster;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ThousandTonzeSwing)
        {
            _caster = null;
        }
        else if (spell.Action.ID == (uint)AID.Microwall && _mammetCasting == caster)
        {
            _mammetCasting = null;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_caster == null || actor.FindStatus((uint)SID.Manawall) != null)
        {
            return;
        }

        if (_mammetCasting != null)
        {
            hints.Add("Stand in Mammet Admirer bubble!", !actor.Position.InCircle(_mammetCasting.Position, 6f));
        }
        else
        {
            hints.Add("Pull lever for Mammet Admirer!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_caster != null && _mammetCasting != null && actor.FindStatus((uint)SID.Manawall) == null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(_mammetCasting.Position, 5.5f), Module.CastFinishAt(_caster.CastInfo!));
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        base.DrawArenaBackground(pcSlot, pc);
        if (_caster != null && _mammetCasting != null)
        {
            Arena.ZoneCircle(_mammetCasting.Position, 6f, Colors.SafeFromAOE);
        }
    }
}

sealed class D211PyracmonStates : StateMachineBuilder
{
    public D211PyracmonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThousandTonzeSwing>()
            .ActivateOnEnter<PredatorialInstinct>()
            .ActivateOnEnter<PiercingGlower>()
            .ActivateOnEnter<HundredTonzeSwipe>()
            .ActivateOnEnter<HundredTonzeSwing>()
            .ActivateOnEnter<EyeOfTheBeholder>()
            .ActivateOnEnter<IronBall>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 21, NameID = 2597)]
public sealed class D211Pyracmon(WorldState ws, Actor primary) : BossModule(ws, primary, new(-68f, -103f), new ArenaBoundsCircle(21f));

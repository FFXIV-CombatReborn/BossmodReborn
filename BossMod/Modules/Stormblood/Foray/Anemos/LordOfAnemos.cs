namespace BossMod.Stormblood.Foray.Anemos.LordOfAnemos;

public enum OID : uint
{
    Boss = 0x2127
}

public enum AID : uint
{
    AutoAttack = 872,

    CrossAttack = 10972,
    CrossAttackRepeat = 10973,
    Inhale = 10974,
    Flood = 10975,
    WaterIII = 10976,
    Benight = 10977
}

sealed class CrossAttack(BossModule module) : Components.SingleTargetCast(module, (uint)AID.CrossAttack);
sealed class Inhale(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Inhale, 30f, shape: new AOEShapeCircle(30f), kind: Kind.TowardsOrigin);
sealed class WaterIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WaterIII, 8f);

sealed class Flood(BossModule module) : Components.GenericAOEs(module, (uint)AID.Flood)
{
    private AOEInstance[] _aoe = [];
    private static readonly AOEShapeCircle circle = new(8f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Inhale)
        {
            _aoe = [new(circle, caster.Position.Quantized(), default, Module.CastFinishAt(spell, 3.1d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Flood)
        {
            _aoe = [];
        }
    }
}

sealed class LordOfAnemosStates : StateMachineBuilder
{
    public LordOfAnemosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrossAttack>()
            .ActivateOnEnter<Inhale>()
            .ActivateOnEnter<Flood>()
            .ActivateOnEnter<WaterIII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1348, SortOrder = 2)]
public sealed class LordOfAnemos(WorldState ws, Actor primary) : AnemosNM(ws, primary);

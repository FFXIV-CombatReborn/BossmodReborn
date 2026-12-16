namespace BossMod.RealmReborn.Quest.Job.LeiasLegacy;

public enum OID : uint
{
    Boss = 0x98, // R0.550, x1
    HedgeKnight = 0x99, // R0.450, x2
    HedgeKnightHealer = 0x9A, // R0.450, x1
    KupluKopo = 0x3A4 // R0.300, x1, ally
}

public enum AID : uint
{
    AutoAttack1 = 871, // Boss->player, no cast, single-target
    AutoAttack2 = 873, // HedgeKnight->player, no cast, single-target
    TrueThrust = 75, // Boss->player, no cast, single-target
    Cure = 120 // HedgeKnightHealer->self, 1.5s cast, single-target
}

sealed class Cure(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Cure)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.HedgeKnightHealer)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

sealed class HedgeKnightHealer(BossModule module) : Components.Adds(module, (uint)OID.HedgeKnightHealer, 2);
sealed class HedgeKnights(BossModule module) : Components.Adds(module, (uint)OID.HedgeKnight, 1);

sealed class KupluKopo(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _kuplu = module.Enemies((uint)OID.KupluKopo);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_kuplu.Count != 0)
        {
            Arena.Actor(_kuplu[0], Colors.Vulnerable);
        }
    }
}

sealed class LeiasLegacyStates : StateMachineBuilder
{
    public LeiasLegacyStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Cure>()
            .ActivateOnEnter<HedgeKnightHealer>()
            .ActivateOnEnter<HedgeKnights>()
            .ActivateOnEnter<KupluKopo>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 65697, NameID = 185)]
public sealed class LeiasLegacy(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

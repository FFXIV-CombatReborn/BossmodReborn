namespace BossMod.Stormblood.Foray.Anemos.Jahannam;

public enum OID : uint
{
    Boss = 0x217D
}

public enum AID : uint
{
    AutoAttack = 10964,

    AncientAeroIII = 10967,
    Tornado = 10968
}

sealed class AncientAeroIII(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientAeroIII);
sealed class AncientAeroIIIKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AncientAeroIII, 10f, shape: new AOEShapeCircle(32.4f));
sealed class Tornado(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Tornado, "Single target damage");

sealed class JahannamStates : StateMachineBuilder
{
    public JahannamStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AncientAeroIII>()
            .ActivateOnEnter<AncientAeroIIIKB>()
            .ActivateOnEnter<Tornado>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1345, SortOrder = 7)]
public sealed class Jahannam(WorldState ws, Actor primary) : AnemosNM(ws, primary);

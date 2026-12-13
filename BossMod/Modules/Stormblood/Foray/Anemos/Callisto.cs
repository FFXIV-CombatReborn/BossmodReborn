namespace BossMod.Stormblood.Foray.Anemos.Callisto;

public enum OID : uint
{
    Boss = 0x2180,
    PoisonSpore = 0x217C
}

public enum AID : uint
{
    AutoAttack = 10870, // attack, single-target

    Champ = 10869, // single-target cast
    ChampRepeat = 10872 // Champ, single-target
}

sealed class Champ(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Champ);

sealed class CallistoStates : StateMachineBuilder
{
    public CallistoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Champ>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1344, SortOrder = 5)]
public sealed class Callisto(WorldState ws, Actor primary) : AnemosNM(ws, primary);

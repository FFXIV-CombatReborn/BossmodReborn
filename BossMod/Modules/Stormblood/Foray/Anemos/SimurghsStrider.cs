namespace BossMod.Stormblood.Foray.Anemos.SimurghsStrider;

public enum OID : uint
{
    Boss = 0x2123
}

public enum AID : uint
{
    AutoAttack = 10843, // attack, single-target

    DreadDive = 10750, // Dread Dive, single-target
    GigaScream = 10751 // 8y circle
}

sealed class GigaScream(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GigaScream, 8f);

sealed class SimurghsStriderStates : StateMachineBuilder
{
    public SimurghsStriderStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GigaScream>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1342, SortOrder = 15)]
public sealed class SimurghsStrider(WorldState ws, Actor primary) : AnemosNM(ws, primary);

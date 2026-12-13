namespace BossMod.Stormblood.Foray.Anemos.Bombadeel;

public enum OID : uint
{
    Boss = 0x2022
}

public enum AID : uint
{
    AutoAttack = 10855, // attack, single-target

    GrandToss = 10856, // Grand Toss, 15y cone
    GrandSpike = 10857, // Grand Spike, single-target
    Pandemic = 10860 // 6y circle
}

sealed class Pandemic(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pandemic, 6f);

sealed class BombadeelStates : StateMachineBuilder
{
    public BombadeelStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Pandemic>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1336, SortOrder = 10)]
public sealed class Bombadeel(WorldState ws, Actor primary) : AnemosNM(ws, primary);

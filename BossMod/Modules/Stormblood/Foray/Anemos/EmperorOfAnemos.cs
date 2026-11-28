namespace BossMod.Stormblood.Foray.Anemos.EmperorOfAnemos;

public enum OID : uint
{
    Boss = 0x2126
}

public enum AID : uint
{
    AutoAttack = 10875,

    CursedSphere = 10774,
    Venom = 10841,
    Incubus = 10842
}

sealed class Venom(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Venom, new AOEShapeCone(11.8f, 60f.Degrees()));
sealed class Incubus(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Incubus, 6f);

sealed class EmperorOfAnemosStates : StateMachineBuilder
{
    public EmperorOfAnemosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Venom>()
            .ActivateOnEnter<Incubus>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1328, SortOrder = 4)]
public sealed class EmperorOfAnemos(WorldState ws, Actor primary) : AnemosNM(ws, primary);

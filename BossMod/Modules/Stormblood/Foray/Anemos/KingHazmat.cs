namespace BossMod.Stormblood.Foray.Anemos.KingHazmat;

public enum OID : uint
{
    Boss = 0x2177,
    Hazmat = 0x2178,
    Dud = 0x2179
}

public enum AID : uint
{
    AutoAttackBoss = 10838, // attack, single-target
    AutoAttackAdd = 10839, // attack, single-target

    BombshellDrop = 10745, // Bombshell Drop, 3.0s base cast, single-target
    SelfDestruct = 10747 // 8y circle
}

sealed class SelfDestruct(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDestruct, 8f);
sealed class Adds(BossModule module) : Components.Adds(module, (uint)OID.Hazmat, 2);

sealed class KingHazmatStates : StateMachineBuilder
{
    public KingHazmatStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SelfDestruct>()
            .ActivateOnEnter<Adds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1341, SortOrder = 16)]
public sealed class KingHazmat(WorldState ws, Actor primary) : AnemosNM(ws, primary);

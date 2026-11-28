namespace BossMod.Stormblood.Foray.Anemos.Caym;

public enum OID : uint
{
    Boss = 0x2021
}

public enum AID : uint
{
    AutoAttack = 10849,

    Prey = 10851,
    DoubleHexEye = 10852,
    KnowingGleam = 10853,
    SanguineSlash = 10854
}

sealed class DoubleHexEye(BossModule module) : Components.CastGaze(module, (uint)AID.DoubleHexEye, range: 40f);

sealed class CaymStates : StateMachineBuilder
{
    public CaymStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DoubleHexEye>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1335, SortOrder = 9)]
public sealed class Caym(WorldState ws, Actor primary) : AnemosNM(ws, primary);

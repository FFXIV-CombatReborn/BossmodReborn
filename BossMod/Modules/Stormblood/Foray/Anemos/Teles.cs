namespace BossMod.Stormblood.Foray.Anemos.Teles;

public enum OID : uint
{
    Boss = 0x2164
}

public enum AID : uint
{
    AutoAttack = 10737,

    HystericVoice = 10738,
    EightfoldSuffering = 10739,
    FourfoldSuffering = 10740,
    Tornado = 10741
}

sealed class HystericVoice(BossModule module) : Components.RaidwideCast(module, (uint)AID.HystericVoice);
sealed class FourfoldSuffering(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FourfoldSuffering, new AOEShapeDonut(5f, 50f));
sealed class Tornado(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Tornado, 6f);

sealed class TelesStates : StateMachineBuilder
{
    public TelesStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HystericVoice>()
            .ActivateOnEnter<FourfoldSuffering>()
            .ActivateOnEnter<Tornado>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1333, SortOrder = 3)]
public sealed class Teles(WorldState ws, Actor primary) : AnemosNM(ws, primary);

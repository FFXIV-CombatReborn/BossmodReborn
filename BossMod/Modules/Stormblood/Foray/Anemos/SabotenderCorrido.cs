namespace BossMod.Stormblood.Foray.Anemos.SabotenderCorrido;

public enum OID : uint
{
    Boss = 0x2163
}

public enum AID : uint
{
    AutoAttack = 10736,

    CactusCrush = 10732,
    ThirtyThousandNeedles = 10876,
    CountlessNeedles = 10730
}

sealed class ThirtyThousandNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThirtyThousandNeedles, 9f);
sealed class CountlessNeedles(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CountlessNeedles);

sealed class SabotenderCorridoStates : StateMachineBuilder
{
    public SabotenderCorridoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThirtyThousandNeedles>()
            .ActivateOnEnter<CountlessNeedles>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1332, SortOrder = 1)]
public sealed class SabotenderCorrido(WorldState ws, Actor primary) : AnemosNM(ws, primary);

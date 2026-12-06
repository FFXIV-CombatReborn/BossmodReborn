namespace BossMod.Stormblood.Foray.Anemos.Amemet;

public enum OID : uint
{
    Boss = 0x2165
}

public enum AID : uint
{
    AutoAttack = 10844,

    Expulse = 10845,
    RazorScales = 10846,
    Overbite = 10847,
    PrimordialRoar = 10848
}

sealed class RazorScales(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RazorScales, new AOEShapeCone(44.9f, 30f.Degrees()));
sealed class PrimordialRoar(BossModule module) : Components.RaidwideCast(module, (uint)AID.PrimordialRoar);

sealed class AmemetStates : StateMachineBuilder
{
    public AmemetStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RazorScales>()
            .ActivateOnEnter<PrimordialRoar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1334, SortOrder = 8)]
public sealed class Amemet(WorldState ws, Actor primary) : AnemosNM(ws, primary);

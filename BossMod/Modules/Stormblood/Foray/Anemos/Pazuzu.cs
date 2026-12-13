namespace BossMod.Stormblood.Foray.Anemos.Pazuzu;

public enum OID : uint
{
    Boss = 0x205F,
    SouthwesternWind1 = 0x2061,
    SouthwesternWind2 = 0x20CA,
    PriestOfStorms = 0x216F,
    DroughtDweller = 0x2170
}

public enum AID : uint
{
    AutoAttackBoss = 10734, // attack, single-target
    AutoAttackPriestOfStorms = 10614, // attack, single-target
    AutoAttackDroughtDweller = 10733, // attack, single-target

    PlagueOfLocusts = 10390, // 6–40y donut
    CloudOfLocusts = 10391, // 12y circle
    DreadWind = 10393, // raidwide cast
    Teleport = 10395,
    DarkAeroVisual = 10396, // Dark Aero, 3.0s base cast, single-target
    TartareanStorm = 10397, // Tartarean Storm, 3.0s base cast, single-target
    DarkAero = 10398, // 41y line, 6y wide
    Camisado = 10399, // single-target cast
    BoonVoid = 10400, // 12.75y 120° cone

    FluidSwing = 10726, // 11y 90° cone
    DarkFireIII = 10727, // 5y circle
    StraightPunch = 10728, // Straight Punch, single-target
    PlainPound = 10729 // 8.08y circle
}

sealed class PlagueOfLocusts(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PlagueOfLocusts, new AOEShapeDonut(6f, 40f));
sealed class CloudOfLocusts(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CloudOfLocusts, 12f);
sealed class DreadWind(BossModule module) : Components.RaidwideCast(module, (uint)AID.DreadWind);
sealed class DarkAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkAero, new AOEShapeRect(41f, 3f));
sealed class Camisado(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Camisado);
sealed class BoonVoid(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BoonVoid, new AOEShapeCone(12.75f, 60f.Degrees()));
sealed class FluidSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FluidSwing, new AOEShapeCone(11f, 45f.Degrees()));
sealed class DarkFireIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkFireIII, 5f);
sealed class PlainPound(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PlainPound, 8.08f);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.PriestOfStorms, (uint)OID.DroughtDweller], 2);

sealed class PazuzuStates : StateMachineBuilder
{
    public PazuzuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<PlagueOfLocusts>()
            .ActivateOnEnter<CloudOfLocusts>()
            .ActivateOnEnter<DreadWind>()
            .ActivateOnEnter<DarkAero>()
            .ActivateOnEnter<Camisado>()
            .ActivateOnEnter<BoonVoid>()
            .ActivateOnEnter<FluidSwing>()
            .ActivateOnEnter<DarkFireIII>()
            .ActivateOnEnter<PlainPound>()
            .ActivateOnEnter<Adds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1329, SortOrder = 20)]
public sealed class Pazuzu(WorldState ws, Actor primary) : AnemosNM(ws, primary);

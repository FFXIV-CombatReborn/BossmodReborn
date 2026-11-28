namespace BossMod.Stormblood.Foray.Anemos.Fafnir;

public enum OID : uint
{
    Boss = 0x2125,
    FossilDragon = 0x2128,
    Helper = 0x219D
}

public enum AID : uint
{
    AutoAttackBoss = 10835,
    AutoAttackFossilDragon = 10791,

    DragonBreath = 10677,
    SpikeFlail = 10678,
    AbsoluteTerror = 10679,
    HeavensfallVisual = 10680,
    Heavensfall = 10681,

    ChaosBreath = 10884,
    DarkThorn = 10885
}

sealed class DragonBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DragonBreath, new AOEShapeCone(31.84f, 45f.Degrees()));
sealed class AbsoluteTerror(BossModule module) : Components.RaidwideCast(module, (uint)AID.AbsoluteTerror);
sealed class Heavensfall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heavensfall, 5f);
sealed class DarkThorn(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.DarkThorn, 6f);

sealed class FafnirStates : StateMachineBuilder
{
    public FafnirStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DragonBreath>()
            .ActivateOnEnter<AbsoluteTerror>()
            .ActivateOnEnter<Heavensfall>()
            .ActivateOnEnter<DarkThorn>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1331, SortOrder = 17)]
public sealed class Fafnir(WorldState ws, Actor primary) : AnemosNM(ws, primary);

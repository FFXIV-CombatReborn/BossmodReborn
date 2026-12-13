namespace BossMod.RealmReborn.Dungeon.D18CopperbellMinesHard.D181HecatoncheirMastermind;

public enum OID : uint
{
    Boss = 0x947, // R1.900, x1
    Flambeau = 0x94B, // R0.600, x0 (spawn during fight)
    Rockvaulter = 0x94C // R1.710, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack1 = 870, // Rockvaulter->player, no cast, single-target
    AutoAttack2 = 872, // MiningDross/Flambeau->player, no cast, single-target
    Blizzard = 967, // Boss->player, 1.0s cast, single-target
    GrandSlam = 989, // Boss->self, no cast, range 6+R ?-degree cone
    SmiteOfRage = 421, // Boss->self, no cast, single-target
    DarkFireIII = 1679, // Boss->location, 3.5s cast, range 5 circle
    SelfDestruct = 1680, // Flambeau->self, 10.0s cast, range 20 circle
    Overpower = 720 // Rockvaulter->self, 2.5s cast, range 6+R 90-degree cone
}

sealed class GrandSlam(BossModule module) : Components.Cleave(module, (uint)AID.GrandSlam, new AOEShapeCone(7.9f, 30f.Degrees()));
sealed class DarkFireIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkFireIII, 5f);
sealed class SelfDestruct(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDestruct, 20f);
sealed class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(7.71f, 45f.Degrees()));

sealed class D181HecatoncheirMastermindStates : StateMachineBuilder
{
    public D181HecatoncheirMastermindStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GrandSlam>()
            .ActivateOnEnter<DarkFireIII>()
            .ActivateOnEnter<SelfDestruct>()
            .ActivateOnEnter<Overpower>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 18, NameID = 2282)]
public sealed class D181HecatoncheirMastermind(WorldState ws, Actor primary) : BossModule(ws, primary, _arena.Center, _arena)
{
    private static readonly ArenaBoundsCustom _arena = new([new PolygonCustom([new(66.0f, -94.0f), new(69.0f, -92.5f), new(77.0f, -93.5f), new(77.0f, -84.5f), new(80.0f, -80.0f), new(82.5f, -79.0f), new(95.0f, -79.0f), new(95.0f, -72.0f), new(93.5f, -67.0f), new(90.0f, -64.0f), new(82.0f, -62.0f), new(79.0f, -58.5f), new(79.0f, -55.0f), new(77.5f, -51.0f), new(74.5f, -48.0f), new(70.0f, -47.0f), new(66.0f, -47.0f), new(66.0f, -49.5f), new(72.5f, -50.0f), new(76.0f, -53.5f), new(75.5f, -59.0f), new(78.0f, -62.0f), new(80.0f, -64.0f), new(83.5f, -65.5f), new(87.0f, -65.5f), new(89.0f, -66.5f), new(92.0f, -69.5f), new(92.5f, -76.0f), new(91.5f, -77.0f), new(81.5f, -77.0f), new(78.0f, -78.5f), new(75.0f, -82.5f), new(74.5f, -89.0f), new(73.5f, -90.0f), new(69.0f, -90.0f), new(66.0f, -88.0f)])], AdjustForHitboxOutwards: true);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Flambeau));
        Arena.Actors(Enemies((uint)OID.Rockvaulter));
    }
}

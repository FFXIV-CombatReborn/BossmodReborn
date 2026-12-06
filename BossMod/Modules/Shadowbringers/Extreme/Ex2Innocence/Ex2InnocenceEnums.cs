namespace BossMod.Shadowbringers.Extreme.Ex2Innocence;

public enum OID : uint
{
    Boss = 0x2903, // R4.400, x1
    Helper = 0x233C, // R0.500, x25
    NailOfCondemnation = 0x2905, // R0.500, x0 (spawn during fight)
    SwordOfCondemnation = 0x2906, // R0.000, x10
    SwordOfCondemnationAdd = 0x2907, // R0.000, x0 (spawn during fight)
    ForgivenShame = 0x2908, // R1.000, x0 (spawn during fight)
    ForgivenVenery = 0x2909 // R1.000, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 16074, // Boss->player, no cast, single-target
    AutoAttackAdd = 870, // ForgivenShame/ForgivenVenery->player, no cast, single-target
    BossJump = 16034, // Boss->location, no cast, single-target
    NailSpawn = 16041, // NailOfCondemnation->self, no cast, single-target
    AddPhaseStart = 17072, // Boss->self, no cast, single-target
    SwordSummon = 17073, // SwordOfCondemnationAdd->self, no cast, single-target
    GuidingLight = 16198, // Helper->ForgivenShame/ForgivenVenery, no cast, single-target

    RighteousBolt = 16077, // Boss->player, 4.7s cast, single-target
    WingedReprobationDuel = 16573, // Boss->self, 2.7s cast, single-target
    DuelDescent = 16082, // Helper->location, no cast, range 2 circle
    DuelDescentPath = 16136, // Helper->location, 7.7s cast, single-target
    DreamOfTheRood1 = 16083, // Helper->self, 3.0s cast, range ?-20 donut
    DreamOfTheRood2 = 16084, // Helper->self, 3.0s cast, range ?-20 donut
    DreamOfTheRood3 = 16085, // Helper->self, 2.7s cast, range ?-20 donut
    DreamOfTheRood4 = 16086, // Helper->self, 2.7s cast, range ?-20 donut
    DreamOfTheRoodRepeat1 = 16125, // Helper->self, no cast, range ?-20 donut
    DreamOfTheRoodRepeat2 = 16126, // Helper->self, no cast, range ?-20 donut
    SoulAndBody1 = 16087, // Helper->self, 2.7s cast, range ?-20 donut
    SoulAndBody2 = 16088, // Helper->self, 2.7s cast, range ?-20 donut
    SoulAndBody3 = 16089, // Helper->self, 3.0s cast, range ?-20 donut
    SoulAndBody4 = 16090, // Helper->self, 3.0s cast, range ?-20 donut
    SoulAndBodyRepeat1 = 16127, // Helper->self, no cast, range ?-20 donut
    SoulAndBodyRepeat2 = 16128, // Helper->self, no cast, range ?-20 donut
    HolyTrinity = 16091, // Helper->self, 2.7s cast, range 40 width 4 rect
    RightfulReprobation = 16092, // Boss->self, 2.7s cast, single-target
    RightfulReprobationAlt = 16093, // Boss->self, 2.7s cast, single-target
    SwordThrow = 16094, // SwordOfCondemnation->location, 2.7s cast, single-target
    SwordReturn = 16095, // SwordOfCondemnation->location, 0.7s cast, single-target
    Reprobation = 16096, // Helper->self, 2.7s cast, range 21 width 4 rect
    ReprobationReturn = 16076, // Helper->self, 0.7s cast, range 42 width 4 rect
    GodRayVisual = 16100, // Boss->self, 4.5s cast, single-target
    GodRayCone = 16102, // Helper->self, 4.5s cast, range 5 100-degree cone
    GodRayMedium = 16103, // Helper->self, 3.5s cast, range 5-10 donut sector
    GodRayOuter = 16104, // Helper->self, 3.5s cast, range 10-20 donut sector
    FlamingSword = 16105, // Helper->self, no cast, range 40 circle
    FlamingSwordVisual = 16066, // SwordOfCondemnationAdd->self, no cast, range 40 circle
    FlamingSwordEnrage = 18185, // Helper->self, no cast, range 40 circle
    Shadowreaver = 16106, // Boss->self, 4.7s cast, range 40 circle
    DropOfLightVisual = 16107, // Boss->self, no cast, single-target
    DropOfLight = 16108, // Helper->player, no cast, range 10 circle
    LightPillar = 16109, // Boss->self, no cast, range 40 width 6 rect
    BeatificVision = 16110, // Boss->self, 5.0s cast, range 45 width 40 rect
    Starbirth = 16111, // Boss->self, 3.0s cast, single-target
    Explosion = 16112, // Orb->self, no cast, range 17 circle
    BeatificVisionEnrage = 16113, // Boss->self, 18.0s cast, range 45 width 40 rect
    ScoldsBridle = 16072, // ForgivenShame->self, 5.7s cast, range 40 circle
    HolySword = 16073, // ForgivenVenery->player, 4.7s cast, single-target
    LightPillarMarker = 14588, // Helper->player, no cast, single-target
    LightPillarVisual = 16190 // Boss->self, 4.7s cast, single-target
}

public enum IconID : uint
{
    DropOfLight = 138, // player
    DuelDescent = 172 // player
}

public enum TetherID : uint
{
    AddLink = 2, // ForgivenVenery->ForgivenShame/ForgivenVenery
    DuelDescent = 17 // NailOfCondemnation->player
}

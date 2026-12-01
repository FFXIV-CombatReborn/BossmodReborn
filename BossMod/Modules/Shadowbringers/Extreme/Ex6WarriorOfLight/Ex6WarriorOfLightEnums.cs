namespace BossMod.Shadowbringers.Extreme.Ex6WarriorOfLight;

public enum OID : uint
{
    Boss = 0x2DCD, // R1.500, x1
    Helper = 0x233C, // R0.500, x32
    SpectralNinja = 0x2DD4, // R1.013-1.350, x2
    SpectralWhiteMage = 0x2DD5, // R1.013-1.350, x2
    SpectralBlackMage = 0x2DD6, // R1.013-1.350, x2
    SpectralDarkKnight = 0x2DD7, // R0.945-1.350, x2
    SpectralBard = 0x2DD8, // R0.945-1.350, x2
    SpectralWarrior = 0x2DD9, // R0.945-1.350, x2
    SpectralSummoner = 0x2DDA, // R0.945-1.350, x2
    WyrmOfLight = 0x2DDB, // R4.200, x2
    SpectralEgi = 0x2DDC // R1.800, x8
}

public enum AID : uint
{
    AutoAttack = 21593, // Boss->player, no cast, single-target
    Teleport = 20293, // Boss->location, no cast, single-target

    TerrorUnleashed = 20233, // Boss->self, 2.7s cast, range 70 circle
    ToTheLimit1 = 20276, // Boss->self, 2.7s cast, single-target
    ToTheLimit2 = 20277, // Boss->self, 2.7s cast, single-target
    ToTheLimit3 = 20278, // Boss->self, 2.7s cast, single-target
    LimitBreak1 = 20828, // Boss->self, 6.0s cast, single-target
    LimitBreak2 = 21451, // Boss->self, 5.7s cast, single-target
    LimitBreak3 = 20219, // Boss->self, 5.7s cast, single-target
    RadiantBraver1 = 20215, // Boss->self, no cast, range 60 cone
    RadiantBraver2 = 20216, // Helper->self, no cast, range 60 cone
    RadiantDesperado1 = 20217, // Boss->self, no cast, range 60 width 8 rect
    RadiantDesperado2 = 20218, // Boss->self, no cast, range 60 width 8 rect
    RadiantMeteor = 20220, // Helper->player, no cast, range 20 circle

    SolemnConfiteorVisual = 20291, // Boss->self, 2.7s cast, single-target
    SolemnConfiteor = 20236, // Helper->location, 2.7s cast, range 6 circle

    AbsoluteHolyVisual = 20267, // Boss->self, 4.7s cast, single-target
    AbsoluteStoneIIIVisual = 20268, // Boss->self, 4.7s cast, single-target
    AbsoluteBlizzardIIIVisual = 20269, // Boss->self, 5.0s cast, single-target
    AbsoluteFireIIIVisual = 20270, // Boss->self, 5.0s cast, single-target
    AbsoluteFlashVisual = 20271, // Boss->self, 5.0s cast, single-target
    AbsoluteHoly = 20202, // Helper->player, no cast, range 6 circle
    AbsoluteStoneIII = 20203, // Helper->self, no cast, range 60 cone
    AbsoluteBlizzardIII = 20204, // Helper->self, no cast, range 70 circle
    AbsoluteFireIII = 20205, // Helper->self, no cast, range 70 circle
    AbsoluteFlash = 20206, // Helper->self, no cast, range 100 circle
    Quintuplecast = 20207, // Boss->self, 12.0s cast, single-target

    ImbuedSaberFire = 20211, // Boss->self, 2.7s cast, single-target
    ImbuedSaberBlizzard = 20212, // Boss->self, 3.0s cast, single-target
    ImbuedSaberHoly = 20213, // Boss->self, 3.0s cast, single-target
    ImbuedSaberStone = 20214, // Boss->self, 2.7s cast, single-target
    CoruscantSaberCircle = 20209, // Boss->self, 7.0s cast, range 10 circle
    CoruscantSaberDonut = 20210, // Boss->self, 7.0s cast, range 5-60 donut
    ImbuedCoruscanceCircle = 20297, // Boss->self, 6.7s cast, range 10 circle
    ImbuedCoruscanceDonut = 20298, // Boss->self, 7.0s cast, range 5-60 donut

    SwordOfLight = 20290, // Boss->self, 2.7s cast, single-target
    ShiningWave = 20232, // Helper->self, no cast, range 50 cone

    TheBitterEnd = 20234, // Boss->player, 5.0s cast, single-target
    ElddragonDive = 20235, // Boss->self, 5.0s cast, range 70 circle
    SummonWyrm = 20289, // Boss->self, 3.0s cast, single-target
    Cauterize = 20231, // WyrmOfLight->self, 4.0s cast, range 40 width 20 rect
    SpecterOfLight = 20279, // Boss->self, 3.0s cast, single-target
    SpecterOfLightFinal = 20827, // Boss->self, 5.0s cast, single-target
    UltimateCrossoverVisual = 21372, // Boss->self, 8.0s cast, single-target
    UltimateCrossover = 20826, // Helper->self, 6.0s cast, range 60 circle
    TrueHallowedGround = 20292, // Boss->self, no cast, single-target

    SuitonSanVisual = 20280, // SpectralNinja->self, 3.0s cast, single-target
    SuitonSan = 20221, // Helper->self, 10.0s cast, range 60 width 60 rect, knockback 30 forward
    KatonSanVisual = 20281, // SpectralNinja->self, 3.0s cast, single-target
    KatonSan = 20222, // Helper->players, 5.0s cast, range 6 circle
    BrimstoneEarthVisual = 20282, // SpectralDarkKnight->self, 8.0s cast, single-target
    BrimstoneEarth = 20223, // Helper->location, 8.0s cast, range 6 circle
    BrimstoneEarthGrow = 20224, // Helper->self, no cast, range ? circle
    FireAndBrimstone = 20225, // Helper->self, no cast, range 60 circle
    DelugeOfDeathVisual = 20283, // SpectralBard->self, 3.0s cast, single-target
    DelugeOfDeath = 20226, // Helper->players, 5.0s cast, range 100 circle
    TwincastWhite = 20284, // SpectralWhiteMage->self, 3.0s cast, single-target
    TwincastBlack = 20285, // SpectralBlackMage->self, 3.0s cast, single-target
    MeteorImpact = 20227, // Helper->self, no cast, range 4 circle
    MeteoricBurst = 20228, // Helper->self, no cast, range 60 circle
    PerfectDecimationVisual = 20286, // SpectralWarrior->self, 5.0s cast, single-target
    PerfectDecimation = 20229, // Helper->self, no cast, range 60 cone
    Summon = 20287, // SpectralSummoner->self, 3.0s cast, single-target
    FlareBreathVisual = 20288, // SpectralSummoner->self, 7.0s cast, single-target
    FlareBreath = 20230 // SpectralEgi->self, no cast, range 60 cone
}

public enum SID : uint
{
    TrueWalkingDead = 2303, // Boss->player, extra=0x0
    LimitGauge = 2193, // Boss->Boss, extra=0xBA/0xBB/0xBC
    ImbuedSaber = 2377, // Boss->Boss, extra=0x1/0x2
    Pyretic = 960, // Helper->player, extra=0x0
    DeepFreeze = 3480, // Helper->player, extra=0x0
    FireResistanceDownII = 2098, // Helper->player, extra=0x0
    PhysicalVulnerabilityUp = 2090, // Boss->player, extra=0x0
    Bleeding = 2088 // none->player, extra=0x0
}

public enum IconID : uint
{
    AbsoluteStone = 40, // player
    AbsoluteHoly = 161 // player
}

public enum TetherID : uint
{
    FlareBreath = 17 // SpectralEgi->player
}

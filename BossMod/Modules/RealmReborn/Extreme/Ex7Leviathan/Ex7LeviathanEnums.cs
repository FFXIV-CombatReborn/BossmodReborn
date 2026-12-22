namespace BossMod.RealmReborn.Extreme.Ex7Leviathan;

public enum OID : uint
{
    Boss = 0xAF2, // R4.500, x1
    Tail = 0xAF3, // R4.500, x0 (spawn during fight)
    SpinningDiveHelper = 0xAF4, // R4.500, x0 (spawn during fight), Helper type
    Helper = 0xAF5, // R0.500, x14, Helper type
    WavetoothSahagin = 0xAF7, // R1.500, x0 (spawn during fight)
    WavespineSahagin = 0xAF8, // R1.500, x0 (spawn during fight)
    GyreSpume = 0xAF9, // R1.000, x0 (spawn during fight)
    WaveSpume = 0xAFA, // R1.000, x0 (spawn during fight)
    BodySlamHelper = 0xB71, // R0.500, x4
    ElementalConverter = 0xB84, // R0.500, x1
    Railings = 0x1E922B, // R2.000, x1, EventObj type
    Converter = 0x1E922A, // R2.000, x1, EventObj type
    HydroShotZone = 0x1E9230, // R0.500, EventObj type
    DreadstormZone = 0x1E9231 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttackBoss = 2082, // Boss->player, no cast, single-target
    AutoAttackAdd = 870, // WavespineSahagin->player, no cast, single-target
    ScaleDarts = 2088, // Tail->player, no cast, single-target

    VeilOfTheWhorl = 2165, // Boss->self, no cast, single-target
    MantleOfTheWhorl = 2164, // Tail->self, no cast, single-target
    BrinyMirror = 2097, // Helper->player, no cast, single-target
    BrinyVeil = 1917, // Helper->player, no cast, single-target

    BodySlam = 2090, // Boss->self, no cast, range 30+R width 10 rect
    BodySlamSouth = 1937, // BodySlamHelper->self, no cast, range 50 ???, knockback 25, south
    BodySlamNorth = 1938, // BodySlamHelper->self, no cast, range 50 ???, knockback 25, north
    SpinningDiveVisual = 2092, // SpinningDiveHelper->self, no cast, range 46+R width 16 rect
    SpinningDive = 2186, // Helper->self, no cast, range 46+R width 16 rect, knockback 10, away from source
    SpinningDiveSide = 2187, // Helper->self, no cast, range 37+R width 16 rect, knockback 10, away from source
    GrandFall = 2095, // Helper->location, 3.0s cast, range 8 circle
    TidalWave = 2094, // Boss->self, no cast, range 60+R circle
    TidalRoarVisual = 1867, // Boss->self, no cast, single-target
    TidalRoar = 2091, // Helper->self, no cast, range 60+R circle

    DreadTideVisual = 1876, // Boss->self, no cast, single-target
    DreadTide1 = 2083, // Helper->location, no cast, range 2 circle
    DreadTide2 = 2084, // Helper->location, no cast, range 3 circle
    DreadTide3 = 2085, // Helper->location, no cast, range 4 circle
    WaterspoutVisual = 1858, // Boss->self, no cast, single-target
    Waterspout = 2089, // Helper->location, no cast, range 4 circle
    AquaBreath = 2086, // Boss->self, no cast, range 10+R circle
    TailWhip = 2087, // Tail->self, no cast, range 10+R circle

    StunShot = 1862, // WavespineSahagin->player, no cast, single-target
    Bilgestorm = 1863, // WavespineSahagin->self, no cast, range 8+R 120-degree cone
    HydroShot = 1864, // WavespineSahagin->location, 3.0s cast, range 5 circle
    Ruin = 1874, // WavetoothSahagin->player, 1.0s cast, single-target
    Darkness = 1875, // WavetoothSahagin->self, 1.0s cast, range 6+R ?-degree cone
    Dreadwash = 1866, // WavetoothSahagin->self, 3.5s cast, range 40+R circle
    Dreadstorm = 1865, // WavetoothSahagin->location, 3.0s cast, range 6 circle

    AetherDraw = 1870, // GyreSpume->ElementalConverter, no cast, single-target
    Splash = 2093, // GyreSpume->self, no cast, range 50+R circle
    AquaBurst = 2184 // WaveSpume->self, no cast, range 50+R circle
}

public enum SID : uint
{
    MantleOfTheWhorl = 477, // Tail->Tail, extra=0x64
    VeilOfTheWhorl = 478, // Boss->Helper/Boss/SpinningDiveHelper, extra=0x64
    BrinyMirror = 432, // Helper->player, extra=0x0
    BrinyVeil = 433, // Helper->player, extra=0x1/0x2/0x3/0x4/0x5/0x6/0x7/0x8/0x9/0xA/0xB
    WaterResistanceDown = 431, // Helper->player, extra=0x1/0x2
    Heavy = 14, // Helper->player, extra=0x19
    Bleeding = 320, // none->player, extra=0x0
    Hysteria = 296, // none->player, extra=0x0
    Paralysis = 17, // WavespineSahagin->player, extra=0x0
    Invincibility = 775 // none->Helper/Boss/Tail/SpinningDiveHelper, extra=0x0
}

public enum TetherID : uint
{
    WaveSpume = 3 // WaveSpume->ElementalConverter/player
}

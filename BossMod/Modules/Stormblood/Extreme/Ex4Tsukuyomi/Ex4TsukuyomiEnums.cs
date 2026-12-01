namespace BossMod.Stormblood.Extreme.Ex4Tsukuyomi;

public enum OID : uint
{
    Boss = 0x2211, // R3.250, x1
    Helper = 0x18D6, // R0.500, x16
    Specter = 0x18D6, // R0.500, x16
    Yotsuyu = 0x223C, // R0.600, x0 (spawn during fight)
    SpecterOfZenos = 0x223A, // R1.152, x0 (spawn during fight)
    SpecterOfGosetsu = 0x223B, // R0.600, x0 (spawn during fight)
    SpecterOfTheHomeland1 = 0x223D, // R0.600, x0 (spawn during fight)
    SpecterOfTheHomeland2 = 0x223E, // R0.600, x0 (spawn during fight)
    SpecterOfThePatriarch = 0x2237, // R0.600, x0 (spawn during fight)
    SpecterOfTheMatriarch = 0x2238, // R0.600, x0 (spawn during fight)
    SpecterOfTheEmpire1 = 0x223F, // R0.600, x0 (spawn during fight)
    SpecterOfTheEmpire2 = 0x2240, // R0.600, x0 (spawn during fight)
    SpecterOfAsahi = 0x2239, // R0.600, x0 (spawn during fight)
    Moonlight = 0x2235, // R1.000, x0 (spawn during fight)
    Moondust = 0x2236, // R1.200, x0 (spawn during fight)
    DancingFan = 0x2233, // R1.600, x0 (spawn during fight)
    MoonPuddle = 0x1EA1A1 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack1 = 11522, // Boss->player, no cast, single-target
    AutoAttack2 = 870, // Boss->player, no cast, single-target
    AutoAttack3 = 12209, // Boss->player, no cast, single-target
    AutoAttackAdd1 = 11542, // SpecterOfThePatriarch/SpecterOfTheMatriarch/SpecterOfTheEmpire1->player/Yotsuyu, no cast, single-target
    AutoAttackAdd2 = 11543, // SpecterOfTheHomeland1->player, no cast, single-target
    AutoAttackAdd3 = 11544, // SpecterOfTheHomeland2/SpecterOfTheEmpire2->player, no cast, single-target
    AutoAttackAdd4 = 11552, // SpecterOfAsahi->Yotsuyu, no cast, single-target

    Reprimand = 11194, // Boss->self, 3.7s cast, range 100 circle
    NightfallGun = 11196, // Boss->self, 3.7s cast, single-target
    NightfallSpear = 11197, // Boss->self, 3.7s cast, single-target
    LeadOfTheUnderworld = 11198, // Boss->self, no cast, range 40+R width 8 rect
    SteelOfTheUnderworld = 11199, // Boss->self, no cast, range 40+R 90-degree cone
    WeaponVanish1 = 11200, // Boss->self, no cast, single-target
    WeaponVanish2 = 11471, // Boss->self, no cast, single-target
    WeaponVanish3 = 11811, // Boss->self, no cast, single-target
    Nightbloom = 11207, // Boss->self, 5.7s cast, range 100 circle
    NightbloomYotsuyu = 11438, // Yotsuyu->self, no cast, single-target
    NightbloomHelper = 11439, // Helper->self, 3.7s cast, range 60 circle

    Concentrativity = 11208, // SpecterOfZenos->self, no cast, range 100 circle, knockback 13 away from source
    UnmovingTroika1 = 11432, // SpecterOfZenos->self, no cast, range 9+R cone
    UnmovingTroika2 = 11433, // Specter->self, 1.4s cast, range 9+R cone
    UnmovingTroika3 = 11434, // Specter->self, 1.8s cast, range 9+R cone
    SpecterOfZenosVisual = 11210, // SpecterOfZenos->self, 2.7s cast, single-target
    GosetsuCharge = 11211, // SpecterOfGosetsu->location, no cast, width 8 rect charge
    GosetsuJump = 11478, // SpecterOfGosetsu->location, no cast, single-target
    Dispersivity = 11212, // Specter->self, no cast, range 100 circle

    SupremeSelenomancy = 11952, // Boss->self, 3.7s cast, single-target
    LunarHalo = 11222, // Moonlight->self, 5.7s cast, range 5-15 donut
    TsukiNoKakera = 11216, // Boss->self, no cast, single-target
    Moonfall = 11217, // Moondust->self, 5.7s cast, range 20 circle
    Moonburst = 11218, // Moondust->self, no cast, range 100 circle
    Moonbeam = 11220, // Moondust->self, 2.0s cast, range 20 circle
    MoondustVisual = 11999, // Specter->self, no cast, single-target
    MidnightRain = 11214, // Boss->self, 1.7s cast, single-target
    MidnightRainVisual = 11215, // Helper->self, no cast, single-target
    LunarRays = 11219, // Boss->self, no cast, single-target
    Antitwilight = 11224, // Boss->self, 4.0s cast, range 100 circle
    ZashikiAsobi = 11205, // Boss->self, 4.0s cast, single-target
    TsukiNoMaiogi = 11206, // DancingFan->self, 4.7s cast, range 10 circle
    TormentUntoDeath1 = 11954, // Boss->self/player, 4.7s cast, range 15+R cone
    TormentUntoDeath2 = 11195, // Boss->self/player, 5.0s cast, range 15+R cone

    DanceOfTheDeadVisual1 = 11261, // Boss->self, no cast, single-target
    DanceOfTheDeadVisual2 = 11262, // Helper->self, no cast, single-target
    DanceOfTheDead = 11472, // Boss->self, no cast, range 100 circle
    BrightBlade = 11227, // Boss->self, 4.7s cast, range 40+R 210-degree cone
    DarkBlade = 11226, // Boss->self, 4.7s cast, range 40+R 210-degree cone
    WaxingGrudge = 11230, // Helper->self, no cast, range 10 circle
    WaningGrudge = 11231, // Helper->self, no cast, range 5-40 donut
    LunacyFirst = 11228, // Boss->players, 4.7s cast, range 6 circle
    LunacyRest = 11229, // Boss->players, no cast, range 6 circle
    HagetsuFirst = 11548, // Boss->players, 4.7s cast, range 6 circle
    HagetsuRest = 11549 // Boss->players, no cast, range 6 circle
}

public enum SID : uint
{
    DownForTheCount = 783, // Boss->player
    Haunt1 = 1542, // none->specters
    Haunt2 = 1543, // none->SpecterOfGosetsu
    Grudge = 1573, // none->Yotsuyu
    Stun = 149, // SpecterOfZenos->player
    Moonlit = 1538, // none->player, extra=0x1-0x5
    Moonshadowed = 1539, // none->player, extra=0x1-0x5
    Doom = 210, // none->player
    Bleeding = 642, // none->player
    VulnerabilityUp = 1789, // Moondust->player
    FullMoon = 1535, // Boss->Boss
    NewMoon = 1536, // Boss->Boss
    BloodMoon = 1537, // Boss->Boss
    Transfiguration = 705, // none->Moondust
    VeilOfShadow = 1540, // none->player
    MagicVulnerabilityUp = 1138, // Boss->player
    PhysicalVulnerabilityUp = 695, // Boss->player
    DamageDown = 1016 // Helper->player
}

public enum IconID : uint
{
    Moonfall = 131, // player->self
    Lunacy = 305, // player->self
    Hagetsu = 23 // player->self
}

public enum TetherID : uint
{
    SpecterTether = 17 // SpecterOfThePatriarch/SpecterOfTheMatriarch/SpecterOfAsahi->Yotsuyu
}

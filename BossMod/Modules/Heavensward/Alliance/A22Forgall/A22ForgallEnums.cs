namespace BossMod.Heavensward.Alliance.A22Forgall;

public enum OID : uint
{
    Boss = 0x1627, // R=2.600
    ShriveledTalon1 = 0x1629, // R=1.000
    ShriveledTalon2 = 0x162A, // R=1.000
    ShriveledTalon3 = 0x162B, // R=1.000
    ShriveledTalon4 = 0x1628, // R=1.000
    Forgall = 0x1631, // R=0.500
    PoisonMist = 0x1630, // R=1.500
    SummonedDahak = 0x162E, // R=5.000
    SummonedSuccubus = 0x162D, // R=2.200
    SummonedHaagenti = 0x162F, // R=2.800
    BloodPuddle = 0x1EA086, // R=0.500
}

public enum AID : uint
{
    AutoAttack = 6101, // Boss->player, no cast, single-target
    AutoAttack2 = 870, // attack, single-target

    Necropurge = 6103, // 10y circle

    MegiddoFlame1 = 6080, // Boss->self, 3.0s cast, single-target
    MegiddoFlame2 = 6081, // Forgall->self, 3.0s cast, range 50+R width 8 rect

    Necropurge1 = 6078, // Boss->self, 3.0s cast, single-target
    Necropurge2 = 6079, // Forgall->location, 12.5s cast, range 8 circle

    BrandOfTheFallen = 6092, // Brand of the Fallen, 6.0s base cast
    DarkEruption1 = 6082, // Boss->self, 2.0s cast, single-target
    DarkEruption2 = 6083, // Forgall->location, 2.0s cast, range 6 circle
    EvilMist = 6085, // Boss->self, 3.0s cast, range 60+R circle
    HellWind = 6091, // Boss->self, 5.0s cast, range 80+R circle
    ManaExplosion = 6088, // Forgall->self, 1.7s cast, range 60 circle
    MegaDeath = 6090, // Boss->self, 11.0s cast, range 80+R circle

    MortalRay = 6100, // SummonedHaagenti->self, 4.0s cast, range 38+R ?-degree cone
    Mow = 6098, // SummonedHaagenti->self, 3.0s cast, range 11+R 120.000-degree cone

    Necropurge3 = 6104, // PoisonMist->location, 2.0s cast, range 10 circle
    PunishingRay = 6084, // Forgall->self, no cast, range 60 circle
    RottenBreath = 6096, // SummonedDahak->self, no cast, range 5+R ?-degree cone

    SweetSteel = 6093, // SummonedSuccubus->self, 3.0s cast, range 14+R 120.000-degree cone
    BeguilingMist = 6094, // SummonedSuccubus->self, 4.0s cast, range 20+R circle
    VoidFireIV = 6095, // SummonedSuccubus->location, 4.0s cast, range 10 circle
    TailDrive = 6097, // SummonedDahak->self, 2.5s cast, range 25+R 90.000-degree cone

    Unknown = 6087,
    Voidblood = 6099, // spread on cast targets
    VoidCall = 6086, // Boss->location, 8.0s cast, range 15 circle
}

public enum SID : uint
{
    GradualZombification = 1045, // Slowly transforming into a brain-craving zombie.
    TheHeatOfBattle = 365, // none->player, extra=0xA
    ReducedRates = 364, // none->player, extra=0x1E
    Invincibility = 1570, // none->player, extra=0x0
    VulnerabilityUp = 202, // Damage taken is increased.
    Weakness = 43, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    Zombification = 371, // Turned into a mindless zombie under enemy control.
    Bleeding = 320, // none->player, extra=0x0
    BrandOfTheFallen = 1065, // Boss->player, extra=0x0
    Toad = 439, // Boss->player, extra=0x1
    Poison = 559, // SummonedHaagenti->player, extra=0x0
    Concussion = 266, // SummonedDahak->player, extra=0x0
    Doom = 910, // SummonedHaagenti->player, extra=0x0
    BrinkOfDeath = 44, // none->player, extra=0x0
}

public enum IconID : uint
{
    DoritoStack = 55, // player->self
    Icon23 = 23, // player->self
    Icon25 = 25, // player->self
}

public enum TetherID : uint
{
    Tether37 = 37,
}

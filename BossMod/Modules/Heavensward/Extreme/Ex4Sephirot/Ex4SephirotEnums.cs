namespace BossMod.Heavensward.Extreme.Ex4Sephirot;

public enum OID : uint
{
    BossP1 = 0x14E2, // R=4.500
    BossP3 = 0x14E3, // R=15.000
    Helper = 0x14E8, // R=0.500
    Binah = 0x14E5, // R=1.275
    Cochma = 0x14E4, // R=2.550
    StormOfWords = 0x14E6, // R=1.000
    CoronalWind = 0x14E7 // R=1.000
}

public enum AID : uint
{
    AutoAttack = 872, // BossP1/Cochma/Binah->player, no cast, single-target
    TripleTrial = 5478, // BossP1->self, no cast, range 14+R ?-degree cone
    Tiferet = 5480, // BossP1->self, no cast, range 80+R circle

    EinSof = 5486, // BossP1->self, no cast, single-target
    EinSofAOE = 5487, // Helper->self, no cast, range 1 circle
    FiendishRage = 5485, // BossP1->players, no cast, range 6 circle
    Chesed = 5479, // BossP1->player, 4.0s cast, single-target
    Ein = 5481, // BossP1->self, 4.0s cast, range 45+R width 45 rect
    Ratzon = 5482, // BossP1->self, no cast, single-target
    RatzonAOEGreen = 5483, // Helper->players, no cast, range 5 circle
    RatzonAOEPurple = 5484, // Helper->players, no cast, range 10 circle

    EmptyHand = 5512, // Cochma->player, no cast, single-target
    SolidStone = 5513, // Binah->player, no cast, single-target
    GenesisCochma = 5514, // Cochma->self, no cast, range 80+R circle
    GenesisBinah = 5515, // Binah->self, no cast, range 80+R circle

    EinSofOhr = 5488, // BossP3->self, no cast, single-target
    EinSofOhrAOE = 5489, // Helper->self, no cast, range 80+R circle
    Yesod = 5502, // Helper->self, 3.0s cast, range 4 circle
    ForceField = 5511, // BossP3->self, no cast, single-target
    GevurahChesed = 5496, // BossP3->self, 5.0s cast, single-target
    ChesedGevurah = 5497, // BossP3->self, 5.0s cast, single-target
    LifeForce = 5498,
    Spirit = 5499,
    FiendishWail = 5493, // BossP3->self, no cast, single-target
    FiendishWailAOE = 5494, // Helper->self, 4.0s cast, range 5 circle
    FiendishWailFail = 5495, // Helper->self, no cast, range 80+R circle
    DaatTethers = 5492, // BossP3->players, no cast, range 5 circle
    EarthShaker = 5500, // BossP3->self, no cast, single-target
    EarthShakerAOE = 5501, // Helper->self, no cast, range 60+R ?-degree cone
    DaatMT = 5490, // BossP3->players, 5.0s cast, range 5 circle
    DaatRandom = 5491, // BossP3->players, no cast, range 5 circle
    PillarOfMercy = 5503, // BossP3->self, no cast, single-target
    PillarOfMercyKnockback = 5504,
    PillarOfMercyAOE = 5505, // 5y circle
    PillarOfMercyUnknown = 5579, // Helper->self, 5.0s cast, range 5 circle
    Malkuth = 5506, // BossP3->self, 4.0s cast, range 80+R circle

    Revelation = 5507, // StormOfWords->self, 20.0s cast, range 80+R circle
    PillarOfSeverity = 5509, // BossP3->self, no cast, single-target
    ImpactOfHod = 5932, // Helper->self, no cast, range 90 circle
    Ascension = 5508, // CoronalWind->self, 4.0s cast, range 6 circle
    PillarOfSeverityAOE = 5510
}

public enum SID : uint
{
    ForceAgainstMight = 1005, // BossP3->player, extra=0x0
    ForceAgainstMagic = 1006 // BossP3->player, extra=0x0
}

public enum IconID : uint
{
    RatzonGreen = 70, // player->self
    RatzonPurple = 71, // player->self
    FiendishRage = 72, // player->self
    Earthshaker = 40, // player->self
    Ascension = 62 // CoronalWind->self
}

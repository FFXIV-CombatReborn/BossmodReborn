namespace BossMod.Dawntrail.Criterion.C01AMT.C013PariOfPlenty;

public enum OID : uint
{
    PariOfPlenty = 0x4A70, // R5.016, x1
    Helper = 0x233C, // R0.500, x32, Helper type
    FlyingCarpet = 0x4A74, // R4.356, x8
    FalseFlame = 0x4A71, // R5.016, x4
    FieryBauble = 0x4A72, // R6.000, x8
    IcyBauble = 0x4A73, // R5.000, x1
    PathPoints = 0x4A75, // R1.000, x6 - Used for pathing mainly in the fight
    BurnPuddle = 0x1EBF20, // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 45545, // PariOfPlenty->player, no cast, single-target
    HeatBurst = 45517, // PariOfPlenty->self, 5.0s cast, range 60 circle
    Jump = 45421, // PariOfPlenty->location, no cast, single-target

    FireflightByEmberlightRight = 45434, // PariOfPlenty->self, 10.0s cast, range 40 width 4 rect
    FireflightByEmberlightLeft = 45435, // Boss->self, 10.0s cast, range 40 width 4 rect
    FireflightByPyrelightRight = 45436, // PariOfPlenty->self, 10.0s cast, range 40 width 4 rect
    FireflightByPyrelightLeft = 45437, // PariOfPlenty->self, 10.0s cast, range 40 width 4 rect
    CarpetRideDashRight = 45440, // Boss/FalseFlame->location, no cast, single-target
    CarpetRideDashLeft = 45441, // Boss/FalseFlame->location, no cast, single-target
    CarpetRide1Right = 45442, // Helper->location, 2.0s cast, ???
    CarpetRide1Left = 45443, // Helper->location, 2.0s cast, ???
    FireflightByEmberlightStack = 45444, // Helper->player, no cast, range 3 circle
    FireflightByPyrelightSpread = 45445, // Helper->players, no cast, range 3 circle
    SunCirclet = 45448, // PariOfPlenty->self, 2.0s cast, range ?-60 donut

    WheelOfFableflightCCW = 45478, // FalseFlame->self, 11.0s cast, range 40 width 4 rect
    WheelOfFableflightCW = 45479, // FalseFlame->self, 11.0s cast, range 40 width 4 rect
    ScatteredKindlingCast = 45536, // PariOfPlenty->self, 8.0s cast, single-target
    ScatteredKindling = 45537, // Helper->player, no cast, range 6 circle
    KindledFlame1Cast = 45538, // PariOfPlenty->self, 8.0s cast, single-target
    KindledFlame1 = 45539, // Helper->players, no cast, range 6 circle
    WheelOfFireflightRTLBack = 45469, // FalseFlame/PariOfPlenty->self, no cast, range 40 ?-degree cone
    WheelOfFireflightRTLFront = 45470, // FalseFlame/PariOfPlenty->self, no cast, range 40 ?-degree cone
    WheelOfFireflightLTRFront = 45471, // FalseFlame/PariOfPlenty->self, no cast, range 40 ?-degree cone
    WheelOfFireflightLTRBack = 45472, // FalseFlame/PariOfPlenty->self, no cast, range 40 ?-degree cone
    FireOfVictory = 45519, // PariOfPlenty->player, 5.0s cast, range 4 circle

    FireflightFourLongNightsE = 45467, // PariOfPlenty->self, 17.0s cast, range 40 width 4 rect
    FireflightFourLongNightsW = 45468, // PariOfPlenty->self, 17.0s cast, range 40 width 4 rect
    FellFirework = 45476, // Helper->player, no cast, range 3 circle
    FireWell = 45477, // Helper->players, no cast, range 3 circle

    ParisCurse = 45551, // PariOfPlenty->self, 5.0s cast, range 60 circle
    CharmingBaubles = 45503, // PariOfPlenty->self, 3.0s cast, single-target
    CharmingBaublesInstant = 45497, // PariOfPlenty->self, no cast, single-target
    ThievesWeave = 46754, // PariOfPlenty->self, 3.0s cast, single-target
    CarpetAppear = 45504, // FlyingCarpet->self, 1.0s cast, single-target
    CarpetDash = 47153, // FlyingCarpet->location, no cast, single-target
    Unravel = 45506, // FlyingCarpet->self, 3.0s cast, single-target
    FableflightRightVerySlow = 45438, // FalseFlame->self, 24.1s cast, range 40 width 4 rect
    FableflightLeftVerySlow = 45439, // FalseFlame->self, 24.1s cast, range 40 width 4 rect
    BurningGleam = 45548, // FieryBauble->self, 7.0s cast, range 40 width 10 cross
    ChillingGleam = 45501, // IcyBauble->self, 2.0s cast, range 40 width 10 cross
    FirePowder = 45523, // Helper->self, no cast, range 15 circle
    HighFirePowder = 45524, // Helper->location, no cast, range 15 circle

    SpurningFlames = 45482, // PariOfPlenty->self, 7.0s cast, range 40 circle
    ImpassionedSparksCast = 45483, // PariOfPlenty->self, 5.0s cast, single-target
    ImpassionedSparksVisual = 45484, // PariOfPlenty->self, no cast, single-target
    ImpassionedSparksFireball = 45485, // Helper->self, 2.0s cast, single-target
    ImpassionedSparksPuddle = 45488, // Helper->self, 6.0s cast, range 8 circle
    BurningPillar = 45527, // Helper->self, 4.0s cast, range 10 circle
    HotFoot = 45542, // Helper->player, no cast, range 10 circle
    ScouringScorn = 45491, // PariOfPlenty->self, 6.0s cast, range 40 circle

    Doubling = 47041, // PariOfPlenty->self, 3.0s cast, single-target
    FableflightRightFast = 45449, // FalseFlame->self, 8.0s cast, range 40 width 4 rect
    FableflightLeftFast = 45450, // FalseFlame->self, 8.0s cast, range 40 width 4 rect
    FableflightRightSlow = 45451, // FalseFlame->self, 15.0s cast, range 40 width 4 rect
    FableflightLeftSlow = 45452, // FalseFlame->self, 15.0s cast, range 40 width 4 rect
    Explosion = 45532, // Helper->self, 8.0s cast, range 4 circle
    UnmitigatedExplosion = 45533, // Helper->self, no cast, range 60 circle
    CarpetRideTetherRight = 46573, // Helper->location, 2.1s cast, ???
    CarpetRideTetherLeft = 46574, // Helper->location, 2.1s cast, ???

    KindledFlame2Cast = 45540, // PariOfPlenty->self, 5.0s cast, single-target
    KindledFlame2 = 45541, // Helper->players, no cast, range 6 circle

    CharmdFlightFourNightsE = 47031, // Boss->self, 17.5s cast, range 40 width 4 rect
    CharmdFlightFourNightsW = 47032, // PariOfPlenty->self, 17.5s cast, range 40 width 4 rect

    SpurningFlamesPreEnrage = 45492, // Boss->self, 7.0s cast, range 40 circle
    ScouringScornEnrageCast = 45493, // Boss->self, 7.0s cast, range 40 circle
    ScouringScornEnrage = 45494, // Boss->self, no cast, range 40 circle
    UtterImmolation = 45525 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    WitchHunt = 2970, // none->PariOfPlenty, extra=0x3F5/0x3F4
    FireResistanceDownII = 2937, // Helper->player, extra=0x0
    MagicVulnerabilityUp = 2941, // Helper->player, extra=0x0
    DarkResistanceDown = 3619, // Helper->player, extra=0x0
    CurseOfImmolation = 4617, // none->player, extra=0x0
    CurseOfSolitude = 4615, // none->player, extra=0x0
    CurseOfCompanionship = 4616, // none->player, extra=0x0
    Fury = 4627, // PariOfPlenty->PariOfPlenty, extra=0x16B
    ChainsOfPassionA = 4844, // none->player, extra=0x0
    ChainsOfPassionB = 4845, // none->player, extra=0x0
    Burns = 3065, // none->player, extra=0x0
    BurningChains = 769, // none->player, extra=0x0
    Prey = 2939 // none->player, extra=0x0
}

public enum IconID : uint
{
    LeftToRight3Sec = 624, // PariOfPlenty->self
    LeftToLeft3Sec = 625, // PariOfPlenty->self
    LeftToRight8Sec = 628, // FalseFlame->self
    LeftToLeft8Sec = 629, // FalseFlame->self
    RightToRight3Sec = 644, // PariOfPlenty->self
    RightToLeft3Sec = 645, // PariOfPlenty->self
    RightToRight8Sec = 646, // FalseFlame->self
    RightToLeft8Sec = 647, // FalseFlame->self
    Tankbuster = 342, // player->self
    Chain = 97, // player->self
    Spread10 = 138, // player->self
    Rug = 631, // player->self
    Stack = 161 // player->self
}

public enum TetherID : uint
{
    Rug = 355, // PathPoints->PathPoints
    Chain = 9, // player->player
    Generic = 17 // FalseFlame->player
}

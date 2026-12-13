namespace BossMod.Dawntrail.Criterion.C01AMT.C012LoneSwordmaster;

public enum OID : uint
{
    LoneSwordmaster = 0x4B1A, // R=5.000
    Helper = 0x233C, // R=0.500
    ForceOfWillWallTether = 0x4B1C, // R=0.500
    ForceOfWillGroundTether = 0x4B1E, // R=1.000
    ForceOfWillSmall = 0x4B1B, // R=1.250
    ForceOfWillLarge = 0x4C3E, // R=2.000
    Rock = 0x4B1D, // R=1.800
    LavaArena = 0x1EBF72, // R=0.500
    ResoundingSilencePuddle = 0x1EBF73, // R=0.500
    RockPuddle = 0x1EBFC8 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 45128, // LoneSwordmaster->player, no cast, single-target
    Jump = 46607, // LoneSwordmaster->location, no cast, single-target
    SteelsbreathReleaseCast = 46686, // LoneSwordmaster->self, 5.0s cast, range 60 circle
    SteelsbreathReleaseLavaCast = 46720, // LoneSwordmaster->self, 5.0s cast, range 60 circle
    NearToHeavenOneCast = 47566, // LoneSwordmaster->self, 5.0s cast, single-target
    FarFromHeavenOneCast = 47567, // LoneSwordmaster->self, 5.0s cast, single-target
    NearToHeavenTwoCast = 47568, // LoneSwordmaster->self, 5.0s cast, single-target
    FarFromHeavenTwoCast = 47569, // LoneSwordmaster->self, 5.0s cast, single-target
    NearToHeavenOne = 46687, // LoneSwordmaster->player, no cast, range 5 circle
    FarFromHeavenOne = 46688, // LoneSwordmaster->player, no cast, range 5 circle
    NearToHeavenTwo = 46689, // LoneSwordmaster->players, no cast, range 5 circle
    FarFromHeavenTwo = 46690, // LoneSwordmaster->players, no cast, range 5 circle
    HeavensConfluenceCircle = 46691, // Helper->players, no cast, range 8 circle
    HeavensConfluenceDonut = 46692, // Helper->player, no cast, range ?-60 donut
    MaleficQuartering = 46693, // LoneSwordmaster->self, 3.0s cast, single-target
    MaleficInfluence1 = 46694, // Helper->player, no cast, single-target
    MaleficInfluence2 = 46695, // Helper->player, no cast, single-target
    MaleficInfluence3 = 46696, // Helper->player, no cast, single-target
    MaleficInfluence4 = 46697, // Helper->player, no cast, single-target
    LashOfLight = 46701, // Helper->self, 4.0s cast, range 40 90.000-degree cone
    ShiftingHorizon = 46700, // LoneSwordmaster->self, 4.0s cast, single-target
    MaleficPortentCast = 46698, // LoneSwordmaster->self, 6.0s cast, single-target
    MaleficPortent = 46699, // Helper->player, no cast, single-target
    UnyieldingWillWall = 48653, // ForceOfWillWallTether->ForceOfWillGroundTether, 7.9s cast, width 4 rect charge
    UnyieldingWillVisual = 46702, // ForceOfWillWallTether->location, no cast, width 4 rect charge
    UnyieldingWillGround = 46703, // ForceOfWillWallTether->player, no cast, width 4 rect charge
    EchoingOrbitCast = 46704, // LoneSwordmaster->self, 4.0s cast, single-target
    EchoingHush = 46705, // Helper->location, 4.0s cast, range 8 circle
    EchoingOrbitAOE = 46706, // Helper->location, 3.0s cast, range 8-60 donut
    EchoingEightCast = 46707, // LoneSwordmaster->self, 4.0s cast, single-target
    EchoingEightAOE = 46708, // Helper->self, 3.0s cast, range 40 width 8 cross
    WaitingWoundsCast = 46713, // LoneSwordmaster->self, 5.0s cast, single-target
    WaitingWounds = 46714, // Helper->location, 5.0s cast, range 10 circle
    SilentEightCast = 46711, // LoneSwordmaster->self, 4.0s cast, single-target
    ResoundingSilenceSpread = 46712, // Helper->player, no cast, range 8 circle
    MawOfTheWolfCast = 46715, // LoneSwordmaster->self, 3.4+1.6s cast, single-target
    MawOfTheWolf = 46716, // Helper->self, 5.0s cast, range 80 width 80 rect
    FangsOfTheUnderworldCast = 46717, // LoneSwordmaster->self, 5.0s cast, single-target
    FangsOfTheUnderworldStack = 46719, // Helper->self, no cast, range 60 width 10 rect
    FangsOfTheUnderworldVisual = 46718, // LoneSwordmaster->self, no cast, single-target
    SteelHorizon = 46721, // LoneSwordmaster->self, 4.0s cast, single-target
    SilentHeat = 46725, // LoneSwordmaster->self, 4.0s cast, single-target
    WillOfTheUnderworldSmallSlow = 46722, // ForceOfWillSmall->self, 8.0s cast, range 40 width 10 rect
    CardinalHorizons = 46733, // LoneSwordmaster->self, 4.0s cast, single-target
    WillOfTheUnderworldSmallFast = 46749, // ForceOfWillSmall->self, 4.0s cast, range 40 width 10 rect
    MaleficAlignmentCast = 46723, // LoneSwordmaster->self, 3.0+1.0s cast, single-target
    MaleficAlignment = 46724, // Helper->self, 4.0s cast, range 40 ?-degree cone
    PlummetTiny = 46727, // Helper->location, 3.0s cast, range 3 circle
    PlummetSmall = 46728, // Helper->location, 3.0s cast, range 5 circle
    PlummetLarge = 46729, // Helper->location, 4.0s cast, range 10 circle
    PlummetMeteor = 46730, // Helper->location, 10.0s cast, range 60 circle
    SteelsbreathBonds = 46731, // LoneSwordmaster->self, no cast, single-target
    WillOfTheUnderworldLarge = 47763, // ForceOfWillLarge->self, 4.5s cast, range 40 width 20 rect
    SteelScream = 46732, // Helper->player, no cast, single-target
    MortalFateCast = 46734, // Boss->self, 12.0+1.0s cast, single-target
    MortalFate = 46735 // Helper->self, 13.0s cast, range 40 90-degree cone, enrage
}

public enum SID : uint
{
    PhysicalVulnerabilityUp = 2940, // LoneSwordmaster/Helper->player, extra=0x0
    MaleficE = 4773, // none->player, extra=0x0
    MaleficW = 4774, // none->player, extra=0x0
    MaleficEW = 4775, // none->player, extra=0x0
    MaleficS = 4776, // none->player, extra=0x0
    MaleficSE = 4777, // none->player, extra=0x0
    MaleficSW = 4778, // none->player, extra=0x0
    MaleficSEW = 4779, // none->player, extra=0x0
    MaleficN = 4780, // none->player, extra=0x0
    MaleficNE = 4781, // none->player, extra=0x0
    MaleficNW = 4782, // none->player, extra=0x0
    MaleficNEW = 4783, // none->player, extra=0x0
    MaleficNS = 4784, // none->player, extra=0x0
    MaleficNSE = 4785, // none->player, extra=0x0
    MaleficNSW = 4786, // none->player, extra=0x0
    MaleficNSEW = 4787, // none->player, extra=0x0
    Bind = 2518, // none->player, extra=0x0
    Incurable = 2398 // none->Rock, extra=0x0
}

public enum IconID : uint
{
    FromHeaven1 = 332, // player->self
    FromHeaven2 = 333, // player->self
    Prey = 652, // player->self
    Ok = 136, // player->self
    Spread = 499, // player->self
    Fangs = 572, // LoneSwordmaster->player
    Chains = 653 // player->self
}

public enum TetherID : uint
{
    TetherN = 357, // player->LoneSwordmaster
    TetherE = 358, // player->LoneSwordmaster
    TetherW = 359, // player->LoneSwordmaster
    TetherS = 360, // player->LoneSwordmaster
    UnyieldingWill = 371, // ForceOfWillWallTether/ForceOfWillGroundTether->ForceOfWillGroundTether/player
    Chains = 163 // player->player
}

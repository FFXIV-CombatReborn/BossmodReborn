namespace BossMod.Dawntrail.Savage.M12SLindwurm;

public enum OID : uint
{
    BossP1 = 0x4AFB, // R13.8
    BossP2 = 0x4B02, // R5.000, x1, present during P1 but does nothing
    AutoAttacker = 0x4AFE, // R0.0-0.5, Part
    SnakeHead = 0x4AFC, // R4.0, Helper, x0 (spawn during fight)
    FloorSnake1 = 0x4AFD, // R1.0, Helper, x0 (spawn during fight)
    FloorSnake2 = 0x4B27, // R1.0, Helper, x0 (spawn during fight)
    FloorSnake3 = 0x4B28, // R1.0, Helper, x0 (spawn during fight)
    BloodVessel = 0x4AFF, // R0.8, x0 (spawn during fight)
    RedOrb = 0x4B00, // R1.8, x0 (spawn during fight), tankbuster orb
    GreenOrb = 0x4B01, // R1.8, x0 (spawn during fight), spread orb
    BurstBlob = 0x1EBF29, // R0.5, EventObj, x0 (spawn during fight)
    Helper = 0x233C, // R0.5

    Luzzelwurm = 0x4B03, // R2.100, x0 (spawn during fight), lil snake
    Lindschrat = 0x4B04, // R5.000, x0 (spawn during fight), clone
    Understudy = 0x4B0A, // R1.000, x0 (spawn during fight), transforms into copy of player
    LindschratSplit = 0x4B29, // R7.500, x0 (spawn during fight), plays clone split animation

    ManaSphereBlackHole = 0x4B05, // R0.600, x0 (spawn during fight)
    ManaSphereBlueSphere = 0x4B06, // R0.600, x0 (spawn during fight)
    ManaSphereGreenDonut = 0x4B07, // R0.600, x0 (spawn during fight)
    ManaSpherePurpleBowtie = 0x4B08, // R0.600, x0 (spawn during fight)
    ManaSphereOrangeBowtie = 0x4B09, // R0.600, x0 (spawn during fight)

    MeteorDark = 0x1EBF26, // R0.500, x0 (spawn during fight), EventObj type
    MeteorWind = 0x1EBF25, // R0.500, x0 (spawn during fight), EventObj type
    MeteorFire = 0x1EBF28, // R0.500, x0 (spawn during fight), EventObj type
    MeteorEarth = 0x1EBF27, // R0.500, x0 (spawn during fight), EventObj type
    TemporalTear = 0x4B0B // R1.000, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttackP1 = 46291, // AutoAttacker->player, no cast, single-target
    TheFixer = 46295, // BossP1->self, 5.0s cast, range 60 circle

    MortalSlayerBoss = 46229, // BossP1->self, 12.0s cast, single-target
    MortalSlayerSpread = 46230, // GreenOrb->players, no cast, range 6 circle
    MortalSlayerTank = 46232, // RedOrb->players, no cast, range 6 circle, tankbuster

    GrotesquerieAct1 = 48829, // BossP1->self, 3.0s cast, single-target
    PhagocyteSpotlightPlayer = 46238, // Helper->location, 3.0s cast, range 5 circle
    RavenousReachBoss = 46185, // BossP1->self, 1.0+10.7s cast, single-target
    RavenousReachHead1 = 46953, // SnakeHead->self, no cast, single-target
    RavenousReachHead2 = 46954, // SnakeHead->self, no cast, single-target
    RavenousReach = 46237, // Helper->self, 10.6s cast, range 35 120-degree cone
    BurstingGrotesquerie = 46250, // Helper->location, no cast, range 6 circle
    SharedGrotesquerie = 46254, // Helper->location, no cast, range 6 circle
    HemorrhagicProjectionP1 = 46255, // Helper->self, no cast, range 60 30-degree cone

    Burst = 46239, // Helper->location, 2.5s cast, range 12 circle
    VisceralBurst = 46294, // Helper->players, no cast, range 6 circle, tankbuster
    FourthWallFusion = 47545, // Helper->players, no cast, range 6 circle, 6-person stack

    GrotesquerieAct2 = 48830, // BossP1->self, 3.0s cast, single-target
    PhagocyteSpotlightFixed = 46262, // Helper->location, 3.0s cast, range 5 circle
    CruelCoilBoss1 = 46264, // BossP1->location, 3.0s cast, single-target
    CruelCoilBoss2 = 46265, // BossP1->location, 3.0s cast, single-target
    CruelCoilBoss3 = 46266, // BossP1->location, 3.0s cast, single-target
    CruelCoilBoss4 = 46267, // BossP1->location, 3.0s cast, single-target
    CruelCoilBind = 46194, // Helper->self, no cast, range 60 circle
    SkinsplitterBoss = 46268, // BossP1->self, no cast, single-target
    Skinsplitter = 46398, // Helper->self, no cast, range 9?-13 donut
    CellChainBreak = 46260, // Helper->location, no cast, range 4 circle, chain broken
    CellChainFail = 46261, // Helper->self, no cast, ???, chain not broken in time
    RoilingMassChain = 46259, // BloodVessel->self, 3.0s cast, range 3 circle
    RoilingMassBlob = 46263, // BloodVessel->self, 3.0s cast, range 3 circle
    UnmitigatedExplosion = 46258, // Helper->self, no cast, range 60 circle, tower failure
    ConstrictorBoss1 = 46269, // BossP1->location, no cast, single-target
    ConstrictorBoss2 = 46270, // BossP1->location, no cast, single-target
    ConstrictorBoss3 = 46271, // BossP1->location, no cast, single-target
    ConstrictorBoss4 = 46272, // BossP1->location, no cast, single-target
    ConstrictorVisual = 46273, // Helper->self, 3.0s cast, range 9 circle
    Constrictor = 46274, // Helper->self, 1.0s cast, range 13 circle

    SplattershedBoss1 = 47555, // BossP1->self, 3.0+2.1s cast, single-target
    SplattershedBoss2 = 47556, // BossP1->self, 3.0+2.1s cast, single-target
    Splattershed = 47558, // Helper->self, no cast, range 60 circle

    GrotesquerieAct3 = 48831, // BossP1->self, 3.0s cast, single-target
    FeralFission = 48649, // BossP1->self, 2.0s cast, single-target
    GrandEntranceAppear1 = 46240, // FloorSnake1->self, 3.0s cast, range 2 circle
    GrandEntranceAppear2 = 46241, // FloorSnake2->self, 3.0s cast, range 2 circle
    GrandEntranceAppear3 = 46242, // FloorSnake3->self, 3.0s cast, range 2 circle
    GrandEntranceDisappear = 46243, // Helper->self, 3.5s cast, range 2 circle
    BringDownTheHouseBoss = 48650, // BossP1->self, no cast, single-target
    BringDownTheHouseLarge = 46244, // Helper->self, 1.0s cast, range 10 width 20 rect
    BringDownTheHouseMedium = 46245, // Helper->self, 1.0s cast, range 10 width 15 rect
    BringDownTheHouseSmall = 46246, // Helper->self, 1.0s cast, range 10 width 10 rect
    MitoticPhase = 46256, // Helper->location, no cast, range 9 circle
    MetamitosisSpawn = 46257, // Helper->location, 1.5s cast, single-target
    Metamitosis = 47395, // Helper->self, 1.8s cast, range 3 circle
    SplitScourgeVisual = 46247, // SnakeHead->self, no cast, single-target
    SplitScourge = 46251, // Helper->self, no cast, range 60 width 10 rect, tankbuster
    VenomousScourge = 46248, // Helper->players, no cast, range 5 circle

    GrotesquerieCurtainCall = 48832, // BossP1->self, 3.0s cast, single-target
    CellShedding = 46252, // Helper->players, no cast, range 6 circle
    CellDeath = 46253, // Helper->player, no cast, single-target, triggered by uncleansed debuff

    SlaughtershedBoss1 = 46275, // BossP1->self, 3.0+2.1s cast, single-target
    SlaughtershedBoss2 = 46278, // BossP1->self, 3.0+2.1s cast, single-target
    Slaughtershed = 44489, // Helper->self, no cast, range 60 circle
    SerpentineScourgeWestEast = 46283, // BossP1->self, no cast, single-target
    RaptorKnucklesWestEast = 46284, // BossP1->self, no cast, single-target
    SerpentineScourgeEastWest = 46285, // BossP1->self, no cast, single-target
    RaptorKnucklesEastWest = 46286, // BossP1->self, no cast, single-target
    SlaughtershedSpread = 46292, // Helper->players, no cast, range 6 circle
    SlaughtershedStack = 46293, // Helper->players, no cast, range 6 circle
    SerpentineScourgeBoss1 = 46289, // BossP1->self, no cast, single-target
    SerpentineScourgeBoss2 = 46290, // BossP1->self, no cast, single-target
    SerpentineScourge = 47548, // Helper->self, 1.0s cast, range 30 width 20 rect
    RaptorKnucklesBoss1 = 46287, // BossP1->self, no cast, single-target
    RaptorKnucklesBoss2 = 46288, // BossP1->self, no cast, single-target
    RaptorKnuckles = 47559, // Helper->self, 0.8s cast, range 60 circle, knockback 30

    TheFixerEnrage = 45767, // BossP1->self, 5.0s cast, range 60 circle
    RefreshingOverkillBoss = 46392, // BossP1->self, 10.0s cast, single-target
    RefreshingOverkillRaidwide = 46393, // BossP1->self, no cast, range 60 circle
    RefreshingOverkillEnrage = 46394, // BossP1->self, no cast, range 60 circle
    P2ArenaTransition = 46395, // Helper->self, 5.0s cast, range 20-30 donut
    P2Vacuum = 48028, // Helper->self, no cast, range 60 circle

    UnkBoss1 = 47044, // BossP1->self, no cast, single-target
    UnkBoss2 = 47045, // BossP1->self, no cast, single-target
    UnkBoss3 = 47579, // BossP1->self, no cast, single-target
    UnkBoss4 = 46190, // BossP1->self, no cast, single-target
    UnkBoss5 = 46201, // BossP1->self, no cast, single-target
    UnkSnake1 = 46234, // SnakeHead->self, no cast, single-target
    UnkSnake2 = 46235, // SnakeHead->self, no cast, single-target
    UnkFloor1 = 46447, // FloorSnake1->self, no cast, single-target
    UnkFloor2 = 46448, // FloorSnake2->self, no cast, single-target
    UnkFloor3 = 46449, // FloorSnake3->self, no cast, single-target

    AutoAttackP2 = 46367, // BossP2->player, no cast, single-target
    ArcadiaAflame = 46376, // BossP2->self, 5.0s cast, range 60 circle
    SnakingKick = 46375, // BossP2->self, 5.0s cast, range 40 180-degree cone
    Dash = 46297, // BossP2/Lindschrat->location, no cast, single-target

    Replication = 46296, // BossP2->self, 3.0s cast, single-target
    WingedScourgeCastVertical = 46298, // Lindschrat->self, 3.0s cast, single-target
    WingedScourgeCastHorizontal = 46299, // Lindschrat->self, 3.0s cast, single-target
    WingedScourge = 46300, // Helper->self, 4.0s cast, range 50 30-degree cone
    TopTierSlamCast = 46301, // Lindschrat->self, 3.0s cast, single-target
    TopTierSlamStack = 46302, // Lindschrat->location, no cast, range 5 circle
    MightyMagicCast = 46303, // Lindschrat->self, 3.0s cast, single-target
    MightyMagicSpread = 46304, // Helper->players, no cast, range 5 circle
    DoubleSobatBoss1 = 46368, // BossP2->self, 5.0s cast, single-target
    DoubleSobatBuster1 = 46369, // BossP2->self, no cast, range 40 180-degree cone
    DoubleSobatBuster2 = 46370, // BossP2->self, no cast, range 40 180-degree cone
    DoubleSobatBuster3 = 46371, // BossP2->self, no cast, range 40 180-degree cone
    DoubleSobatBuster4 = 46372, // BossP2->self, no cast, range 40 180-degree cone
    DoubleSobatRepeat = 46373, // Helper->self, 4.6s cast, range 40 180-degree cone
    EsotericFinisher = 46374, // Helper->players, no cast, range 10 circle

    Staging = 46305, // BossP2->self, 3.0s cast, single-target
    UnderstudyTransform = 46306, // Helper->self, no cast, single-target, just guessing what this does
    FirefallSplashCast = 46307, // BossP2->self, 5.7s cast, single-target
    FirefallSplash = 46308, // BossP2->location, no cast, range 5 circle
    ScaldingWaves = 46309, // Helper->self, no cast, range 50 10-degree cone
    ManaBurstVisual = 46310, // BossP2/Lindschrat->self, no cast, single-target
    ManaBurstAOE = 46311, // Helper->location, no cast, range 20 circle
    HeavySlam = 46312, // Lindschrat->location, no cast, range 5 circle
    UnmitigatedImpact = 46320, // Helper->self, no cast, range 60 circle, Heavy Slam "tower" failure
    GrotesquerieVisual = 46313, // Lindschrat->self, no cast, single-target
    GrotesquerieHelper = 46314, // Helper->player, no cast, single-target
    HemorrhagicProjectionP2 = 46315, // Helper->self, no cast, range 50 50-degree cone

    Reenactment = 46316, // BossP2->self, 3.0s cast, single-target
    FirefallSplashReplay = 46317, // Lindschrat->Understudy, no cast, range 5 circle
    ManaBurstReplayVisual = 46318, // Lindschrat->self, no cast, single-target
    ManaBurstReplay = 48099, // Helper->Understudy, no cast, range 20 circle
    NetherwrathNear = 46382, // BossP2->self, 5.0s cast, single-target
    NetherwrathFar = 46383, // BossP2->self, 5.0s cast, single-target
    TimelessSpite = 46384, // Helper->players, no cast, range 6 circle
    ScaldingWavesReplay = 47329, // Helper->self, no cast, range 50 10-degree cone
    GrotesquerieReplayVisual = 46321, // Lindschrat->self, no cast, single-target
    HemorrhagicProjectionReplay = 47394, // Helper->self, no cast, range 50 45-degree cone
    HeavySlamReplayVisual = 46319, // Lindschrat->Understudy, no cast, single-target
    HeavySlamReplay = 48733, // Helper->self, no cast, range 5 circle

    MutatingCells = 46341, // BossP2->self, 3.0s cast, single-target
    MutatingCellsVisual = 46342, // Helper->player, no cast, single-target
    BloodMana = 46331, // BossP2->self, 3.0s cast, single-target
    BlackHoleUnk = 48304, // ManaSphereBlackHole->self, no cast, single-target, not sure, probably "flashing" animation on spawn/absorb
    ManaSphereSpawn = 46333, // ManaSpheres->location, no cast, single-target
    BloodyBurst = 46334, // Helper->players, no cast, range 5 circle
    BlackHoleAbsorb = 46335, // ManaSpheres->ManaSphereBlackHole, no cast, single-target
    MutatingUnmitigatedExplosion = 46344, // Helper->player, no cast, single-target
    MutatingDramaticLysis = 46343, // Helper->player, no cast, single-target
    BloodWakening = 46336, // BossP2->self, 3.0s cast, single-target
    BlackHoleActivate = 46332, // ManaSphereBlackHole->self, no cast, single-target, triggers after Blood Wakening and immediately before stored aoes
    LindwurmsWaterIII = 46337, // Helper->self, no cast, range 8 circle
    LindwurmsAeroIII = 46338, // Helper->self, no cast, range 5-60 donut
    StraightforwardThunderII = 46339, // Helper->self, no cast, range 40 120-degree cone
    SidewaysFireII = 46340, // Helper->self, no cast, range 40 120-degree cone
    NetherworldNear = 46379, // BossP2->self, 5.0s cast, single-target
    NetherworldFar = 46380, // BossP2->self, 5.0s cast, single-target
    WailingWave = 46381, // Helper->players, no cast, range 6 circle

    IdyllicDream = 46345, // BossP2->self, 5.0s cast, range 60 circle, raidwide
    TwistedVision = 48098, // BossP2->self, 4.0s cast, single-target

    PowerGusherHorizontalCastFirst = 46351, // Lindschrat->self, 5.0s cast, single-target
    PowerGusherVerticalCastFirst = 46352, // Lindschrat->self, 5.0s cast, single-target
    SnakingKickCastFirst = 46353, // Lindschrat->self, 5.0s cast, range 10 circle
    PowerGusherHorizontalCastSecond = 46362, // Lindschrat->self, 3.0s cast, single-target
    PowerGusherVerticalCastSecond = 46363, // Lindschrat->self, 3.0s cast, single-target
    SnakingKickCastSecond = 48303, // Lindschrat->self, 5.0s cast, range 10 circle
    PowerGusherAOEVisual = 46354, // Helper->self, 5.0s cast, range 60 90-degree cone
    PowerGusherHorizontalVisual = 46355, // Lindschrat->self, no cast, single-target
    PowerGusherVerticalVisual = 46356, // Lindschrat->self, no cast, single-target
    SnakingKickVisual = 46357, // Lindschrat->self, no cast, single-target
    PowerGusher = 46358, // Helper->self, no cast, range 60 90-degree cone
    IdyllicDreamSnakingKick = 48789, // Helper->self, no cast, range 10 circle

    LindwurmsMeteor = 46322, // BossP2->self, 5.0s cast, range 60 circle
    Downfall = 46323, // BossP2->self, 3.0s cast, single-target
    ArcadianArcanumCast = 46377, // BossP2->self, 3.0s cast, single-target
    ArcadianArcanum = 47577, // Helper->players, no cast, range 6 circle
    IdyllicDreamManaBurstVisual = 46359, // Lindschrat->self, no cast, single-target
    IdyllicDreamManaBurst = 46360, // Helper->players, no cast, range 20 circle
    IdyllicDreamHeavySlam = 46361, // Lindschrat->location, no cast, range 5 circle
    CosmicKiss = 46324, // Helper->self, no cast, range 3 circle
    CosmicKissUnmitigatedExplosion = 46325, // Helper->self, no cast, range 60 circle
    LindwurmsDarkII = 46326, // Helper->self, no cast, range 50 width 10 rect
    LindwurmsStoneIII = 46327, // Helper->self, 5.0s cast, range 4 circle
    LindwurmsThunderII = 46330, // Helper->self, no cast, range 60 30-degree cone
    LindwurmsGlare = 46328, // Helper->player, no cast, single-target

    TemporalCurtain = 46364, // BossP2->self, 3.0s cast, single-target
    TemporalTearEnter = 46365, // Lindschrat->location, no cast, single-target
    TemporalTearExit = 46366, // Lindschrat->location, no cast, single-target

    ReplicationHell = 46188, // BossP2->self, 5.0s cast, single-target
    ArcadianHellRaidwide = 46387, // BossP2->self, 5.0s cast, range 60 circle
    ArcadianHell4x = 46388, // Lindschrat->self, 5.0s cast, range 60 circle
    ArcadianHell8x = 46389, // Lindschrat->self, 5.0s cast, range 60 circle
    ArcadianHellEnrage = 46391, // BossP2->self, 10.0s cast, range 60 circle
    ArcadianHell16x = 48833 // Lindschrat->self, 10.0s cast, range 60 circle
}

public enum SID : uint
{
    UnkOrb = 3792, // BossP1->GreenOrb/RedOrb, extra=0x12/0x16/0x13/0x17/0x14/0x15/0x76/0x18
    UnkBoss = 3913, // none->BossP1, extra=0x444

    MagicVulnerabilityUp = 2941, // BossP2/Helper/Lindschrat->player, extra=0x0
    PoisonResistanceDownII = 3935, // GreenOrb/RedOrb/BloodVessel->player, extra=0x0

    DirectedGrotesquerie = 4976, // none->player, extra=0x0
    Direction = 3558, // none->player, extra=0x40C/0x40D/0x40E/0x40F (cone front/right/back/left), 0x436/0x437/0x438/0x439 (tower north/east/south/west)
    BurstingGrotesquerie = 4761, // Helper->player, extra=0x0
    SharedGrotesquerie = 4762, // none->player, extra=0x0
    RottingFlesh = 4763, // none->player, extra=0x0
    MitoticPhase = 4764, // none->player, extra=0x0

    BondsOfFleshAlpha = 4752, // none->player, extra=0x0
    UnbreakableFleshAlpha = 4753, // none->player, extra=0x0
    BondsOfFleshBeta = 4754, // none->player, extra=0x0
    UnbreakableFleshBeta = 4755, // none->player, extra=0x0
    FirstInLine = 3004, // none->player, extra=0x0
    SecondInLine = 3005, // none->player, extra=0x0
    ThirdInLine = 3006, // none->player, extra=0x0
    FourthInLine = 3451, // none->player, extra=0x0

    Bind = 2518, // none->player, extra=0x0
    FateOfTheWurm = 4772, // none->player, extra=0x0, disables jump

    FireResistanceDownII = 2937, // Lindschrat->player, extra=0x0
    DarkResistanceDownII = 3323, // Helper->player, extra=0x0
    LightResistanceDownII = 4164, // Helper->player, extra=0x0
    UnderstudyUnk = 2056, // none->Understudy, extra=0x442
    BossUnk = 4435, // none->BossP2, extra=0x9
    MutationA = 4769, // none->player, extra=0x0
    MutatingCells = 4770, // none->player, extra=0x0
    MutationB = 4771, // none->player, extra=0x0
    LindwurmsPortent = 4765, // none->player, extra=0x0
    FarawayPortent = 4766, // none->player, extra=0x0
    NearbyPortent = 4767, // none->player, extra=0x0
    HotBlooded = 4768, // none->player, extra=0x0
    Doom = 3364 // Helper->player, extra=0x0
}

public enum IconID : uint
{
    SharedGrotesquerie = 93, // player->self
    BurstingGrotesquerie = 139, // player->self
    FourthWallFusion = 161, // player->self
    SlaughtershedStack = 317, // player->self
    VisceralBurst = 344, // player->self
    DirectedGrotesquerie = 354, // player->self
    SlaughtershedSpread = 375, // player->self
    CellChainSpawn = 657, // player->self

    DoubleSobat = 598 // player->self
}

public enum TetherID : uint
{
    CellChain = 366, // player->player

    RepCone = 367, // Lindschrat->player
    RepSpread = 368, // Lindschrat->player
    RepStack = 369, // Lindschrat->player
    Fixed = 373, // 4B0A/4B04/BossP2->player
    RepBoss = 374 // BossP2->player
}

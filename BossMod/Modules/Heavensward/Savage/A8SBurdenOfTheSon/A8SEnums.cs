namespace BossMod.Heavensward.Savage.A8SBurdenOfTheSon;

public enum OID : uint
{
    Onslaughter = 0x1525, // R6.400, x1
    SteamGasket = 0x1526, // R1.000, x0 (spawn during fight)
    SteamRegulatorA = 0x1527, // R1.000, x0 (spawn during fight)
    SteamRegulatorB = 0x1528, // R1.000, x0 (spawn during fight)
    Blaster = 0x1529, // R2.250, x0 (spawn during fight)
    BlasterMirage = 0x152A, // R2.250, x0 (spawn during fight)
    Vortexer = 0x152B, // R2.250, x0 (spawn during fight)
    Swindler = 0x152C, // R2.250, x0 (spawn during fight)
    Brawler = 0x152D, // R2.250, x0 (spawn during fight)
    SteamChakram = 0x152E, // R3.000, x0 (spawn during fight)
    PowerPlasmaBeta = 0x152F, // R1.500, x0 (spawn during fight)
    PowerPlasmaGamma = 0x1530, // R1.000, x0 (spawn during fight)
    BruteJustice = 0x1531, // R5.400, x0 (spawn during fight)
    Waterspout = 0x1533, // R3.200, x0 (spawn during fight)
    SteamBomb = 0x1534, // R1.000, x0 (spawn during fight)
    JStorm = 0x1535, // R1.000, x0 (spawn during fight)
    Helper = 0x1536, // R0.500, x34, mixed types
    SludgeVoidzone = 0x1E958C, // R0.500, x0 (spawn during fight), EventObj type
    IceVoidzone = 0x1E958D, // R0.500, x0 (spawn during fight), EventObj type
    IceVoidzoneGrown = 0x1E958E, // R0.500, x0 (spawn during fight), EventObj type
    ExecutionSquare = 0x1E9FBE // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttackOnslaughter = 5673, // Onslaughter->player, no cast, single-target
    HydrothermalMissile = 5674, // Onslaughter->players, no cast, range 3 circle
    PerpetualRay = 5675, // Onslaughter->player, 5.0s cast, single-target
    PerpetualRayRepeat = 5676, // Onslaughter->player, no cast, single-target
    SeedOfTheSky = 5677, // Helper->self, 3.0s cast, range 5 circle
    MegaBeamOnslaughter = 5678, // Onslaughter->self, 3.0s cast, range 70+R width 6 rect
    Discoid = 5679, // Onslaughter->self, 3.0s cast, single-target
    Explosion = 5680, // SteamGasket->self, 1.5s cast, range 4 circle
    Legislation = 5681, // Onslaughter->self, 3.0s cast, single-target
    Execution = 5682, // Onslaughter->self, 3.0s cast, single-target
    RetributionA = 5683, // SteamRegulatorA->self, no cast, range 100 circle
    RetributionB = 5684, // SteamRegulatorB->self, no cast, range 100 circle
    HundredMegatonzeShock = 5685, // Onslaughter->self, no cast, range 80+R circle
    HundredMegatonzeShockTelegraph = 5686, // Helper->self, 3.0s cast, range 80+R circle, proximity

    AutoAttackBlaster = 5687, // Blaster/BlasterMirage->player, no cast, single-target
    BruteForceBlaster = 5688, // Blaster/BlasterMirage->player, no cast, single-target
    MindBlast = 5689, // Blaster->self, 3.0s cast, range 80+R circle, interruptible
    AutoAttackBrawler = 5690, // Brawler->player, no cast, single-target
    MagickedMarkBrawler = 5691, // Brawler->player, no cast, single-target
    Attachment = 5692, // Brawler->self, no cast, single-target
    SingleBuster = 5693, // Brawler->self, no cast, range 70+R width 8 rect
    DoubleBuster = 5694, // Brawler->self, no cast, range 70+R width 16 rect
    RocketDrill = 5695, // Brawler->player, no cast, single-target
    DoubleDrillCrush = 5696, // Brawler->self, no cast, single-target
    DrillDrive = 5697, // Helper->player, no cast, range 9 circle
    SuperUltraPowerPlasmaAlpha = 5698, // PowerPlasmaGamma->self, no cast, range 80 circle
    UltraPowerPlasma = 5699, // PowerPlasmaBeta->self, no cast, range 80 circle
    PowerPlasma = 5700, // PowerPlasmaGamma->self, no cast, range 6 circle
    AutoAttackSwindler = 5701, // Swindler->player, no cast, single-target
    MagickedMarkSwindler = 5702, // Swindler->player, no cast, single-target
    Height = 5703, // Swindler->self, 5.0s cast, single-target
    Enumeration = 5705, // Helper->self, no cast, range 5 circle
    BioArithmeticks = 5706, // Swindler->self, 3.0s cast, range 80+R circle
    AuxiliaryPower = 5707, // Brawler/Swindler->self, no cast, range 10+R circle
    AutoAttackVortexer = 5708, // Vortexer->player, no cast, single-target
    BruteForceVortexer = 5709, // Vortexer->player, no cast, single-target
    CrashingThunder = 5710, // Helper->self, no cast, range 8 circle
    PunishingThunder = 5711, // Helper->self, no cast, range 80 circle
    BallisticMissile = 5712, // Vortexer->self, no cast, single-target
    EarthMissile = 5713, // Helper->location, 3.0s cast, range 5 circle
    SelfDetonateVortexer = 5714, // Vortexer->self, 5.0s cast, range 80+R circle
    SelfDetonateBrawler = 5715, // Brawler->self, 5.0s cast, range 80+R circle
    EyeOfTheChakram = 5716, // SteamChakram->self, 6.0s cast, range 70+R width 6 rect
    IceMissile = 5717, // Helper->player, no cast, range 6 circle
    UltraFlash = 5718, // Vortexer->self, 5.0s cast, range 80+R circle, line of sight
    SuperCyclone = 5719, // Vortexer->self, 3.0s cast, range 80+R circle, knockback 20 away from source
    Mirage = 5720, // BlasterMirage->location, no cast, range 5 circle
    Supercharge = 5721, // BlasterMirage->self, 4.0s cast, range 70+R width 5 rect
    Blinder = 5722, // BlasterMirage->player, 4.0s cast, single-target, gaze
    PowerTackle = 5723, // BlasterMirage->player, 4.0s cast, single-target, face the mirage
    Minefield = 5724, // Helper->location, 3.0s cast, range 5 circle
    Mine = 5725, // SteamBomb->self, no cast, range 12 circle
    HiddenMinefield = 5726, // Helper->location, 3.0s cast, range 5 circle
    HiddenMine = 5727, // Helper->self, no cast, range 8 circle
    HiddenMineShrapnel = 5728, // Helper->self, no cast, range 80+R circle

    AutoAttackBruteJustice = 5729, // BruteJustice->player, no cast, single-target
    Flarethrower = 5730, // BruteJustice->self, no cast, range 31+R 90-degree cone
    DoubleRocketPunch = 5731, // BruteJustice->player, 4.0s cast, range 3 circle
    MegaBeam = 5732, // BruteJustice->self, 3.0s cast, range 70+R width 6 rect
    SuperJump = 5733, // BruteJustice->player, 3.0s cast, range 10 circle
    ApocalypticRayVisual = 5734, // BruteJustice->self, 2.0s cast, single-target
    ApocalypticRay = 5735, // Helper->self, no cast, range 25+R 90-degree cone
    MissileCommand = 5736, // BruteJustice->self, no cast, single-target
    ShortNeedle = 5737, // Helper->self, no cast, range 80 circle
    LongNeedle = 5738, // Helper->location, 3.0s cast, range 6 circle
    LongNeedlePrey = 5739, // Helper->player, no cast, range 6 circle
    LongNeedleStack = 5740, // Helper->player, no cast, range 6 circle
    JKick = 5741, // BruteJustice->self, no cast, range 80+R circle
    Justice = 5742, // BruteJustice->self, 5.0s cast, single-target
    Verdict = 5743, // BruteJustice->self, 5.0s cast, single-target
    Gavel = 5744, // BruteJustice->self, 5.0s cast, range 80 circle
    GaleForce = 5745, // JStorm->player, no cast, single-target
    HurricaneForce = 5746, // JStorm->self, no cast, range 80 circle
    LinkUp = 5747, // BruteJustice->self, 3.0s cast, single-target
    JStorm = 5748, // BruteJustice->self, no cast, range 80+R circle
    JWave = 5749, // Helper->self, no cast, range 80 circle
    CrashingWave = 5750, // Helper->self, no cast, range 8 circle
    Drainage = 5752, // Waterspout->player, no cast, range 6 circle
    Transform = 5756, // Helper->self, no cast, range 80 circle, knockback 30 away from source
    ElementalJammer = 5758, // Vortexer->self, 3.0s cast, single-target
    FinalPunch = 5900, // BruteJustice->player, 4.0s cast, range 3 circle
    FinalApocalypse = 5910, // BruteJustice->self, no cast, single-target
    FinalApocalypseAOE = 5923, // Helper->self, no cast, range 25+R 90-degree cone
    FinalBeam = 5925 // BruteJustice->self, no cast, range 70+R width 6 rect
}

public enum SID : uint
{
    Paralysis = 17, // SteamBomb->player, extra=0x0
    VulnerabilityUp = 202, // Helper/SteamBomb->player, extra=0x1-0x8
    Heavy = 240, // none->player, extra=0x1E
    Frostbite = 268, // none->player, extra=0x0
    Sludge = 270, // none->player, extra=0x0
    VulnerabilityUpPerpetualRay = 444, // Onslaughter->player, extra=0x0
    HPPenalty = 456, // Helper->player, extra=0x1
    Bind = 457, // BruteJustice->player, extra=0x0
    Prey = 562, // none->player, extra=0x0
    HealingMagicDown = 697, // Helper->player, extra=0x0
    DamageDown = 1016, // BlasterMirage/Helper/Waterspout->player, extra=0x1-0x4
    AlliedArithmeticks = 1020, // none->Swindler, extra=0x0
    LowArithmeticks = 1021, // none->player, extra=0x0
    HighArithmeticks = 1022, // none->player, extra=0x0
    CompressedWater = 1023, // BruteJustice->player, extra=0x0
    CompressedLightning = 1024, // Vortexer->player, extra=0x0
    LightningResistanceDownII = 1026, // Helper->player, extra=0x0
    FinalPunishment = 1027, // none->player, extra=0x1/0x2/0x3/0x4
    FinalDecreeNisiA = 1029, // none->player, extra=0x0
    FinalDecreeNisiB = 1030, // none->player, extra=0x0
    FinalJudgmentMaxHP = 1031, // none->player, extra=0x0
    FinalJudgmentMinHP = 1032, // none->player, extra=0x0
    FinalFlight = 1038, // JStorm->player, extra=0x0
    MagneticLevitation = 1044, // none->player, extra=0x1E
    DirectAttack = 1048 // SteamRegulatorA/SteamRegulatorB->player, extra=0x0
}

public enum IconID : uint
{
    Mirage = 8, // player->self
    Prey = 30, // player->self
    Verdict = 35, // player->self
    Height = 37, // player->self
    LongNeedleStack = 62, // player->self
    Enumeration2 = 64, // player->self
    Enumeration3 = 65, // player->self
    Enumeration4 = 66, // player->self
    IceMissile = 67, // player->self
    CompressedWater = 68, // player->self
    CompressedLightning = 69 // player->self
}

public enum TetherID : uint
{
    Mirage = 1, // BlasterMirage/SteamGasket->player
    Drainage = 3, // Waterspout->player
    MirageLink = 5, // Blaster->BlasterMirage
    RegulatorA = 28, // SteamRegulatorA->player
    RegulatorB = 29 // SteamRegulatorB->player
}

namespace BossMod.Heavensward.Extreme.Ex2Bismarck;

public enum OID : uint
{
    Boss = 0xEEC, // R6.000, x1
    Helper = 0xEED, // R0.500, x20
    VaporBubble = 0xEF0, // R1.200, x0 (spawn during fight)
    NatmaiiVundu = 0xEF1, // R2.000, x0 (spawn during fight)
    LanmaiiVundu = 0xEF2, // R1.500, x0 (spawn during fight)
    VukmaiiVundu = 0xEF3, // R1.300, x0 (spawn during fight)
    Sosanuwa = 0xEF4, // R3.500, x0 (spawn during fight)
    Ulsanuwa = 0xEF5, // R3.500, x0 (spawn during fight)
    FunnelCloud = 0xEF6, // R1.000, x0 (spawn during fight)
    MagitekFieldGenerator = 0xF60, // R1.000, x1
    ChitinCarapace = 0x1145, // R5.000, x1
    Corona = 0x1146, // R5.000, x1, Part type
    HelperB = 0x1214, // R0.500, x1
    Dragonkiller = 0x12EB, // R1.000, x2
    HelperC = 0x1303, // R1.000, x1
    SosanuwaHelper = 0x13C3, // R0.500, x0 (spawn during fight)
    FieldGeneratorSwitch = 0x1E9A25, // R0.500, x1, EventObj type
    DragonkillerNorth = 0x1E9A28, // R0.500, x1, EventObj type
    DragonkillerSouth = 0x1E9A29 // R0.500, x1, EventObj type
}

public enum AID : uint
{
    AutoAttackNatmaii = 870, // NatmaiiVundu->player, no cast, single-target
    AutoAttackAdds = 872, // LanmaiiVundu/Sosanuwa/Ulsanuwa->player, no cast, single-target

    CetaceanRageFirst = 4010, // Boss->self, 5.7s cast, range 50 circle
    BaleenBombVisual = 4011, // Boss->self, 2.7s cast, single-target
    RainStormVisual = 4012, // Boss->self, 2.7s cast, single-target
    PrimalTears = 4014, // Boss->self, 3.0s cast, range 8 circle
    SharpGustVisual = 4015, // Boss->self, 2.7s cast, single-target
    LightningBoltVisual = 4016, // Boss->self, 2.7s cast, single-target
    MagickedBubble = 4017, // Boss->self, no cast, single-target
    Writhe = 4018, // Boss->self, no cast, single-target
    WhaleSong = 4019, // Boss->self, no cast, single-target
    BreachBlast = 4020, // Boss->self, no cast, range 50 circle
    Windcaller = 4021, // Boss->self, 2.7s cast, single-target
    WaterCannon = 4024, // VaporBubble->player, no cast, range 3 circle
    DeathBlossom = 4025, // NatmaiiVundu->self, 2.2s cast, range 5 circle
    Morrowmotes = 4026, // NatmaiiVundu/LanmaiiVundu/VukmaiiVundu->self, no cast, single-target
    FallingSky = 4027, // LanmaiiVundu/VukmaiiVundu->self, 2.2s cast, range 5 circle
    HowlingWing = 4028, // LanmaiiVundu->self, 2.2s cast, range 30 width 6 rect
    PowerfulGust = 4029, // VukmaiiVundu->player, 0.7s cast, single-target
    ExtremeWind = 4030, // VukmaiiVundu->location, 2.2s cast, range 5 circle
    DryFin = 4031, // Sosanuwa->self, no cast, range 9+R cone
    DeadWind = 4032, // Sosanuwa->self, 2.7s cast, range 100 circle
    WetFin = 4033, // Ulsanuwa->self, no cast, range 9+R cone
    DeadWater = 4034, // Ulsanuwa->self, 2.7s cast, range 100 circle
    BaleenBomb = 4035, // Helper->location, 3.2s cast, range 5 circle
    VacuumWave = 4036, // Helper->self, no cast, range 100 circle
    AtmosphericDisruption = 4037, // Helper->self, no cast, single-target
    Shrug = 4038, // Helper->player, no cast, single-target
    BossVisual1 = 4039, // Boss->self, no cast, single-target
    BossVisual2 = 4040, // Boss->self, no cast, single-target
    BossVisual3 = 4041, // Boss->self, no cast, single-target
    HardsilverChain = 4042, // Dragonkiller->self, no cast, single-target
    RainStorm = 4069, // Helper->self, 2.7s cast, range 50 circle
    Thunderhead = 4070, // Helper->location, 2.7s cast, range 5 circle
    LightningBolt = 4071, // Helper->location, 3.7s cast, range 4 circle
    SharpGust = 4705, // Helper->self, 2.7s cast, range 50 circle, knockback 12 forward
    FunnelCloudHit = 4765, // Helper->self, no cast, range 4 circle
    MagitekField = 4778, // MagitekFieldGenerator->self, no cast, single-target
    ThunderheadVisual = 4906, // Boss->self, 2.7s cast, single-target
    CetaceanRage = 4918, // Boss->self, 5.7s cast, range 50 circle
    Reflect = 5050, // SosanuwaHelper->player, no cast, single-target
    BreachBlastRepeat = 5061, // Helper->self, no cast, range 50 circle
    AtmosphericDisruptionLand = 5063 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    VulnerabilityDown = 350, // none->Sosanuwa/Ulsanuwa
    Turbulence = 716, // Helper->player, extra=0x1-0x5
    WillOfTheWind = 717, // Sosanuwa->player
    WillOfTheWater = 718, // Ulsanuwa->player
    Whaleback = 719 // none->player
}

public enum TetherID : uint
{
    SanuwaLink = 35, // Sosanuwa->Ulsanuwa
    DragonkillerA = 39, // Dragonkiller->Boss
    DragonkillerB = 40 // Dragonkiller->Boss
}

namespace BossMod.Heavensward.Extreme.Ex5Nidhogg;

public enum OID : uint
{
    Boss = 0x15F0, // R12.000/2.700 (dragon/human form), x1
    NidhoggJump = 0x15F1, // R2.700, x0 (spawn during fight)
    NidhoggsFang = 0x15F3, // R1.000, x0 (spawn during fight)
    NidhoggsClaw = 0x15F4, // R1.000, x0 (spawn during fight)
    TheSablePrice = 0x15F5, // R1.000, x0 (spawn during fight)
    TheScarletPrice = 0x15F6, // R1.500, x0 (spawn during fight)
    ShadowBrobinyak = 0x15F7, // R3.960, x0 (spawn during fight)
    ShadowFalak = 0x15F8, // R4.900, x0 (spawn during fight)
    ShadowDragon = 0x15F9, // R3.400, x0 (spawn during fight)
    Helper = 0x15FA, // R0.500, x32
    HighJumpVoidzone = 0x1EA05C, // R0.500, x0 (spawn during fight), EventObj type
    DarkdragonDiveVoidzone = 0x1EA140 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttackDragon = 870, // Boss->player, no cast, single-target
    AutoAttackHuman = 871, // Boss->player, no cast, single-target
    AutoAttackAdds = 872, // ShadowBrobinyak/ShadowFalak->player, no cast, single-target

    TheScarletWhisper = 6037, // Boss->self, no cast, range 10+R 120-degree cone
    DeafeningBellow = 6038, // Boss->self, no cast, range 80 circle
    Cauterize = 6039, // Boss->self, 4.2s cast, range 80+R width 22 rect
    Touchdown = 6040, // Boss->self, no cast, range 80 circle
    Visual1 = 6041, // Boss->self, no cast, single-target
    HorridRoarFloor = 6042, // Helper->location, 3.2s cast, range 6 circle
    HorridRoarSky = 6043, // Helper->player, no cast, range 6 circle
    HotWingVisual = 6044, // Boss->self, 3.7s cast, single-target
    HotWing = 6045, // Helper->self, 3.7s cast, range 28 width 62 rect
    HotTailVisual = 6046, // Boss->self, 3.7s cast, single-target
    HotTail = 6047, // Helper->self, 3.7s cast, range 62 width 16 rect
    ElectricPredation = 6048, // ShadowFalak->self, no cast, range 8+R 120-degree cone
    TheSerpentsApple = 6051, // ShadowBrobinyak->self, no cast, range 8+R 90-degree cone
    OriginalSin = 6052, // ShadowBrobinyak->player, no cast, single-target
    RipperClaw = 6053, // ShadowDragon->self, 3.2s cast, range 5+R 90-degree cone
    Fireball = 6054, // ShadowDragon->location, 3.2s cast, range 6 circle
    BoneShaker = 6056, // ShadowDragon->self, no cast, range 80 circle
    FinalChorusVisual = 6057, // Boss->self, no cast, single-target
    FinalChorus = 6058, // Helper->self, no cast, range 80 circle
    Visual2 = 6059, // Boss->self, no cast, single-target
    FlareStar = 6060, // TheSablePrice->self, no cast, range 5+R circle
    EyeOfTheTyrant = 6061, // Boss->player, 4.7s cast, range 6 circle
    HighJump = 6062, // NidhoggJump->location, no cast, range 8 circle
    DarkdragonDiveVisual = 6063, // NidhoggJump->self, no cast, single-target
    DarkdragonDive = 6064, // Helper->self, 4.7s cast, range 5 circle
    DarkdragonDiveFail = 6065, // Helper->self, no cast, range 80 circle
    Geirskogul = 6066, // Boss/NidhoggJump->self, 2.7s cast, range 62+R width 8 rect
    SoulTether = 6067, // NidhoggJump->player, no cast, range 5 circle
    AlaMorn = 6068, // Boss->player, 3.7s cast, single-target
    Drachenlance = 6069, // Boss->self, no cast, range 10+R 90-degree cone
    BitterHate = 6070, // Helper->player, no cast, single-target
    DeadlyCurse = 6071, // Helper->player, no cast, single-target
    AkhMornFirst = 6072, // Boss->player, 4.7s cast, range 6 circle
    AkhMornRest = 6073, // Boss->player, no cast, range 6 circle
    FlameBlastVisual = 6074, // TheScarletPrice->self, 5.2s cast, single-target
    FlameBlast = 6075, // Helper->self, 10.2s cast, range 50 width 17 rect
    DeafeningBellowEnrage = 6076, // Boss->self, 9.7s cast, range 80 circle
    SelfDetonate = 6077, // NidhoggsFang/NidhoggsClaw->self, 51.7s cast, single-target
    SuperJumpVisual = 6105, // Boss->location, no cast, single-target
    SuperJump = 6106, // Helper->self, 8.7s cast, range 64 circle
    SelfDetonateAOE = 6211, // Helper->self, no cast, range 100 circle
    MortalChorus = 6282, // Boss->self, no cast, range 60 circle, knockback 15 away from source
    MortalChorusVisual = 6283, // Helper->self, no cast, single-target
    Bloodrage = 6506, // Helper->self, no cast, range 100 circle
    Visual3 = 6508 // Boss->self, no cast, single-target
}

public enum SID : uint
{
    Hysteria = 296, // Helper->player, extra=0x0
    Burns = 619, // Helper->player, extra=0x1
    BurnsPuddle = 250, // none->player, extra=0x0
    PhysicalVulnerabilityUp = 657, // ShadowBrobinyak->player, extra=0x1
    MagicVulnerabilityUp = 658, // ShadowFalak->player, extra=0x1
    VulnerabilityUp = 444, // ShadowDragon->player, extra=0x0
    Disease = 1114, // ShadowBrobinyak->player, extra=0x28
    BitterHate = 1066 // Helper->player, extra=0x1-0x8
}

public enum IconID : uint
{
    HorridRoar = 23, // player
    EyeOfTheTyrant = 62, // player
    HighJump = 76, // player
    AkhMorn = 305 // player
}

public enum TetherID : uint
{
    SoulTether = 1, // NidhoggJump->player
    Fangbound = 51 // player->NidhoggsFang
}

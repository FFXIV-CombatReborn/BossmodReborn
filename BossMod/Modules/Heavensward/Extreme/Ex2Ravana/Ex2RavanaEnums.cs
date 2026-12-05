namespace BossMod.Heavensward.Extreme.Ex2Ravana;

public enum OID : uint
{
    Boss = 0xEB5, // R3.500, x1
    MoonGana = 0xEB7, // R1.000, x0 (spawn during fight)
    SpiritGana = 0xEB9, // R0.600, x0 (spawn during fight)
    RavanasWill = 0xEBB, // R1.000, x0 (spawn during fight)
    Chandrahas = 0xEBD, // R0.700, x0 (spawn during fight)
    IronGate = 0x10A2, // R7.000, x8
    RavanaClone = 0x1202, // R3.500, x14
    ChandrahasHelper = 0x1336, // R3.500, x1
    Helper = 0x13D3, // R0.500, x18
    LiberationPuddle = 0x1E9C14, // R0.500, x0 (spawn during fight), EventObj type
    BarrierS = 0x1E9989, // R0.500, x1, EventObj type
    BarrierSW = 0x1E998A, // R0.500, x1, EventObj type
    BarrierW = 0x1E998B, // R0.500, x1, EventObj type
    BarrierNW = 0x1E998C, // R0.500, x1, EventObj type
    BarrierN = 0x1E998D, // R0.500, x1, EventObj type
    BarrierNE = 0x1E998E, // R0.500, x1, EventObj type
    BarrierE = 0x1E998F, // R0.500, x1, EventObj type
    BarrierSE = 0x1E9990, // R0.500, x1, EventObj type
    FireFloorCross = 0x1E9991 // R0.500, x1, EventObj type
}

public enum AID : uint
{
    AutoAttack = 5092, // Boss->player, no cast, single-target

    DragonflyAvatar = 3712, // Boss->self, no cast, single-target
    ScorpionAvatar = 3713, // Boss->self, no cast, single-target
    BeetleAvatar = 3714, // Boss->self, no cast, single-target
    FallingLaughter = 3730, // MoonGana/SpiritGana->self, 9.7s cast, single-target
    ChandrahasSpawn = 3732, // Chandrahas->location, no cast, single-target
    BlindingBlade = 3743, // Boss->self, no cast, range 7+R cone
    TheSeeingLeft = 3744, // Boss->self, 1.2s cast, single-target
    TheSeeingRight = 3745, // Boss->self, 1.2s cast, single-target
    TheSeeingWings = 3746, // Boss->self, 1.2s cast, single-target
    Revengeance = 3747, // Boss->player, no cast, single-target
    Tapasya = 3748, // Boss->self, no cast, range 9+R 120-degree cone, knockback 2 away from source
    TapasyaFollowUp = 3749, // Helper->self, no cast, range 12 120-degree cone, knockback 2 away from source
    AtmaLinga = 3750, // Boss->self, no cast, range 40 circle
    SwiftLiberation = 3751, // Boss->self, 16.7s cast, single-target
    SwiftLiberationDash = 3752, // Boss/RavanaClone->location, no cast, width 8 rect charge
    SwiftLiberationVisual = 3753, // Boss->self, 2.7s cast, single-target
    SwiftLiberationRect = 3754, // Helper->self, 3.7s cast, range 44 width 8 rect
    LiberationSpread = 3755, // RavanaClone->player, no cast, range 12 circle
    FinalLiberation = 3756, // Boss->self, 16.7s cast, single-target
    FinalLiberationDash = 3757, // Boss/RavanaClone->location, no cast, width 8 rect charge
    LiberationDonut = 3758, // Boss->self, 2.7s cast, range 6-20 donut
    LiberationCircle = 3759, // Boss->self, 2.7s cast, range 15 circle, knockback 30 away from source
    BlessingOfFireVisual = 3760, // Boss->self, no cast, single-target
    WarlordShell = 3761, // Boss->self, 1.7s cast, single-target
    WarlordFlame = 3762, // Boss->self, no cast, range 40 circle, knockback 40 away from source
    BloodyFuller = 3763, // Boss->self, 4.7s cast, range 100 circle
    LaughingMoonFirst = 3764, // RavanaClone->location, no cast, range 40 width 0 rect
    Chandrahas = 3765, // ChandrahasHelper->self, no cast, range 40 circle
    TheRoseOfConviction = 3766, // Boss->self, no cast, single-target
    TheRoseOfConquest = 3767, // RavanasWill->self, no cast, range 6 circle
    PillarsOfHeaven = 3768, // Boss->self, 2.7s cast, range 40 circle, knockback 40 away from source
    LaughingRose = 3769, // Boss->player, no cast, range 6 circle
    Surpanakha = 3770, // Boss->self, no cast, range 40+R cone
    TheRoseOfHate = 3771, // Boss->self, 2.7s cast, range 40+R width 8 rect
    PreludeToLiberation = 3772, // Boss->self, 15.7s cast, range 15 circle
    PreludeToLiberationVisual = 3773, // Boss->self, 2.7s cast, single-target
    PreludeToLiberationRect = 3774, // Helper->self, no cast, range 40 width 8 rect
    PreludeToLiberationSpread = 3775, // RavanaClone->player, no cast, range 12 circle
    Liberation = 3776, // Boss->self, 15.7s cast, range 40+R 270-degree cone, knockback 10 away from source
    LiberationClone = 3777, // Boss/RavanaClone->self, no cast, range 12 circle
    LiberationCharge = 3778, // Boss/RavanaClone->self, 0.7s cast, range 44 width 16 rect
    PhaseVisual1 = 4761, // Helper->self, no cast, single-target
    LaughingMoon = 4767, // RavanaClone->location, no cast, range 40 width 0 rect
    BladesOfCarnageAndLiberation = 4986, // Boss->self, no cast, single-target
    Fire = 5017, // MoonGana->player, 0.7s cast, single-target
    Blizzard = 5018, // SpiritGana->player, 0.7s cast, single-target
    PreludeToLiberationLine = 5052, // Helper->self, 3.7s cast, range 40 width 8 rect
    LiberationDonutHelper = 5060, // Helper->self, 2.7s cast, range 6-20 donut
    FinalLiberationSpread = 5135, // RavanaClone->player, no cast, range 12 circle
    PhaseVisual2 = 5055, // Helper->self, no cast, single-target
    PhaseVisual3 = 5056 // Helper->self, no cast, single-target
}

public enum SID : uint
{
    Prey = 420, // Boss->player, extra=0x0
    DirectionalParry = 680, // Boss->Boss, extra=0x7/0xB/0xE
    BlessingOfEarth = 683, // Boss->Boss, extra=0x0
    BlessingOfFire = 684, // Boss->Boss, extra=0x0
    Fetters = 770 // Boss->player, extra=0x0
}

public enum IconID : uint
{
    LaughingRose = 32, // player
    Prey = 41, // player
    SwiftLiberation1 = 50, // player
    SwiftLiberation2 = 51, // player
    SwiftLiberation3 = 52, // player
    SwiftLiberation4 = 53, // player
    LiberationSpread = 57 // player
}

public enum TetherID : uint
{
    RavanasWill = 17 // RavanasWill->player
}

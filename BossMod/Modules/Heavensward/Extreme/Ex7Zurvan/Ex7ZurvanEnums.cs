namespace BossMod.Heavensward.Extreme.Ex7Zurvan;

public enum OID : uint
{
    BossP1 = 0x1930, // R7.440, x1
    BossP2 = 0x1931, // R5.270, x1
    SoarHelper = 0x1932, // R5.270, x3
    Helper = 0x1937, // R0.500, x10
    ExecratedWitHelper = 0x19A, // R0.500, x5
    ExecratedWill = 0x1933, // R3.600, x0 (spawn during fight)
    ExecratedWit = 0x1934, // R3.000, x0 (spawn during fight)
    ExecratedWile = 0x1935, // R3.000, x0 (spawn during fight)
    ExecratedThew = 0x1936, // R2.100, x0 (spawn during fight)
    PlatformE = 0x1EA28A, // R2.000, x1, EventObj type
    PlatformN = 0x1EA28B, // R2.000, x1, EventObj type
    PlatformW = 0x1EA28C, // R2.000, x1, EventObj type
    FlamingHalberdVoidzone = 0x1EA2A4, // R0.500, x0 (spawn during fight), EventObj type
    IcyVoidzone = 0x1EA2A5, // R0.500, x0 (spawn during fight), EventObj type
    SouthernCrossVoidzone = 0x1EA2A6, // R0.500, x0 (spawn during fight), EventObj type
    FireTower = 0x1EA2A7, // R0.500, x0 (spawn during fight), EventObj type
    IceTower = 0x1EA2A8 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttackBossP2 = 872, // BossP2->player, no cast, single-target
    AutoAttackAdds = 6498, // ExecratedThew/ExecratedWill->player, no cast, single-target
    MetalCutterP1 = 7743, // BossP1->self, no cast, range 30+R 90-degree cone
    FlareStar = 7246, // BossP1->self, 3.0s cast, single-target
    FlareStarAOE = 7247, // Helper->location, 3.6s cast, range 6 circle
    Purge = 7248, // BossP1->self, no cast, range 100 circle
    Eidos1 = 7249, // BossP2->self, no cast, single-target
    MetalCutterP2 = 7280, // BossP2->self, no cast, range 30+R 90-degree cone
    Soar = 7689, // BossP2->self, 5.0s cast, single-target
    TwinSpiritFirst = 7250, // SoarHelper->location, 5.0s cast, width 10 rect charge
    TwinSpiritSecond = 7251, // SoarHelper->location, 1.0s cast, width 10 rect charge
    FlamingHalberd = 7252, // Helper->location, no cast, range 12 circle
    DemonicDive = 7253, // BossP2->location, no cast, range 7 circle
    CoolFlame = 7254, // Helper->location, no cast, range 8 circle
    DemonsClaw = 7281, // BossP2->player, 3.0s cast, single-target
    WaveCannonShared = 7282, // BossP2->self, 5.0s cast, range 50+R width 10 rect
    Eidos2 = 7255, // BossP2->self, no cast, single-target
    IceAndFire = 7256, // BossP2->self, no cast, single-target
    BitingHalberd = 7257, // BossP2->self, 5.0s cast, range 50+R 270-degree cone
    TailEnd = 7258, // BossP2->self, 5.0s cast, range 15 circle
    Ciclicle = 7259, // BossP2->self, 5.0s cast, range 10-20 donut
    SouthernCross = 7260, // BossP2->self, 3.0s cast, single-target
    SouthernCrossAOE = 7261, // Helper->location, 3.5s cast, range 6 circle
    AddPhaseStart = 7262, // BossP2->self, no cast, single-target
    HardThrust = 7729, // ExecratedWill->player, no cast, single-target
    Berserk = 7730, // ExecratedWill->self, no cast, single-target
    MeracydianMeteor = 7267, // ExecratedWit->location, 20.0s cast, range 100 circle
    Comet = 7268, // ExecratedWitHelper->location, 2.0s cast, range 4 circle
    MeracydianFire = 7733, // ExecratedWile->player, no cast, single-target
    MeracydianFear = 7734, // ExecratedWile->self, 5.0s cast, range 100 circle
    Eidos3 = 7263, // BossP2->self, no cast, single-target
    AhuraMazda = 7264, // BossP2->self, no cast, range 100 circle
    InfiniteFire = 7271, // Helper->player, no cast, single-target
    InfiniteIce = 7272, // Helper->player, no cast, single-target
    WaveCannonSolo = 7283, // BossP2->self, 5.0s cast, range 50+R width 10 rect
    Tyrfing = 7277, // BossP2->player, 3.0s cast, single-target
    TyrfingAOE = 7278, // BossP2->player, no cast, single-target
    TyrfingFire = 7279, // BossP2->player, no cast, range 5 circle
    BrokenSeal = 7623, // BossP2->self, 3.0s cast, single-target
    SouthStar = 7273, // Helper->self, no cast, range 2 circle
    NorthStar = 7274, // Helper->self, no cast, range 2 circle
    SouthStarUnsoaked = 7275, // Helper->self, no cast, range 100 circle
    NorthStarUnsoaked = 7276, // Helper->self, no cast, range 100 circle
    SouthStarWrong = 7780, // Helper->self, no cast, range 2 circle
    NorthStarWrong = 7781, // Helper->self, no cast, range 2 circle
    Enrage = 7769, // BossP2->self, 10.0s cast, single-target
    EnrageAOE = 7768 // Helper->location, no cast, range 12 circle
}

public enum SID : uint
{
    InfiniteFire = 1143, // none->player, extra=0x0
    InfiniteIce = 1144 // none->player, extra=0x0
}

public enum IconID : uint
{
    FlamingHalberd = 44, // player
    DemonicDive = 62, // player
    CoolFlame = 23, // player
    WaveCannon = 14 // player
}

public enum TetherID : uint
{
    InfiniteAnguish = 1, // player->player
    InfiniteFire = 5, // player->player
    InfiniteIce = 8 // player->player
}

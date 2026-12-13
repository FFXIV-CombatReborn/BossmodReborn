namespace BossMod.Heavensward.Alliance.A31DeathgazeHollow;

public enum OID : uint
{
    Boss = 0x190F, // R=26.000
    Helper = 0x1911, // R=0.500
    FierceWind = 0x1912, // R=1.000
    VoidSprite = 0x1910, // R=2.000
    Actor1ea2e7 = 0x1EA2E7, // R=0.500
    Actor1ea273 = 0x1EA273, // R=2.000
    IceCrystal1 = 0x1EA233, // R=2.000
    IceCrystal2 = 0x1EA234, // R=2.000
    IceCrystal3 = 0x1EA235, // R=2.000
    IceCrystal4 = 0x1EA236, // R=2.000
    IceCrystal5 = 0x1EA237, // R=2.000
    IceCrystal6 = 0x1EA238, // R=2.000
    DeathSquare1 = 0x1EA239, // R=2.000
    DeathSquare2 = 0x1EA23A, // R=2.000
    DeathSquare3 = 0x1EA23B, // R=2.000
    DeathSquare4 = 0x1EA23C, // R=2.000
    DeathSquare5 = 0x1EA23D, // R=2.000
    DeathSquare6 = 0x1EA23E, // R=2.000
    DeathSquare7 = 0x1EA23F, // R=2.000
    DeathSquare8 = 0x1EA240, // R=2.000
}

public enum AID : uint
{
    Benediction = 6844, // Helper->location, 5.0s cast, range 6 circle
    BitingWind = 7317, // FierceWind->self, no cast, range 4 circle
    BoltOfDarkness1 = 7302, // Boss->self, 6.0s cast, single-target
    BoltOfDarkness2 = 7303, // Boss->self, 6.0s cast, single-target
    BoltOfDarkness3 = 7315, // Helper->self, 6.8s cast, range 31+R width 20 rect
    DarkII = 7318, // 50y 60° cone
    Doomsay = 7301, // Boss->self, 3.0s cast, range 100 circle
    Doomsay2 = 7300, // Boss->self, 3.0s cast, range 100 circle
    Ruin = 2214, // VoidSprite->player, 1.0s cast, single-target
    SpikeOfDarkness = 7761, // Boss->player, no cast, single-target
    VoidAeroII = 7308, // 1911->player, no cast, range 5 circle
    VoidAeroII3 = 7288, // Boss->self, 5.0s cast, single-target
    VoidAeroIII1 = 7290, // Boss->self, 3.0s cast, single-target
    VoidAeroIII2 = 7291, // Boss->self, 3.0s cast, single-target
    VoidAeroIIIAOE = 7309, // Helper->self, 6.0s cast, range 10 circle
    VoidAeroIIV = 7289, // Boss->self, 5.0s cast, single-target
    VoidAeroIVKB1 = 7292, // Boss->self, 2.5s cast, single-target
    VoidAeroIVKB2 = 7293, // Boss->self, 2.5s cast, single-target
    Unknown3 = 7310, // Helper->self, 6.0s cast, range 40 circle
    VoidAeroIV2 = 7311, // Helper->self, 3.0s cast, range 31+R width 60 rect
    VoidBlizzardIII1 = 7284, // Boss->self, 2.5s cast, single-target
    VoidBlizzardIII2 = 7285, // Boss->self, 2.5s cast, single-target
    VoidBlizzardIIIAOE = 7306, // Helper->self, 3.0s cast, range 40+R ?-degree cone
    VoidBlizzardIV1 = 7286, // Boss->self, 3.0s cast, single-target
    VoidBlizzardIV2 = 7287, // Boss->self, 3.0s cast, single-target
    VoidBlizzardIVAOE = 7307, // Helper->location, 5.0s cast, range 40 circle
    VoidDeath = 7312, // Helper->self, 9.0s cast, range 10 circle
    VoidDeathKB = 7313, // Helper->self, no cast, range 40 circle
    VoidDeathKB2 = 7314, // Helper->self, no cast, range 40 circle
    VoidDeath3 = 7294, // Boss->self, 8.4s cast, single-target
    Unknown4 = 7297, // Boss->self, no cast, single-target
    VoidDeathIV1 = 7298, // Boss->self, 3.0s cast, single-target
    VoidDeathIV2 = 7299, // Boss->self, 3.0s cast, single-target
    VoidDeathVisual = 7295, // Boss->self, 8.4s cast, single-target
}

public enum SID : uint
{
    Frostbite = 268, // Helper->player, extra=0x0
    Doom = 910, // Boss->player, extra=0x0
    Windburn = 269, // FierceWind->player, extra=0x0
    Bleeding = 273, // Helper->player, extra=0x0
    Heavy = 1107, // Helper->player, extra=0x50
}

public enum IconID : uint
{
    WindSpread = 70, // player->self
}

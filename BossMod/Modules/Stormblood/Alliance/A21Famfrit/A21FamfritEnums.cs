namespace BossMod.Stormblood.Alliance.A21Famfrit;

public enum OID : uint
{
    Montblanc = 0x239D, // R0.300, x1
    RamzaBasLexentale = 0x23E, // R0.500, x1
    Actor1ea2ef = 0x1EA2EF, // R0.500, x1, EventObj type
    Actor1ea1a1 = 0x1EA1A1, // R2.000, x3 (spawn during fight), EventObj type
    Boss = 0x225A, // R6.480, x1
    Helper = 0x18D6, // R0.500, x24 (spawn during fight), Helper type
    AncientEngraving = 0x1EA9EB, // R0.500, x0 (spawn during fight), EventObj type
    DarkEwer = 0x225B, // R2.400, x0 (spawn during fight)
    DarkRain = 0x225C, // R2.200, x0 (spawn during fight)
    Actor1ea7d5 = 0x1EA7D5, // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    BrinyCannonade1 = 11329, // Boss->self, 5.0s cast, single-target
    BrinyCannonade2 = 11333, // Helper->players, no cast, range 6 circle
    DarkCannonade1 = 11330, // Boss->self, 6.0s cast, single-target
    DarkCannonade2 = 11332, // Helper->player, no cast, single-target
    DarkeningDeluge = 11350, // Helper->location, 3.0s cast, range 8 circle
    DarkeningRainfall = 11327, // Boss->self, 3.0s cast, single-target
    DarkEwer = 11331, // Boss->self, 3.0s cast, single-target
    DarkRain1 = 11328, // Boss->self, 4.0s cast, single-target
    DarkRain2 = 11334, // Helper->self, 3.5s cast, range 8 circle
    Explosion = 11349, // DarkRain->self, 20.0s cast, range 80 circle
    Jet = 11348, // Helper->self, no cast, range 6 circle
    Materialize = 11347, // DarkEwer->self, 3.0s cast, range 6 circle
    TidePod = 11326, // Boss->player, 4.0s cast, single-target
    Tsunami1 = 11336, // Boss->self, 3.0s cast, single-target
    Tsunami2 = 11338, // Boss->self, 3.0s cast, single-target
    Tsunami3 = 11339, // Boss->self, 3.0s cast, single-target
    Tsunami4 = 11337, // Boss->self, 3.0s cast, single-target
    Tsunami5 = 11340, // Boss->self, no cast, single-target
    Tsunami6 = 11341, // Boss->self, no cast, single-target
    Tsunami7 = 11342, // Boss->self, no cast, single-target
    Tsunami8 = 11343, // Boss->self, no cast, single-target
    Tsunami9 = 11344, // Helper->self, 5.0s cast, range 40 circle, knockback 15, away from source
    Tsunami10 = 11345, // Helper->self, no cast, range 36+R 120-degree cone, knockback 15, source forward
    Tsunami11 = 11346, // Helper->self, no cast, range 36+R 120-degree cone
    UnknownAbility = 11335, // Boss->location, no cast, single-target
    WaterIV = 11325 // Boss->self, 4.0s cast, range 80 circle
}

public enum SID : uint
{
    TheHeatOfBattle = 365, // none->player, extra=0xA
    ReducedRates = 364, // none->player, extra=0x1E
    Invincibility = 1570, // none->player, extra=0x0
    Weakness = 43, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    BrinkOfDeath = 44, // none->player, extra=0x0
    MagicVulnerabilityUp = 658, // DarkRain->player, extra=0x1
    Dropsy = 289 // none->player, extra=0x0
}

public enum IconID : uint
{
    Icon198 = 198, // player->self
    Spreadmarker = 139, // player->self
    DoritoStack = 55 // player->self
}

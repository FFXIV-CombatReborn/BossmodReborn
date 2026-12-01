namespace BossMod.Stormblood.Extreme.Ex1Susano;

public enum OID : uint
{
    Boss = 0x1B9C, // R3.500, x1
    SusanoBig = 0x1B9D, // R0.000, x1
    Helper = 0x1BA1, // R0.500, x24
    Thunderhead = 0x1BA0, // R3.000, x0 (spawn during fight)
    ClashTrigger = 0x1BA2, // R1.000, x0 (spawn during fight)
    AmeNoMurakumo = 0x1C85, // R8.000, x0 (spawn during fight), Part type
    DarkLevin = 0x1B9F, // R1.000, x0 (spawn during fight)
    BladesShadow = 0x1EA479 // R2.000, x1, EventObj type
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    Assail = 8236, // Boss->player, no cast, single-target
    RasenKaikyoVisual = 8237, // Boss->self, 2.7s cast, single-target
    RasenKaikyo = 8238, // Helper->location, 2.7s cast, range 6 circle
    YataNoKagami = 8239, // Boss->player, no cast, single-target, knockback 20 away from source
    Brightstorm = 8240, // Boss->players, no cast, range 6 circle
    SheerForce = 8241, // Helper->self, no cast, range 40 circle
    AmeNoMurakumoRaidwide = 8242, // SusanoBig->self, no cast, range 40 circle
    Stormsplitter = 8243, // Boss->player, 5.0s cast, range 20+R width 4 rect
    TheHiddenGate = 8244, // Boss->self, no cast, single-target
    TheSealedGate = 8245, // AmaNoIwato->self, 15.0s cast, single-target
    Ukehi = 8246, // Boss->self, 4.0s cast, range 40 circle
    UkehiRepeat = 8247, // Boss->self, no cast, range 40 circle
    Seasplitter = 8248, // Helper->self, 2.7s cast, range 21 width 40 rect
    Seasplitter1 = 8249, // Helper->self, no cast, range 7 width 40 rect
    Seasplitter2 = 8250, // Helper->self, no cast, range 7 width 40 rect
    Seasplitter3 = 8251, // Helper->self, no cast, range 7 width 40 rect
    Levinbolt = 8252, // Helper->player, no cast, range 2 circle
    Electrocution = 8253, // Helper->self, no cast, range 20 width 40 rect
    Churn = 8254, // Helper->self, no cast, single-target
    ChurningDeep = 8255, // Helper->player, no cast, single-target
    YasakaniNoMagatama = 8256, // Boss->self, no cast, single-target
    ThePartingClouds = 8257, // Thunderhead->self, 2.7s cast, range 50+R width 10 rect
    Shock = 8260, // DarkLevin->self, no cast, range 6 circle
    AmeNoMurakumoRectAOE = 8588, // Helper->self, 3.7s cast, range 40 width 6 rect
    SusanoBigVisual = 8646, // SusanoBig->self, no cast, single-target
    AmeNoMurakumo = 8647, // SusanoBig->self, no cast, range 40 circle
    AmeNoMurakumoWipe = 9506, // AmeNoMurakumo->self, 23.7s cast, single-target
    SeasplitterVisual = 9661 // Helper->self, 2.6s cast, single-target
}

public enum SID : uint
{
    Paralysis = 216, // Thunderhead->player
    Churning = 1270, // Helper->player
    Clashing = 1271, // Boss->player
    FleshWound = 624, // Boss->player
    SlashingResistanceDownII = 1272 // Boss->player
}

public enum IconID : uint
{
    YataNoKagami = 23, // player
    Brightstorm = 62, // player
    Churn = 75 // player
}

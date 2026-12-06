namespace BossMod.Heavensward.Extreme.Ex6Sophia;

public enum OID : uint
{
    Boss = 0x1791, // R5.000, x1
    AionTeleos = 0x178C, // R5.000, x0 (spawn during fight)
    Barbelo = 0x1792, // R5.000, x1
    Demiurge2 = 0x1793, // R0.750, x0 (spawn during fight)
    Demiurge3 = 0x1794, // R0.750, x0 (spawn during fight)
    Demiurge1 = 0x1795, // R0.750, x0 (spawn during fight)
    Helper1 = 0x19A, // R0.500, x8
    Helper2 = 0x1B2, // R0.500, x21
    ArenaTilt = 0x1EA12C, // R2.000, x1, EventObj type
    RingOfPain = 0x1EA199 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttackDemi1 = 870, // Demiurge1->player, no cast, single-target
    AutoAttackDemi3 = 871, // Demiurge3->player, no cast, single-target
    AutoAttackDemi2 = 872, // Demiurge2->player, no cast, single-target
    AutoAttackBoss = 6595, // Boss->player, no cast, single-target
    RemoveLowerHead = 6531, // Boss->self, no cast, single-target
    RestoreLowerHead = 6532, // Boss->self, no cast, single-target

    Execute = 6570, // Boss->self, 5.0s cast, single-target
    Duplicate = 6571, // AionTeleos->Boss, 3.0s cast, single-target
    ThunderDonut = 6572, // Boss->self, 3.0s cast, range 5-15+R donut
    ExecuteDonut = 6573, // AionTeleos->self, 5.0s cast, range 5-15+R donut
    Aero = 6574, // Boss->self, 3.0s cast, range 5+R circle
    ExecuteAero = 6575, // AionTeleos->self, 5.0s cast, range 5+R circle
    ThunderCone = 6576, // Boss->self, 3.0s cast, range 15+R 90-degree cone
    ExecuteCone = 6577, // AionTeleos->self, 5.0s cast, range 15+R 90-degree cone
    DischordantDamnation1 = 6578, // Helper2->self, no cast, range 40 circle
    DischordantCleansing1 = 6579, // Helper2->player, no cast, single-target
    DischordantDamnation2 = 6580, // Helper2->self, no cast, range 40 circle
    DischordantCleansing2 = 6581, // Helper2->player, no cast, single-target
    DivineSpark = 6582, // Demiurge2->self, 4.0s cast, range 50 circle
    CureII = 6583, // Demiurge2->Boss, 2.0s cast, single-target
    GnosticRant = 6584, // Demiurge3->self, 4.0s cast, range 40+R 270-degree cone
    GnosticSpear = 6585, // Demiurge3->self, 3.0s cast, range 20+R width 4 rect
    RingOfPain = 6586, // Demiurge3->self, 3.0s cast, range 5 circle
    VerticalKenoma = 6587, // Demiurge1->self, 2.0s cast, single-target
    HorizontalKenoma = 6588, // Demiurge1->self, 2.0s cast, single-target
    Revengeance = 6589, // Helper2->player, no cast, single-target
    Infusion = 6536, // Demiurge1->player, 6.0s cast, width 10 rect charge
    CloudyHeavens = 6590, // Boss->self, 3.0s cast, range 50+R circle
    LightDewShort = 6591, // Barbelo->self, 2.0s cast, range 50+R width 18 rect
    LightDewLong = 6592, // Barbelo->self, 7.0s cast, range 50+R width 18 rect
    Onrush = 6593, // Boss->self, 3.0s cast, range 50+R width 16 rect
    Gnosis = 6594, // Barbelo->self, 3.0s cast, range 50+R circle
    ArmsOfWisdom = 6596, // Boss->player, 4.0s cast, single-target
    Cintamani = 6597, // Boss->self, no cast, range 45+R circle

    Quasar1 = 6510, // Boss->self, 2.7s cast, single-target
    ScalesOfWisdomStart = 6529, // Boss->self, no cast, range 60 circle
    QuasarKnockbackMicro = 6537, // Helper1->player, no cast, single-target
    Quasar2 = 6567, // Boss->self, 3.0s cast, single-target
    QuasarLight = 6568, // Helper2->location, 7.2s cast, range 1 circle
    QuasarHeavy = 6569, // Helper2->location, 7.2s cast, range 1 circle
    QuasarTilt = 6732, // Helper2->self, no cast, range 80 circle
    QuasarProximity1 = 6790, // Helper2->location, 5.0s cast, range 15 circle
    QuasarProximity2 = 6791, // Helper2->location, 5.0s cast, range 30 circle
    QuasarKnockbackShort = 6846, // Helper1->player, no cast, single-target
    QuasarKnockbackLong = 6847, // Helper1->player, no cast, single-target
    ScalesOfWisdomRaidwide = 6881, // Helper2->self, no cast, range 80+R circle

    Enrage = 6880 // Boss->self, no cast, range 45+R circle
}

public enum IconID : uint
{
    Pairs1 = 77, // player
    Pairs2 = 78 // player
}

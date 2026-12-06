namespace BossMod.Stormblood.Alliance.A22Belias;

public enum OID : uint
{
    TeleportationCrystal = 0x1EA9C1, // R2.000, x1, EventObj type
    Actor1ea1a1 = 0x1EA1A1, // R2.000, x7, EventObj type
    TeleportationCrystal1 = 0x1EA9BF, // R2.000, x1, EventObj type
    AncientClockworkDevice = 0x1EA9C8, // R2.000, x1, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    TeleportationCrystal2 = 0x1EA9C0, // R2.000, x1, EventObj type
    AncientClockworkDevice1 = 0x1EA9C9, // R2.000, x1, EventObj type
    Montblanc = 0x239D, // R0.300, x1
    RamzaBasLexentale = 0x23E, // R0.500, x1
    Boss = 0x22A4, // R5.100, x2
    Helper = 0x18D6, // R0.500, x24, Helper type
    Actor1ea9a4 = 0x1EA9A4, // R0.500, x0 (spawn during fight), EventObj type
    Actor22a6 = 0x22A6, // R1.500, x0 (spawn during fight)
    Gigas = 0x22A5, // R3.400, x0 (spawn during fight)
    Actor1ea9a5 = 0x1EA9A5, // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    CrimsonCyclone1 = 11490, // Boss->location, 5.0s cast, single-target
    CrimsonCyclone2 = 11491, // Helper->self, no cast, range 40+R width 20 rect
    CrimsonCyclone3 = 11492, // Helper->self, no cast, range 60+R width 20 rect
    CrimsonCyclone4 = 11615, // Boss->self, no cast, range 70+R width 20 rect
    Eruption = 11485, // Helper->location, 3.0s cast, range 8 circle
    Fire = 11483, // Boss->player, 4.0s cast, single-target
    FireIV = 11484, // Boss->self, 5.0s cast, range 90 circle
    GigasAutoAttack = 870, // Gigas->player, no cast, single-target
    Hellfire = 11496, // Boss->self, no cast, range 60 circle
    TheHandOfTime = 11493, // Boss->self, 5.0s cast, single-target
    TimeBomb1 = 11494, // Boss->self, 3.0s cast, single-target
    TimeBomb2 = 11495, // Helper->self, 2.0s cast, range 60 90-degree cone
    TimeEruptionVisual = 11486, // Boss->self, 3.0s cast, single-target
    TimeEruptionAOEFirst = 11487, // Helper->self, 5.0s cast, range 20 width 20 rect
    TimeEruptionAOESecond = 11488 // Helper->self, 8.0s cast, range 20 width 20 rect
}

public enum SID : uint
{
    Invincibility = 1570, // none->player, extra=0x0
    VulnerabilityUp = 202, // Helper/Boss->player, extra=0x1/0x2/0x3
    Slow1 = 1509, // Helper->player, extra=0x0
    Weakness = 43, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    Slow2 = 1568, // none->player, extra=0x1/0x2/0x3
    Burns = 530, // none->player, extra=0x1/0x2/0x3
    TemporalDisplacement = 1119, // none->player, extra=0x0
    TemporalBarrier = 1571, // none->player, extra=0x0
    VulnerabilityDown = 350 // none->Gigas, extra=0x0
}

public enum IconID : uint
{
    Icon198 = 198, // player->self
    Icon97 = 97, // player->self
    Icon102 = 102 // player->self
}

public enum TetherID : uint
{
    Tether5 = 5, // Actor22a6->player
    Tether78 = 78, // Actor22a6->player
    Tether14 = 14 // Gigas->Gigas
}

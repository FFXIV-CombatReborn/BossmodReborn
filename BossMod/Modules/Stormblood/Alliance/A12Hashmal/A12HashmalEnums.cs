namespace BossMod.Stormblood.Alliance.A12Hashmal;

public enum OID : uint
{
    Boss = 0x1F83, // R=6.000
    CommandTower1 = 0x18D6, // R=0.500
    LinaMewrilah = 0x23E, // R=0.500
    CommandTower2 = 0x1F86, // R=7.300
    SandSphere = 0x1F84,
    PennantstoneGolem = 0x1F85, // R=1.100
    ControlTowerObject = 0x1EA7DF, // R=0.500
    EarthHammerObject = 0x1EA7E1, // R=0.500
    TowerCollision = 0x1EA1A1, // R=2.000
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    ControlTower1 = 9665, // Boss->self, 3.0s cast, range 60 circle
    ControlTower2 = 9666, // CommandTower1->self, 4.0s cast, range 6 circle
    CommandTower3 = 9660, // Boss->self, 3.0s cast, range 60 circle
    CommandTower4 = 9838, // CommandTower1->self, 5.5s cast, range 10 circle

    EarthHammer = 9675, // Boss->self, 5.0s cast, single-target
    EarthShaker = 9672, // CommandTower1->self, 5.0s cast, range 60+R 60.000-degree cone
    ExtremeEdge1 = 9680, // Boss->self, 6.0s cast, range 60+R width 36 rect
    ExtremeEdge2 = 9678, // Boss->self, 6.0s cast, range 60+R width 36 rect
    FallingRock = 9683, // spread on cast targets
    FallingBoulder = 9682, // stack on cast target
    Hammerfall = 9676, // CommandTower1->self, 1.0s cast, range 40 circle
    Impact = 9671, // CommandTower1->self, no cast, range 60 circle
    JaggedEdge = 9677, // CommandTower1->location, 3.3s cast, range 8 circle
    Landwaster1 = 9669, // Boss->self, 5.0s cast, single-target
    Landwaster2 = 9670, // CommandTower1->self, 7.0s cast, range 60 circle
    QuakeIV = 9688, // Boss->self, 4.0s cast, range 60 circle
    RockCutter = 9687, // baited AoE
    Sanction1 = 9667, // Boss->self, no cast, range 60 circle
    Sanction2 = 9987, // Sanction, 60y circle
    SubmissionTower = 9837, // raidwide cast
    Summon = 9684, // Boss->self, 3.0s cast, single-target
    ToDust = 9673, // raidwide cast
    Towerfall1 = 9668, // CommandTower1->self, no cast, range 40+R width 10 rect
    Towerfall2 = 9674, // 40.5y line, 16y wide

    GolemAutoAttack = 872, // PennantstoneGolem->player, no cast, single-target
    Demolish = 9686, // PennantstoneGolem->self, 4.0s cast, range 60 circle
    Might = 9685, // PennantstoneGolem->self, no cast, single-target
}

public enum SID : uint
{
    BrinkOfDeath = 44, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    Weakness = 43, // none->player, extra=0x0
    FleshWound = 264, // Boss->player, extra=0x0
    TheHeatOfBattle = 365, // none->player, extra=0xA
    ThatWhichBindsUs = 361, // Spiritbonding speed is increased.
    ReducedRates = 364, // none->player, extra=0x1E
}

public enum IconID : uint
{
    Icon62 = 62,
    Icon120 = 120, // player->self
    Icon230 = 230, // player->self
}

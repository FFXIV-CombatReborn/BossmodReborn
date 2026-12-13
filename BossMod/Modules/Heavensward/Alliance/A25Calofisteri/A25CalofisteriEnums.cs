namespace BossMod.Heavensward.Alliance.A25Calofisteri;

public enum OID : uint
{
    Boss = 0x1661, // R=5.500
    CalofisteriHelper1 = 0x1B2, // R=0.500
    CalofisteriHelper2 = 0x138F, // R=0.500
    LurkingLock = 0x1667, // R=1.000
    Entanglement = 0x1668, // R=5.920
    GrandBijou = 0x1666, // R=1.430
    Bijou1 = 0x1665, // R=0.660
    Bijou2 = 0x1682,
    LivingLock1 = 0x1663, // R=3.600
    LivingLock2 = 0x1664, // R=3.600
    LivingLock3 = 0x1662, // R=3.600
}

public enum AID : uint
{
    AuraBurst = 6177, // Boss->self, no cast, range 60 circle
    BloodiedNail = 6175, // Boss->self, no cast, range 10+R ?-degree cone

    CoifChange1 = 6154, // Boss->self, no cast, single-target
    CoifChange2 = 6158, // Boss->self, no cast, single-target

    DancingMad = 6168, // Boss->self, no cast, single-target
    DancingMad1 = 6170, // Boss->self, no cast, range 60 circle
    DancingMad2 = 6171, // CalofisteriHelper2->self, no cast, range 60 circle

    DepthCharge = 6176, // Boss->location, 5.0s cast, width 10 rect charge

    EvilCurl = 6166, // LivingLock1->self, no cast, range 15 circle
    EvilSwitch = 6165, // LivingLock3->self, no cast, range 60+R width 18 rect
    EvilTress = 6167, // LivingLock2->self, no cast, range 12 circle

    Extension1 = 6162, // Boss->self, 3.0s cast, single-target
    Extension2 = 6163, // CalofisteriHelper1->location, 3.0s cast, range 6 circle

    FeintParticleBeam1 = 6439, // CalofisteriHelper1->location, 3.5s cast, range 3 circle
    FeintParticleBeam2 = 6440, // CalofisteriHelper1->location, no cast, range 3 circle

    Garrotte1 = 6407,
    Garrotte2 = 6174, // Garrote, 7.0s base cast

    Graft = 6172, // LurkingLock->self, 3.0s cast, range 5 circle

    Haircut1 = 6155, // Boss->self, 2.0s cast, range 60+R 180.000-degree cone
    Haircut2 = 6159, // Boss->self, 2.0s cast, range 60+R 180.000-degree cone

    ManaDrain = 6169, // Boss->self, no cast, single-target
    Penetration = 6178, // Boss->self, 5.0s cast, range 60 circle

    Recharge1 = 6437, // Bijou1->Boss, 30.0s cast, single-target
    Recharge2 = 6438, // GrandBijou->Boss, 60.0s cast, single-target

    SplitEnd1 = 6156, // Boss->self, no cast, range 20+R ?-degree cone
    SplitEnd2 = 6160, // Boss->self, no cast, range 20+R ?-degree cone

    Unknown1 = 6157, // Boss->self, no cast, single-target
    Unknown2 = 6173,
    Unknown3 = 6161, // Boss->self, no cast, single-target
}

public enum SID : uint
{
    Invincibility = 1570, // none->player, extra=0x0
    BrinkOfDeath = 44, // none->player, extra=0x0
    Fetters = 668, // Entanglement->player, extra=0x0
    FleshWound = 264, // Boss->player, extra=0x0
    VulnerabilityUp1 = 202, // Damage taken is increased.
    VulnerabilityUp2 = 714, // Damage taken is increased.
    Stun = 149, // Boss->player, extra=0x0
    Weakness = 43, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
}

public enum IconID : uint
{
    Nox = 197, // player->self
}

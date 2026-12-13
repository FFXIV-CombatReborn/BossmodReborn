namespace BossMod.Heavensward.Alliance.A11Cetus;

public enum OID : uint
{
    Boss = 0x13F7, // R=8.000
    Cetus = 0x13FB, // R=0.500
    Actor1401 = 0x1401, // R=8.000
    HybodusPup = 0x13F9, // R=1.950
    Hybodus = 0x13F8, // R=3.300
    Hydrocore = 0x13FA, // R=2.400
    Hydrosphere = 0xEEE, // R=1.600
    WaterPuddle = 0x1E9E3D, // R=0.500
}

public enum AID : uint
{
    AutoAttack1 = 872, // Boss->player, no cast, single-target
    AutoAttack2 = 870, // Hybodus->player, no cast, single-target

    BiteAndRun = 5166, // HybodusPup->player, 15.0s cast, width 5 rect charge
    BodySlam = 5158, // Boss->location, 4.0s cast, range 10 circle
    ElectricSwipe = 5156, // Boss->self, 2.5s cast, range 17+R 60.000-degree cone
    ElectricWhorl = 5161, // Boss->self, 4.0s cast, range 60 circle
    Expulsion = 5160, // Boss->self, 3.0s cast, range 6+R circle
    FeedingCall1 = 5163,
    FeedingCall2 = 5395,
    FeedingCall3 = 5164,
    Hydrobomb = 5162, // Cetus->self, no cast, range 10 circle
    Hydrocannon = 5155, // Boss->self, no cast, range 22+R width 6 rect
    Immersion = 5159, // Boss->self, 3.0s cast, range 80+R circle
    Jaws = 5165, // Hybodus->player, no cast, single-target
    Symbiosis = 5157, // Boss->self, 2.0s cast, single-target
    Water = 5168, // Hydrocore->player, 1.0s cast, single-target
}

public enum SID : uint
{
    Paralysis = 17, // Boss->player, extra=0x0
    Dropsy1 = 272, // none->player, extra=0x0
    Hover = 412, // Zu flies up out of reach and becomes untargetable
    Electrocution = 271, // Boss->player, extra=0x0
    Stun1 = 149, // none->player, extra=0x0
    Dropsy2 = 531, // Sustaining water damage over time.
    Throttle = 938, // none->player, extra=0x0
    VulnerabilityDown = 406, // none->Hydrocore, extra=0x4/0x3/0x2/0x1
    Windburn = 269, // Boss->player, extra=0x0
    Stun2 = 2, // Boss->player, extra=0x0
    Invincibility = 1570, // none->player, extra=0x0
}

public enum IconID : uint
{
    Icon20 = 20, // player->self
}

public enum TetherID : uint
{
    Tether3 = 3, // Hydrosphere->Hydrocore
}

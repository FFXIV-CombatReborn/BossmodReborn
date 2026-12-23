namespace BossMod.Shadowbringers.Extreme.Ex8DiamondWeapon;

public enum OID : uint
{
    Boss = 0x32DF, // R5.000-18.000, x1
    Helper = 0x233C, // R0.500, x32, mixed types
    ArticulatedBit = 0x32E1, // R1.200, x4 (spawn during fight)
    ArticulatedBitFist = 0x32E0, // R1.200, x4 (spawn during fight)
    Actor1ea1a1 = 0x1EA1A1, // R2.000, x1, EventObj type
    Exit = 0x1E850B // R0.500, x1, EventObj type
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    AutoAttackLine = 24520, // Helper->self, no cast, range 40 width 4 rect
    Jump = 24556, // Boss->self, no cast, single-target

    AdamantPurgeRight = 24474, // Boss->self, 3.7s cast, single-target
    AdamantPurgeLeft = 24475, // Boss->self, 4.0s cast, single-target
    AdamantPurgeRightBits = 24476, // Boss->self, 4.0s cast, single-target
    AdamantPurgeLeftBits = 24477, // Boss->self, 4.0s cast, single-target
    AdamantPurgeRightHomingLaser = 24482, // Boss->self, 4.0s cast, single-target
    AdamantPurgeLeftHomingLaser = 24483, // Boss->self, 3.7s cast, single-target
    AdamantPurgeRightDiamondFlash = 24484, // Boss->self, 3.7s cast, single-target
    AdamantPurgeLeftDiamondFlash = 24485, // Boss->self, 4.0s cast, single-target
    ClawSwipeRightVisual = 24478, // Boss->self, no cast, single-target
    ClawSwipeLeftVisual = 24479, // Boss->self, no cast, single-target
    ClawSwipeRight = 24514, // Helper->self, 0.5s cast, range 22 width 42 rect
    ClawSwipeLeft = 24515, // Helper->self, 0.5s cast, range 22 width 42 rect
    HomingLaserVisual = 24480, // Boss->self, no cast, single-target
    HomingLaser = 24516, // Helper->player, 0.7s cast, range 5 circle
    DiamondFlash = 24481, // Boss->self, no cast, range 40 width 6 rect

    DiamondRainVisual = 24487, // Boss->self, 4.7s cast, single-target
    DiamondRain = 24521, // Helper->self, no cast, range ? circle
    PhotonBurstVisual = 24488, // Boss->self, 4.7s cast, single-target
    PhotonBurst = 24522, // Helper->player, 5.7s cast, range 60 circle

    CodeChiXiStigma = 24493, // Boss->self, 3.7s cast, single-target
    CodeChiXiStigmaVisual1 = 24555, // Helper->self, no cast, single-target
    CodeChiXiStigmaVisual2 = 24510, // Boss->self, no cast, single-target
    FistVisual = 24490, // ArticulatedBitFist->location, no cast, single-target
    FistReturn = 24573, // ArticulatedBitFist->location, no cast, single-target
    DiamondShot = 24512, // ArticulatedBitFist->player, no cast, single-target
    AuriCycloneVisual = 24505, // Boss->self, 4.6s cast, single-target
    AuriCycloneJump1 = 24506, // Boss->location, no cast, single-target
    AuriCycloneJump2 = 24507, // Boss->location, no cast, single-target
    AuriCyclone1 = 24529, // Helper->self, 5.6s cast, range 5 circle
    AuriCyclone2 = 24530, // Helper->self, 7.1s cast, range 5 circle
    AirshipsBaneVisual = 24574, // Boss->location, 3.2s cast, single-target
    AirshipsBane = 24531, // Helper->self, 4.2s cast, range 42 width 22 rect
    RestoringArmor = 24494, // Boss->self, no cast, single-target

    Outrage = 24508, // Boss->self, 4.7s cast, range 45 circle
    AuriDoomstead = 24509, // Boss->player, 5.0s cast, range 5 circle
    AuriArtsJump = 24661, // Boss->location, no cast, single-target
    AuriArtsZigZag = 24568, // Boss->location, 6.7s cast, single-target
    AuriArtsZigZag2 = 24495, // Boss->location, 6.7s cast, single-target
    AuriArtsZigZagEnd = 24497, // Boss->location, no cast, single-target
    AuriArtsHangEnd = 24499, // Boss->self, no cast, single-target
    AuriArtsSlamJump = 24500, // Boss->location, no cast, single-target
    AuriArtsSlamDash = 24496, // Boss->location, no cast, single-target
    AuriArtsSlamLand = 24502, // Boss->location, no cast, single-target
    AuriArtsDashFirst = 24921, // Helper->location, 0.2s cast, width 10 rect charge
    AuriArtsDash = 24525, // Helper->location, 0.2s cast, width 10 rect charge
    AuriArtsDashVisual1 = 24569, // Boss->location, no cast, single-target
    AuriArtsDashVisual2 = 24570, // Boss->location, no cast, single-target
    AuriArtsDashEnd = 24879, // Boss->location, no cast, single-target
    AuriArtsHang = 24498, // Boss->location, 1.7s cast, single-target
    AuriArtsSlam = 24501, // Boss->self, 4.9s cast, single-target
    AuriArtsLine = 24526, // Helper->self, 0.1s cast, range 50 width 10 rect
    AuriArtsCircle = 24527, // Helper->self, 0.8s cast, range 16 circle
    VerticalCleaveVisual = 24503, // Boss->self, 2.0s cast, single-target
    VerticalCleave = 24528, // Helper->self, 3.7s cast, range 45 circle, knockback

    ArticulatedBits = 24489, // Boss->self, 4.0s cast, single-target
    ArticulatedBits2 = 24513, // Boss->self, 4.0s cast, single-target
    AetherialBullet = 24491, // ArticulatedBit->self, 3.0s cast, range 40 width 5 rect
    FloodRayVisual = 24486, // Boss->self, 12.0s cast, single-target
    FloodRay = 24519, // Boss->self, no cast, range 40 cone
    FloodRayEnrageVisual = 24557, // Boss->self, 10.0s cast, single-target
    FloodRayEnrage = 24558, // Boss->self, no cast, range 40 cone
    DiamondShrapnelVisual = 24492, // Boss->self, 4.0s cast, single-target
    DiamondShrapnelFirst = 24523, // Helper->self, 6.0s cast, range 8 circle
    DiamondShrapnelRest = 24524, // Helper->self, no cast, range 8 circle
    AdamantSphere = 24900, // Boss->self, 4.0s cast, single-target
    Burst = 24517, // Helper->self, no cast, range 3 circle
    BigBurst = 24518 // Helper->self, no cast, range 100 circle
}

public enum SID : uint
{
    SystemLock = 2578, // none->player, extra=0x0
    MagicVulnerabilityUp = 658, // Helper->player, extra=0x1-0x8
    VulnerabilityUp = 1789 // Helper->player, extra=0x1
}

public enum IconID : uint
{
    FloodRay1 = 79, // player
    FloodRay8 = 86, // player
    PhotonBurst = 87, // player
    DiamondShrapnel = 197, // player
    AuriDoomstead = 243 // player
}

public enum TetherID : uint
{
    FistSamePlatform = 57, // ArticulatedBitFist->player
    FistOtherPlatform = 1 // ArticulatedBitFist->player
}

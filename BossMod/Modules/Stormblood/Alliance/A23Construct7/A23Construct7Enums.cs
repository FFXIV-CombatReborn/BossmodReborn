namespace BossMod.Stormblood.Alliance.A23Construct7;

public enum OID : uint
{
    AncientClockworkDevice = 0x1EA9CB, // R2.000, x1, EventObj type
    Actor1ea1a1 = 0x1EA1A1, // R2.000, x6 (spawn during fight), EventObj type
    TeleportationCrystal = 0x1EA9C4, // R2.000, x1, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    Montblanc = 0x239D, // R0.300, x1
    RamzaBasLexentale = 0x23E, // R0.500, x1
    Helper = 0x18D6, // R0.500, x24 (spawn during fight), mixed types
    Construct = 0x225D, // R4.200, x1
    LooseCog = 0x225E, // R8.700, x0 (spawn during fight)
    CrudeScrawling = 0x1EA9ED, // R0.500, x0 (spawn during fight), EventObj type
    Actorb84 = 0xB84, // R0.500, x0 (spawn during fight)
    Missile = 0x225F, // R1.300, x0 (spawn during fight)
    Construct711 = 0x22A3, // R3.150, x0 (spawn during fight)
    Construct713 = 0x2260, // R3.150, x0 (spawn during fight)
    Construct712 = 0x22A2, // R3.150, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 872, // Construct/Construct711/Construct712/Construct713->player, no cast, single-target
    Accelerate = 11365, // Construct->players, 8.0s cast, range 6 circle
    AnnihilationMode = 11353, // Construct->self, 10.0s cast, single-target
    Compress1 = 11356, // Construct->self, 2.5s cast, range 100+R width 7 rect
    Compress2 = 11357, // Construct->self, 2.5s cast, range 100 width 7 cross
    ComputationMode = 11351, // Construct->self, 5.0s cast, single-target
    Destroy1 = 11354, // Construct->player, 5.0s cast, single-target
    Destroy2 = 11377, // Construct->player, 5.0s cast, single-target
    Dispose1 = 11359, // Construct->self, 7.0s cast, range 100+R 60-degree cone
    Dispose2 = 11360, // Construct->self, no cast, range 100+R 60-degree cone
    Dispose3 = 11497, // Boss->self, 7.0s cast, range 100+R 90-degree cone
    Dispose4 = 11498, // Boss->self, no cast, range 100+R 90-degree cone
    DivideByThree = 11466, // Construct->self, 10.0s cast, range 100 circle
    DivideByFour = 11468, // Construct->self, 10.0s cast, range 100 circle
    DivideByFive = 11469, // Construct->self, 10.0s cast, range 100 circle
    Ignite1 = 11366, // Construct->self, 3.0s cast, range 100+R width 20 rect
    Ignite2 = 11367, // Helper/Construct7->players, no cast, range 10 circle
    Incinerate1 = 11364, // Construct->self, 5.0s cast, range 100 circle
    Incinerate2 = 11464, // Construct->self, 10.0s cast, range 100 circle
    Incinerate3 = 11612, // Construct->self, 5.0s cast, range 100 circle
    Incinerate4 = 11613, // Construct->self, 10.0s cast, range 100 circle
    Indivisible = 11470, // Construct->self, 10.0s cast, range 100 circle
    Lithobrake1 = 11368, // Construct->self, 5.0s cast, range 100 circle
    Lithobrake2 = 11550, // Helper->self, 5.0s cast, range 100 circle, damage falloff
    Pulverize1 = 11361, // Construct->self, 7.0s cast, range 15 circle
    Pulverize2 = 11362, // Helper/Construct7->location, 4.0s cast, range 12 circle
    Subtract = 11372, // Construct->self, 5.0s cast, range 100 circle
    Tartarus = 11363, // Construct->Helper, no cast, range 100 circle, knockback 20
    TartarusMode = 11352, // Construct->self, 5.0s cast, single-target
    Ventilate = 11369, // Construct->self, 10.0s cast, range 8 circle, knockback 2
    UnknownAbility1 = 11370, // Construct->self, no cast, single-target
    UnknownAbility2 = 11371, // Construct->self, no cast, single-target
    Triboelectricity = 11373, // LooseCog->self, no cast, range 8 circle
    BallisticMissile = 11442, // Construct712->self, 6.0s cast, single-target
    MissileExplosion = 11375, // Missile->self, no cast, range 3 circle
    Ferrofluid = 11555, // Construct713->self, 6.0s cast, single-target
    AccelerationBombCast = 11556, // Construct711->self, 6.0s cast, single-target
    Magnetism = 11557, // Helper->self, no cast, range 100 circle, attract 10 between tethered players
    Ultramagnetism = 11558, // Helper->self, no cast, range 1 circle
    AccelerationBombDetonate = 11559 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    AnnihilationMode = 1564, // Construct->player/Construct, extra=0x0
    BrinkOfDeath = 44, // none->player, extra=0x0
    ComputationBoost = 1565, // none->player, extra=0x1/0x2/0x3/0x4
    ComputationError = 1566, // none->player, extra=0x1/0x2
    ComputationMode = 1562, // Construct->Helper/Construct/player, extra=0x0
    DamageDown = 696, // Construct/Helper/Missile->player, extra=0x0
    DownForTheCount = 783, // Construct->player, extra=0xEC7
    Hover = 1515, // none->LooseCog, extra=0x1F4
    HPBoost1 = 1558, // none->player, extra=0x0
    HPBoost2 = 1559, // none->player, extra=0x0
    HPBoost3 = 1560, // none->player, extra=0x0
    HPBoost4 = 1561, // none->player, extra=0x0
    HPPenalty = 1557, // Construct->player, extra=0x9
    Invincibility = 1570, // none->player, extra=0x0
    Minimum = 438, // Boss->player, extra=0xF
    Paralysis = 17, // LooseCog->player, extra=0x0
    Stun = 149, // none->player, extra=0x0
    TartarusMode = 1563, // Construct->Helper/Construct, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    Weakness = 43, // none->player, extra=0x0
    PositiveCharge = 698, // none->player, extra=0x0
    NegativeCharge = 699, // none->player, extra=0x0
    AccelerationBomb = 1384 // none->player, extra=0x0
}

public enum IconID : uint
{
    Icon100 = 100, // player->self
    Icon136 = 136, // player->self
    Icon137 = 137, // player->self
    Icon138 = 138, // player->self
    PositiveCharge = 48, // player->self
    NegativeCharge = 49, // player->self
    AccelerationBomb = 75, // player->self
    Tankbuster = 218 // player->self
}

public enum TetherID : uint
{
    Polarity = 38 // player->player
}

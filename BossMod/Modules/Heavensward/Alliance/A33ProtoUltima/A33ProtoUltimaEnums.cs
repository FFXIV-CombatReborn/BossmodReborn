namespace BossMod.Heavensward.Alliance.A33ProtoUltima;

public enum OID : uint
{
    Boss = 0x1967, // R=6.000
    ProtoUltimaHelper = 0x196A, // R=0.500
    ProtoUltimaHelper2 = 0x196C, // R=1.500
    AllaganDreadnaught = 0x196B, // R=3.000
    ProtoBit = 0x1968, // R=0.600
    AetherCollector = 0x1969, // R=1.000
}

public enum AID : uint
{
    BossAutoAttack = 7573, // Boss->players, no cast, range 2 circle
    AllaganDreadnaughtAutoAttack = 872, // AllaganDreadnaught->player, no cast, single-target
    AetherBend = 7577, // Boss->self, no cast, range 8+R circle
    AetherialAbsorbption = 7590, // AetherCollector->Boss, no cast, single-target
    AetherialPool = 7587, // ProtoUltimaHelper->self, 3.5s cast, range 32 circle
    AetherochemicalFlare = 7762, // Boss->self, 5.0s cast, range 40+R circle
    AetherochemicalLaser1 = 7574, // Boss->self, 3.3s cast, range 65+R width 8 rect
    AetherochemicalLaser2 = 7575, // Boss->self, 3.0s cast, range 65+R width 8 rect
    AetherochemicalLaser3 = 7576, // Boss->self, 3.0s cast, range 65+R width 8 rect
    CitadelBuster1 = 7579, // Boss->self, no cast, range 65+R width 10 rect
    CitadelBuster2 = 7595, // ProtoUltimaHelper->self, 2.5s cast, range 65+R width 10 rect
    DiffractiveLaser = 7594, // Boss->self, no cast, range 12+R ?-degree cone
    DiffractiveLaser2 = 7583, // 20.6y 60° cone
    Eikonizer = 7597, // ProtoUltimaHelper->self, no cast, range 40 circle
    FlareStar = 7588, // ProtoUltimaHelper->self, 7.0s cast, range 31+R circle
    LightPillar = 7578, // Boss->self, no cast, single-target
    LightPillar2 = 7589, // 3y circle
    LightPillar3 = 7592, // Light Pillar, 3y circle
    Rotoswipe = 4556, // AllaganDreadnaught->self, 3.0s cast, range 8+R 120.000-degree cone
    IntegratedAetheromodulator = 7582, // 12–15.6y donut
    Supernova1 = 7581, // Boss->self, 6.0s cast, range 40+R circle
    SupernovaEnrage = 7593, // Boss->self, 60.0s cast, range 40+R circle
    SupernovaEnrageRepeat = 7764, // Supernova, 40y circle + hitbox
    Touchdown = 7580, // Boss->self, no cast, range 6+R circle
    WreckingBall = 4557, // AllaganDreadnaught->location, 4.0s cast, range 8 circle
    UnknownWeaponskill1 = 7584, // Boss->self, no cast, single-target
    UnknownWeaponskill2 = 7585, // Boss->self, no cast, single-target
    UnknownWeaponskill3 = 7586, // Boss->self, no cast, single-target
    UnknownWeaponskill4 = 7596, // ProtoUltimaHelper2->self, no cast, range 8 circle
}

public enum IconID : uint
{
    Icon62 = 62, // ProtoUltimaHelper2->self
    Nox = 197, // player->self
}

public enum TetherID : uint
{
    Tether12 = 12, // AetherCollector->Boss
}

public enum SID : uint
{
    _Gen_Slow = 9, // Boss->player, extra=0x0
    _Gen_Weakness = 43, // none->player, extra=0x0
    _Gen_Transcendent = 418, // none->player, extra=0x0
}

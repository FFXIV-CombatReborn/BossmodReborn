namespace BossMod.Shadowbringers.Savage.E10SShadowkeeper;

public enum OID : uint
{
    Boss = 0x3069, // R6.300, x1
    ShadowSlash = 0x3068, // R6.300, x4
    ShadowImplosion = 0x306A, // R6.300, x5
    ShadowClone = 0x306B, // R4.500, x4 (spawn during fight)
    BossShadow = 0x306C, // R1.000, x0 (spawn during fight)
    ShadowOfAHero = 0x306D, // R0.500, x0 (spawn during fight)
    Flameshadow = 0x306E, // R1.500, x0 (spawn during fight), casts Shadefire
    Shadefire = 0x306F, // R1.300, x0 (spawn during fight), casts Flameshadow
    Helper = 0x233C
}

public enum AID : uint
{
    AutoAttack = 23306, // Boss->player, no cast, single-target
    BossMove = 23304, // Boss->location, no cast, single-target

    DeepshadowNova1 = 22246, // Boss->self, 5.0s cast, single-target
    DeepshadowNovaAOE1 = 22247, // Helper->self, 5.5s cast, range 80 circle
    DeepshadowNova2 = 22334, // Boss->self, 5.0s cast, single-target
    DeepshadowNova3 = 22335, // Boss->self, 5.0s cast, single-target
    DeepshadowNovaAOE2 = 22336, // Helper->self, 5.5s cast, range 100 circle

    GigaSlash1 = 22248, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    GigaSlash2 = 22249, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    GigaSlashVisual1 = 22250, // Boss->self, 6.0s cast, single-target
    GigaSlash3 = 22251, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    GigaSlash4 = 22252, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    GigaSlashVisual2 = 22253, // Boss->self, 6.0s cast, single-target
    Implosion1 = 22254, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone
    Implosion2 = 22255, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone
    ImplosionVisual1 = 22256, // Boss->self, 6.0s cast, single-target
    Implosion3 = 22257, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone
    Implosion4 = 22258, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone
    ImplosionVisual2 = 22259, // Boss->self, 6.0s cast, single-target
    GigaSlashVisual3 = 22260, // Boss->self, 6.0s cast, single-target
    GigaSlash5 = 22263, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    GigaSlashVisual4 = 22264, // Boss->self, 6.0s cast, single-target
    GigaSlash6 = 22267, // ShadowSlash->self, 6.0s cast, range 70 180-degree cone
    ImplosionVisual3 = 22268, // Boss->self, 6.0s cast, single-target
    Implosion5 = 22271, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone
    ImplosionVisual4 = 22272, // Boss->self, 6.0s cast, single-target
    Implosion6 = 22275, // ShadowImplosion->self, 6.0s cast, range 70 180-degree cone

    ShadowServant1 = 22276, // Boss->self, 3.0s cast, single-target
    ShadowServant2 = 22277, // Boss->self, 3.0s cast, single-target
    GigaSlashServant1 = 22281, // ShadowSlash->self, 4.0s cast, range 70 180-degree cone
    GigaSlashServant2 = 22285, // ShadowSlash->self, 4.0s cast, range 70 180-degree cone
    ImplosionServant1 = 22289, // ShadowImplosion->self, 4.0s cast, range 70 180-degree cone
    ImplosionServant2 = 22293, // ShadowImplosion->self, 4.0s cast, range 70 180-degree cone
    GigaSlashServantVisual1 = 23340, // Boss->self, 12.0s cast, single-target
    GigaSlashServantVisual2 = 23341, // Boss->self, 12.0s cast, single-target
    ImplosionServantVisual1 = 23342, // Boss->self, 12.0s cast, single-target
    ImplosionServantVisual2 = 23343, // Boss->self, 12.0s cast, single-target

    DistantScream = 22294, // Helper->self, 5.5s cast, range 80 circle, knockback 16 away from source
    ThroneOfShadow = 22295, // Helper->self, 6.5s cast, range 16 circle

    ShadowCleave = 22296, // Boss->self, 7.0s cast, single-target
    ShadowCleaveAOE = 22297, // Helper->player, no cast, range 100 30-degree cone
    SwathOfSilence = 22298, // ShadowOfAHero->self, no cast, range 8 cone
    SwathOfSilenceTeleport = 23487, // ShadowOfAHero->self, 2.5s cast, range 8 cone
    ShadowkeeperTeleport = 22304, // Boss->self, 4.0s cast, single-target

    Dualspell = 22330, // Boss->self, 8.0s cast, single-target
    BlightingBlitz = 22331, // Helper->ShadowOfAHero, 8.0s cast, single-target
    BlightingBurstFirst = 22332, // Helper->player, 8.0s cast, range 6 circle
    BlightingBurstRepeat = 22333, // Helper->player, no cast, range 6 circle
    ShadowHitByBlightingBlitz = 22300, // Helper->player, no cast, single-target
    ShadowHitByBlightingBurst = 22303, // Helper->self, no cast

    PitchBogVisual = 22305, // Boss->self, 5.0s cast, single-target
    PitchBog = 22306, // Helper->self, 5.0s cast, range 6 circle
    StolenShadow = 22307, // Helper->self, no cast, range 6 circle

    UmbraSmash = 23466, // Boss->player, 4.0s cast, single-target
    UmbraSmashRepeat = 22308, // Boss->player, no cast, single-target
    ShadowsEdgeVisual = 23308, // Boss->self, 4.0s cast, single-target
    ShadowsEdge = 22309, // Boss->player, no cast, range 50 width 8 rect
    DarknessUnleashedVisual = 23310, // Boss->self, 4.0s cast, single-target
    DarknessUnleashed = 22310, // Boss->player, no cast, range 8 circle

    SpawnShadow = 22311, // Boss->self, 4.0s cast, single-target
    ShadowWarrior = 22329, // Boss->self, 3.0s cast, single-target
    BarbsOfAgony1 = 22314, // ShadowClone->self, 5.0s cast, range 70 180-degree cone
    BarbsOfAgonyVisual = 22339, // ShadowClone->self, 5.0s cast, single-target
    BarbsOfAgony2 = 23334, // ShadowImplosion->self, 6.0s cast, range 60 180-degree cone
    BarbsOfAgony3 = 23335, // ShadowImplosion->self, 5.0s cast, range 60 180-degree cone

    FadeToShadow = 22315, // Boss->self, 4.0s cast, single-target
    CloakOfShadowsVisual1 = 22316, // ShadowClone->self, 5.0s cast, single-target
    CloakOfShadowsVisual2 = 22317, // ShadowClone->self, 10.0s cast, single-target
    CloakOfShadows1 = 23313, // Helper->self, 7.5s cast, range 20 circle
    CloakOfShadows2 = 23314, // Helper->self, 12.5s cast, range 20 circle
    CloakOfShadows3 = 23315, // Helper->self, 7.5s cast, range 20 circle
    CloakOfShadows4 = 23316, // Helper->self, 12.5s cast, range 20 circle

    ShackledTogether = 22318, // Boss->self, 3.0s cast, single-target
    SearingShackle = 22319, // Helper->player, no cast, single-target
    ShackledApart = 23468, // Boss->self, 3.0s cast, single-target

    UmbralOrbs1 = 22320, // Boss->self, 3.0s cast, single-target
    UmbralOrbs2 = 22321, // Boss->self, 3.0s cast, single-target
    Shadefire = 22322, // Flameshadow->player, no cast, range 6 circle
    Flameshadow = 22323, // Shadefire->player, no cast, range 6 circle

    Voidgate = 22324, // Boss->self, 4.0s cast, single-target
    VoidgateAmplifier = 23503, // Boss->self, 4.0s cast, single-target
    VoidPulse = 22325, // Helper->self, 4.0s cast, range 100 circle

    ShadowyEruptionVisual1 = 22326, // Boss->self, 5.0s cast, single-target
    ShadowyEruptionVisual2 = 22327, // Boss->self, 5.0s cast, single-target
    ShadowyEruption = 22328, // Helper->self, 3.0s cast, range 6 circle

    DoomArc = 22337, // Boss->self, 10.0s cast, single-target, enrage
    DoomArcAOE = 22338 // Helper->self, no cast, range 100 circle
}

public enum SID : uint
{
    Shadowed = 2423, // Helper->player, extra=0x0
    ServantOfShadow1 = 2420, // Boss->player, extra=0x0
    ServantOfShadow2 = 2421, // Boss->player, extra=0x0
    ServantOfShadow3 = 2422, // Boss->player, extra=0x0
    Bind = 2518, // Boss->player, extra=0x0
    SlashingResistanceDown = 2508, // Boss->player, extra=0x1/0x2/0x3/0x4
    Hover = 1515 // none->Flameshadow/Shadefire, extra=0xBE
}

public enum IconID : uint
{
    EdgeOrUnleashed = 16, // player->self
    ShadowNumber1 = 79, // ShadowOfAHero->self
    ShadowNumber2 = 80, // ShadowOfAHero->self
    ShadowNumber3 = 81, // ShadowOfAHero->self
    Dualspell = 100 // player->self
}

public enum TetherID : uint
{
    ShadowWarrior = 131, // player/Boss->Boss/ShadowClone
    ShadowOfAHero = 132 // ShadowOfAHero->player
}

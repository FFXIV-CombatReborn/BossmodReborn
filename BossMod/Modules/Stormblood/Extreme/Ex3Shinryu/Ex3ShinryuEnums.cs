namespace BossMod.Stormblood.Extreme.Ex3Shinryu;

public enum OID : uint
{
    Boss = 0x1F5A, // R=22.000
    Tail = 0x1F87, // R=17.940
    Cocoon = 0x1F88, // R=3.000
    Ginryu = 0x1F89, // R=1.800
    Icicle = 0x1F8B, // R=2.500
    EyeOfTheStorm = 0x1F8C, // R=1.000
    WormsHeart = 0x1F8D, // R=5.000
    LeftWing = 0x1F8E, // R=10.000
    RightWing = 0x1F8F, // R=10.000
    Hakkinryu = 0x1F90, // R=3.600
    MassiveCocoon = 0x1F91, // R=6.000
    Reiryu = 0x1F92, // R=2.000
    Helper = 0x1FA7, // R=0.500
    Helper2 = 0x1FA8, // R=0.500
    LeftWingP3 = 0x1FA9, // R=11.200
    RightWingP3 = 0x1FAA, // R=11.200
    Platform = 0x1EA1A1, // R=2.000
    WaterSpout = 0x1E8536, // R=2.000
    WaterPuddle = 0x1E950D // R=0.500
}

public enum AID : uint
{
    AutoAttack = 9720, // RightWing/LeftWing/LeftWingP3/RightWingP3->player, no cast, single-target
    EarthenFuryVisual = 9725, // Boss->self, 10.0s cast, single-target
    EarthenFury = 9694, // Helper->self, 10.0s cast, range 60 circle
    EarthenFurySmash = 9742, // Helper->self, 10.0s cast, range 20 width 20 rect
    TidalWaveVisual = 9721, // Boss->self, 10.0s cast, single-target
    TidalWave = 9690, // Helper->self, 10.0s cast, range 80+R width 60 rect
    HellfireVisual = 9722, // Boss->self, 10.0s cast, single-target
    Hellfire = 9691, // Helper->self, 10.0s cast, range 60 circle
    JudgmentBoltVisual = 9723, // Boss->self, 10.0s cast, single-target
    JudgmentBolt = 9692, // Helper->self, 10.0s cast, range 60 circle
    DiamondDustVisual = 9724, // Boss->self, 10.0s cast, single-target
    DiamondDust = 9693, // Helper->self, 10.0s cast, range 60 circle
    AerialBlastVisual = 9726, // Boss->self, 10.0s cast, single-target
    AerialBlast = 9695, // Helper->self, 10.0s cast, range 60 circle
    SuperCyclone = 9740, // Helper->self, 0.5s cast, range 90 circle
    BurningChains = 9730, // Helper->self, no cast
    TailSlap1 = 9698, // Tail->self, 3.0s cast, range 40 width 20 rect
    TailSlap2 = 9741, // Tail->self, 3.0s cast, range 40 width 20 rect
    TailSlapTile = 9699, // Tail->self, no cast, single-target
    LevinboltVisual = 9706, // RightWing->self, 8.0s cast, single-target
    Levinbolt = 9707, // Helper->players, no cast, range 5 circle
    HypernovaVisual = 9704, // RightWing->self, 8.0s cast, single-target
    Hypernova = 9705, // Helper/Helper2->players, no cast, range 8 circle
    SummonIcicle = 9710, // LeftWing->self, 4.0s cast, single-target
    IcicleImpact = 9711, // Icicle->self, no cast, range 6 circle
    Spikesicle = 9712, // Icicle->self, 2.5s cast, range 62+R width 10 rect
    IceStormVisual = 9713, // LeftWing->self, 6.0s cast, single-target
    IceStorm = 9714, // Helper/Helper2->self, no cast, range 60 circle
    AkhMorn = 9715, // Boss->players, 4.0s cast, range 4 circle
    AkhMornRepeat = 9716, // Boss->players, no cast, range 4 circle
    AkhRhai = 9717, // Helper->location, no cast, range 4 circle
    AkhRhai2 = 9718, // Helper->location, no cast, range 4 circle
    EarthBreath = 9708, // Boss->self, 6.0s cast, range 6+R ?-degree cone
    EarthBreathAOE = 9709, // Helper->self, no cast, range 80+R 60.000-degree cone
    Dragonfist = 9744, // Boss->self, no cast, single-target
    DragonfistAOE = 9745, // Helper->self, 4.0s cast, range 16 circle
    GyreCharge = 9731, // Helper->self, 6.3s cast, range 100+R width 60 rect
    DragonSpirit = 9746, // Helper2->self, no cast, range 90 circle
    Dragonflight = 7635, // Reiryu->self, 30.0s cast, single-target
    DarkMatter = 9703, // Boss->self, 3.0s cast, range 90 circle
    Touchdown = 9747, // Boss->self, no cast, single-target
    TouchdownAOE = 9748, // Helper2->self, 5.0s cast, range 50 circle
    MeteorImpact = 9701, // MassiveCocoon/Cocoon->self, 4.0s cast, range 60 circle
    MeteorImpact2 = 9743, // Helper->self, 5.0s cast, range 60 circle
    ExplosiveHatch = 9702, // Cocoon->self, no cast, range 90 circle
    CocoonHatch = 9733, // MassiveCocoon/Cocoon->self, no cast, single-target
    Fireball = 9739, // Ginryu/Hakkinryu->location, 2.5s cast, range 4 circle
    BlazingTrail = 9737, // Ginryu/Hakkinryu->self, 3.0s cast, range 15+R width 11 rect
    SpikedTail = 9736, // Hakkinryu/Ginryu->player, 1.5s cast, single-target
    DeathSentence = 9738, // Hakkinryu->player, 4.0s cast, single-target
    Collapse = 9735, // Hakkinryu->self, no cast, range 8 cone
    DoubleDive = 9734, // Hakkinryu->self, 3.0s cast
    Protostar = 9700, // Boss->self, 6.0s cast, range 100 width 40 rect
    ProtostarAOE = 9727, // Helper->self, no cast
    TailSpitVisual = 9749, // Boss->self, 1.0s cast, single-target
    TailSpit = 9750, // Helper2->self, 3.3s cast, range 30 circle
    TailSpitSmall = 7633, // Helper2->self, 3.3s cast, range 5 circle
    Shatter = 9751, // Boss->self, no cast, single-target
    AetherialRay = 9752, // Helper2->self, 2.5s cast, range 100 width 3 rect
    Wormwail = 9800, // Boss->self, 5.0s cast, range ?-50 donut
    BenightingBreathVisual = 9801, // Boss->self, 3.3s cast, single-target
    BenightingBreath = 9802, // Helper2->self, 4.0s cast, range 50 ?-degree cone
    TeraSlash = 9803, // Boss->player, 4.0s cast, single-target
    AtomicRayVisual = 9804, // Boss->self, 2.5s cast, single-target
    AtomicRay = 9805, // Helper2->players, no cast, range 6 circle
    TidalWaveEnrage = 9806, // Boss->self, 70.0s cast, single-target
    TidalWaveEnrageAOE = 10005, // Helper->self, no cast, range 80 width 60 rect
    JudgmentBoltEnrage = 10008, // LeftWingP3->self, 35.0s cast, single-target
    HellfireEnrage = 10009, // RightWingP3->self, 35.0s cast, single-target
    HellfireEnrageAOE = 10010, // Helper->self, no cast, range 60 circle
    JudgmentBoltEnrageAOE = 10011, // Helper->self, no cast, range 60 circle
    HypernovaVisualP3 = 10015, // RightWingP3->self, 10.0s cast, single-target
    LevinboltVisualP3 = 10016, // RightWingP3->self, 10.0s cast, single-target
    SummonIcicleP3 = 10017, // LeftWingP3->self, 4.0s cast, single-target
    IceStormVisualP3 = 10018, // LeftWingP3->self, 6.0s cast, single-target
    LevinboltAOE = 10021 // Helper2->location, 3.0s cast, range 5 circle
}

public enum SID : uint
{
    BurningChains = 769, // none->player, extra=0x0
    Fetters = 822, // Boss->player, extra=0xEC4
    ThinIce = 911, // none->player, extra=0xFA
    Affixed = 1267, // Boss->player, extra=0x18/0x13/0xF/0xC/0xD/0x12
    WormsCurse = 1419, // Reiryu->player, extra=0x0
    DeepFreeze = 3480 // Boss->player, extra=0x0
}

public enum IconID : uint
{
    Earthshaker = 40, // player->self
    CocoonSpread = 57, // player->self
    BurningChains = 97, // player->self
    AtomicRay = 93, // player->self
    TailMarker = 126 // player->self
}

public enum TetherID : uint
{
    Dragonflight = 1, // Reiryu->player
    BurningChains = 9, // player->player
    AkhMorn = 22 // player->player
}

namespace BossMod.Shadowbringers.Trial.T06EmeraldWeapon;

public enum OID : uint
{
    Boss = 0x303A, // R=6.996
    BossP2 = 0x3153, // R=6.996
    Helper = 0x233C, // R=0.500
    BlackWolfsImage = 0x2DD0, // R=1.000
    MagneticMine = 0x303D, // R=2.040
    ClawBitA = 0x303B, // R=1.000
    ClawBitB = 0x303E, // R=1.000
    Energy = 0x303C, // R=0.500
    ImperialImage = 0x303F, // R=0.850
    BitbladeA = 0x3162, // R=1.000
    BitbladeB = 0x3163, // R=1.000
    EmeraldCloneA = 0x316D, // R=6.996
    EmeraldCloneB = 0x316E // R=6.996
}

public enum AID : uint
{
    EmeraldBeam1 = 21802, // Boss->self, 6.0s cast, single-target
    EmeraldBeam2 = 21808, // Boss->self, 6.0s cast, single-target
    PhotonLaserCircle = 21812, // Helper->self, 3.0s cast, range 12 circle
    PhotonLaserDonut1 = 21814, // Helper->self, 3.0s cast, range 10-17 donut
    PhotonLaserDonut2 = 21816, // Helper->self, 3.0s cast, range 16-23 donut
    PhotonLaserDonut3 = 20504, // Helper->self, 2.8s cast, range 15-20 donut
    PhotonLaserDonut4 = 20503, // Helper->self, 2.8s cast, range 20-25 donut
    HeatRayDonut = 20380, // Helper->self, 5.0s cast, range 7-30 donut
    HeatRay = 20381, // Helper->self, 6.0s cast, range 25 60.000-degree cone
    DivideEtImperaVisual1 = 21813, // Boss->self, 5.0s cast, single-target
    DivideEtImperaVisual2 = 21817, // BossP2->self, 5.0s cast, single-target
    Split1 = 21818, // Boss->self, 3.0s cast, single-target
    Split2 = 21819, // Boss->self, 3.0s cast, single-target
    EmeraldCrusher1 = 21820, // EmeraldCloneA->self, 7.0s cast, range 6 circle
    EmeraldCrusher2 = 21821, // EmeraldCloneB->self, 7.0s cast, range 6 circle
    EmeraldCrusherKnockback = 21822, // Helper->self, 1.0s cast, range 50 circle
    Sidescathe1 = 21823, // Boss->self, 4.0s cast, range 50 width 25 rect
    Sidescathe2 = 21824, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe3 = 21825, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe4 = 21826, // Boss->self, 4.0s cast, range 50 width 25 rect
    PulseLaserVisual = 21831, // Boss->self, 2.8s cast, single-target
    PulseLaser = 21832, // Helper->self, 3.0s cast, range 50 width 6 rect
    BitStorm = 21834, // Boss->self, no cast, range ?-25 donut
    DivideEtImperaHit1 = 21838, // Boss->player, no cast, range 4 circle
    BitPlasma = 21839, // ClawBitB/ClawBitA->self, 5.0s cast, single-target
    Aetheroplasm = 21841, // Energy->self, no cast, range 4 circle
    EmeraldShot = 21844, // Boss->player, 5.0s cast, single-target
    OptimizedUltima = 21845, // Boss->self, 5.0s cast, range 40 circle
    LegioPhantasmatis = 21849, // BossP2->self, 5.0s cast, single-target
    RankAndFile = 21850, // BlackWolfsImage->self, 4.0s cast, single-target
    FireAway = 21854, // BlackWolfsImage->self, 3.0s cast, single-target
    ShotsFired = 21855, // ImperialImage->self, 2.0s cast, range 50 width 5 rect
    Heirsbane = 21857, // BlackWolfsImage->player, no cast, single-target
    PrimusTerminusEstVisual = 21858, // BossP2->self, 7.0s cast, single-target
    PrimusTerminusEstLine = 21862, // BitbladeB->self, no cast, range 50 width 5 rect
    SecundusTerminusEstVisual = 21863, // BossP2->self, 5.0s cast, single-target
    SecundusTerminusEstExplosion1 = 21864, // BitbladeB/BitbladeA->self, no cast, range 5 circle
    SecundusTerminusEstExplosion2 = 21865, // BitbladeB/BitbladeA->self, no cast, range 5 circle
    SecundusTerminusEst = 21866, // Helper->self, 7.0s cast, range 25 width 10 cross
    TertiusTerminusEstVisual = 21867, // BossP2->self, 5.0s cast, single-target
    TertiusTerminusEstCircle = 21868, // BitbladeB/BitbladeA->self, 3.0s cast, range 5 circle
    TertiusTerminusEst = 21869, // Helper->self, 7.0s cast, range 25 width 10 cross
    DivideEtImpera = 21871, // Helper->self, 6.0s cast, range 40 30.000-degree cone
    DivideEtImperaHit2 = 21872, // BossP2->player, no cast, range 4 circle
    DivideEtImperaAOE = 23458, // Helper->player, no cast, single-target
    PrimusTerminusEstCircle = 19262, // BitbladeA->self, 11.0s cast, range 5 circle
    DisruptionField = 23298, // Boss->self, 4.0s cast, single-target
    DisruptionFieldPull = 23299,
    MagitekMagnetism1 = 23301, // Boss->self, 5.0s cast, single-target
    MagitekMagnetism2 = 23302, // Boss->self, 5.0s cast, single-target
    Explosion = 23300, // MagneticMine->self, no cast, range 12 circle
    OptimizedUltimaP2 = 23311 // BossP2->self, 5.0s cast, range 40 circle
}

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.OptimizedUltima, (uint)AID.OptimizedUltimaP2, (uint)AID.DisruptionField]);
sealed class EmeraldShot(BossModule module) : Components.SingleTargetCast(module, (uint)AID.EmeraldShot);
sealed class PhotonLaserCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserCircle, 12f);
sealed class PhotonLaserDonut1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut1, new AOEShapeDonut(10f, 17f));
sealed class PhotonLaserDonut2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut2, new AOEShapeDonut(16f, 23f));
sealed class PhotonLaserDonut3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut3, new AOEShapeDonut(15f, 20f));
sealed class PhotonLaserDonut4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut4, new AOEShapeDonut(20f, 25f));
sealed class HeatRayDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatRayDonut, new AOEShapeDonut(7f, 30f));
sealed class HeatRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatRay, new AOEShapeCone(25f, 30f.Degrees()));
sealed class EmeraldCrusher(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.EmeraldCrusher1, (uint)AID.EmeraldCrusher2], 6f);
sealed class EmeraldCrusherKnockback(BossModule module) : Components.SimpleKnockbackGroups(module, [(uint)AID.EmeraldCrusher1, (uint)AID.EmeraldCrusher2], 18f, stopAtWall: true);
sealed class Sidescathe(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Sidescathe1, (uint)AID.Sidescathe2, (uint)AID.Sidescathe3, (uint)AID.Sidescathe4], new AOEShapeRect(50f, 12.5f));
sealed class PulseLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PulseLaser, new AOEShapeRect(50f, 3f));
sealed class DivideEtImpera(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DivideEtImpera, new AOEShapeCone(40f, 15f.Degrees()));
sealed class DivideEtImperaTankbuster(BossModule module) : Components.GenericBaitAway(module, centerAtTarget: true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeCircle _shape = new(4f);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.DivideEtImperaVisual1 or (uint)AID.DivideEtImperaVisual2 && WorldState.Actors.Find(caster.TargetID) is Actor target)
        {
            CurrentBaits.Add(new(caster, target, _shape, Module.CastFinishAt(spell, 0.2d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DivideEtImperaHit1 or (uint)AID.DivideEtImperaHit2)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }
}
sealed class ShotsFired(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ShotsFired, new AOEShapeRect(50f, 2.5f));
sealed class PrimusTerminusEstCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PrimusTerminusEstCircle, 5f);
sealed class TertiusTerminusEstCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TertiusTerminusEstCircle, 5f);
sealed class TerminusEstCrosses(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SecundusTerminusEst, (uint)AID.TertiusTerminusEst], new AOEShapeCross(25f, 5f));
sealed class MagitekMagnetism(BossModule module) : Components.CastHints(module, [(uint)AID.MagitekMagnetism1, (uint)AID.MagitekMagnetism2], "Magnetism: watch your charge relative to the mines!");

sealed class MagneticMines(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _mines = module.Enemies((uint)OID.MagneticMine);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _mines.Count; ++i)
        {
            var m = _mines[i];
            if (!m.IsDead)
            {
                Arena.AddCircleUnfilled(m.Position, 12f, Colors.Danger);
            }
        }
    }
}

sealed class T06EmeraldWeaponStates : StateMachineBuilder
{
    public T06EmeraldWeaponStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<EmeraldShot>()
            .ActivateOnEnter<PhotonLaserCircle>()
            .ActivateOnEnter<PhotonLaserDonut1>()
            .ActivateOnEnter<PhotonLaserDonut2>()
            .ActivateOnEnter<PhotonLaserDonut3>()
            .ActivateOnEnter<PhotonLaserDonut4>()
            .ActivateOnEnter<HeatRayDonut>()
            .ActivateOnEnter<HeatRay>()
            .ActivateOnEnter<EmeraldCrusher>()
            .ActivateOnEnter<EmeraldCrusherKnockback>()
            .ActivateOnEnter<Sidescathe>()
            .ActivateOnEnter<PulseLaser>()
            .ActivateOnEnter<DivideEtImpera>()
            .ActivateOnEnter<DivideEtImperaTankbuster>()
            .ActivateOnEnter<ShotsFired>()
            .ActivateOnEnter<PrimusTerminusEstCircle>()
            .ActivateOnEnter<TertiusTerminusEstCircle>()
            .ActivateOnEnter<TerminusEstCrosses>()
            .ActivateOnEnter<MagitekMagnetism>()
            .ActivateOnEnter<MagneticMines>()
            .Raw.Update = () =>
            {
                var p2 = module.Enemies((uint)OID.BossP2);
                return p2.Count != 0 && p2[0].IsDead || module.PrimaryActor.IsDestroyed && p2.Count == 0;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 762, NameID = 9696)]
public sealed class T06EmeraldWeapon(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.BossP2, (uint)OID.BlackWolfsImage];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _enemies);
    }
}

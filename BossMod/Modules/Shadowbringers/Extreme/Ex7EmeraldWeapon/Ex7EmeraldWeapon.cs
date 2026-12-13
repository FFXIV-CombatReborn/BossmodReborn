namespace BossMod.Shadowbringers.Extreme.Ex7EmeraldWeapon;

public enum OID : uint
{
    Boss = 0x3041,
    BossP2 = 0x3154,
    Helper = 0x233C,
    BlackWolfsImage = 0x2DD1,
    CeruleumSphere = 0x304A,
    Nitrosphere = 0x304B,
    BitbladeA = 0x3164,
    BitbladeB = 0x3165
}

public enum AID : uint
{
    EmeraldBeam = 21873, // Emerald Beam, 6.0s base cast, single-target
    PhotonLaserCircle = 21883, // 12y circle
    PhotonLaserDonut1 = 21885, // 10–17y donut
    PhotonLaserDonut2 = 21887, // 16–23y donut
    PhotonLaserDonut3 = 20504, // 15–20y donut
    PhotonLaserDonut4 = 20503, // 20–25y donut
    HeatRay = 23507, // 25y 60° cone
    EmeraldCrusher1 = 21891, // Emerald Crusher, 7.0s base cast, 6y circle
    EmeraldCrusher2 = 21892, // Emerald Crusher, 7.0s base cast, 6y circle
    EmeraldCrusher3 = 21974, // Emerald Crusher, 7.0s base cast, 6y circle
    EmeraldCrusherKnockback = 21893, // Emerald Crusher, 1.0s base cast, 50y circle
    Sidescathe1 = 21894, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe2 = 21895, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe3 = 21896, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe4 = 21897, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe5 = 21972, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    Sidescathe6 = 21973, // Sidescathe, 4.0s base cast, 50y line, 25y wide
    AireTamStorm1 = 21902, // Aire Tam Storm, 7.0s base cast, 6y circle
    AireTamStorm2 = 21903, // Aire Tam Storm, 7.0s base cast, 6y circle
    AireTamStorm3 = 21968, // Aire Tam Storm, 7.0s base cast, 6y circle
    Expire1 = 21904, // Expire, 4.0s base cast, 12y circle
    Expire2 = 21905, // Expire, 4.0s base cast, 12y circle
    Expire3 = 21969, // Expire, 4.0s base cast, 12y circle
    MagitekMagnetism1 = 21908, // Magitek Magnetism, 5.0s base cast, single-target
    MagitekMagnetism2 = 21909, // Magitek Magnetism, 5.0s base cast, single-target
    PulseLaser = 21914, // 50y line, 6y wide
    AetheroplasmProduction1 = 21930, // Aetheroplasm Production, 5.0s base cast, single-target
    AetheroplasmProduction2 = 21931, // Aetheroplasm Production, 5.0s base cast, single-target
    ExtinctionImpact = 21933, // Extinction Impact, 3.0s base cast, 50y circle
    EmeraldShot = 21936, // single-target cast
    OptimizedUltima1 = 21937, // Optimized Ultima, 5.0s base cast, 40y circle
    OptimizedUltima2 = 21938, // Optimized Ultima, 5.0s base cast, 40y circle
    Breakthrough = 21939, // 53y line, 32y wide
    LegioPhantasmatis = 21940, // Legio Phantasmatis, 5.0s base cast, single-target
    UnluckyLot = 21941, // 8y circle
    ShotsFired = 21943, // 50y line, 5y wide
    MagitekCannon = 21950, // Magitek Cannon, 5.0s base cast, 60y circle
    DivideEtImperaVisual = 21851, // Divide et Impera, 5.0s base cast, single-target
    DivideEtImpera = 21977, // Divide et Impera, 40y cone
    PrimusTerminusEstVisual = 21955, // Primus Terminus Est, 8.0s base cast, single-target
    SecundusTerminusEst = 21963, // Secundus Terminus Est, 7.0s base cast
    TertiusTerminusEstCircle = 21965, // 5y circle
    TertiusTerminusEst = 21966, // Tertius Terminus Est, 7.0s base cast
    DisruptionField = 23298 // Disruption Field, 4.0s base cast, single-target
}

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.OptimizedUltima1, (uint)AID.OptimizedUltima2, (uint)AID.DisruptionField, (uint)AID.MagitekCannon]);
sealed class EmeraldShot(BossModule module) : Components.SingleTargetCast(module, (uint)AID.EmeraldShot);
sealed class PhotonLaserCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserCircle, 12f);
sealed class PhotonLaserDonut1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut1, new AOEShapeDonut(10f, 17f));
sealed class PhotonLaserDonut2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut2, new AOEShapeDonut(16f, 23f));
sealed class PhotonLaserDonut3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut3, new AOEShapeDonut(15f, 20f));
sealed class PhotonLaserDonut4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhotonLaserDonut4, new AOEShapeDonut(20f, 25f));
sealed class HeatRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatRay, new AOEShapeCone(25f, 30f.Degrees()));
sealed class EmeraldCrusher(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.EmeraldCrusher1, (uint)AID.EmeraldCrusher2, (uint)AID.EmeraldCrusher3], 6f);
sealed class EmeraldCrusherKnockback(BossModule module) : Components.SimpleKnockbackGroups(module, [(uint)AID.EmeraldCrusher1, (uint)AID.EmeraldCrusher2, (uint)AID.EmeraldCrusher3], 18f, stopAtWall: true);
sealed class Sidescathe(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Sidescathe1, (uint)AID.Sidescathe2, (uint)AID.Sidescathe3, (uint)AID.Sidescathe4, (uint)AID.Sidescathe5,
    (uint)AID.Sidescathe6], new AOEShapeRect(50f, 12.5f));
sealed class AireTamStorm(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.AireTamStorm1, (uint)AID.AireTamStorm2, (uint)AID.AireTamStorm3], 6f);
sealed class Expire(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Expire1, (uint)AID.Expire2, (uint)AID.Expire3], 12f);
sealed class PulseLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PulseLaser, new AOEShapeRect(50f, 3f));
sealed class Breakthrough(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Breakthrough, new AOEShapeRect(53f, 16f));
sealed class UnluckyLot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UnluckyLot, 8f);
sealed class ShotsFired(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ShotsFired, new AOEShapeRect(50f, 2.5f));
sealed class TertiusTerminusEstCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TertiusTerminusEstCircle, 5f);
sealed class TerminusEstCrosses(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SecundusTerminusEst, (uint)AID.TertiusTerminusEst], new AOEShapeCross(25f, 5f));
sealed class MagitekMagnetism(BossModule module) : Components.CastHints(module, [(uint)AID.MagitekMagnetism1, (uint)AID.MagitekMagnetism2], "Magnetism: watch your charge relative to the mines!");
sealed class AetheroplasmProduction(BossModule module) : Components.CastHints(module, [(uint)AID.AetheroplasmProduction1, (uint)AID.AetheroplasmProduction2], "Intercept the spheres before they meet!");

sealed class DivideEtImpera(BossModule module) : Components.GenericBaitAway(module, (uint)AID.DivideEtImpera)
{
    private static readonly AOEShapeCone _cone = new(40f, 15f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.DivideEtImperaVisual)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var activation = Module.CastFinishAt(spell, 1d);
        for (var i = 0; i < party.Length; ++i)
        {
            CurrentBaits.Add(new(caster, party[i], _cone, activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }
}

sealed class Ex7EmeraldWeaponStates : StateMachineBuilder
{
    public Ex7EmeraldWeaponStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<EmeraldShot>()
            .ActivateOnEnter<PhotonLaserCircle>()
            .ActivateOnEnter<PhotonLaserDonut1>()
            .ActivateOnEnter<PhotonLaserDonut2>()
            .ActivateOnEnter<PhotonLaserDonut3>()
            .ActivateOnEnter<PhotonLaserDonut4>()
            .ActivateOnEnter<HeatRay>()
            .ActivateOnEnter<EmeraldCrusher>()
            .ActivateOnEnter<EmeraldCrusherKnockback>()
            .ActivateOnEnter<Sidescathe>()
            .ActivateOnEnter<AireTamStorm>()
            .ActivateOnEnter<Expire>()
            .ActivateOnEnter<PulseLaser>()
            .ActivateOnEnter<Breakthrough>()
            .ActivateOnEnter<UnluckyLot>()
            .ActivateOnEnter<ShotsFired>()
            .ActivateOnEnter<TertiusTerminusEstCircle>()
            .ActivateOnEnter<TerminusEstCrosses>()
            .ActivateOnEnter<MagitekMagnetism>()
            .ActivateOnEnter<AetheroplasmProduction>()
            .ActivateOnEnter<DivideEtImpera>()
            .Raw.Update = () =>
            {
                var p2 = module.Enemies((uint)OID.BossP2);
                return p2.Count != 0 && p2[0].IsDead || module.PrimaryActor.IsDestroyed && p2.Count == 0;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 763, NameID = 9696, PlanLevel = 80)]
public sealed class Ex7EmeraldWeapon(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.BossP2, (uint)OID.BlackWolfsImage, (uint)OID.CeruleumSphere, (uint)OID.Nitrosphere];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _enemies);
    }
}

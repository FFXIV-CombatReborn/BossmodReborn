namespace BossMod.Dawntrail.Extreme.Ex1Valigarmanda;

sealed class Triscourge(BossModule module) : Components.RaidwideCast(module, (uint)AID.Triscourge);
sealed class RuinForetold(BossModule module) : Components.RaidwideCast(module, (uint)AID.RuinForetold);
sealed class SkyruinFire(BossModule module) : Components.RaidwideCast(module, (uint)AID.SkyruinFireAOE);
sealed class SkyruinIce(BossModule module) : Components.RaidwideCast(module, (uint)AID.SkyruinIceAOE);
sealed class SkyruinThunder(BossModule module) : Components.RaidwideCast(module, (uint)AID.SkyruinThunderAOE);
sealed class DisasterZoneFire(BossModule module) : Components.RaidwideCast(module, (uint)AID.DisasterZoneFireAOE);
sealed class DisasterZoneIce(BossModule module) : Components.RaidwideCast(module, (uint)AID.DisasterZoneIceAOE);
sealed class DisasterZoneThunder(BossModule module) : Components.RaidwideCast(module, (uint)AID.DisasterZoneThunderAOE);
sealed class Tulidisaster1(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterAOE1, 3.2d);
sealed class Tulidisaster2(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterAOE2, 8.5d);
sealed class Tulidisaster3(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterAOE3, 8d);
sealed class IceTalon(BossModule module) : Components.BaitAwayIcon(module, 6f, (uint)IconID.IceTalon, (uint)AID.IceTalonAOE, 5.1d, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class WrathUnfurled(BossModule module) : Components.RaidwideCast(module, (uint)AID.WrathUnfurledAOE);
sealed class TulidisasterEnrage1(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterEnrageAOE1, 3.2d);
sealed class TulidisasterEnrage2(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterEnrageAOE2, 8.5d);
sealed class TulidisasterEnrage3(BossModule module) : Components.RaidwideTimed(module, (uint)AID.TulidisasterEnrageAOE3, 8.1d);

// TODO: investigate how exactly are omens drawn for northern cross & susurrant breath
[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 833u, NameID = 12854u, PlanLevel = 100)]
public sealed class Ex1Valigarmanda(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsRect(20f, 15f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.IceBoulderJail));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.IceBoulderJail => 2,
                (uint)OID.Boss => 1,
                _ => 0
            };
        }
    }
}


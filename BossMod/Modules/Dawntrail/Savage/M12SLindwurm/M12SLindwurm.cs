namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class TheFixer(BossModule module) : Components.RaidwideCast(module, (uint)AID.TheFixer);
sealed class Splattershed(BossModule module) : Components.RaidwideCastsDelay(module, [(uint)AID.SplattershedBoss1, (uint)AID.SplattershedBoss2], [(uint)AID.Splattershed], 2.5d);
sealed class Slaughtershed(BossModule module) : Components.RaidwideCastsDelay(module, [(uint)AID.SlaughtershedBoss1, (uint)AID.SlaughtershedBoss2], [(uint)AID.Slaughtershed], 2.4d);

[ModuleInfo(BossModuleInfo.Maturity.Contributed,
    Contributors = "SRP, additional enhancements by Topas",
    PrimaryActorOID = (uint)OID.BossP1,
    GroupType = BossModuleInfo.GroupType.CFC,
    GroupID = 1075u,
    NameID = 14378u,
    PlanLevel = 100)]
public sealed class M12SLindwurm(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), DefaultBounds)
{
    public static readonly ArenaBoundsRect DefaultBounds = new(20f, 15f);
}

namespace BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster;

abstract class FiresteelFracture(BossModule module, uint aid) : Components.Cleave(module, aid, new AOEShapeCone(40f, 30f.Degrees()));
sealed class NFiresteelFracture(BossModule module) : FiresteelFracture(module, (uint)AID.NFiresteelFracture);
sealed class SFiresteelFracture(BossModule module) : FiresteelFracture(module, (uint)AID.SFiresteelFracture);

abstract class PureFire(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, 6f);
sealed class NPureFire(BossModule module) : PureFire(module, (uint)AID.NPureFireAOE);
sealed class SPureFire(BossModule module) : PureFire(module, (uint)AID.SPureFireAOE);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", PrimaryActorOID = (uint)OID.NBoss, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 878u, NameID = 11393u, SortOrder = 5, PlanLevel = 90)]
public sealed class C013NShadowcaster(WorldState ws, Actor primary) : V1SildihnSubterrane.V14ZelessGah.VCZelessGah(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", PrimaryActorOID = (uint)OID.SBoss, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 879u, NameID = 11393u, SortOrder = 5, PlanLevel = 90)]
public sealed class C013SShadowcaster(WorldState ws, Actor primary) : V1SildihnSubterrane.V14ZelessGah.VCZelessGah(ws, primary);

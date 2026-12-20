namespace BossMod.Endwalker.Alliance.A11Byregot;

sealed class OrdealOfThunder(BossModule module) : Components.RaidwideCast(module, (uint)AID.OrdealOfThunder);
sealed class ByregotWard(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ByregotWard, new AOEShapeCone(10f, 45f.Degrees()), tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 866u, NameID = 11281u, SortOrder = 1, PlanLevel = 90)]
public sealed class A11Byregot(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, 700f), new ArenaBoundsSquare(24.5f));

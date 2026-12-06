namespace BossMod.Heavensward.Alliance.A35Diabolos;

class Nightmare(BossModule module) : Components.CastGaze(module, (uint)AID.Nightmare);
class RuinousOmen1(BossModule module) : Components.RaidwideCast(module, (uint)AID.RuinousOmen1);
class RuinousOmen2(BossModule module) : Components.RaidwideCast(module, (uint)AID.RuinousOmen2);
class UltimateTerror(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UltimateTerror, new AOEShapeDonut(5, 19.5f));
class NightTerror(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon62, (uint)AID.NightTerror, 10f, 5.3d);
class AutoAttackCleave(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack, new AOEShapeCone(10.5f, 60f.Degrees()), activeWhileCasting: false);
class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCall, "Kill Deathgates!", showCastTimeLeft: true);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Deathgate, (uint)OID.Lifegate]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 220, NameID = 2564, SortOrder = 5)]
public class A35Diabolos(WorldState ws, Actor primary) : BossModule(ws, primary, new(-350, -445), new ArenaBoundsCircle(35))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Deathgate => 3,
                (uint)OID.Lifegate => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Deathgate));
        Arena.Actors(Enemies((uint)OID.Lifegate));
    }
}

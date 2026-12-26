namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class CrownOfArcadia(BossModule module) : Components.RaidwideCast(module, (uint)AID.CrownOfArcadia);
sealed class DanceOfDominationFirst(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.DanceOfDominationTrophy, (uint)AID.DanceOfDomination1, 6.6d, "Multi-hit raidwide");
sealed class DanceOfDominationLast(BossModule module) : Components.RaidwideInstant(module, (uint)AID.DanceOfDomination3, 4.2d, "Multi-hit raidwide")
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DanceOfDomination1)
        {
            Activation = WorldState.FutureTime(Delay);
        }
        base.OnEventCast(caster, spell);
    }
}
sealed class Charybdistopia(BossModule module) : Components.CastHint(module, (uint)AID.Charybdistopia, "Set hp to 1");
sealed class OneAndOnly(BossModule module) : Components.RaidwideCast(module, (uint)AID.OneAndOnly1);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, PrimaryActorOID = (uint)OID.Boss, Contributors = "Topas", GroupType = BossModuleInfo.GroupType.CFC,
GroupID = 1073u, NameID = 14305u, SortOrder = 1, PlanLevel = 100)]
public sealed class M11STheTyrant(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaChanges.ArenaCenter, ArenaChanges.InitialBounds);

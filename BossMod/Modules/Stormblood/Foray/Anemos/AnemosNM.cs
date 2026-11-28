namespace BossMod.Stormblood.Foray.Anemos;

public abstract class AnemosNM(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor == PrimaryActor ? 1 : e.Actor.InCombat ? 0 : AIHints.Enemy.PriorityUndesirable;
        }
    }
}

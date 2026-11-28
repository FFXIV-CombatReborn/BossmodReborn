namespace BossMod.Stormblood.Ultimate.UCOB;

// adds phase: tanks park twintania and nael east, melee wait north, healers and ranged wait in the middle until the bosses are up
sealed class P4AddsPositioning(UCOB module) : BossComponent(module)
{
    private readonly UCOB _module = module;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spawned = false;

        if (hints.FindEnemy(_module.Twintania()) is { } t)
        {
            spawned = true;
            t.DesiredPosition = new(11.5f, -5.5f);
            t.DesiredRotation = 180f.Degrees();
        }

        if (hints.FindEnemy(_module.Nael()) is { } n)
        {
            spawned = true;
            n.DesiredPosition = new(13f, -1f);
            n.DesiredRotation = 90f.Degrees();
        }

        var role = actor.Class.GetRole();
        if (spawned)
        {
            // healers and ranged should hang out next to the bosses
            if (role is Role.Healer or Role.Ranged)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(new WPos(18f, -9f), 5f, 0.5f));
            }
        }
        else
        {
            switch (role)
            {
                case Role.Melee:
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(new WPos(default, -11f), 4f));
                    break;
                case Role.Healer:
                case Role.Ranged:
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(new WPos(default, default), 4f));
                    break;
            }
        }
    }
}

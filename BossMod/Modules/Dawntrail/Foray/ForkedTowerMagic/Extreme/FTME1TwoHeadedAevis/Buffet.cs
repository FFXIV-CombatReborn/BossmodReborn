namespace BossMod.Dawntrail.Foray.ForkedTowerMagic.Extreme.FTME1TwoHeadedAevis;

sealed class Buffet(FTME1TwoHeadedAevis module) : BossComponent(module)
{
    private readonly Actor?[] AssignedBoss = new Actor?[PartyState.MaxPartySize];
    //private readonly FTME1TwoHeadedAevisConfig _config = Service.Config.Get<FTME1TwoHeadedAevisConfig>();

    public Actor? GetAssignedBoss(int slot)
    {
        return slot is >= 0 and < PartyState.MaxPartySize ? AssignedBoss[slot] : null;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Buffet && Raid.FindSlot(source.InstanceID) is var slot && slot is >= 0 and < PartyState.MaxPartySize)
        {
            AssignedBoss[slot] = WorldState.Actors.Find(tether.Target);
        }
    }

    // fall back since players outside arena bounds do not get tethered but will still receive status effects
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var boss = status.ID switch
        {
            (uint)SID.EpicHero => Module.PrimaryActor,
            (uint)SID.FatedHero => module.BlueHead(),
            _ => null
        };
        if (boss != null && Raid.FindSlot(actor.InstanceID) is var slot && slot is >= 0 and < PartyState.MaxPartySize)
        {
            AssignedBoss[slot] = boss;
        }
    }

    // if player joins fight late, statemachine won't reset this component properly
    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.EpicVillain or (uint)SID.FatedVillain)
        {
            Array.Clear(AssignedBoss);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (slot is >= 0 and < PartyState.MaxPartySize && AssignedBoss[slot] is var assignedSlot && assignedSlot != null && WorldState.Actors.Find(actor.TargetID) is Actor target)
        {
            if (target != assignedSlot)
            {
                hints.Add($"Target {assignedSlot?.Name}!");
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (slot is >= 0 and < PartyState.MaxPartySize && AssignedBoss[slot] is var assignedSlot && WorldState.Actors.Find(actor.TargetID) is Actor target)
        {
            if (assignedSlot != null)
            {
                var count = hints.PotentialTargets.Count;
                for (var i = 0; i < count; ++i)
                {
                    var enemy = hints.PotentialTargets[i];
                    if (enemy.Actor != assignedSlot)
                    {
                        enemy.Priority = AIHints.Enemy.PriorityInvincible;
                    }
                }
                /*
                // also ignore forced targeting if current target is a PC
                if (_config.ForceTargeting && (target == null || target.Type != ActorType.Player) && target != assignedSlot)
                {
                    hints.ForcedTarget = assignedSlot;
                }
                */
            }
            else
            {
                var count = hints.PotentialTargets.Count;
                for (var i = 0; i < count; ++i)
                {
                    var enemy = hints.PotentialTargets[i];
                    if (enemy.Actor.HPMP.CurHP == 1u)
                    {
                        enemy.Priority = AIHints.Enemy.PriorityPointless;
                    }
                    /*
                    else if (_config.ForceTargeting && (target == null || target.Type != ActorType.Player))
                    {
                        hints.ForcedTarget = enemy?.Actor;
                    }
                    */
                }
            }
        }
    }
}

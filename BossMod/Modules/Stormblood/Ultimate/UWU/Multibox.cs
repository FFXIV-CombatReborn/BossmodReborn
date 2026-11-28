using BossMod.Autorotation;

namespace BossMod.Stormblood.Ultimate.UWU;

// TODO: delete this and just put a "stand here" entry in each cdplan for countdown
sealed class Multibox(RotationModuleManager manager, Actor player) : RotationModule(manager, player)
{
    public static RotationModuleDefinition Definition()
    {
        return new RotationModuleDefinition("Auto-UWU", "Auto-food, prepull position", "AI", "xan", RotationModuleQuality.WIP, new(~0ul), 70, 70, RelatedBossModule: typeof(UWU));
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        if (Player.InCombat || World.Client.CountdownRemaining <= 0f)
        {
            return;
        }

        // well fed (48) should last for the whole fight
        if (!(Player.FindStatus(48u, DateTime.MaxValue)?.ExpireAt > World.FutureTime(1020d)))
        {
            Hints.ActionsToExecute.Push(ActionDefinitions.IDPopcorn, Player, ActionQueue.Priority.High);
        }

        if (primaryTarget != null)
        {
            var destination = primaryTarget.Position + primaryTarget.DirectionTo(Player) * (14f + primaryTarget.HitboxRadius + 0.5f);
            var sh = new SDPrecisePosition(destination, new(0f, 1f), 0.5f, Player.Position, 0.1f);
            Hints.GoalZones.Add(p => sh.Distance(p) > 0f ? 5f : 0f);
        }
    }
}

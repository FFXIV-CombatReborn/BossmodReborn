namespace BossMod.Autorotation.MiscAI;

[AutomovementModule]
public sealed class StayWithinLeylines(IRotationModuleHost manager, Actor player) : AutomovementModule(manager, player)
{
    public enum Tracks
    {
        Goal
    }

    public static RotationModuleDefinition Definition()
    {
        RotationModuleDefinition def = new("Misc AI: Stay within leylines when active", "Black Mage movement module.", "AI", "Taurenkey", RotationModuleQuality.Basic, BitMask.Build(Class.BLM), 1000);

        def.Define(Tracks.Goal).As<EnabledByDefault>("Goal", "Add goal zone to Leylines (for AI movement)")
            .AddOption(EnabledByDefault.Enabled)
            .AddOption(EnabledByDefault.Disabled);

        return def;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        if (!Player.InCombat || Player.FindStatus(BLM.SID.CircleOfPower) != null || strategy.Option(Tracks.Goal).As<EnabledByDefault>() != EnabledByDefault.Enabled)
        {
            return;
        }

        foreach (var x in World.Actors)
        {
            if (x.OID == 0x179 && x.OwnerID == Player.InstanceID)
            {
                Hints.GoalZones.Add(AIHints.GoalSingleTarget(x.Position, 0.2f));
                return;
            }
        }
    }
}

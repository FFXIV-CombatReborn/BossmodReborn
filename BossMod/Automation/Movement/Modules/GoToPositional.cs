namespace BossMod.Autorotation.MiscAI;

[AutomovementModule]
public sealed class GoToPositional(IRotationModuleHost manager, Actor player) : AutomovementModule(manager, player)
{
    public enum Tracks
    {
        Positional,
        EdgeBuffer
    }

    public enum EdgeBufferStrategy
    {
        [PropertyDisplay("None")]
        None,
        [PropertyDisplay("Small (0.5 y)")]
        Small,
        [PropertyDisplay("Medium (1.5 y)")]
        Medium,
        [PropertyDisplay("Large (3 y)")]
        Large
    }

    private static readonly Positional[] positionals = Enum.GetValues<Positional>();
    private static readonly AI.AIConfig _config = Service.Config.Get<AI.AIConfig>();

    public static RotationModuleDefinition Definition()
    {
        RotationModuleDefinition def = new("Misc AI: Goes to specified positional", "Module for use with other rotation plugins.", "AI", "erdelf", RotationModuleQuality.Basic, new(~0ul), 1000);

        var track = def.Define(Tracks.Positional).As<Positional>("Positional", "Positional");

        for (var i = 0; i < 4; ++i)
        {
            track.AddOption(positionals[i]);
        }

        def.Define(Tracks.EdgeBuffer).As<EdgeBufferStrategy>("EdgeBuffer", "Edge buffer", 20)
            .AddOption(EdgeBufferStrategy.None, "Stand at positional edges")
            .AddOption(EdgeBufferStrategy.Small, "Prefer staying 0.5y inside from the edges")
            .AddOption(EdgeBufferStrategy.Medium, "Prefer staying 1.5y inside from the edges")
            .AddOption(EdgeBufferStrategy.Large, "Prefer staying 3y inside from the edges");

        return def;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        if (!Player.InCombat
            || Player.FindStatus((uint)ClassShared.SID.TrueNorth) != null
            || primaryTarget == null
            || primaryTarget is { Omnidirectional: true })
        {
            return;
        }

        // when enabled, RotationSolverReborn's live desired positional overrides the manual track selection
        var positional = _config.FollowRSRDesiredPositional ? Hints.RSRDesiredPositional : strategy.Option(Tracks.Positional).As<Positional>();
        if (positional == Positional.Any)
        {
            return;
        }

        //mainly from Basexan.UpdatePositionals
        var correct = positional switch
        {
            Positional.Flank => Math.Abs(primaryTarget.Rotation.ToDirection().Dot((Player.Position - primaryTarget.Position).Normalized())) < 0.7071067f,
            Positional.Rear => primaryTarget.Rotation.ToDirection().Dot((Player.Position - primaryTarget.Position).Normalized()) < -0.7071068f,
            _ => true
        };

        var cushion = strategy.Option(Tracks.EdgeBuffer).As<EdgeBufferStrategy>() switch
        {
            EdgeBufferStrategy.Small => 0.5f,
            EdgeBufferStrategy.Medium => 1.5f,
            EdgeBufferStrategy.Large => 3.0f,
            _ => 0f
        };

        Hints.RecommendedPositional = (primaryTarget, positional, true, correct);
        Hints.GoalZones.Add(Hints.GoalSingleTarget(primaryTarget, positional, Player, World.Actors, cushion: cushion));
    }
}

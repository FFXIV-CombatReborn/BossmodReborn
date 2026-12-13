using System.Globalization;

namespace BossMod.Autorotation.MiscAI;

[PresetModule]
public sealed class StayCloseToPartyRole(IRotationModuleHost manager, Actor player) : PresetModule(manager, player)
{
    public enum Tracks
    {
        Role,
        Range
    }

    public enum RangeDefinition
    {
        OnHitbox
    }

    public static RotationModuleDefinition Definition()
    {
        RotationModuleDefinition def = new("Misc AI: Stay within range of party role", "Module for use by AutoDuty preset.", "AI", "erdelf", RotationModuleQuality.Basic, new(~0ul), 1000);

        var roleRef = def.Define(Tracks.Role).As<Role>("Role", "Role to stay close to");

        foreach (var role in Enum.GetValues<Role>())
        {
            roleRef.AddOption(role);
        }

        var rangeRef = def.Define(Tracks.Range).As<RangeDefinition>("range", "Range to ally", renderer: typeof(FakeFloatRenderer));

        rangeRef.AddOption(RangeDefinition.OnHitbox, "Stay on edge of hitbox (+/- 1 unit)");
        for (var f = 1.1f; f <= 30f; f = MathF.Round(f + 0.1f, 1))
        {
            rangeRef.AddOption((RangeDefinition)(f * 10f - 10f), internalNameOverride: f.ToString(CultureInfo.InvariantCulture));
        }

        return def;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        var role = strategy.Option(Tracks.Role).As<Role>();
        if (role != Role.None && role != Manager.Player?.Role)
        {
            Actor? roleActor = null;
            var party = World.Party.WithoutSlot(false, true);
            for (var i = 0; i < party.Length; ++i)
            {
                if (party[i].Role == role)
                {
                    roleActor = party[i];
                    break;
                }
            }
            if (roleActor != null)
            {
                var position = roleActor.Position;
                var radius = roleActor.HitboxRadius;
                var range = strategy.Option(Tracks.Range);
                if (range.As<RangeDefinition>() == RangeDefinition.OnHitbox)
                {
                    Hints.GoalZones.Add(p => p.InDonut(position, radius - 1f, radius + 1f) ? 0.5f : 0f);
                }
                else
                {
                    Hints.GoalZones.Add(AIHints.GoalSingleTarget(position, (range.Value.Option + 10f) * 0.1f + roleActor.HitboxRadius, 1f));
                }
            }
        }
    }
}

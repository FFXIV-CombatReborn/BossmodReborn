using BossMod.Autorotation;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterHints(BossModuleManager bossmod, AIHints hints, PlanManager autorotation)
    {
        Register("Hints.NextDamageIn", () =>
        {
            var predicted = hints.PredictedDamage;
            return predicted.Count == 0 ? float.MaxValue : (float)(predicted[0].Activation - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Hints.NextDamageType", () =>
        {
            var predicted = hints.PredictedDamage;
            return predicted.Count == 0 ? 0 : (int)predicted[0].Type;
        });

        Register("Hints.MaxCastTime", () => hints.MaxCastTime);

        Register("Hints.ForceCancelCastMechanic", () => hints.ForceCancelCastMechanic);
        Register("Hints.ForceCancelCastOther", () => hints.ForceCancelCastOther);

        Register("Hints.ForbiddenZonesCount", () => hints.ForbiddenZones.Count);
        Register("Hints.ForbiddenZonesNextActivation", () => hints.ForbiddenZones.Count == 0 ? float.MaxValue : (float)(hints.ForbiddenZones[0].activation - bossmod.WorldState.CurrentTime).TotalSeconds);
        Register("Hints.ArenaCenter", () => new Vector2(hints.PathfindMapCenter.X, hints.PathfindMapCenter.Z));
        Register("Hints.ArenaRadius", () => hints.PathfindMapBounds.Radius);
        Register("Hints.PredictedDamagePlayers", () => hints.PredictedDamage.Count == 0 ? 0ul : hints.PredictedDamage[0].Players.Raw);
        Register("Hints.ForbiddenDirectionsCount", () => hints.ForbiddenDirections.Count);
        Register("Hints.ShouldCleansePlayers", () => hints.ShouldCleanse.Raw);
        Register("Hints.InteractWithTargetOID", () => hints.InteractWithTarget?.InstanceID ?? 0ul);
        Register("Hints.RecommendedPositional", () => (int)hints.RecommendedPositional.Pos);
        // Type-specific damage prediction endpoints — search ALL entries for the first matching type
        Register("Hints.NextRaidwideDamageIn", () =>
        {
            var predicted = hints.PredictedDamage;
            var now = bossmod.WorldState.CurrentTime;
            for (var i = 0; i < predicted.Count; ++i)
            {
                if (predicted[i].Type == AIHints.PredictedDamageType.Raidwide)
                {
                    return (float)(predicted[i].Activation - now).TotalSeconds;
                }
            }
            return float.MaxValue;
        });

        Register("Hints.NextTankbusterDamageIn", () =>
        {
            var predicted = hints.PredictedDamage;
            var now = bossmod.WorldState.CurrentTime;
            for (var i = 0; i < predicted.Count; ++i)
            {
                if (predicted[i].Type == AIHints.PredictedDamageType.Tankbuster)
                {
                    return (float)(predicted[i].Activation - now).TotalSeconds;
                }
            }
            return float.MaxValue;
        });

        Register("Hints.SpecialModeIn", () =>
        {
            return hints.ImminentSpecialMode == default
                ? float.MaxValue
                : (float)(hints.ImminentSpecialMode.activation - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Hints.SpecialModeType", () =>
        {
            return hints.ImminentSpecialMode == default ? 0 : (int)hints.ImminentSpecialMode.mode;
        });

        // Returns true if the destination position is safe (within arena bounds, not in a forbidden zone or temporary obstacle).
        // 'from' is the player's current world position (XZ used); 'to' is the intended destination (XZ used).
        // Use this to validate movement-ability targets before executing them.
        Register("Hints.IsPositionSafe", (Vector3 to) =>
        {
            var player = bossmod.WorldState.Party.Player();
            return player != null && ActionPredicate.IsDashSafe(player.Position, new WPos(to.X, to.Z), hints);
        });

        // Same as Hints.IsPositionSafe but with an explicit source position, useful when the dash origin differs from the player's current position.
        Register("Hints.IsDashSafe", (Vector3 from, Vector3 to) =>
            ActionPredicate.IsDashSafe(new WPos(from.X, from.Z), new WPos(to.X, to.Z), hints));

        // Returns true if dashing forward (or backward) by 'range' yalms from the player's current position/rotation is safe.
        // Mirrors DashFixedDistanceCheck: dest = playerPos + playerRotation * range (negated when backwards=true).
        Register("Hints.IsFixedDashSafe", (float range, bool backwards) =>
        {
            var player = bossmod.WorldState.Party.Player();
            if (player == null)
            {
                return false;
            }

            var dest = player.Position + player.Rotation.ToDirection() * range * (backwards ? -1f : 1f);
            return ActionPredicate.IsDashSafe(player.Position, dest, hints);
        });

        // Returns true if backdashing 'range' yalms directly away from 'enemyPos' is safe.
        // Mirrors BackdashCheck: dir = normalize(playerPos - enemyPos), dest = playerPos + dir * range.
        Register("Hints.IsBackdashSafe", (Vector3 enemyPos, float range) =>
        {
            var player = bossmod.WorldState.Party.Player();
            if (player == null)
            {
                return false;
            }

            var dir = (player.Position - new WPos(enemyPos.X, enemyPos.Z)).Normalized();
            var dest = player.Position + dir * range;
            return ActionPredicate.IsDashSafe(player.Position, dest, hints);
        });
        Register("Rotation.ActionQueue.HasEntries", () =>
        {
            var entries = CollectionsMarshal.AsSpan(autorotation.Hints.ActionsToExecute.Entries);
            var len = entries.Length;
            for (var i = 0; i < len; ++i)
            {
                ref readonly var e = ref entries[i];
                if (!e.Manual)
                {
                    return true;
                }
            }
            return false;
        });
    }
}

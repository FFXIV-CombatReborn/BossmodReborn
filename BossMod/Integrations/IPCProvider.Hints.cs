namespace BossMod;

sealed partial class IPCProvider
{
    private readonly record struct PredictedDamage(AIHints.PredictedDamageType Type, float In, List<ulong> Players);
    private readonly record struct ForbiddenDirection(float Center, float HalfWidth, float In);
    private readonly record struct Target(ulong ID, uint OID, int Priority, float AttackStrength, bool ShouldBeTanked, bool PreferProvoking, bool PreferShirking, bool ShouldBeInterrupted, bool ShouldBeStunned,
        bool ShouldBeDispelled, bool StayAtLongRange, bool Spikes);
    private readonly record struct QueuedAction(ActionType Type, uint ID, ulong Target, float Priority, float ExpireIn, float Delay, float CastTime, bool Manual);

    private void RegisterHints(AIHints hints, ZoneModuleManager zonemod)
    {
        RegisterDamageHints(hints);
        RegisterPositionHints(hints);
        RegisterTargetHints(hints);

        Register("Hints.MaxCastTime", () => hints.MaxCastTime);
        Register("Hints.HoldCasts", () => hints.HoldCasts);
        Register("Hints.ForceCancelCastMechanic", () => hints.ForceCancelCastMechanic);
        Register("Hints.ForceCancelCastOther", () => hints.ForceCancelCastOther);

        Register("Hints.SpecialModeIn", () => hints.ImminentSpecialMode == default ? float.MaxValue : SecondsUntil(hints.ImminentSpecialMode.activation));
        Register("Hints.SpecialModeEndIn", () => hints.ImminentSpecialMode.finish == default ? float.MaxValue : SecondsUntil(hints.ImminentSpecialMode.finish));
        Register("Hints.SpecialModeType", () => (int)hints.ImminentSpecialMode.mode);

        Register("Hints.IsPlayerAtRisk", () => _bossmod.ActiveModule is { } module && Player is { } player && module.HasRiskHintsForPlayer(PartyState.PlayerSlot, player));
        Register("Hints.GetPlayerHints", () =>
        {
            List<(string Text, bool IsRisk)> result = [];
            if (_bossmod.ActiveModule is { } module && Player is { } player)
            {
                result.AddRange(module.GetPlayerHintsCached(PartyState.PlayerSlot, player, out _));
            }
            return result;
        });
        Register("Hints.GetGlobalHints", () =>
        {
            List<string> result = [];
            if (_bossmod.ActiveModule is { } module && Player is { } player)
            {
                result.AddRange(module.CalculateGlobalHints(player));
            }
            else if (zonemod.ActiveModule is { } zone)
            {
                result.AddRange(zone.CalculateGlobalHints());
            }
            return result;
        });

        Register("Rotation.ActionQueue.HasEntries", () =>
        {
            foreach (var e in hints.ActionsToExecute.Entries)
            {
                if (!e.Manual)
                {
                    return true;
                }
            }
            return false;
        });
        Register("Rotation.ActionQueue.GetEntries", () =>
        {
            var entries = hints.ActionsToExecute.Entries;
            List<QueuedAction> result = [with(entries.Count)];
            foreach (var e in entries)
            {
                result.Add(new(e.Action.Type, e.Action.ID, e.Target?.InstanceID ?? 0ul, e.Priority, e.Expire, e.Delay, e.CastTime, e.Manual));
            }
            return ToJson(result);
        });
    }

    private void RegisterDamageHints(AIHints hints)
    {
        Register("Hints.NextDamageIn", () => hints.PredictedDamage.Count == 0 ? float.MaxValue : SecondsUntil(hints.PredictedDamage[0].Activation));
        Register("Hints.NextDamageType", () => hints.PredictedDamage.Count == 0 ? 0 : (int)hints.PredictedDamage[0].Type);
        Register("Hints.NextRaidwideDamageIn", () => NextDamageIn(hints, AIHints.PredictedDamageType.Raidwide));
        Register("Hints.NextTankbusterDamageIn", () => NextDamageIn(hints, AIHints.PredictedDamageType.Tankbuster));
        Register("Hints.NextSharedDamageIn", () => NextDamageIn(hints, AIHints.PredictedDamageType.Shared));
        Register("Hints.PredictedDamagePlayers", () => hints.PredictedDamage.Count == 0 ? 0ul : hints.PredictedDamage[0].Players.Raw);
        Register("Hints.GetPredictedDamage", () =>
        {
            List<PredictedDamage> result = [with(hints.PredictedDamage.Count)];
            foreach (var d in hints.PredictedDamage)
            {
                result.Add(new(d.Type, SecondsUntil(d.Activation), MemberIDs(d.Players)));
            }
            return ToJson(result);
        });
        Register("Hints.ShouldCleansePlayers", () => hints.ShouldCleanse.Raw);
        Register("Hints.GetCleanseTargets", () => MemberIDs(hints.ShouldCleanse));
    }

    private void RegisterPositionHints(AIHints hints)
    {
        Register("Hints.ArenaCenter", () => new Vector2(hints.PathfindMapCenter.X, hints.PathfindMapCenter.Z));
        Register("Hints.ArenaRadius", () => hints.PathfindMapBounds.Radius);
        Register("Hints.IsInArena", (Vector3 position) => hints.PathfindMapBounds.Contains(new WPos(position.X, position.Z) - hints.PathfindMapCenter));
        Register("Hints.ForbiddenZonesCount", () => hints.ForbiddenZones.Count);
        Register("Hints.ForbiddenZonesNextActivation", () => hints.ForbiddenZones.Count == 0 ? float.MaxValue : Math.Max(0f, SecondsUntil(hints.ForbiddenZones[0].activation)));
        Register("Hints.PositionSafeFor", (Vector3 position) => PositionSafeFor(hints, new(position.X, position.Z)));

        Register("Hints.ForbiddenDirectionsCount", () => hints.ForbiddenDirections.Count);
        Register("Hints.GetForbiddenDirections", () =>
        {
            List<ForbiddenDirection> result = [with(hints.ForbiddenDirections.Count)];
            foreach (var (center, halfWidth, activation) in hints.ForbiddenDirections)
            {
                result.Add(new(center.Rad, halfWidth.Rad, Math.Max(0f, SecondsUntil(activation))));
            }
            return ToJson(result);
        });
        Register("Hints.IsRotationSafe", (float rotation, float withinSeconds) =>
        {
            foreach (var (center, halfWidth, activation) in hints.ForbiddenDirections)
            {
                if (SecondsUntil(activation) <= withinSeconds && center.AlmostEqual(rotation.Radians(), halfWidth.Rad))
                {
                    return false;
                }
            }
            return true;
        });

        Register("Hints.ForbidDashes", () => hints.ForbidDashes);
        Register("Hints.IsPositionSafe", (Vector3 to) => Player is { } player && ActionPredicate.IsDashSafe(player.Position, new(to.X, to.Z), hints));
        Register("Hints.IsDashSafe", (Vector3 from, Vector3 to) => ActionPredicate.IsDashSafe(new(from.X, from.Z), new(to.X, to.Z), hints));
        Register("Hints.IsFixedDashSafe", (float range, bool backwards) =>
            Player is { } player && ActionPredicate.IsDashSafe(player.Position, player.Position + player.Rotation.ToDirection() * (backwards ? -range : range), hints));
        Register("Hints.IsBackdashSafe", (Vector3 enemyPos, float range) =>
            Player is { } player && ActionPredicate.IsDashSafe(player.Position, player.Position + (player.Position - new WPos(enemyPos.X, enemyPos.Z)).Normalized() * range, hints));
    }

    private void RegisterTargetHints(AIHints hints)
    {
        Register("Hints.RecommendedPositional", () => (int)hints.RecommendedPositional.Pos);
        Register("Hints.ForcedTargetID", () => hints.ForcedTarget?.InstanceID ?? 0ul);
        Register("Hints.InteractTargetID", () => hints.InteractWithTarget?.InstanceID ?? 0ul);
        Register("Hints.InteractTargetOID", () => hints.InteractWithTarget?.OID ?? 0u);
        Register("Hints.GetTargetPriority", (ulong targetID) => FindTarget(hints, targetID)?.Priority);
        Register("Hints.GetTargets", () =>
        {
            List<Target> result = [with(hints.PotentialTargets.Count)];
            foreach (var e in hints.PotentialTargets)
            {
                result.Add(new(e.Actor.InstanceID, e.Actor.OID, e.Priority, e.AttackStrength, e.ShouldBeTanked, e.PreferProvoking, e.PreferShirking, e.ShouldBeInterrupted, e.ShouldBeStunned,
                    e.ShouldBeDispelled, e.StayAtLongRange, e.Spikes));
            }
            return ToJson(result);
        });
    }

    private float NextDamageIn(AIHints hints, AIHints.PredictedDamageType type)
    {
        foreach (var d in hints.PredictedDamage)
        {
            if (d.Type == type)
            {
                return SecondsUntil(d.Activation);
            }
        }
        return float.MaxValue;
    }

    private float PositionSafeFor(AIHints hints, WPos position)
    {
        if (!hints.PathfindMapBounds.Contains(position - hints.PathfindMapCenter))
        {
            return 0f;
        }
        foreach (var obstacle in hints.TemporaryObstacles)
        {
            if (obstacle.Contains(position))
            {
                return 0f;
            }
        }
        foreach (var (shape, activation, _) in hints.ForbiddenZones)
        {
            if (shape.Contains(position))
            {
                return Math.Max(0f, SecondsUntil(activation));
            }
        }
        return float.MaxValue;
    }

    private static AIHints.Enemy? FindTarget(AIHints hints, ulong targetID)
    {
        foreach (var e in hints.PotentialTargets)
        {
            if (e.Actor.InstanceID == targetID)
            {
                return e;
            }
        }
        return null;
    }

    private List<ulong> MemberIDs(BitMask slots)
    {
        List<ulong> result = [];
        var members = _bossmod.WorldState.Party.Members;
        for (var i = 0; i < members.Length; ++i)
        {
            if (slots[i] && members[i].InstanceId != 0)
            {
                result.Add(members[i].InstanceId);
            }
        }
        return result;
    }
}

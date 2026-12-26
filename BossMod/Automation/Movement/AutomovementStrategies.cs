using BossMod.Autorotation;
using BossMod.Autorotation.MiscAI;

namespace BossMod.AI;

readonly record struct ModuleStrategies(Type Type, StrategyValue?[] Values);

static class AutomovementStrategies
{
    public const int MaxRangeOption = 290;

    public static List<ModuleStrategies> Build(AIConfig config)
    {
        List<ModuleStrategies> result = [];
        if (config.AutoTarget || config.OpenTreasure)
        {
            var values = Add<AutoTarget>(result);
            values[(int)AutoTarget.Track.General] = Option(config.AutoTarget ? AutoTarget.GeneralStrategy.Aggressive : AutoTarget.GeneralStrategy.Passive);
            values[(int)AutoTarget.Track.Retarget] = Option(config.Retarget);
            values[(int)AutoTarget.Track.QuestBattle] = TargetFlag(config.TargetQuestBattles);
            values[(int)AutoTarget.Track.DeepDungeon] = TargetFlag(config.TargetDeepDungeons);
            values[(int)AutoTarget.Track.EpicEcho] = TargetFlag(config.TargetUnsynced);
            values[(int)AutoTarget.Track.Hunt] = TargetFlag(config.TargetHunts);
            values[(int)AutoTarget.Track.FATE] = TargetFlag(config.TargetFates);
            values[(int)AutoTarget.Track.TreasureHunt] = TargetFlag(config.TargetTreasureHunts);
            values[(int)AutoTarget.Track.Everything] = TargetFlag(config.TargetEverything);
            values[(int)AutoTarget.Track.CollectFATE] = TargetFlag(config.IgnorePassiveFateMobs);
            values[(int)AutoTarget.Track.Treasure] = TargetFlag(config.OpenTreasure);
            values[(int)AutoTarget.Track.MaxTargets] = new StrategyValueInt() { Value = Math.Clamp(config.MaxPulledTargets, 0, 30) };
            values[(int)AutoTarget.Track.Zodiac] = TargetFlag(config.TargetZodiac);
            values[(int)AutoTarget.Track.Foray] = TargetFlag(config.TargetForays);
        }

        if (config.FateHelper)
        {
            var values = Add<FateUtils>(result);
            values[(int)FateUtils.Track.Handin] = FateFlag(config.FateHandIn);
            values[(int)FateUtils.Track.Collect] = FateFlag(config.FateCollect);
            values[(int)FateUtils.Track.Sync] = Option(config.FateSync);
            values[(int)FateUtils.Track.Chocobo] = FateFlag(config.FateChocobo);
        }

        if (config.StayNearTarget)
        {
            Add<StayCloseToTarget>(result)[(int)StayCloseToTarget.Tracks.Range] = Range(config.StayNearTargetRange);
        }

        if (config.AlwaysGoToPositional)
        {
            var values = Add<GoToPositional>(result);
            values[(int)GoToPositional.Tracks.Positional] = Option(config.DesiredPositional);
            values[(int)GoToPositional.Tracks.EdgeBuffer] = Option(config.PositionalEdgeBuffer);
        }

        if (config.StayNearRole != Role.None)
        {
            var values = Add<StayCloseToPartyRole>(result);
            values[(int)StayCloseToPartyRole.Tracks.Role] = Option(config.StayNearRole);
            values[(int)StayCloseToPartyRole.Tracks.Range] = Range(config.StayNearRoleRange);
        }

        if (config.StayInLeylines)
        {
            Add<StayWithinLeylines>(result)[(int)StayWithinLeylines.Tracks.Goal] = Option(EnabledByDefault.Enabled);
        }

        if (config.LooseFollow)
        {
            Add<FollowSlot>(result)[0] = new StrategyValueInt() { Value = Math.Clamp(config.LooseFollowSlot, 0, PartyState.MaxPartySize - 1) };
        }
        return result;
    }

    public static StrategyValue?[] BuildMovement(AIConfig config)
    {
        var values = Values(typeof(NormalMovement));
        if (config.OverridePlanDefaults)
        {
            values[(int)NormalMovement.Track.Destination] = Option(NormalMovement.DestinationStrategy.Pathfind);
        }
        if (config.MoveToFixedSpot)
        {
            values[(int)NormalMovement.Track.Destination] = Option(NormalMovement.DestinationStrategy.Explicit, config.FixedSpot);
        }
        if (config.UptimeRange != NormalMovement.RangeStrategy.Any)
        {
            values[(int)NormalMovement.Track.Range] = Option(config.UptimeRange, config.UptimeRangeTarget);
        }
        if (Cast(config.CastHandling) is { } cast)
        {
            values[(int)NormalMovement.Track.Cast] = Option(cast);
        }
        if (config.IgnoreSpecialModes)
        {
            values[(int)NormalMovement.Track.SpecialModes] = Option(NormalMovement.SpecialModesStrategy.Ignore);
        }
        if (config.SeparateDodgeDelay)
        {
            values[(int)NormalMovement.Track.SeparateDodgeDelay] = Option(NormalMovement.SeparateDodgeDelayStrategy.Enabled);
        }
        return values;
    }

    private static NormalMovement.CastStrategy? Cast(AICastHandling handling) => handling switch
    {
        AICastHandling.Leeway => NormalMovement.CastStrategy.Leeway,
        AICastHandling.Greedy => NormalMovement.CastStrategy.Greedy,
        AICastHandling.FinishMove => NormalMovement.CastStrategy.FinishMove,
        AICastHandling.DropMove => NormalMovement.CastStrategy.DropMove,
        AICastHandling.FinishInstants => NormalMovement.CastStrategy.FinishInstants,
        AICastHandling.DropInstants => NormalMovement.CastStrategy.DropInstants,
        _ => null
    };

    private static StrategyValue?[] Add<T>(List<ModuleStrategies> result) where T : StrategyModule
    {
        var values = Values(typeof(T));
        result.Add(new(typeof(T), values));
        return values;
    }

    private static StrategyValue?[] Values(Type type) => new StrategyValue?[RotationModuleRegistry.Modules[type].Definition.Configs.Count];

    private static StrategyValueTrack Option<T>(T option, AITarget target = default) where T : Enum
        => new() { Option = EnumCast.ToInt32(option), Target = target.Target, TargetParam = target.Param, Offset1 = target.Offset1, Offset2 = target.Offset2 };

    private static StrategyValueTrack TargetFlag(bool enabled) => Option(enabled ? AutoTarget.Flag.Enabled : AutoTarget.Flag.Disabled);

    private static StrategyValueTrack FateFlag(bool enabled) => Option(enabled ? FateUtils.Flag.Enabled : FateUtils.Flag.Disabled);

    private static StrategyValueTrack Range(float range) => new() { Option = Math.Clamp((int)MathF.Round(range * 10f) - 10, 0, MaxRangeOption) };
}

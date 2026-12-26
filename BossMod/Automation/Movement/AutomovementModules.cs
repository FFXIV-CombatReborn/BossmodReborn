using BossMod.Autorotation;
using BossMod.Autorotation.MiscAI;

namespace BossMod.AI;

public readonly record struct ModuleMovement(
    NormalMovement.DestinationStrategy? Destination,
    WPos ExplicitDestination,
    float DestinationExpireIn,
    NormalMovement.RangeStrategy Range,
    Actor? RangeReference,
    NormalMovement.CastStrategy? Cast,
    float CastExpireIn,
    bool IgnoreSpecialModes,
    float? Cushion,
    double? MoveDelay,
    double? DodgeDelay,
    bool PositionsTarget)
{
    public bool ForbidMovement => Destination == NormalMovement.DestinationStrategy.None;
}

sealed class AutomovementModules(AutomovementHost host, PlanManager planner, AISettings settings) : IDisposable
{
    private static readonly HashSet<Type> _targetingTypes = [typeof(AutoTarget)];

    private sealed record class SettingsModule(Type Type, RotationModuleDefinition Definition, Func<IRotationModuleHost, Actor, StrategyModule> Builder) : IRotationModuleData;

    private sealed record class Entry(IRotationModuleData Data, StrategyModule Module, StrategyValue[] Values, StrategyValue?[]? Settings);

    private readonly List<Entry> _modules = [];
    private readonly RotationModuleDefinition _movementDefinition = RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition;
    private readonly StrategyValue[] _movementValues = new StrategyValue[RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition.Configs.Count];
    private readonly bool[] _movementSet = new bool[RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition.Configs.Count];
    private readonly StrategyValue[] _movementEmpty = EmptyValues(RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition);
    private StrategyValue?[]? _movementSettings;
    private int _builtVersion = -1;
    private PlanExecution? _builtPlan;
    private Actor? _builtPlayer;
    private Class _builtClass;
    private int _builtLevel;
    private bool _builtPvP;
    private bool _builtRP;

    public bool WantsLoSFix
    {
        get
        {
            var count = _modules.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_modules[i].Module.WantsLoSFix)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void Dispose() => Clear();

    public void Clear()
    {
        var count = _modules.Count;
        for (var i = 0; i < count; ++i)
        {
            _modules[i].Module.Dispose();
        }
        _modules.Clear();
        _movementSettings = null;
        _builtVersion = -1;
        _builtPlan = null;
        _builtPlayer = null;
    }

    public ModuleMovement Execute(bool allowTargeting, float estimatedAnimLockDelay, bool isMoving)
    {
        var player = host.Player;
        if (player == null)
        {
            Clear();
            return default;
        }

        var plan = ActivePlan();
        var isRP = Transformation.HasTransformationStatus(player);
        var pvp = host.WorldState.IsPvPArea;
        if (settings.Version != _builtVersion || plan != _builtPlan || player != _builtPlayer || player.Class != _builtClass || player.Level != _builtLevel || pvp != _builtPvP || isRP != _builtRP)
        {
            Rebuild(plan, player, isRP, pvp);
        }

        var hints = host.Hints;
        var target = hints.ForcedTarget ?? host.WorldState.Actors.Find(player.TargetID);
        var positionsTarget = false;
        var count = _modules.Count;
        for (var i = 0; i < count; ++i)
        {
            var m = _modules[i];
            var type = m.Data.Type;
            if (!allowTargeting && _targetingTypes.Contains(type))
            {
                continue;
            }

            if (!Resolve(type, m.Data.Definition, m.Values, m.Settings, plan))
            {
                continue;
            }

            var goals = hints.GoalZones.Count;
            m.Module.Execute(new StrategyValues(m.Data.Definition.Configs, m.Values), target, estimatedAnimLockDelay, isMoving);
            positionsTarget |= type == typeof(StayCloseToTarget) || type == typeof(GoToPositional) && hints.GoalZones.Count > goals;
        }

        var config = settings.Current;
        if (!Resolve(typeof(NormalMovement), _movementDefinition, _movementValues, _movementSettings, plan, config.OverridePlanDefaults, _movementSet, _movementEmpty))
        {
            return new() { PositionsTarget = positionsTarget };
        }

        var planned = plan?.FindModule(typeof(NormalMovement)) >= 0;
        var strategy = new StrategyValues(_movementDefinition.Configs, _movementValues);
        var destinationOpt = strategy.Option(NormalMovement.Track.Destination);
        NormalMovement.DestinationStrategy? destination = planned || _movementSet[(int)NormalMovement.Track.Destination] ? destinationOpt.As<NormalMovement.DestinationStrategy>() : null;
        var destinationValue = destinationOpt.Value;
        var explicitDestination = destination == NormalMovement.DestinationStrategy.Explicit
            ? host.ResolveTargetLocation(destinationValue.Target, destinationValue.TargetParam, destinationValue.Offset1, destinationValue.Offset2)
            : default;
        var rangeOpt = strategy.Option(NormalMovement.Track.Range);
        var range = rangeOpt.As<NormalMovement.RangeStrategy>();
        var rangeReference = range != NormalMovement.RangeStrategy.Any ? host.ResolveTargetOverride(rangeOpt.Value.Target, rangeOpt.Value.TargetParam) : null;
        var castOpt = strategy.Option(NormalMovement.Track.Cast);
        NormalMovement.CastStrategy? cast = planned || _movementSet[(int)NormalMovement.Track.Cast] ? castOpt.As<NormalMovement.CastStrategy>() : null;
        var ignoreSpecialModes = strategy.Option(NormalMovement.Track.SpecialModes).As<NormalMovement.SpecialModesStrategy>() == NormalMovement.SpecialModesStrategy.Ignore;
        float? cushion = !_movementSet[(int)NormalMovement.Track.ForbiddenZoneCushion] ? null : strategy.Option(NormalMovement.Track.ForbiddenZoneCushion).As<NormalMovement.ForbiddenZoneCushionStrategy>() switch
        {
            NormalMovement.ForbiddenZoneCushionStrategy.Small => 0.5f,
            NormalMovement.ForbiddenZoneCushionStrategy.Medium => 1.5f,
            NormalMovement.ForbiddenZoneCushionStrategy.Large => 3f,
            _ => 0f
        };
        double? moveDelay = _movementSet[(int)NormalMovement.Track.DelayMovement] ? DelaySeconds(strategy.Option(NormalMovement.Track.DelayMovement).As<NormalMovement.DelayMovementStrategy>()) : null;
        double? dodgeDelay = null;
        if (strategy.Option(NormalMovement.Track.SeparateDodgeDelay).As<NormalMovement.SeparateDodgeDelayStrategy>() == NormalMovement.SeparateDodgeDelayStrategy.Enabled)
        {
            dodgeDelay = !_movementSet[(int)NormalMovement.Track.DodgeDelayMovement] && config.SeparateDodgeDelay
                ? config.DodgeDelay
                : DelaySeconds(strategy.Option(NormalMovement.Track.DodgeDelayMovement).As<NormalMovement.DelayMovementStrategy>());
        }
        return new(destination, explicitDestination, destinationValue.ExpireIn, range, rangeReference, cast, castOpt.Value.ExpireIn, ignoreSpecialModes, cushion, moveDelay, dodgeDelay, positionsTarget);
    }

    private static double DelaySeconds(NormalMovement.DelayMovementStrategy strategy) => strategy switch
    {
        NormalMovement.DelayMovementStrategy.Short => 0.5d,
        NormalMovement.DelayMovementStrategy.Long => 1d,
        _ => 0d
    };

    private PlanExecution? ActivePlan() => !planner.PlanSuspended && planner.Planner?.Plan != null ? planner.Planner : null;

    private void Rebuild(PlanExecution? plan, Actor player, bool isRP, bool pvp)
    {
        Clear();
        _builtVersion = settings.Version;
        _builtPlan = plan;
        _builtPlayer = player;
        _builtClass = player.Class;
        _builtLevel = player.Level;
        _builtPvP = pvp;
        _builtRP = isRP;

        foreach (var (type, values) in AutomovementStrategies.Build(settings.Current))
        {
            var entry = RotationModuleRegistry.Modules[type];
            TryAdd(new SettingsModule(type, entry.Definition, entry.Builder), values, player, isRP, pvp);
        }

        var movement = AutomovementStrategies.BuildMovement(settings.Current);
        _movementSettings = Array.Exists(movement, static v => v != null) ? movement : null;

        var planModules = plan?.Plan?.Modules;
        if (planModules != null)
        {
            var count = planModules.Count;
            for (var i = 0; i < count; ++i)
            {
                TryAdd(planModules[i], null, player, isRP, pvp);
            }
        }
    }

    private void TryAdd(IRotationModuleData data, StrategyValue?[]? values, Actor player, bool isRP, bool pvp)
    {
        if (data.Type == typeof(NormalMovement) || !RotationModuleRegistry.IsAutomovementModule(data.Type))
        {
            return;
        }

        var count = _modules.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_modules[i].Data.Type == data.Type)
            {
                return;
            }
        }

        var def = data.Definition;
        if (!def.Classes[(int)player.Class] || player.Level < def.MinLevel || player.Level > def.MaxLevel || !def.CanUseWhileRoleplaying && isRP)
        {
            return;
        }

        var compatible = def.PvP switch
        {
            PvPCompatibility.None => !pvp,
            PvPCompatibility.PvPOnly => pvp,
            _ => true
        };
        if (!compatible || !Integrity.Accept(data.Type, data.Builder))
        {
            return;
        }

        var insertionIndex = count;
        while (insertionIndex > 0 && _modules[insertionIndex - 1].Data.Definition.Order > def.Order)
        {
            --insertionIndex;
        }
        _modules.Insert(insertionIndex, new(data, data.Builder(host, player), new StrategyValue[def.Configs.Count], values));
    }

    private static StrategyValue[] EmptyValues(RotationModuleDefinition def)
    {
        var configs = def.Configs;
        var res = new StrategyValue[configs.Count];
        for (var i = 0; i < res.Length; ++i)
        {
            res[i] = configs[i].CreateEmpty();
        }
        return res;
    }

    private bool Resolve(Type type, RotationModuleDefinition def, StrategyValue[] values, StrategyValue?[]? setting, PlanExecution? plan, bool ignorePlanDefaults = false, bool[]? isSet = null, StrategyValue[]? empty = null)
    {
        var planIndex = plan?.FindModule(type) ?? -1;
        if (setting == null && planIndex < 0)
        {
            return false;
        }

        var ws = host.WorldState;
        var slot = host.PlayerSlot;
        var configs = def.Configs;
        var len = values.Length;
        for (var i = 0; i < len; ++i)
        {
            var planEntry = planIndex >= 0 ? plan!.ActiveEntryValue(planIndex, i, ws, slot) : null;
            var planDefault = planIndex >= 0 && !ignorePlanDefaults ? plan!.DefaultValue(planIndex, i) : null;
            values[i] = planEntry ?? setting?[i] ?? planDefault ?? empty?[i] ?? configs[i].CreateEmpty();
            if (isSet != null)
            {
                isSet[i] = planEntry != null || planDefault != null && !Equals(planDefault, empty?[i]) || setting?[i] != null;
            }
        }
        return true;
    }
}

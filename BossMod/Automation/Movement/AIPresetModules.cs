using BossMod.Autorotation;
using BossMod.Autorotation.MiscAI;

namespace BossMod.AI;

public readonly record struct PresetMovement(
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

sealed class AIPresetModules(AutomovementHost host, PlanManager planner) : IDisposable
{
    private static readonly HashSet<Type> _targetingTypes = [typeof(AutoTarget)];

    private sealed record class Entry(IRotationModuleData Data, StrategyModule Module, StrategyValue[] Values);

    private readonly List<Entry> _modules = [];
    private readonly RotationModuleDefinition _movementDefinition = RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition;
    private readonly StrategyValue[] _movementValues = new StrategyValue[RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition.Configs.Count];
    private readonly bool[] _movementSet = new bool[RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition.Configs.Count];
    private readonly StrategyValue[] _movementEmpty = EmptyValues(RotationModuleRegistry.Modules[typeof(NormalMovement)].Definition);
    private Preset? _builtPreset;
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
        _builtPreset = null;
        _builtPlan = null;
        _builtPlayer = null;
    }

    public PresetMovement Execute(Preset? preset, bool allowTargeting, float estimatedAnimLockDelay, bool isMoving)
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
        if (preset != _builtPreset || plan != _builtPlan || player != _builtPlayer || player.Class != _builtClass || player.Level != _builtLevel || pvp != _builtPvP || isRP != _builtRP)
        {
            Rebuild(preset, plan, player, isRP, pvp);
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

            if (!Resolve(type, m.Data.Definition, m.Values, preset, plan))
            {
                continue;
            }

            m.Module.Execute(new StrategyValues(m.Data.Definition.Configs, m.Values), target, estimatedAnimLockDelay, isMoving);
            positionsTarget |= type == typeof(GoToPositional) || type == typeof(StayCloseToTarget);
        }

        if (!Resolve(typeof(NormalMovement), _movementDefinition, _movementValues, preset, plan, _movementSet, _movementEmpty))
        {
            return new() { PositionsTarget = positionsTarget };
        }

        var strategy = new StrategyValues(_movementDefinition.Configs, _movementValues);
        var destinationOpt = strategy.Option(NormalMovement.Track.Destination);
        var destination = destinationOpt.As<NormalMovement.DestinationStrategy>();
        var destinationValue = destinationOpt.Value;
        var explicitDestination = destination == NormalMovement.DestinationStrategy.Explicit
            ? host.ResolveTargetLocation(destinationValue.Target, destinationValue.TargetParam, destinationValue.Offset1, destinationValue.Offset2)
            : default;
        var rangeOpt = strategy.Option(NormalMovement.Track.Range);
        var range = rangeOpt.As<NormalMovement.RangeStrategy>();
        var rangeReference = range != NormalMovement.RangeStrategy.Any ? host.ResolveTargetOverride(rangeOpt.Value.Target, rangeOpt.Value.TargetParam) : null;
        var castOpt = strategy.Option(NormalMovement.Track.Cast);
        var ignoreSpecialModes = strategy.Option(NormalMovement.Track.SpecialModes).As<NormalMovement.SpecialModesStrategy>() == NormalMovement.SpecialModesStrategy.Ignore;
        float? cushion = !_movementSet[(int)NormalMovement.Track.ForbiddenZoneCushion] ? null : strategy.Option(NormalMovement.Track.ForbiddenZoneCushion).As<NormalMovement.ForbiddenZoneCushionStrategy>() switch
        {
            NormalMovement.ForbiddenZoneCushionStrategy.Small => 0.5f,
            NormalMovement.ForbiddenZoneCushionStrategy.Medium => 1.5f,
            NormalMovement.ForbiddenZoneCushionStrategy.Large => 3f,
            _ => 0f
        };
        double? moveDelay = _movementSet[(int)NormalMovement.Track.DelayMovement] ? DelaySeconds(strategy.Option(NormalMovement.Track.DelayMovement).As<NormalMovement.DelayMovementStrategy>()) : null;
        double? dodgeDelay = strategy.Option(NormalMovement.Track.SeparateDodgeDelay).As<NormalMovement.SeparateDodgeDelayStrategy>() == NormalMovement.SeparateDodgeDelayStrategy.Enabled
            ? DelaySeconds(strategy.Option(NormalMovement.Track.DodgeDelayMovement).As<NormalMovement.DelayMovementStrategy>())
            : null;
        return new(destination, explicitDestination, destinationValue.ExpireIn, range, rangeReference, castOpt.As<NormalMovement.CastStrategy>(), castOpt.Value.ExpireIn, ignoreSpecialModes, cushion, moveDelay, dodgeDelay, positionsTarget);
    }

    private static double DelaySeconds(NormalMovement.DelayMovementStrategy strategy) => strategy switch
    {
        NormalMovement.DelayMovementStrategy.Short => 0.5d,
        NormalMovement.DelayMovementStrategy.Long => 1d,
        _ => 0d
    };

    private PlanExecution? ActivePlan() => !planner.PlanSuspended && planner.Planner?.Plan != null ? planner.Planner : null;

    private void Rebuild(Preset? preset, PlanExecution? plan, Actor player, bool isRP, bool pvp)
    {
        Clear();
        _builtPreset = preset;
        _builtPlan = plan;
        _builtPlayer = player;
        _builtClass = player.Class;
        _builtLevel = player.Level;
        _builtPvP = pvp;
        _builtRP = isRP;

        if (preset != null)
        {
            var modules = preset.Modules;
            var count = modules.Count;
            for (var i = 0; i < count; ++i)
            {
                TryAdd(modules[i], player, isRP, pvp);
            }
        }

        var planModules = plan?.Plan?.Modules;
        if (planModules != null)
        {
            var count = planModules.Count;
            for (var i = 0; i < count; ++i)
            {
                TryAdd(planModules[i], player, isRP, pvp);
            }
        }
    }

    private void TryAdd(IRotationModuleData data, Actor player, bool isRP, bool pvp)
    {
        if (data.Type == typeof(NormalMovement) || !RotationModuleRegistry.IsPresetModule(data.Type))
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
        _modules.Insert(insertionIndex, new(data, data.Builder(host, player), new StrategyValue[def.Configs.Count]));
    }

    private static StrategyValue PickTrackValue(StrategyValue? planEntry, StrategyValue? presetValue, StrategyValue? planDefault, StrategyConfig config)
        => planEntry ?? presetValue ?? planDefault ?? config.CreateEmpty();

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

    private static bool PresetSetsTrack(Preset.ModuleSettings module, int track, Preset.Modifier mods)
    {
        foreach (ref var s in module.SerializedSettings.AsSpan())
        {
            if (s.Track == track && (s.Mod & mods) == s.Mod)
            {
                return true;
            }
        }
        foreach (ref var s in module.TransientSettings.AsSpan())
        {
            if (s.Track == track && (s.Mod & mods) == s.Mod)
            {
                return true;
            }
        }
        return false;
    }

    private bool Resolve(Type type, RotationModuleDefinition def, StrategyValue[] values, Preset? preset, PlanExecution? plan, bool[]? isSet = null, StrategyValue[]? empty = null)
    {
        var presetIndex = -1;
        if (preset != null)
        {
            var modules = preset.Modules;
            var count = modules.Count;
            for (var i = 0; i < count; ++i)
            {
                if (modules[i].Type == type)
                {
                    presetIndex = i;
                    break;
                }
            }
        }

        var planIndex = plan?.FindModule(type) ?? -1;
        if (presetIndex < 0 && planIndex < 0)
        {
            return false;
        }

        var mods = Preset.CurrentModifiers();
        var presetValues = presetIndex >= 0 ? preset!.ActiveStrategyOverrides(presetIndex, mods).Values : null;
        var ws = host.WorldState;
        var slot = host.PlayerSlot;
        var configs = def.Configs;
        var len = values.Length;
        for (var i = 0; i < len; ++i)
        {
            var planEntry = planIndex >= 0 ? plan!.ActiveEntryValue(planIndex, i, ws, slot) : null;
            var planDefault = planIndex >= 0 ? plan!.DefaultValue(planIndex, i) : null;
            values[i] = PickTrackValue(planEntry, presetValues?[i], planDefault, configs[i]);
            if (isSet != null)
            {
                isSet[i] = planEntry != null || planDefault != null && !Equals(planDefault, empty?[i]) || presetIndex >= 0 && PresetSetsTrack(preset!.Modules[presetIndex], i, mods);
            }
        }
        return true;
    }
}

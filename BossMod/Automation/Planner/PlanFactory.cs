namespace BossMod.Autorotation;

public static class PlanFactory
{
    public const string UtilityCategory = "Utility for planner";

    public static readonly Class[] Jobs =
    [
        Class.PLD, Class.WAR, Class.DRK, Class.GNB,
        Class.WHM, Class.SCH, Class.AST, Class.SGE,
        Class.MNK, Class.DRG, Class.NIN, Class.SAM, Class.RPR, Class.VPR,
        Class.BRD, Class.MCH, Class.DNC,
        Class.BLM, Class.SMN, Class.RDM, Class.PCT,
    ];

    public static Plan Create(BossModuleRegistry.Info encounter, Class cls, string name)
    {
        var plan = new Plan(name, encounter.ModuleType) { Guid = Guid.NewGuid().ToString(), Class = cls, Level = encounter.PlanLevel };
        foreach (var (type, entry) in RotationModuleRegistry.OrderedModules)
        {
            var def = entry.Definition;
            if (def.Category != UtilityCategory || def.PvP == PvPCompatibility.PvPOnly || def.Classes.Raw == ~0ul || !def.Classes[(int)cls] || def.MinLevel > plan.Level)
            {
                continue;
            }
            plan.AddModule(type, def, entry.Builder);
        }
        return plan;
    }

    public static Plan Duplicate(Plan source, string name)
    {
        var copy = source.MakeClone();
        copy.Guid = Guid.NewGuid().ToString();
        copy.Name = name;
        return copy;
    }

    public static string NextName(PlanDatabase db, Type encounter, Class cls)
    {
        var plans = db.GetPlans(encounter, cls).Plans;
        for (var i = plans.Count + 1; ; ++i)
        {
            var name = $"Plan {i}";
            if (!plans.Exists(p => p.Name == name))
            {
                return name;
            }
        }
    }

    public static bool IsReadableByRotationSolver(StrategyConfigTrack config) => config.Options.Count > 1 && (config.AssociatedActions.Count == 1 || config.AssociatedActions.Count == config.Options.Count - 1);

    public static ActionID OptionAction(StrategyConfigTrack config, int option)
    {
        var actions = config.AssociatedActions;
        if (option <= 0 || option >= config.Options.Count)
        {
            return default;
        }
        if (actions.Count == config.Options.Count - 1)
        {
            return actions[option - 1];
        }
        return actions.Count == 1 ? actions[0] : default;
    }

    public static bool IsActionModule(RotationModuleDefinition definition)
    {
        var configs = definition.Configs;
        var count = configs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (configs[i] is StrategyConfigTrack { AssociatedActions.Count: > 0 })
            {
                return true;
            }
        }
        return false;
    }

    public static (int Entries, int Readable) CountEntries(Plan plan)
    {
        var entries = plan.Targeting.Count;
        var readable = 0;
        foreach (var m in plan.Modules)
        {
            for (var i = 0; i < m.Tracks.Count; ++i)
            {
                var track = m.Tracks[i];
                entries += track.Count;
                if (m.Definition.Configs[i] is StrategyConfigTrack config && IsReadableByRotationSolver(config))
                {
                    foreach (var e in track)
                    {
                        if (!e.Disabled && e.Value is StrategyValueTrack value && OptionAction(config, value.Option) != default)
                        {
                            ++readable;
                        }
                    }
                }
            }
        }
        return (entries, readable);
    }
}

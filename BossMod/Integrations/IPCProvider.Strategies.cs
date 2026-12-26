using BossMod.Autorotation;

namespace BossMod;

sealed partial class IPCProvider
{
    private sealed record class StrategyModuleDescription(string Type, string Name, string Description, string Category, bool IsAutomovementModule, int MinLevel, int MaxLevel, List<Class> Classes, List<StrategyTrack>? Tracks);
    private readonly record struct StrategyTrack(string Name, string DisplayName, string Kind, double? Min, double? Max, List<StrategyTrackOption>? Options);
    private readonly record struct StrategyTrackOption(string Name, string DisplayName, int MinLevel, int MaxLevel);

    private void RegisterStrategies()
    {
        Register("Strategies.GetModules", static () =>
        {
            List<StrategyModuleDescription> result = [];
            foreach (var (type, entry) in RotationModuleRegistry.OrderedModules)
            {
                result.Add(Describe(type, entry, false));
            }
            return ToJson(result);
        });
        Register("Strategies.GetModule", static (string? moduleType) =>
            moduleType != null && RotationModuleRegistry.FindType(moduleType) is { } type && RotationModuleRegistry.Modules.TryGetValue(type, out var entry) ? ToJson(Describe(type, entry, true)) : null);
    }

    private static StrategyModuleDescription Describe(Type type, RotationModuleRegistry.Entry entry, bool includeTracks)
    {
        var def = entry.Definition;
        List<Class> classes = [];
        foreach (var c in Enum.GetValues<Class>())
        {
            if (c != Class.None && def.Classes[(int)c])
            {
                classes.Add(c);
            }
        }
        return new(type.FullName ?? type.Name, def.DisplayName, def.Description, def.Category, entry.IsAutomovementModule, def.MinLevel, def.MaxLevel, classes, includeTracks ? def.Configs.ConvertAll(DescribeTrack) : null);
    }

    private static StrategyTrack DescribeTrack(StrategyConfig config) => config switch
    {
        StrategyConfigTrack track => new(track.InternalName, track.UIName, "Option", null, null, track.Options.ConvertAll(static o => new StrategyTrackOption(o.InternalName, o.UIName, o.MinLevel, o.MaxLevel))),
        StrategyConfigFloat number => new(number.InternalName, number.UIName, "Float", number.MinValue, number.MaxValue, null),
        StrategyConfigInt number => new(number.InternalName, number.UIName, "Int", number.MinValue, number.MaxValue, null),
        _ => new(config.InternalName, config.UIName, "Unknown", null, null, null)
    };
}

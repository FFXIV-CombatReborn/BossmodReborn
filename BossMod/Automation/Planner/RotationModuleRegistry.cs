using System.Collections.Frozen;

namespace BossMod.Autorotation;

// database containing all registered rotation module definitions and builder functions
public static class RotationModuleRegistry
{
    public readonly record struct Entry(RotationModuleDefinition Definition, Func<IRotationModuleHost, Actor, StrategyModule> Builder, bool IsAutomovementModule);

    private static readonly FrozenDictionary<string, Type> _modulesByName;
    public static readonly FrozenDictionary<Type, Entry> Modules;
    public static readonly ImmutableArray<KeyValuePair<Type, Entry>> OrderedModules;

    static RotationModuleRegistry()
    {
        Dictionary<Type, Entry> modules = [];
        Dictionary<string, Type> modulesByName = [];
        GeneratedRegistries.RegisterRotationModules(modules, modulesByName);
        Modules = modules.ToFrozenDictionary();
        OrderedModules = [.. modules];
        _modulesByName = modulesByName.ToFrozenDictionary();
    }

    public static bool IsAutomovementModule(Type type) => Modules.TryGetValue(type, out var entry) && entry.IsAutomovementModule;

    public static Type? FindType(string typeName)
    {
        var assemblySeparator = typeName.IndexOf(',');
        return _modulesByName.GetValueOrDefault(assemblySeparator >= 0 ? typeName[..assemblySeparator].Trim() : typeName);
    }
}

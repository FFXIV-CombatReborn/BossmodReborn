using System.Reflection;

namespace BossMod;

public sealed class IntegrityMonitor(BossModuleManager bossmod, ZoneModuleManager zonemod)
{
    private const long HookScanIntervalMs = 1000;
    private const string HookLibrary = "MonoMod.RuntimeDetour";

    private readonly Dictionary<Assembly, HookTable?> _hookTables = [];
    private long _nextHookScan;

    public bool Compromised()
    {
        if (Integrity.Current == null)
        {
            CheckModules(bossmod.LoadedModules);
            CheckModules(bossmod.PendingModules);
            if (zonemod.ActiveModule is { } zone)
            {
                Integrity.Accept(zone.GetType());
            }
        }

        if (Environment.TickCount64 >= _nextHookScan)
        {
            _nextHookScan = Environment.TickCount64 + HookScanIntervalMs;
            RemoveHooks();
        }
        return Integrity.Current != null;
    }

    private static void CheckModules(List<BossModule> modules)
    {
        var count = modules.Count;
        for (var i = 0; i < count; ++i)
        {
            var module = modules[i];
            Integrity.Accept(module.GetType());
            var components = module.Components;
            var countC = components.Count;
            for (var j = 0; j < countC; ++j)
            {
                Integrity.Accept(components[j].GetType());
            }
        }
    }

    private void RemoveHooks()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        var len = assemblies.Length;
        for (var i = 0; i < len; ++i)
        {
            var assembly = assemblies[i];
            if (assembly.IsDynamic || assembly.FullName?.StartsWith(HookLibrary + ",", StringComparison.Ordinal) != true)
            {
                continue;
            }

            if (!_hookTables.TryGetValue(assembly, out var table))
            {
                _hookTables[assembly] = table = HookTable.Create(assembly);
                if (table == null)
                {
                    Service.Log($"[Integrity] Cannot read hooks from {assembly.FullName}");
                }
            }

            table?.RemoveOwnHooks();
        }
    }

    private sealed class HookTable(IDictionary tracked, MethodInfo info, PropertyInfo isDetoured, PropertyInfo? detours, PropertyInfo? ilHooks)
    {
        private readonly HashSet<MethodBase> _failed = [];

        public static HookTable? Create(Assembly assembly)
        {
            var manager = assembly.GetType($"{HookLibrary}.DetourManager");
            var info = manager?.GetMethod("GetDetourInfo", BindingFlags.Static | BindingFlags.Public, [typeof(MethodBase)]);
            var isDetoured = info?.ReturnType.GetProperty("IsDetoured");
            return manager?.GetField("detourStates", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) is not IDictionary tracked || info == null || isDetoured == null ? null
                : new(tracked, info, isDetoured, info.ReturnType.GetProperty("Detours"), info.ReturnType.GetProperty("ILHooks"));
        }

        public void RemoveOwnHooks()
        {
            foreach (var key in tracked.Keys)
            {
                if (key is MethodBase method && Integrity.IsOwn(method.DeclaringType) && info.Invoke(null, [method]) is { } state && isDetoured.GetValue(state) is true)
                {
                    RemoveFrom(method, state);
                }
            }
        }

        private void RemoveFrom(MethodBase method, object state)
        {
            var name = $"{method.DeclaringType?.Name}.{method.Name}";
            List<object> hooks = [];
            Collect(detours, state, hooks);
            Collect(ilHooks, state, hooks);
            Integrity.Report(hooks.Count != 0 ? Source(hooks[0]) : null, $"{name} was hooked");
            try
            {
                foreach (var hook in hooks)
                {
                    hook.GetType().GetMethod("Undo", Type.EmptyTypes)!.Invoke(hook, null);
                    Service.Log($"[Integrity] Removed a hook on {name} (source: {Source(hook)?.GetName().Name})");
                }
            }
            catch (Exception ex)
            {
                if (_failed.Add(method))
                {
                    Service.Log($"[Integrity] Cannot remove the hook on {name}: {ex.GetBaseException()}");
                }
            }
        }

        private static void Collect(PropertyInfo? property, object state, List<object> hooks)
        {
            if (property?.GetValue(state) is IEnumerable applied)
            {
                foreach (var hook in applied)
                {
                    hooks.Add(hook);
                }
            }
        }

        private static Assembly? Source(object hook)
        {
            var type = hook.GetType();
            return ((type.GetProperty("Entry") ?? type.GetProperty("ManipulatorMethod"))?.GetValue(hook) as MethodBase)?.Module.Assembly;
        }
    }
}

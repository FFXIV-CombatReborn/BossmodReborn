using System.Threading;

namespace BossMod.Replays.Visualization;

sealed class ModulePass : IDisposable
{
    public enum LifeKind
    {
        Loaded,
        Activated,
        Deactivated,
        Unloaded
    }

    public readonly record struct LifeEvent(DateTime Time, string Module, LifeKind Kind, string Detail);

    public readonly record struct ComponentSpan(string Module, string Name, string FullName, DateTime Start, DateTime End);

    public readonly record struct Fault(DateTime Time, string Module, string Message);

    public readonly record struct ArenaChange(DateTime Time, string Module, string Text);

    public sealed class Result
    {
        public readonly List<LifeEvent> Life = [];
        public readonly List<ComponentSpan> Components = [];
        public readonly List<Fault> Faults = [];
        public readonly List<ArenaChange> Arenas = [];
    }

    private readonly CancellationTokenSource _cancel = new();
    private int _progress;
    private readonly int _total;

    public readonly Task<Result> Task;

    public ModulePass(Replay replay)
    {
        _total = Math.Max(1, replay.Ops.Count);
        Task = System.Threading.Tasks.Task.Run(() => Run(replay, _cancel.Token), _cancel.Token);
    }

    public float Progress => Math.Clamp((float)Volatile.Read(ref _progress) / _total, 0f, 1f);

    public void Dispose()
    {
        _cancel.Cancel();
        _cancel.Dispose();
    }

    private Result Run(Replay replay, CancellationToken token)
    {
        var result = new Result();
        var player = new ReplayPlayer(replay);
        using var mgr = new BossModuleManager(player.WorldState, followConfig: false, quiet: true);
        var open = new Dictionary<BossComponent, int>();
        var arenas = new Dictionary<BossModule, (ArenaBounds Bounds, WPos Center)>();
        var seen = new HashSet<BossComponent>();
        var faultCount = new Dictionary<string, int>();

        void Life(BossModule m, LifeKind kind)
        {
            var detail = kind == LifeKind.Loaded ? $"primary {m.PrimaryActor.OID:X} [{m.PrimaryActor.InstanceID & 0xFFFF:X4}]" : "";
            result.Life.Add(new(player.WorldState.CurrentTime, m.GetType().Name, kind, detail));
        }

        void AddFault(string module, string message)
        {
            var key = $"{module}|{message}";
            var n = faultCount.GetValueOrDefault(key);
            faultCount[key] = n + 1;
            if (n < 5)
            {
                result.Faults.Add(new(player.WorldState.CurrentTime, module, message));
            }
        }

        void Close(BossModule m, DateTime now)
        {
            var closing = new List<BossComponent>();
            foreach (var (comp, index) in open)
            {
                if (comp.Module == m)
                {
                    closing.Add(comp);
                    result.Components[index] = result.Components[index] with { End = now };
                }
            }
            foreach (var comp in closing)
            {
                open.Remove(comp);
            }
            arenas.Remove(m);
        }

        using var loaded = mgr.ModuleLoaded.Subscribe(m => Life(m, LifeKind.Loaded));
        using var activated = mgr.ModuleActivated.Subscribe(m => Life(m, LifeKind.Activated));
        using var deactivated = mgr.ModuleDeactivated.Subscribe(m => Life(m, LifeKind.Deactivated));
        using var unloaded = mgr.ModuleUnloaded.Subscribe(m =>
        {
            Life(m, LifeKind.Unloaded);
            Close(m, player.WorldState.CurrentTime);
        });
        using var crashed = mgr.ModuleCrashed.Subscribe((m, ex) => AddFault(m.GetType().Name, Describe("Update", ex)));

        var ops = 0;
        void Step()
        {
            token.ThrowIfCancellationRequested();
            var now = player.WorldState.CurrentTime;
            try
            {
                mgr.Update();
            }
            catch (Exception ex)
            {
                AddFault(Owner(mgr, ex) ?? mgr.ActiveModule?.GetType().Name ?? "module manager", Describe("Update", ex));
            }

            try
            {
                Track(now);
            }
            catch (Exception ex)
            {
                AddFault("background run", Describe("Component tracking", ex));
            }

            ops = Math.Min(_total, ops + 1);
            if ((ops & 63) == 0)
            {
                Volatile.Write(ref _progress, PlayerProgress(player, replay));
            }
        }

        void Track(DateTime now)
        {
            for (var mi = 0; mi < mgr.LoadedModules.Count; ++mi)
            {
                var m = mgr.LoadedModules[mi];
                var name = m.GetType().Name;
                seen.Clear();
                for (var ci = 0; ci < m.Components.Count; ++ci)
                {
                    var comp = m.Components[ci];
                    seen.Add(comp);
                    if (!open.ContainsKey(comp))
                    {
                        open[comp] = result.Components.Count;
                        result.Components.Add(new(name, comp.GetType().Name, comp.GetType().FullName ?? comp.GetType().Name, now, DateTime.MaxValue));
                    }
                }

                List<BossComponent>? removed = null;
                foreach (var (comp, index) in open)
                {
                    if (comp.Module == m && !seen.Contains(comp))
                    {
                        (removed ??= []).Add(comp);
                        result.Components[index] = result.Components[index] with { End = now };
                    }
                }
                if (removed != null)
                {
                    foreach (var comp in removed)
                    {
                        open.Remove(comp);
                    }
                }

                if (m.StateMachine.ActiveState != null)
                {
                    var bounds = m.Bounds;
                    var center = m.Center;
                    if (!arenas.TryGetValue(m, out var previous) || !ReferenceEquals(previous.Bounds, bounds) || previous.Center != center)
                    {
                        arenas[m] = (bounds, center);
                        result.Arenas.Add(new(now, name, $"{bounds.GetType().Name} R={bounds.Radius:f2} center {center}"));
                    }
                }
            }
        }

        while (true)
        {
            try
            {
                player.AdvanceTo(DateTime.MaxValue, Step);
                break;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                AddFault(Owner(mgr, ex) ?? mgr.ActiveModule?.GetType().Name ?? "module manager", Describe("An event handler", ex));
            }
        }

        var end = replay.Ops[^1].Timestamp;
        for (var i = 0; i < result.Components.Count; ++i)
        {
            if (result.Components[i].End == DateTime.MaxValue)
            {
                result.Components[i] = result.Components[i] with { End = end };
            }
        }
        Volatile.Write(ref _progress, _total);
        return result;
    }

    private static int PlayerProgress(ReplayPlayer player, Replay replay)
    {
        var next = player.NextTimestamp();
        if (next == default)
        {
            return replay.Ops.Count;
        }
        var first = replay.Ops[0].Timestamp;
        var last = replay.Ops[^1].Timestamp;
        var fraction = last > first ? (next - first) / (last - first) : 1d;
        return (int)(fraction * replay.Ops.Count);
    }

    private static string? Owner(BossModuleManager mgr, Exception ex)
    {
        var frames = new System.Diagnostics.StackTrace(ex, false).GetFrames();
        foreach (var frame in frames)
        {
            var type = frame.GetMethod()?.DeclaringType;
            while (type != null && !typeof(BossComponent).IsAssignableFrom(type) && !typeof(BossModule).IsAssignableFrom(type))
            {
                type = type.DeclaringType;
            }
            if (type == null || type == typeof(BossComponent) || type == typeof(BossModule))
            {
                continue;
            }
            if (typeof(BossModule).IsAssignableFrom(type))
            {
                return type.Name;
            }
            foreach (var m in mgr.LoadedModules)
            {
                foreach (var c in m.Components)
                {
                    if (c.GetType() == type)
                    {
                        return $"{m.GetType().Name} / {type.Name}";
                    }
                }
            }
            return type.Name;
        }
        return null;
    }

    private static string Describe(string what, Exception ex) => $"{what} threw {ex.GetType().Name}: {ex.Message}{FirstFrame(ex)}";

    private static string FirstFrame(Exception ex)
    {
        var trace = ex.StackTrace;
        if (trace == null)
        {
            return "";
        }
        foreach (var line in trace.Split('\n'))
        {
            if (line.Contains("BossMod.", StringComparison.Ordinal))
            {
                return $" at {line.Trim()}";
            }
        }
        return "";
    }
}

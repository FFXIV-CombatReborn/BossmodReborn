using BossMod.AI;
using BossMod.Autorotation;
using BossMod.Pathfinding;
using Dalamud.Plugin.Ipc;
using System.Text.Json;

namespace BossMod;

sealed partial class IPCProvider : IDisposable
{
    public const string Prefix = "BossModReborn.";

    private const string UnknownCaller = "another plugin";
    private static readonly JsonSerializerOptions _jsonOptions = new(Serialization.BuildSerializationOptions()) { WriteIndented = false };

    private readonly List<Action> _unregister = [];
    private readonly ConcurrentQueue<(string Name, Action Send)> _events = [];
    private readonly BossModuleManager _bossmod;
    private string _caller = UnknownCaller;

    private DateTime Now => _bossmod.WorldState.CurrentTime;
    private Actor? Player => _bossmod.WorldState.Party.Player();

    public IPCProvider(BossModuleManager bossmod, ZoneModuleManager zonemod, AIHints hints, PlanManager planner, MovementOverride movement, AIManager ai, ObstacleMapManager obstacles, ReplayManagementWindow replays)
    {
        _bossmod = bossmod;
        try
        {
            RegisterGeneral();
            RegisterModules(zonemod);
            RegisterTimeline(planner);
            RegisterHints(hints, zonemod);
            RegisterMovement(hints, movement, ai);
            RegisterConfiguration();
            RegisterStrategies();
            RegisterPlans(planner);
            RegisterObstacles(obstacles);
            RegisterParty();
            RegisterReplays(replays);
        }
        catch
        {
            Unregister();
            throw;
        }
        Event("Initialized")();
    }

    public void Dispose()
    {
        Unregister();
        _events.Clear();
        Event("Disposed")();
        SendEvents();
    }

    public void SendEvents()
    {
        if (_events.IsEmpty)
        {
            return;
        }

        for (var count = _events.Count; count > 0 && _events.TryDequeue(out var e); --count)
        {
            try
            {
                e.Send();
            }
            catch (Exception ex)
            {
                Service.Logger.Error(ex, $"[IPC] A subscriber of {Prefix}{e.Name} failed");
            }
        }
    }

    private void RegisterGeneral()
    {
        Register("ApiVersion", static () => (1, 0));
        Register("Version", static () => typeof(IPCProvider).Assembly.GetName().Version?.ToString() ?? "");
        Register("OpenSettings", static (string? page) => RebornUI.MaterialUI.OpenSettings(page ?? ""), true);
    }

    private void Unregister()
    {
        foreach (var action in _unregister)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Service.Logger.Error(ex, "[IPC] Failed to unregister an endpoint");
            }
        }
        _unregister.Clear();
    }

    private static string ToJson<T>(T value) => JsonSerializer.Serialize(value, _jsonOptions);

    private static Class ParseClass(uint classJob) => classJob <= byte.MaxValue && Enum.IsDefined((Class)classJob) ? (Class)classJob : Class.None;

    private float SecondsUntil(DateTime time) => time == DateTime.MaxValue ? float.MaxValue : (float)(time - Now).TotalSeconds;

    private T Invoke<T>(ICallGateProvider provider, Func<T> func)
    {
        var caller = provider.GetContext()?.SourcePlugin?.InternalName ?? UnknownCaller;
        return Service.Framework.IsInFrameworkUpdateThread ? Execute() : Service.Framework.RunOnFrameworkThread(Execute).GetAwaiter().GetResult();

        T Execute()
        {
            _caller = caller;
            return func();
        }
    }

    private void OnUnregister(ICallGateProvider provider, bool command)
    {
        _unregister.Add(provider.UnregisterFunc);
        if (command)
        {
            _unregister.Add(provider.UnregisterAction);
        }
    }

    private void Register<TRet>(string name, Func<TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<TRet>(Prefix + name);
        provider.RegisterFunc(() => Invoke(provider, func));
        if (command)
        {
            provider.RegisterAction(() => _ = Invoke(provider, func));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, TRet>(string name, Func<T1, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, TRet>(Prefix + name);
        provider.RegisterFunc(a1 => Invoke(provider, () => func(a1)));
        if (command)
        {
            provider.RegisterAction(a1 => _ = Invoke(provider, () => func(a1)));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, T2, TRet>(string name, Func<T1, T2, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, TRet>(Prefix + name);
        provider.RegisterFunc((a1, a2) => Invoke(provider, () => func(a1, a2)));
        if (command)
        {
            provider.RegisterAction((a1, a2) => _ = Invoke(provider, () => func(a1, a2)));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, T2, T3, TRet>(string name, Func<T1, T2, T3, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, T3, TRet>(Prefix + name);
        provider.RegisterFunc((a1, a2, a3) => Invoke(provider, () => func(a1, a2, a3)));
        if (command)
        {
            provider.RegisterAction((a1, a2, a3) => _ = Invoke(provider, () => func(a1, a2, a3)));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, T2, T3, T4, TRet>(string name, Func<T1, T2, T3, T4, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, T3, T4, TRet>(Prefix + name);
        provider.RegisterFunc((a1, a2, a3, a4) => Invoke(provider, () => func(a1, a2, a3, a4)));
        if (command)
        {
            provider.RegisterAction((a1, a2, a3, a4) => _ = Invoke(provider, () => func(a1, a2, a3, a4)));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, T2, T3, T4, T5, TRet>(string name, Func<T1, T2, T3, T4, T5, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, T3, T4, T5, TRet>(Prefix + name);
        provider.RegisterFunc((a1, a2, a3, a4, a5) => Invoke(provider, () => func(a1, a2, a3, a4, a5)));
        if (command)
        {
            provider.RegisterAction((a1, a2, a3, a4, a5) => _ = Invoke(provider, () => func(a1, a2, a3, a4, a5)));
        }
        OnUnregister(provider, command);
    }

    private void Register<T1, T2, T3, T4, T5, T6, TRet>(string name, Func<T1, T2, T3, T4, T5, T6, TRet> func, bool command = false)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, T3, T4, T5, T6, TRet>(Prefix + name);
        provider.RegisterFunc((a1, a2, a3, a4, a5, a6) => Invoke(provider, () => func(a1, a2, a3, a4, a5, a6)));
        if (command)
        {
            provider.RegisterAction((a1, a2, a3, a4, a5, a6) => _ = Invoke(provider, () => func(a1, a2, a3, a4, a5, a6)));
        }
        OnUnregister(provider, command);
    }

    private Action Event(string name)
    {
        var provider = Service.PluginInterface.GetIpcProvider<object>(Prefix + name);
        return () => Enqueue(provider, name, provider.SendMessage);
    }

    private Action<T1> Event<T1>(string name)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, object>(Prefix + name);
        return a1 => Enqueue(provider, name, () => provider.SendMessage(a1));
    }

    private Action<T1, T2> Event<T1, T2>(string name)
    {
        var provider = Service.PluginInterface.GetIpcProvider<T1, T2, object>(Prefix + name);
        return (a1, a2) => Enqueue(provider, name, () => provider.SendMessage(a1, a2));
    }

    private void Enqueue(ICallGateProvider provider, string name, Action send)
    {
        if (provider.SubscriptionCount > 0)
        {
            _events.Enqueue((name, send));
        }
    }

    private void Track(EventSubscription subscription) => _unregister.Add(subscription.Dispose);
}

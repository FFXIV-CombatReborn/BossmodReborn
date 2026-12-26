using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Common;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using System.IO;
using System.Reflection;
using System.Threading;

[module: SkipLocalsInit]
namespace BossMod;

public sealed class Plugin : IAsyncDalamudPlugin
{
    public static string Name => "BossMod Reborn";

    private readonly IDalamudPluginInterface _dalamud;
    private readonly string _gameVersion = "unknown";

    private PresetDatabase _presetDB = null!;
    private PlanDatabase _planDB = null!;
    private WorldState _ws = null!;
    private AIHints _hints = null!;
    private BossModuleManager _bossmod = null!;
    private ZoneModuleManager _zonemod = null!;
    private AIHintsBuilder _hintsBuilder = null!;
    private MovementOverride _movementOverride = null!;
    private ActionManagerEx _amex = null!;
    private WorldStateGameSync _wsSync = null!;
    private PlanManager _planner = null!;
    private AI.AIManager _ai = null!;
    private AI.Broadcast _broadcast = null!;
    private IPCProvider _ipc = null!;
    private DTRProvider _dtr = null!;
    private MultiboxManager _mbox = null!;
    private PartyRolesManager _partyRoles = null!;
    private CancelCastTweak _cancelCastTweak = null!;
    private PluginCommands _commands = null!;
    private FrameUpdate _frame = null!;
    private IntegrityMonitor _integrity = null!;
    private bool _integrityWarned;
    private WorldOverlayNode? _worldOverlayNode;
    private ContentsFinderIndicator? _contentsFinderIndicator;
    private uint _cachedTerritoryId;
    private bool _cachedIsDeepDungeon;

    private BossModuleMainWindow _wndBossmod = null!;
    private BossModuleHintsWindow _wndBossmodHints = null!;
    private BossModulePrePullHintsWindow _wndBossmodPrePullHints = null!;
    private ZoneModuleWindow _wndZone = null!;
    private ReplayManagementWindow _wndReplay = null!;
    private PlanWindow _wndPlan = null!;
    private MainDebugWindow _wndDebug = null!;
    private RotationSolverRebornModule _rsr = null!;

    public Plugin(IDalamudPluginInterface dalamud, ISigScanner sigScanner, IDataManager dataManager)
    {
        _dalamud = dalamud;

        if (!dalamud.ConfigDirectory.Exists)
        {
            dalamud.ConfigDirectory.Create();
        }
        var type = dalamud.GetType().Assembly;
        var dalamudRoot = type.
                GetType("Dalamud.Service`1", true)!.MakeGenericType(type.GetType("Dalamud.Dalamud", true)!).
                GetMethod("Get")!.Invoke(null, BindingFlags.Default, null, [], null);
        var dalamudStartInfo = dalamudRoot?.GetType().GetProperty("StartInfo", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(dalamudRoot) as DalamudStartInfo;
        _gameVersion = dalamudStartInfo?.GameVersion?.ToString() ?? "unknown";
        Loc.ClientLanguage = dalamudStartInfo?.Language.ToString() ?? "";

        InteropGenerator.Runtime.Resolver.GetInstance.Setup(sigScanner.SearchBase, _gameVersion, new(dalamud.ConfigDirectory.FullName + "/cs.json"));
        FFXIVClientStructs.Interop.Generated.Addresses.Register();
        Dx11ArenaRenderer.Initialize(_dalamud.UiBuilder.DeviceHandle);
        dalamud.Create<Service>();
        Service.LogHandlerDebug = msg => Service.Logger.Debug(msg);
        Service.LogHandlerVerbose = msg => Service.Logger.Verbose(msg);
        Service.LuminaGameData = dataManager.GameData;
        Service.WindowSystem = new("bmr");
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        await Task.Run(InteropGenerator.Runtime.Resolver.GetInstance.Resolve, cancellationToken);

        await Task.Run(() =>
        {
            Service.Config.Initialize();
            Service.Config.LoadFromFile(_dalamud.ConfigFile);

            var autorotDir = new DirectoryInfo(_dalamud.ConfigDirectory.FullName + "/autorot");
            if (!autorotDir.Exists)
            {
                autorotDir.Create();
            }
            _presetDB = new(autorotDir.FullName + "/presets", new(_dalamud.AssemblyLocation.DirectoryName! + "/RebornPresets.json"));
            _planDB = new(autorotDir.FullName + "/plans");
        }, cancellationToken);

        await Service.Framework.RunOnFrameworkThread(InitOnFrameworkThread);
    }

    private unsafe void InitOnFrameworkThread()
    {
        Service.Condition.ConditionChange += OnConditionChanged;
        MultiboxUnlock.Exec();
        Camera.Instance = new();
        _worldOverlayNode = new();
        Dx11ArenaRenderer.SetWorldOverlayNode(_worldOverlayNode);
        _contentsFinderIndicator = new();


        ActionDefinitions.Instance.UnlockCheck = QuestUnlocked; // ensure action definitions are initialized and set unlock check functor (we don't really store the quest progress in clientstate, for now at least)

        var qpf = (ulong)FFXIVClientStructs.FFXIV.Client.System.Framework.Framework.Instance()->PerformanceCounterFrequency;
        _rsr = new(_dalamud);
        _ws = new(qpf, _gameVersion);
        _hints = new();
        _cancelCastTweak = new(_ws, _hints);
        _bossmod = new(_ws);
        _zonemod = new(_ws);
        _integrity = new(_bossmod, _zonemod);
        _hintsBuilder = new(_ws, _bossmod, _zonemod, _rsr);
        _movementOverride = new(_dalamud);
        _amex = new(_ws, _hints, _movementOverride, _rsr);
        _wsSync = new(_ws, _amex);
        _planner = new(_planDB, _bossmod, _hints, rotationSolverActive: () => _rsr.IsAutorotationActive);
        _ai = new(_ws, _hints, _bossmod, _presetDB, _planner, _amex, _movementOverride);
        _broadcast = new();
        _ipc = new(_bossmod, _hints, _planner, _movementOverride, _ai, _hintsBuilder.Obstacles);
        _dtr = new(_planner, _ai);
        _mbox = new(_presetDB, _ws);
        _partyRoles = new(_ws);
        _wndBossmod = new(_bossmod, _zonemod);
        Service.BossModWindow = _wndBossmod;
        _wndBossmodHints = new(_bossmod, _zonemod);
        _wndBossmodPrePullHints = new(_bossmod);
        _wndZone = new(_zonemod);
        var config = Service.Config.Get<ReplayManagementConfig>();
        var defaultReplayDir = new DirectoryInfo(_dalamud.ConfigDirectory.FullName + "/replays");
        var replayDir = string.IsNullOrEmpty(config.ReplayFolder) ? defaultReplayDir.FullName : config.ReplayFolder;
        _wndReplay = new ReplayManagementWindow(_ws, _bossmod, _planDB, defaultReplayDir);
        UIPlanDatabaseEditor.ReplayDirectory = new(replayDir);
        _wndPlan = new(_planner, _amex, () => OpenSettings("Presets"));
        _wndDebug = new(_ws, _planner, _zonemod, _amex, _movementOverride, _hintsBuilder, _rsr);
        RebornUI.MaterialUI.Start(_dalamud, _ws, _presetDB, _planDB, _planner, _ai, new DirectoryInfo(replayDir));
        _commands = new(OpenSettings, _wndDebug, _wndReplay, _wndPlan, _ai, _planner);
        _frame = new(_ws, _hints, _wsSync, _partyRoles, _bossmod, _zonemod, _hintsBuilder, _amex, _movementOverride, _planner, _ai, _broadcast, _dtr, new(_ws, _hints, _movementOverride, _amex, _cancelCastTweak));

        _dalamud.UiBuilder.DisableAutomaticUiHide = true;
        _dalamud.UiBuilder.Draw += _frame.Run;
        _dalamud.UiBuilder.Draw += UpdateConfig;
        _dalamud.UiBuilder.Draw += CheckIntegrity;
        _dalamud.ActivePluginsChanged += OnActivePluginsChanged;
        _dalamud.UiBuilder.OpenMainUi += () => OpenSettings("");
        _dalamud.UiBuilder.OpenConfigUi += () => OpenSettings("");
    }

    public async ValueTask DisposeAsync()
    {
        await Service.Framework.RunOnFrameworkThread(() =>
        {
            if (_frame != null)
            {
                _dalamud.UiBuilder.Draw -= _frame.Run;
            }
            _dalamud.UiBuilder.Draw -= UpdateConfig;
            _dalamud.UiBuilder.Draw -= CheckIntegrity;
            _dalamud.ActivePluginsChanged -= OnActivePluginsChanged;
            _wndBossmod?.Dispose();
            Service.Condition.ConditionChange -= OnConditionChanged;
            Dx11ArenaRenderer.SetWorldOverlayNode(null);
            _worldOverlayNode?.Dispose();
            _worldOverlayNode = null;
            _contentsFinderIndicator?.Dispose();
            _contentsFinderIndicator = null;
            Dx11ArenaRenderer.Shutdown();
            RebornUI.MaterialUI.Stop();
        });
        _commands?.Dispose();
        Replays.Visualization.GaugeVisualizer.Dispose();
        _wndDebug?.Dispose();
        _wndPlan?.Dispose();
        _wndReplay?.Dispose();
        _wndZone?.Dispose();
        _wndBossmodPrePullHints?.Dispose();
        _wndBossmodHints?.Dispose();
        _partyRoles?.Dispose();
        _mbox?.Dispose();
        _dtr?.Dispose();
        _ipc?.Dispose();
        _ai?.Dispose();
        _planner?.Dispose();
        await Service.Framework.RunOnFrameworkThread(() =>
        {
            _wsSync?.Dispose();
            _amex?.Dispose();
            _movementOverride?.Dispose();
        });
        _hintsBuilder?.Dispose();
        _zonemod?.Dispose();
        _bossmod?.Dispose();
        _rsr?.Dispose();
        Service.Config.Flush();
        GarbageCollection();
    }

    private static void UpdateConfig() => Service.Config.Update(ImGui.IsAnyItemActive());

    private void CheckIntegrity()
    {
        if (!_integrity.Compromised() || _integrityWarned)
        {
            return;
        }

        _integrityWarned = true;
        var notice = new IntegrityNotice(_dalamud, Integrity.Current!);
        if (Service.Condition[ConditionFlag.InCombat])
        {
            Service.Notifications.AddNotification(new()
            {
                Title = Name,
                Content = notice.Message,
                Type = Dalamud.Interface.ImGuiNotification.NotificationType.Warning,
                InitialDuration = TimeSpan.FromSeconds(30d),
            });
        }
    }

    private static void OnActivePluginsChanged(IActivePluginsChangedEventArgs args)
    {
        if (args.Kind is not PluginListInvalidationKind.Unloaded)
        {
            return;
        }

        foreach (var name in args.AffectedInternalNames)
        {
            Service.Config.ClearTemporary(name);
        }
    }

    private static void OpenSettings(string page)
    {
        if (!RebornUI.MaterialUI.OpenSettings(page))
        {
            Service.Logger.Error("[RebornUI] Settings window is unavailable");
        }
    }

    private unsafe bool QuestUnlocked(uint link)
    {
        if (link == 0)
        {
            return true;
        }
        var territoryId = FFXIVClientStructs.FFXIV.Client.Game.GameMain.Instance()->CurrentTerritoryTypeId;
        if (territoryId != _cachedTerritoryId)
        {
            _cachedTerritoryId = territoryId;
            _cachedIsDeepDungeon = Service.LuminaRow<Lumina.Excel.Sheets.TerritoryType>(territoryId)?.TerritoryIntendedUse.RowId == 31u;
        }
        return _cachedIsDeepDungeon || UIState.Instance()->IsUnlockLinkUnlockedOrQuestCompleted(link);
    }

    private static void OnConditionChanged(ConditionFlag flag, bool value)
    {
        Service.Log($"Condition change: {flag}={value}");
    }

    public static void GarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}

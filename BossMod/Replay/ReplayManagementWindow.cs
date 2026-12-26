using BossMod.Autorotation;
using BossMod.RebornUI;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Windowing;
using Lumina.Excel.Sheets;
using RebornMaterial;
using System.Diagnostics;
using System.IO;

namespace BossMod;

public sealed class ReplayManagementWindow : RebornPanelWindow
{
    private readonly WorldState _ws;
    private readonly DirectoryInfo _defaultLogDir;
    private DirectoryInfo _logDir;
    private static readonly ReplayManagementConfig _config = Service.Config.Get<ReplayManagementConfig>();
    private readonly ReplayManager _manager;
    private readonly ReplayUploader _uploader;
    private readonly ReplayLibrary _library;
    private readonly EventSubscriptions _subscriptions;
    private readonly BossModuleManager _bmm;
    private ReplayRecorder? _recorder;
    private string _message = "";
    private bool _recordingManual; // recording was started manually, and so should not be stopped automatically
    private readonly HashSet<BossModule> _active = [];
    private readonly Dictionary<BossModule, EventSubscription> _listeners = [];
    private readonly ReplayArchive _archive = new();
    private RecordingSession? _session;
    private ReplayDuty _duty;
    private uint _territory;
    private uint _pendingCompletion;
    private readonly AutoRecording _auto = new();
    private bool _combat;
    private readonly FileDialogManager _folderDialog = new();
    private string _lastErrorMessage = "";
    private DalamudLinkPayload? _startLinkPayload;
    private DalamudLinkPayload? _uploadLinkPayload;
    private DalamudLinkPayload? _disableAlertLinkPayload;

    private static readonly WindowSizeConstraints _constraints = new()
    {
        MinimumSize = new(420f, 320f),
        MaximumSize = new(5000f, 5000f),
    };

    public ReplayManagementWindow(WorldState ws, BossModuleManager bmm, PlanDatabase plans, DirectoryInfo logDir) : base("Replay Management###Replay recorder", "BMR - Replay Management", new(680f, 580f), _constraints)
    {
        _ws = ws;
        _defaultLogDir = logDir;
        _logDir = string.IsNullOrEmpty(_config.ReplayFolder) ? _defaultLogDir : new DirectoryInfo(_config.ReplayFolder);
        _manager = new(plans, _logDir.FullName);
        _uploader = new(() => _logDir, () => _recorder?.LogPath);
        Service.ReplayUploader = _uploader;
        _library = new(() => _logDir, _manager.Open);
        Service.ReplayLibrary = _library;
        _bmm = bmm;
        _subscriptions = new
        (
            _config.Modified.ExecuteAndSubscribe(() =>
            {
                IsOpen = _config.ShowUI;
                UpdateLogDirectory();
            }),
            _ws.CurrentZoneChanged.Subscribe(op => OnZoneChange(op.CFCID)),
            _ws.FrameStarted.Subscribe(_ => Tick()),
            _ws.DirectorUpdate.Subscribe(OnDirectorUpdate),
            _ws.Actors.InCombatChanged.Subscribe(actor =>
            {
                if (actor == _ws.Party.Player())
                    OnCombat(actor.InCombat);
            }),
            _ws.Client.ActiveFateChanged.Subscribe(op => _session?.OnFate(op.Value.ID)),
            _bmm.ModuleLoaded.Subscribe(Watch),
            _bmm.ModuleUnloaded.Subscribe(Unwatch),
            _bmm.ModuleCrashed.Subscribe((m, _) => _session?.Fault(m, null, true)),
            _bmm.ModuleActivated.Subscribe(OnModuleActivation),
            _bmm.ModuleDeactivated.Subscribe(OnModuleDeactivation)
        );
        Service.DutyState.DutyCompleted += OnDutyCompleted;
        OnZoneChange(_ws.CurrentCFCID);
        foreach (var module in _bmm.LoadedModules)
        {
            Watch(module);
            if (module.StateMachine.ActiveState != null)
                OnModuleActivation(module);
        }

        RespectCloseHotkey = false;
    }

    protected override void Dispose(bool disposing)
    {
        Service.DutyState.DutyCompleted -= OnDutyCompleted;
        FinishRecording(false);
        _archive.Dispose();
        foreach (var listener in _listeners.Values)
            listener.Dispose();
        _subscriptions.Dispose();
        _manager.Dispose();
        if (Service.ReplayUploader == _uploader)
        {
            Service.ReplayUploader = null;
        }
        _uploader.Dispose();
        if (Service.ReplayLibrary == _library)
        {
            Service.ReplayLibrary = null;
        }
        _library.Dispose();
        if (_startLinkPayload != null)
        {
            Service.ChatGui.RemoveChatLinkHandler(0u);
            _startLinkPayload = null;
        }
        if (_uploadLinkPayload != null)
        {
            Service.ChatGui.RemoveChatLinkHandler(1u);
            _uploadLinkPayload = null;
        }
        if (_disableAlertLinkPayload != null)
        {
            Service.ChatGui.RemoveChatLinkHandler(2u);
            _disableAlertLinkPayload = null;
        }
        base.Dispose(disposing);
    }

    public void SetVisible(bool vis)
    {
        if (_config.ShowUI != vis)
        {
            _config.ShowUI = vis;
            _config.Modified.Fire();
        }
    }

    public override void PreOpenCheck() => _manager.Update();

    protected override string Title => Loc.T("Replay Management");

    protected override (string Text, Vector4? Color) Status
        => IsRecording() ? (Loc.T("Recording"), M3.Scheme.Error) : (Loc.T("Idle"), null);

    protected override void DrawContents()
    {
        using (M3Card.Begin("replay_recording", Loc.T("Recording"), FontAwesomeIcon.Video))
        {
            var recording = IsRecording();
            var flow = new M3Flow();
            if (ReplayManager.ActionButton(ref flow, "##record", recording ? Loc.T("Stop recording") : Loc.T("Start recording"),
                    recording ? M3ButtonStyle.Tonal : M3ButtonStyle.Filled, recording ? FontAwesomeIcon.Stop : FontAwesomeIcon.Circle))
            {
                if (recording)
                {
                    StopRecording();
                }
                else
                {
                    StartRecording("", true);
                    _lastErrorMessage = IsRecording() ? "" : Loc.T("Could not start recording. Check the replay folder and try again.");
                }
            }

            if (ReplayManager.ActionButton(ref flow, "##select_replay_folder", Loc.T("Select folder"), M3ButtonStyle.Outlined, FontAwesomeIcon.Folder))
            {
                _folderDialog.OpenFolderDialog(Loc.T("Select replay folder"), (success, path) =>
                {
                    if (success)
                    {
                        _lastErrorMessage = "";
                        _config.ReplayFolder = path;
                        _config.Modified.Fire();
                    }
                }, _logDir.FullName);
            }

            if (ReplayManager.ActionButton(ref flow, "##open_replay_folder", Loc.T("Open folder"), M3ButtonStyle.Text, FontAwesomeIcon.FolderOpen))
            {
                _lastErrorMessage = OpenDirectory(_logDir);
            }

            M3Text.Draw(_logDir.FullName, M3TextStyle.Muted, wrap: true);

            if (IsRecording())
            {
                M3Widgets.Divider();
                var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);
                M3Widgets.TextField("##log_marker", Loc.T("Log marker"), ref _message, width, 1024);
                if (M3Widgets.Button("##add_log_marker", Loc.T("Add marker"), M3ButtonStyle.Tonal, FontAwesomeIcon.Tag, enabled: _message.Length > 0))
                {
                    _ws.Execute(new WorldState.OpUserMarker(_message));
                    _message = "";
                }
            }

            if (_lastErrorMessage.Length > 0)
            {
                M3Widgets.Banner("##replay_folder_error", _lastErrorMessage, M3Severity.Error, FontAwesomeIcon.ExclamationCircle);
            }
        }

        _folderDialog.Draw();
        _manager.Draw();
    }

    public bool IsRecording() => _recorder != null;

    public string? RecordingPath => _recorder?.LogPath;

    public override void OnClose()
    {
        SetVisible(false);
        base.OnClose();
    }

    public bool ShouldAutoRecord => _config.AutoRecord2 && (_config.AutoARR || !Service.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.DutyRecorderPlayback]);

    private void OnZoneChange(uint cfcId)
    {
        var changed = _duty.Id != cfcId || _territory != _ws.CurrentZone;
        if (!changed)
            return;
        if (_recordingManual && _session != null)
            _session.Mixed = true;
        else
            FinishRecording();

        _duty = ReplayDuty.Get(cfcId);
        _territory = _ws.CurrentZone;
        _auto.Reset();
        _combat = false;
        _pendingCompletion = 0;
        _active.Clear();
        foreach (var listener in _listeners.Values)
            listener.Dispose();
        _listeners.Clear();
        UpdateAutomatic();
        if (_config.ImportantDutyAlert && _duty is { Missing: true, Excluded: false } && !IsRecording())
        {
            _startLinkPayload ??= Service.ChatGui.AddChatLinkHandler(0u, (id, str) =>
            {
                if (id == default)
                {
                    StartRecording("", true);
                    if (IsRecording())
                        Service.ChatGui.Print("[BMR] Replay recording started");
                }
            });
            _disableAlertLinkPayload ??= Service.ChatGui.AddChatLinkHandler(2u, (id, str) =>
            {
                if (id == 2u)
                {
                    _config.ImportantDutyAlert = false;
                    _config.Modified.Fire();
                    Service.ChatGui.Print("[BMR] Important duty alert disabled");
                }
            });
            var alertPayload =
                new TextPayload("[BMR] This duty does not yet have a complete module. Recording and uploading a replay will help enable module creation. ");
            var linkTextPayload = new TextPayload("[Start replay recording]");
            var disableTextPayload = new TextPayload("[Permanently disable these alerts]");

            var seString = new SeStringBuilder()
                .Add(alertPayload)
                .Add(_startLinkPayload)
                .Add(linkTextPayload)
                .Add(RawPayload.LinkTerminator)
                .AddText(" ")
                .Add(_disableAlertLinkPayload)
                .Add(disableTextPayload)
                .Add(RawPayload.LinkTerminator)
                .Build();
            Service.ChatGui.Print(seString);
        }
    }

    private void Watch(BossModule module)
    {
        if (module is DemoModule || _listeners.ContainsKey(module))
            return;
        _listeners.Add(module, module.Error.Subscribe((m, component, _) => _session?.Fault(m, component, false)));
    }

    private void Unwatch(BossModule module)
    {
        if (_listeners.Remove(module, out var listener))
            listener.Dispose();
        OnModuleDeactivation(module);
    }

    private void OnModuleActivation(BossModule module)
    {
        if (module is DemoModule || !_active.Add(module))
            return;
        if (_active.Count == 1)
            _session?.Module(true);
        if (_duty.Id == 0)
            UpdateAutomatic(module);
    }

    private void OnModuleDeactivation(BossModule module)
    {
        if (!_active.Remove(module) || _active.Count > 0)
            return;
        _session?.Module(false);
        if (_duty.Id == 0)
            UpdateAutomatic();
    }

    private void OnDutyCompleted(Dalamud.Game.DutyState.IDutyStateEventArgs args)
        => System.Threading.Interlocked.Exchange(ref _pendingCompletion, args.ContentFinderCondition.RowId);

    private void OnDirectorUpdate(WorldState.OpDirectorUpdate op)
    {
        if (op.UpdateID == 0x40000005)
            _session?.Wipe();
        if (op.UpdateID == 0x40000003)
            Complete();
    }

    private void Complete()
    {
        if (!_duty.CanClear)
            return;
        _auto.Complete(_ws.CurrentTime);
        _session?.Complete();
    }

    private void UpdateAutomatic(BossModule? module = null)
    {
        if (_recordingManual)
            return;
        var record = _auto.ShouldRecord(_duty, _ws.CurrentTime, ShouldAutoRecord, _combat, _active.Count > 0, IsRecording());
        if (record && !IsRecording())
            StartRecording(module == null ? "" : $"{module.GetType().Name}-");
        else if (!record && IsRecording())
            FinishRecording();
    }

    private void OnCombat(bool combat)
    {
        if (_combat == combat)
            return;
        _combat = combat;
        _session?.Combat(combat);
        if (_duty.Field)
            UpdateAutomatic();
    }

    private void Tick()
    {
        if (System.Threading.Volatile.Read(ref _pendingCompletion) != 0)
        {
            var completed = System.Threading.Interlocked.Exchange(ref _pendingCompletion, 0);
            if (completed != 0 && completed == _duty.Id)
                Complete();
        }
        if (_listeners.Count > _bmm.LoadedModules.Count)
        {
            foreach (var module in _listeners.Keys)
                if (!_bmm.LoadedModules.Contains(module))
                    Unwatch(module);
        }
        OnCombat(_ws.Party.Player()?.InCombat == true);
        UpdateAutomatic();
    }

    public void StartRecording(string prefix, bool manual = false)
    {
        if (IsRecording())
        {
            return; // already recording
        }

        try
        {
            _logDir.Create();
        }
        catch (Exception ex)
        {
            _auto.Suppress();
            Service.Log($"Failed to create the replay folder: {ex}");
            return;
        }

        try
        {
            _recorder = new(_ws, _config.WorldLogFormat, true, _logDir, prefix + GetPrefix(), _config.Anonymize);
            _recordingManual = manual;
            _session = new(_ws, _duty);
            if (_combat)
                _session.Combat(true);
            if (_active.Count > 0)
                _session.Module(true);
        }
        catch (Exception ex)
        {
            _auto.Suppress();
            Service.Log($"Failed to start recording: {ex}");
        }
    }

    public void StopRecording()
    {
        if (IsRecording())
            _auto.Suppress();
        FinishRecording();
    }

    private void FinishRecording(bool notify = true)
    {
        if (_recorder is not { } recorder || _session is not { } session)
            return;
        _recorder = null;
        _session = null;
        _recordingManual = false;
        var summary = session.Finish();
        try
        {
            using (recorder)
                recorder.WriteSummary(summary);
            _archive.Enqueue(recorder.LogPath, summary, _config);
        }
        catch (Exception ex)
        {
            Service.Log($"Failed to finish recording: {ex}");
            return;
        }
        if (notify && _config.ImportantDutyAlert && session.Duty.ForFate(summary.Fate) is { Missing: true, Excluded: false } && !summary.Mixed)
        {
            _uploadLinkPayload ??= Service.ChatGui.AddChatLinkHandler(1u, (id, str) =>
            {
                if (id == 1u)
                {
                    MaterialUI.OpenSettings(nameof(ReplayManagementConfig));
                }
            });
            var alertPayload =
                new TextPayload(
                    "[BMR] You recorded a duty without a complete module. Uploading this replay helps with module development. ");
            var linkTextPayload = new TextPayload("[Upload the replay]");
            var seString = new SeStringBuilder().Add(alertPayload).Add(_uploadLinkPayload).Add(linkTextPayload).Add(RawPayload.LinkTerminator).Build();
            Service.ChatGui.Print(seString);
        }
    }

    public void UpdateLogDirectory()
    {
        var newLogDir = string.IsNullOrEmpty(_config.ReplayFolder) ? _defaultLogDir : new DirectoryInfo(_config.ReplayFolder);
        _logDir = newLogDir;
        _manager.SetLogDirectory(_logDir.FullName);
    }

    private unsafe string GetPrefix()
    {
        string? prefix = null;
        if (_ws.CurrentCFCID != default)
        {
            prefix = Service.LuminaRow<ContentFinderCondition>(_ws.CurrentCFCID)?.Name.ToString();
        }

        if (_ws.CurrentZone != default)
        {
            prefix ??= Service.LuminaRow<TerritoryType>(_ws.CurrentZone)?.PlaceName.ValueNullable?.NameNoArticle.ToString();
        }

        prefix ??= "World";
        prefix = Utils.StringToIdentifier(prefix);
        prefix = KnownDutyPrefix(_ws.CurrentCFCID, prefix) ?? prefix;

        var player = _ws.Party.Player();
        if (player != null)
        {
            prefix += "_" + player.Class + player.Level;
            if (!_config.Anonymize)
            {
                var nameParts = player.Name.Split(' ');
                List<string> shortenedParts = [];
                var nameLen = nameParts.Length;
                for (var i = 0; i < nameLen; ++i)
                {
                    ref var part = ref nameParts[i];
                    var len = Math.Min(2, part.Length);
                    shortenedParts.Add(part[..len]);
                }

                prefix += "_" + string.Join("_", shortenedParts);
            }
        }

        var cf = FFXIVClientStructs.FFXIV.Client.Game.UI.ContentsFinder.Instance();
        if (cf == null)
            return prefix;
        if (cf->IsUnrestrictedParty)
        {
            prefix += "_U";
        }

        if (cf->IsLevelSync)
        {
            prefix += "_LS";
        }

        if (cf->IsMinimalIL)
        {
            prefix += "_MI";
        }

        if (cf->IsSilenceEcho)
        {
            prefix += "_NE";
        }

        return prefix;
    }

    private static string? KnownDutyPrefix(uint cfcId, string dutyName)
    {
        if (cfcId == default || dutyName.Length == 0)
        {
            return null;
        }
        foreach (var info in BossModuleRegistry.OrderedModules)
        {
            if (info.GroupID != cfcId || info.GroupType is BossModuleInfo.GroupType.None or BossModuleInfo.GroupType.ForayFATE or BossModuleInfo.GroupType.Quest
                or BossModuleInfo.GroupType.Fate or BossModuleInfo.GroupType.Hunt or BossModuleInfo.GroupType.GoldSaucer)
            {
                continue;
            }
            var parts = info.ModuleType.Namespace?.Split('.');
            if (parts == null || parts.Length < 3)
            {
                continue;
            }
            return $"{info.Expansion.ShortName()}_{parts[2]}_{dutyName}";
        }
        return null;
    }

    private string OpenDirectory(DirectoryInfo dir)
    {
        if (!dir.Exists)
        {
            return Loc.F("Directory '{0}' not found.", dir);
        }

        try
        {
            Process.Start(new ProcessStartInfo(dir.FullName) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening directory {dir}: {e}");
            return Loc.F("Failed to open folder '{0}', open it manually.", dir);
        }
    }
}

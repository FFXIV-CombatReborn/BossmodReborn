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
    private readonly EventSubscriptions _subscriptions;
    private readonly BossModuleManager _bmm;
    private ReplayRecorder? _recorder;
    private string? _lastRecordedLogPath;
    private string _message = "";
    private bool _recordingManual; // recording was started manually, and so should not be stopped automatically
    private bool _recordingDuty; // recording was started automatically because we've entered duty
    private int _recordingActiveModules; // recording was started automatically, because we've activated N modules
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
        _bmm = bmm;
        _subscriptions = new
        (
            _config.Modified.ExecuteAndSubscribe(() =>
            {
                IsOpen = _config.ShowUI;
                UpdateLogDirectory();
            }),
            _ws.CurrentZoneChanged.Subscribe(op => OnZoneChange(op.CFCID)),
            _bmm.ModuleActivated.Subscribe(OnModuleActivation),
            _bmm.ModuleDeactivated.Subscribe(OnModuleDeactivation)
        );
        OnZoneChange(_ws.CurrentCFCID);

        RespectCloseHotkey = false;
    }

    protected override void Dispose(bool disposing)
    {
        _recorder?.Dispose();
        _subscriptions.Dispose();
        _manager.Dispose();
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

    protected override string Title => "Replay Management";

    protected override (string Text, Vector4? Color) Status
        => IsRecording() ? ("Recording", M3.Scheme.Error) : ("Idle", null);

    protected override void DrawContents()
    {
        using (M3Card.Begin("replay_recording", "Recording", FontAwesomeIcon.Video))
        {
            var recording = IsRecording();
            var flow = new M3Flow();
            if (ReplayManager.ActionButton(ref flow, "##record", recording ? "Stop recording" : "Start recording",
                    recording ? M3ButtonStyle.Tonal : M3ButtonStyle.Filled, recording ? FontAwesomeIcon.Stop : FontAwesomeIcon.Circle))
            {
                if (recording)
                {
                    StopRecording();
                }
                else
                {
                    StartRecording("", true);
                    _lastErrorMessage = IsRecording() ? "" : "Could not start recording. Check the replay folder and try again.";
                }
            }

            if (ReplayManager.ActionButton(ref flow, "##select_replay_folder", "Select folder", M3ButtonStyle.Outlined, FontAwesomeIcon.Folder))
            {
                _folderDialog.OpenFolderDialog("Select replay folder", (success, path) =>
                {
                    if (success)
                    {
                        _lastErrorMessage = "";
                        _config.ReplayFolder = path;
                        _config.Modified.Fire();
                    }
                }, _logDir.FullName);
            }

            if (ReplayManager.ActionButton(ref flow, "##open_replay_folder", "Open folder", M3ButtonStyle.Text, FontAwesomeIcon.FolderOpen))
            {
                _lastErrorMessage = OpenDirectory(_logDir);
            }

            M3Text.Draw(_logDir.FullName, M3TextStyle.Muted, wrap: true);

            if (IsRecording())
            {
                M3Widgets.Divider();
                var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);
                M3Widgets.TextField("##log_marker", "Log marker", ref _message, width, 1024);
                if (M3Widgets.Button("##add_log_marker", "Add marker", M3ButtonStyle.Tonal, FontAwesomeIcon.Tag, enabled: _message.Length > 0))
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

    public override void OnClose()
    {
        SetVisible(false);
        base.OnClose();
    }

    public bool ShouldAutoRecord => _config.AutoRecord2 && (_config.AutoARR || !Service.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.DutyRecorderPlayback]);

    private bool OnZoneChange(uint cfcId)
    {
        if (_config.ImportantDutyAlert && IsImportantDuty(cfcId) && !ShouldAutoRecord)
        {
            _startLinkPayload ??= Service.ChatGui.AddChatLinkHandler(0u, (id, str) =>
            {
                if (id == default)
                {
                    StartRecording("", true);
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
        if (!ShouldAutoRecord || _recordingManual)
        {
            return false; // don't care
        }

        var isDuty = cfcId != 0u;
        if (_recordingDuty == isDuty)
        {
            return false; // don't care
        }

        _recordingDuty = isDuty;

        if (isDuty && !IsRecording())
        {
            StartRecording("");
            return true;
        }

        if (!isDuty && _recordingActiveModules <= 0 && IsRecording())
        {
            StopRecording();
            return true;
        }

        return false;
    }

    private static readonly Dictionary<uint, bool> StaticDutyImportance = GenerateStaticDutyMap();

    private static Dictionary<uint, bool> GenerateStaticDutyMap()
    {
        var map = new Dictionary<uint, bool>();

        uint[] alwaysImportantDuties =
        [
            280u, 539u, 694u, 788u, 908u,
            1006u, 700u, 736u, 779u, 878u,
            879u, 946u, 947u, 979u, 980u,
            801u, 807u, 809u, 811u, 873u,
            877u, 881u, 884u, 937u, 939u,
            941u, 943u, 993u, 1060u, 819u,
            909u, 688u, 745u, 268u, 276u,
            586u
        ];
        for (var i = 0; i < alwaysImportantDuties.Length; ++i)
        {
            map[alwaysImportantDuties[i]] = true;
        }

        // ignored duties
        uint[] alwaysIgnoredDuties = [0u, 650u, 127u, 130u, 195u, 756u, 180u, 701u, 473u, 721u, 1065u];
        for (var i = 0; i < alwaysIgnoredDuties.Length; ++i)
        {
            map[alwaysIgnoredDuties[i]] = false;
        }

        static void AddRange(Dictionary<uint, bool> dict, uint start, uint end)
        {
            for (var i = start; i <= end; ++i)
            {
                dict[i] = false;
            }
        }

        AddRange(map, 197u, 199u); // lord of verminion
        AddRange(map, 481u, 535u); // chocobo races
        AddRange(map, 552u, 579u); // lord of verminion
        AddRange(map, 599u, 608u); // hidden gorge + leap of faith
        AddRange(map, 640u, 645u); // air force one + mahjong
        AddRange(map, 705u, 713u); // leap of faith
        AddRange(map, 730u, 734u); // ocean fishing
        AddRange(map, 766u, 775u); // mahjong + ocean fishing
        AddRange(map, 835u, 843u); // crystalline conflict
        AddRange(map, 847u, 864u); // crystalline conflict
        AddRange(map, 912u, 923u); // crystalline conflict
        AddRange(map, 927u, 935u); // leap of faith
        AddRange(map, 952u, 957u); // ocean fishing
        AddRange(map, 967u, 978u); // crystalline conflict
        AddRange(map, 1012u, 1014u); // tutorial
        AddRange(map, 1046u, 1057u); // crystalline conflict
        AddRange(map, 1080u, 1083u); // frontline, air force one
        AddRange(map, 1098u, 1100u); // ocean fishing
        AddRange(map, 1102u, 1113u); // crystalline conflict

        // check modules for WIP and non existing
        foreach (var module in BossModuleRegistry.RegisteredModules.Values)
        {
            if (module.Maturity != BossModuleInfo.Maturity.WIP)
            {
                var id = module.GroupID;
                if (!map.ContainsKey(id))
                {
                    map[id] = false;
                }
            }
        }

        return map;
    }

    private bool IsImportantDuty(uint cfcId) => !StaticDutyImportance.TryGetValue(cfcId, out var isImportant) || isImportant;

    private void OnModuleActivation(BossModule m)
    {
        if (!ShouldAutoRecord || _recordingManual)
        {
            return; // don't care
        }

        ++_recordingActiveModules;
        if (!IsRecording())
        {
            StartRecording($"{m.GetType().Name}-");
        }
    }

    private void OnModuleDeactivation(BossModule m)
    {
        if (!ShouldAutoRecord || _recordingManual || _recordingActiveModules <= 0)
        {
            return; // don't care
        }

        --_recordingActiveModules;
        if (_recordingActiveModules <= 0 && !_recordingDuty && IsRecording())
        {
            StopRecording();
        }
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
            Service.Log($"Failed to create the replay folder: {ex}");
            return;
        }

        // if there are too many replays, delete oldest
        if (_config.MaxReplays > 0)
        {
            try
            {
                var replays = _logDir.GetFiles("*.log");
                var excess = replays.Length - _config.MaxReplays + 1; // leave space for the recording about to be created
                if (excess > 0)
                {
                    Array.Sort(replays, static (a, b) => a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
                    for (var i = 0; i < excess; ++i)
                    {
                        replays[i].Delete();
                    }
                }
            }
            catch (Exception ex)
            {
                Service.Log($"Failed to delete old replays: {ex}");
            }
        }

        try
        {
            _recorder = new(_ws, _config.WorldLogFormat, true, _logDir, prefix + GetPrefix(), _config.Anonymize);
            _recordingManual = manual;
        }
        catch (Exception ex)
        {
            Service.Log($"Failed to start recording: {ex}");
        }
    }

    public void StopRecording()
    {
        _lastRecordedLogPath = _recorder?.LogPath;
        if (_config.ImportantDutyAlert && IsImportantDuty(_recorder?.CFCID ?? default))
        {
            _uploadLinkPayload ??= Service.ChatGui.AddChatLinkHandler(1u, (id, str) =>
            {
                if (id == 1u)
                {
                    Task.Run(() =>
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "https://forms.gle/azKuE9mfbz9qG8EBA",
                            UseShellExecute = true
                        });
                    });
                    Service.ChatGui.Print($"[BMR] The path to your replay is: {_lastRecordedLogPath}");
                }
            });
            var alertPayload =
                new TextPayload(
                    "[BMR] You recorded a duty without a complete module. Uploading this replay helps with module development. ");
            var linkTextPayload = new TextPayload("[Upload the replay]");
            var seString = new SeStringBuilder().Add(alertPayload).Add(_uploadLinkPayload).Add(linkTextPayload).Add(RawPayload.LinkTerminator).Build();
            Service.ChatGui.Print(seString);
        }
        _recordingManual = false;
        _recordingDuty = false;
        _recordingActiveModules = 0;
        _recorder?.Dispose();
        _recorder = null;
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
        foreach (var info in BossModuleRegistry.RegisteredModules.Values)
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
            return $"Directory '{dir}' not found.";
        }

        try
        {
            Process.Start(new ProcessStartInfo(dir.FullName) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening directory {dir}: {e}");
            return $"Failed to open folder '{dir}', open it manually.";
        }
    }
}

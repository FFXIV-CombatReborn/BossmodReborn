using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.IO;
using System.Threading;

namespace BossMod;

public sealed class ReplayManager(PlanDatabase plans, string logDirectory) : IDisposable
{
    private sealed class ReplayEntry : IDisposable
    {
        public string Path;
        public float Progress;
        public CancellationTokenSource Cancel = new();
        public Task<Replay> Replay;
        public Replays.Visualization.ReplayDetailsWindow? Window;
        public bool AutoShowWindow;
        public Action<string?>? Opened;
        public string? ParseError;
        public bool Selected;
        public bool Disposed;
        public bool Disposing;
        public DateTime? InitialTime;

        public ReplayEntry(string path, bool autoShow, SemaphoreSlim parseThrottle, DateTime? initialTime = null, Action<string?>? opened = null)
        {
            Path = path;
            AutoShowWindow = autoShow;
            InitialTime = initialTime;
            Opened = opened;

            var tcs = new TaskCompletionSource<Replay>(TaskCreationOptions.RunContinuationsAsynchronously);
            Replay = tcs.Task;
            _ = parseThrottle.WaitAsync(Cancel.Token).ContinueWith(t =>
            {
                if (!t.IsCompletedSuccessfully)
                {
                    tcs.TrySetResult(new());
                    return;
                }

                var result = new Replay();
                try
                {
                    if (!Cancel.IsCancellationRequested)
                    {
                        result = ReplayParserLog.Parse(path, ref Progress, Cancel.Token, out ParseError, opened != null);
                    }
                }
                catch (Exception ex)
                {
                    Service.Log($"[ReplayManager] Parse failed for {path}: {ex}");
                }
                finally
                {
                    try
                    {
                        parseThrottle.Release();
                    }
                    catch (ObjectDisposedException)
                    {
                    }
                    tcs.TrySetResult(result);
                }
            }, TaskScheduler.Default);
        }

        public void Dispose()
        {
            if (Disposing)
            {
                return;
            }
            Disposing = true;
            Opened?.Invoke(Loc.T("Opening this replay was cancelled."));
            Opened = null;
            Window?.Dispose();
            Cancel.Cancel();
            Disposed = true;
            _ = Replay.ContinueWith(static (t, s) =>
            {
                ((CancellationTokenSource)s!).Dispose();
                t.Dispose();
            }, Cancel, TaskScheduler.Default);
        }

        public void Show(PlanDatabase plans)
        {
            Window ??= new(Replay.Result, plans, InitialTime);
            Window.IsOpen = true;
            Window.Restore();
            Window.BringToFront();
        }
    }

    private sealed record class AnalysisEntry(string Identifier, List<ReplayEntry> Replays) : IDisposable
    {
        public Replays.Analysis.AnalysisManager? Analysis;
        public UISimpleWindow? Window;
        public bool Disposed;

        public void Dispose()
        {
            Window?.Dispose();
            Analysis?.Dispose();
            Disposed = true;
        }

        public void Show()
        {
            if (Analysis == null)
            {
                var loaded = new List<Replay>(Replays.Count);
                for (var i = 0; i < Replays.Count; ++i)
                {
                    var r = Replays[i];
                    if (r.Replay.IsCompletedSuccessfully && r.Replay.Result.Ops.Count > 0)
                    {
                        loaded.Add(r.Replay.Result);
                    }
                }
                Analysis = new(loaded);
            }
            Window ??= new($"Multiple logs: {Identifier}", Analysis.Draw, false, new(1200f, 800f));
            Window.IsOpen = true;
        }
    }

    private readonly List<ReplayEntry> _replayEntries = [];
    private readonly List<AnalysisEntry> _analysisEntries = [];
    private readonly SemaphoreSlim _parseThrottle = new(Math.Clamp(Environment.ProcessorCount / 2, 1, 2));
    private int _nextAnalysisId;
    private int _activeConversions;
    private string _path = "";
    private bool _convertAnonymize;
    private FileDialog? _fileDialog;
    private string _logDirectory = logDirectory;
    private readonly PlanDatabase _plans = plans;

    public void SetLogDirectory(string logDirectory) => _logDirectory = logDirectory;

    public void Open(string path, Action<string?> opened)
    {
        foreach (var entry in _replayEntries)
        {
            if (entry.Disposed || !string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (entry.Replay.IsCompletedSuccessfully && entry.Replay.Result.Ops.Count > 0)
            {
                entry.Show(_plans);
                opened(null);
            }
            else if (!entry.Replay.IsCompleted)
            {
                entry.AutoShowWindow = true;
                entry.Opened += opened;
            }
            else
            {
                entry.Dispose();
                break;
            }
            return;
        }
        _replayEntries.Add(new(path, true, _parseThrottle, opened: opened));
    }

    public void Dispose()
    {
        for (var i = 0; i < _analysisEntries.Count; ++i)
        {
            _analysisEntries[i].Dispose();
        }

        var pending = new List<Task>(_replayEntries.Count);
        for (var i = 0; i < _replayEntries.Count; ++i)
        {
            var e = _replayEntries[i];
            pending.Add(e.Replay);
            e.Dispose();
        }
        var allCompleted = true;
        if (pending.Count > 0)
        {
            try
            {
                allCompleted = Task.WhenAll(pending).Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                allCompleted = false;
                Service.Log($"[ReplayManager] Error waiting for replay parse shutdown: {ex}");
            }
        }
        if (allCompleted)
        {
            _parseThrottle.Dispose();
        }
    }

    public void Update()
    {
        if (_replayEntries.Count == 0 && _analysisEntries.Count == 0)
        {
            return;
        }

        // remove disposed entries
        _replayEntries.RemoveAll(static e => e.Disposed);
        _analysisEntries.RemoveAll(static e => e.Disposed);

        // auto-show replay windows that are now ready
        for (var i = 0; i < _replayEntries.Count; ++i)
        {
            var e = _replayEntries[i];
            if (e.AutoShowWindow && e.Window == null && e.Replay.IsCompleted)
            {
                e.AutoShowWindow = false;
                if (e.Replay.IsCompletedSuccessfully && e.Replay.Result.Ops.Count > 0)
                {
                    e.Show(_plans);
                    e.Opened?.Invoke(null);
                }
                else
                {
                    e.Opened?.Invoke(e.ParseError ?? Loc.T("No readable entries in this replay."));
                }
                e.Opened = null;
            }
        }
        // auto-show analysis windows that are now ready, auto dispose entries that had their windows closed
        for (var i = 0; i < _analysisEntries.Count; ++i)
        {
            var e = _analysisEntries[i];
            if (e.Analysis == null && AllReplaysCompleted(e.Replays))
            {
                e.Show();
            }
            if (e.Window != null && !e.Window.IsOpen)
            {
                e.Dispose();
            }
        }
    }

    public void Draw()
    {
        using (M3Card.Begin("replay_import", Loc.T("Open replays"), FontAwesomeIcon.FolderOpen))
        {
            DrawNewEntry();
            var active = Volatile.Read(ref _activeConversions);
            if (active > 0)
            {
                M3Text.Draw(active == 1 ? Loc.T("Converting 1 replay…") : Loc.F("Converting {0} replays…", active), M3TextStyle.Muted);
                M3Widgets.LinearProgressIndeterminate(new(ContentWidth(), 4f * M3.Scale));
            }
        }

        using (M3Card.Begin("replay_entries", Loc.T("Loaded replays"), FontAwesomeIcon.List))
        {
            if (_replayEntries.Count == 0)
            {
                M3Widgets.EmptyState("##no_replays", Loc.T("No replays loaded"), Loc.T("Open a replay file or load replays from a folder."), FontAwesomeIcon.FolderOpen);
            }
            else
            {
                DrawEntriesOperations();
                DrawEntries();
            }
        }

        if (_fileDialog?.Draw() ?? false)
        {
            if (_fileDialog.GetIsOk())
            {
                var results = _fileDialog.GetResults();
                _path = results.Count > 0 ? results[0] : "";
                _logDirectory = _fileDialog.GetCurrentPath();
            }
            _fileDialog.Hide();
            _fileDialog = null;
        }
    }

    private static float ContentWidth()
        => MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);

    internal static bool ActionButton(ref M3Flow flow, string id, string label, M3ButtonStyle style, FontAwesomeIcon icon, bool enabled = true)
    {
        flow.Next(M3Widgets.ButtonWidth(icon, label));
        return M3Widgets.Button(id, label, style, icon, enabled: enabled);
    }

    private void DrawEntries()
    {
        var disposed = false;
        foreach (var entry in _replayEntries)
        {
            if (entry.Disposed)
            {
                continue;
            }

            using var id = ImRaii.PushId(entry.Path);
            M3Widgets.Divider();
            var filename = Path.GetFileName(entry.Path);
            if (string.IsNullOrEmpty(filename))
            {
                filename = entry.Path;
            }

            var labelWidth = MathF.Max(1f, ContentWidth() - M3Widgets.CheckboxHitSize().X - 8f * M3.Scale);
            var label = M3Navigation.Truncate(filename, labelWidth);
            M3Widgets.LabeledCheckbox($"{label}###select", ref entry.Selected, tooltip: entry.Path);
            M3Text.Draw(entry.Path, M3TextStyle.Muted, wrap: true);

            var flow = new M3Flow();
            var loading = !entry.Replay.IsCompleted;
            if (loading)
            {
                var progress = Math.Clamp(Volatile.Read(ref entry.Progress), 0f, 1f);
                M3Text.Draw(Loc.F("Loading replay ({0:P0})", progress), M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), progress);
            }
            else if (!entry.Replay.IsCompletedSuccessfully || entry.Replay.Result.Ops.Count == 0)
            {
                M3Text.Draw(Loc.T("Could not load this replay."), M3TextStyle.Error);
            }
            else
            {
                if (ActionButton(ref flow, "##show", Loc.T("Show"), M3ButtonStyle.Tonal, FontAwesomeIcon.Play))
                {
                    entry.Show(_plans);
                }

                if (ActionButton(ref flow, "##convert", Loc.T("Convert"), M3ButtonStyle.Outlined, FontAwesomeIcon.ExchangeAlt))
                {
                    M3Menu.Open("##formats");
                }

                DrawConversionMenu(entry.Replay.Result);
            }

            if (ActionButton(ref flow, "##unload", loading ? Loc.T("Cancel loading") : Loc.T("Unload"), M3ButtonStyle.Text, FontAwesomeIcon.Times))
            {
                entry.Dispose();
                foreach (var analysis in _analysisEntries)
                {
                    if (!analysis.Disposed && analysis.Replays.Contains(entry))
                    {
                        analysis.Dispose();
                    }
                }
                disposed = true;
            }
        }

        if (disposed)
        {
            Plugin.GarbageCollection();
        }
    }

    private void DrawConversionMenu(Replay replay)
    {
        using var menu = M3Menu.Begin("##formats");
        if (!menu.IsOpen)
        {
            return;
        }

        if (M3Menu.Item("##verbose", Loc.T("Verbose text")))
        {
            ConvertLog(replay, ReplayLogFormat.TextVerbose, _convertAnonymize);
        }

        if (M3Menu.Item("##short", Loc.T("Short text")))
        {
            ConvertLog(replay, ReplayLogFormat.TextCondensed, _convertAnonymize);
        }

        if (M3Menu.Item("##uncompressed", Loc.T("Uncompressed binary")))
        {
            ConvertLog(replay, ReplayLogFormat.BinaryUncompressed, _convertAnonymize);
        }

        if (M3Menu.Item("##compressed", Loc.T("Compressed binary")))
        {
            ConvertLog(replay, ReplayLogFormat.BinaryCompressed, _convertAnonymize);
        }

        M3Menu.Divider();
        M3Widgets.LabeledCheckbox(Loc.T("Anonymize during conversion"), ref _convertAnonymize);
    }

    private void DrawEntriesOperations()
    {
        var numSelected = 0;
        var numLoaded = 0;
        foreach (var entry in _replayEntries)
        {
            if (!entry.Disposed)
            {
                ++numLoaded;
                if (entry.Selected)
                {
                    ++numSelected;
                }
            }
        }

        M3Text.Draw(Loc.F("{0} of {1} selected", numSelected, numLoaded), M3TextStyle.Muted);
        var flow = new M3Flow();
        var selectAll = numSelected < numLoaded;
        if (ActionButton(ref flow, "##select_all", selectAll ? Loc.T("Select all") : Loc.T("Clear selection"), M3ButtonStyle.Text, FontAwesomeIcon.CheckSquare, numLoaded > 0))
        {
            foreach (var entry in _replayEntries)
            {
                entry.Selected = !entry.Disposed && selectAll;
            }
        }

        if (ActionButton(ref flow, "##analyze_selected", Loc.T("Analyze selected"), M3ButtonStyle.Tonal, FontAwesomeIcon.ChartLine, numSelected > 0))
        {
            var selected = new List<ReplayEntry>(numSelected);
            foreach (var entry in _replayEntries)
            {
                if (!entry.Disposed && entry.Selected)
                {
                    selected.Add(entry);
                }
            }
            _analysisEntries.Add(new((++_nextAnalysisId).ToString(), selected));
        }

        if (ActionButton(ref flow, "##unload_selected", Loc.T("Unload selected"), M3ButtonStyle.Text, FontAwesomeIcon.Times, numSelected > 0))
        {
            UnloadReplays(onlySelected: true);
        }

        if (ActionButton(ref flow, "##unload_all", Loc.T("Unload all"), M3ButtonStyle.Text, FontAwesomeIcon.Times, numLoaded > 0))
        {
            UnloadReplays(onlySelected: false);
        }
    }

    private void UnloadReplays(bool onlySelected)
    {
        foreach (var analysis in _analysisEntries)
        {
            if (analysis.Disposed)
            {
                continue;
            }

            foreach (var entry in analysis.Replays)
            {
                if (!onlySelected || entry.Selected)
                {
                    analysis.Dispose();
                    break;
                }
            }
        }

        foreach (var entry in _replayEntries)
        {
            if (!entry.Disposed && (!onlySelected || entry.Selected))
            {
                entry.Dispose();
            }
        }

        Plugin.GarbageCollection();
    }

    private void DrawNewEntry()
    {
        M3Widgets.TextField("##replay_path", Loc.T("File or folder path"), ref _path, ContentWidth(), 500);
        var flow = new M3Flow();
        if (ActionButton(ref flow, "##browse", Loc.T("Browse"), M3ButtonStyle.Outlined, FontAwesomeIcon.FolderOpen))
        {
            if (_fileDialog == null)
            {
                _fileDialog = new FileDialog("select_log", "Select file or directory", "Log files{.log},All files{.*}", _logDirectory, "", ".log", 1, false, ImGuiFileDialogFlags.SelectOnly);
                _fileDialog.SelectionChanged += static (e, s) => { };
            }
            _fileDialog.Show();
        }

        var cleanPath = GetCleanPath();
        var hasPath = cleanPath.Length > 0;
        if (ActionButton(ref flow, "##open", Loc.T("Open"), M3ButtonStyle.Filled, FontAwesomeIcon.Play, hasPath && !HasReplayEntry(cleanPath)))
        {
            _path = cleanPath;
            _replayEntries.Add(new(cleanPath, true, _parseThrottle));
        }

        if (ActionButton(ref flow, "##load_all", Loc.T("Load all"), M3ButtonStyle.Tonal, FontAwesomeIcon.FileImport, hasPath))
        {
            _path = cleanPath;
            LoadAll(cleanPath);
        }

        if (ActionButton(ref flow, "##analyze_all", Loc.T("Analyze all"), M3ButtonStyle.Text, FontAwesomeIcon.ChartLine, hasPath && !HasAnalysisEntry(cleanPath)))
        {
            _path = cleanPath;
            var replays = LoadAll(cleanPath);
            if (replays.Count > 0)
            {
                _analysisEntries.Add(new(cleanPath, replays));
            }
        }
    }

    private string GetCleanPath() => _path.Length >= 2 && _path.StartsWith('"') && _path.EndsWith('"') ? _path[1..^1] : _path;

    private bool HasReplayEntry(string path)
    {
        for (var i = 0; i < _replayEntries.Count; ++i)
        {
            if (_replayEntries[i].Path == path)
            {
                return true;
            }
        }
        return false;
    }

    private bool HasAnalysisEntry(string identifier)
    {
        for (var i = 0; i < _analysisEntries.Count; ++i)
        {
            if (_analysisEntries[i].Identifier == identifier)
            {
                return true;
            }
        }
        return false;
    }

    private static bool AllReplaysCompleted(List<ReplayEntry> replays)
    {
        for (var i = 0; i < replays.Count; ++i)
        {
            if (!replays[i].Replay.IsCompleted)
            {
                return false;
            }
        }
        return true;
    }

    private List<ReplayEntry> LoadAll(string path)
    {
        try
        {
            var res = new List<ReplayEntry>();
            var di = new DirectoryInfo(path);
            var pattern = "*.log";
            if (!di.Exists && (di.Parent?.Exists ?? false))
            {
                pattern = di.Name;
                di = di.Parent;
            }
            foreach (var fi in di.EnumerateFiles(pattern, new EnumerationOptions { RecurseSubdirectories = true }))
            {
                ReplayEntry? r = null;
                for (var i = 0; i < _replayEntries.Count; ++i)
                {
                    if (_replayEntries[i].Path == fi.FullName)
                    {
                        r = _replayEntries[i];
                        break;
                    }
                }
                if (r == null)
                {
                    r = new ReplayEntry(fi.FullName, false, _parseThrottle);
                    _replayEntries.Add(r);
                }
                res.Add(r);
            }
            return res;
        }
        catch (Exception e)
        {
            Service.Log($"Failed to read {path}: {e}");
            return [];
        }
    }

    private void ConvertLog(Replay r, ReplayLogFormat format, bool anonymize)
    {
        if (r.Ops.Count == 0)
        {
            return;
        }

        var outDir = new DirectoryInfo(_logDirectory);
        Interlocked.Increment(ref _activeConversions);
        _ = Task.Run(() =>
        {
            try
            {
                var player = new ReplayPlayer(r);
                player.WorldState.Frame.Timestamp = r.Ops[0].Timestamp; // so that we get correct name etc.
                using var relogger = new ReplayRecorder(player.WorldState, format, false, outDir, format.ToString(), anonymize);
                player.AdvanceTo(DateTime.MaxValue, static () => { });
                if (r.Summary != null)
                    relogger.WriteSummary(r.Summary with { Converted = true });
            }
            catch (Exception ex)
            {
                Service.Log($"Failed to convert replay {r.Path}: {ex}");
            }
            finally
            {
                Interlocked.Decrement(ref _activeConversions);
            }
        });
    }
}

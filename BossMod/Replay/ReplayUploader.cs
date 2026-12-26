using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Lumina.Excel.Sheets;
using RebornMaterial;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

namespace BossMod;

public sealed class ReplayUploader : IDisposable
{
    public const string ServiceUrl = "https://bmr-replay-upload.bmr-replay-uploader.workers.dev";
    public const string UploadEndpoint = ServiceUrl + "/upload";
    private const string StatusEndpoint = ServiceUrl + "/status";
    private const string FormUrl = "https://forms.gle/azKuE9mfbz9qG8EBA";
    public const long MaxUploadBytes = 95L * 1024 * 1024;
    private const int RecentCount = 5;
    private const int InfoMaxEntries = 20000;
    private const int MaxNameLength = 150;

    private enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        Unavailable
    }

    private enum UploadState
    {
        Ready,
        Queued,
        Validating,
        Uploading,
        Uploaded,
        Duplicate,
        Rejected,
        Failed
    }

    private sealed class Entry(FileInfo file)
    {
        public readonly string Path = file.FullName;
        public readonly long Length = file.Length;
        public readonly DateTime LastWriteUtc = file.LastWriteTimeUtc;
        public readonly DateTime FallbackTime = file.CreationTime;
        public ReplayIndex? Index;
        public float Progress;
        private readonly Lock _lock = new();
        private UploadState _state;
        private string _message = "";

        public bool Matches(FileInfo file) => Path == file.FullName && Length == file.Length && LastWriteUtc == file.LastWriteTimeUtc;

        public void Set(UploadState state, string message = "", float progress = 0f)
        {
            lock (_lock)
            {
                _state = state;
                _message = message;
                Volatile.Write(ref Progress, progress);
            }
        }

        public (UploadState State, string Message) Snapshot()
        {
            lock (_lock)
            {
                return (_state, _message);
            }
        }
    }

    private sealed class ProgressStream(Stream inner, Entry entry) : Stream
    {
        private readonly float _invLength = inner.Length > 0 ? 1f / inner.Length : 0f;

        public override bool CanRead => true;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count) => Report(inner.Read(buffer, offset, count));
        public override int Read(Span<byte> buffer) => Report(inner.Read(buffer));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => Report(await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private int Report(int read)
        {
            Volatile.Write(ref entry.Progress, inner.Position * _invLength);
            return read;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    private static readonly ReplayManagementConfig _config = Service.Config.Get<ReplayManagementConfig>();
    private readonly Func<DirectoryInfo> _logDir;
    private readonly Func<string?> _activeRecording;
    private readonly DirectoryInfo _tempDir;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _cancel = new();
    private readonly SemaphoreSlim _uploadThrottle = new(1);
    private readonly List<Entry> _entries = [];
    private volatile ConnectionState _connection;
    private string? _scanDirectory;
    private string? _scanTarget;
    private bool _scanAll;
    private bool _scanned;
    private bool _scannedAll;

    public ReplayUploader(Func<DirectoryInfo> logDir, Func<string?> activeRecording)
    {
        _logDir = logDir;
        _activeRecording = activeRecording;
        _tempDir = new(Path.Combine(Service.PluginInterface.ConfigDirectory.FullName, "upload-temp"));
        _http = new() { Timeout = TimeSpan.FromMinutes(15) };
        _http.DefaultRequestHeaders.UserAgent.Add(new("BossModReborn", typeof(ReplayUploader).Assembly.GetName().Version?.ToString() ?? "0"));
        try
        {
            if (_tempDir.Exists)
            {
                foreach (var f in _tempDir.EnumerateFiles("*.log"))
                {
                    f.Delete();
                }
            }
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayUploader] Failed to clean temporary files: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _cancel.Cancel();
        _http.Dispose();
        _uploadThrottle.Dispose();
        _scanCancel?.Dispose();
        _cancel.Dispose();
    }

    public void Draw()
    {
        ApplyDelete();
        Refresh();

        M3Text.Draw(Loc.T("Submit Ultimate, current high-end, missing module or module error recordings to help with development. Nothing is sent until you press Upload, and each replay is checked before it is sent."), M3TextStyle.Muted, wrap: true);
        if (_config.AnonymizeUploads)
        {
            M3Text.Draw(Loc.T("The uploaded copy replaces player names and content IDs and removes raw network packets and user markers. Your own replay file is not changed. Uploaded replays can be downloaded by BossMod Reborn module developers."), M3TextStyle.Muted, wrap: true);
        }
        else
        {
            M3Text.Draw(Loc.T("Uploads are not anonymized, so they include player names. They are only visible to the project maintainer, not to other module developers."), M3TextStyle.Warning, wrap: true);
        }

        if (_connection != ConnectionState.Connected)
        {
            DrawConnection();
            return;
        }

        var flow = new M3Flow();
        for (var i = 0; i < Sections.Length; ++i)
        {
            flow.Next(M3Widgets.ChipWidth(Loc.T(Sections[i])));
            if (M3Widgets.Chip($"##section{i}", Loc.T(Sections[i]), _section == i))
            {
                _section = i;
                Rebuild();
            }
        }
        var needsAll = _section != 0;
        var scanning = _scan != null && (_scanAll || !needsAll);
        var scanned = needsAll ? _scannedAll : _scanned;
        if (scanning)
        {
            var stopping = _scanCancel is not { IsCancellationRequested: false };
            if (M3Widgets.Button("##scan", stopping ? Loc.T("Stopping…") : Loc.T("Stop scan"), M3ButtonStyle.Tonal, FontAwesomeIcon.Stop, enabled: !stopping,
                tooltip: Loc.T("Stop scanning. Recordings already found stay in the list.")))
            {
                StopScan();
            }
        }
        else if (M3Widgets.Button("##scan", scanned ? Loc.T("Rescan") : Loc.T("Scan"), M3ButtonStyle.Tonal, FontAwesomeIcon.Search,
            tooltip: needsAll ? Loc.T("Look through the whole log folder. This can take a while with many recordings.") : Loc.T("Look for your most recent recordings.")))
        {
            RequestScan(needsAll);
        }
        if (_indexing && (_scanAll || !needsAll))
            M3Text.Draw(Loc.T("Indexing older recordings…"), M3TextStyle.Muted);
        if (!scanned && !scanning)
        {
            M3Text.Draw(Loc.T("Press Scan to look for recordings."), M3TextStyle.Muted);
            return;
        }
        if (_section == 0)
        {
            foreach (var entry in _recent)
                DrawEntry(entry);
        }
        else
        {
            foreach (var (id, group) in _groups)
            {
                var title = DutyName(id, group[0].Index!.Summary!.Zone);
                var collapsed = _collapsed.Contains(id);
                if (M3Widgets.Button($"##group{id}", $"{title} ({Math.Min(10, group.Count)})", M3ButtonStyle.Text, collapsed ? FontAwesomeIcon.ChevronRight : FontAwesomeIcon.ChevronDown))
                {
                    if (!_collapsed.Remove(id))
                        _collapsed.Add(id);
                }
                if (!collapsed)
                    for (var i = 0; i < Math.Min(10, group.Count); ++i)
                        DrawEntry(group[i]);
            }
        }
        if (_section == 0 ? _recent.Count == 0 : _groups.Count == 0)
            M3Text.Draw(_scan != null || _indexing ? Loc.T("Checking recordings…") : Loc.T("No recordings in this section."), M3TextStyle.Muted);
    }

    private void DrawConnection()
    {
        var connection = _connection;
        var connecting = connection == ConnectionState.Connecting;
        if (connection == ConnectionState.Unavailable)
        {
            M3Text.Draw(Loc.T("Uploader not currently available due to maintenance"), M3TextStyle.Warning, wrap: true);
            if (M3Widgets.Button("##form", Loc.T("Open the Google Form uploader"), M3ButtonStyle.Tonal, FontAwesomeIcon.ExternalLinkAlt, tooltip: FormUrl))
            {
                var error = RebornUI.HomePage.OpenLink(FormUrl);
                if (error.Length > 0)
                {
                    M3Snackbar.Show(error, severity: M3Severity.Error);
                }
            }
        }
        if (M3Widgets.Button("##connect", connecting ? Loc.T("Connecting…") : Loc.T("Connect to uploader"), M3ButtonStyle.Tonal, FontAwesomeIcon.Plug, enabled: !connecting,
            tooltip: Loc.T("Check that BossMod Reborn can reach the upload server.")))
        {
            _connection = ConnectionState.Connecting;
            var cancel = _cancel.Token;
            _ = Task.Run(async () => _connection = await TestConnection(cancel).ConfigureAwait(false) ? ConnectionState.Connected : ConnectionState.Unavailable, cancel);
        }
    }

    private async Task<bool> TestConnection(CancellationToken cancel)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            using var response = await _http.GetAsync(StatusEndpoint, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Service.Log($"[ReplayUploader] Connection check returned {(int)response.StatusCode}.");
                return false;
            }
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false));
            var available = doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("uploads", out var uploads) && uploads.ValueKind == JsonValueKind.True;
            if (!available)
            {
                Service.Log("[ReplayUploader] The server is not accepting uploads.");
            }
            return available;
        }
        catch (Exception ex)
        {
            if (!cancel.IsCancellationRequested)
            {
                Service.Log($"[ReplayUploader] Connection check failed: {ex.Message}");
            }
            return false;
        }
    }

    private void DrawEntry(Entry entry)
    {
        using var id = ImRaii.PushId(entry.Path);
        M3Widgets.Divider();
        var summary = entry.Index?.Summary;
        var loading = entry.Index == null;
        var start = summary == null ? entry.FallbackTime : new DateTime(summary.Start);
        M3Text.Draw(summary == null ? loading ? Loc.T("Reading replay…") : Loc.T("Unreadable replay") : DutyName(summary.Duty, summary.Zone), M3TextStyle.Label);
        M3Text.Draw($"{start:yyyy-MM-dd HH:mm} · {FormatSize(entry.Length)}", M3TextStyle.Muted);
        if (summary != null)
        {
            if (summary.Fate != 0 && Service.LuminaRow<Fate>(summary.Fate) is { } fate)
                M3Text.Draw(fate.Name.ToString(), M3TextStyle.Label);
            var kind = summary.Clip ? Loc.T("Clear pull") : summary.Clear > 0 ? Loc.T("Clear · Full recording") :
                summary.Wipes > 0 ? Loc.T("Progression") : Loc.T("Full recording");
            var duration = TimeSpan.FromTicks(summary.End - summary.Start);
            var pulls = summary.Pulls == 1 ? Loc.T("1 pull") : Loc.F("{0} pulls", summary.Pulls);
            M3Text.Draw($"{kind} · {duration:hh\\:mm\\:ss} · {pulls}", M3TextStyle.Muted);
            if (entry.Index?.Damaged == true)
                M3Text.Draw(Loc.T("Damaged recording. Only the readable part can be sent."), M3TextStyle.Warning, wrap: true);
            if (summary.HasErrors)
            {
                M3Text.Draw(Loc.F("{0} module errors · {1} crashes", summary.Errors, summary.Crashes), M3TextStyle.Warning);
                if (summary.Faults.Length > 0)
                    M3Text.Draw($"{summary.Faults[0].Module} · {summary.Faults[0].Component}", M3TextStyle.Muted);
            }
        }
        if (entry.Index?.Uploaded == true)
        {
            M3Text.Draw(Loc.T("Already uploaded."), M3TextStyle.Success);
            DrawDelete(entry);
            return;
        }
        var (state, message) = entry.Snapshot();
        switch (state)
        {
            case UploadState.Queued:
                M3Text.Draw(Loc.T("Waiting for another upload to finish…"), M3TextStyle.Muted);
                break;
            case UploadState.Validating:
                M3Text.Draw(message, M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), Math.Clamp(Volatile.Read(ref entry.Progress), 0f, 1f));
                break;
            case UploadState.Uploading:
                var progress = Math.Clamp(Volatile.Read(ref entry.Progress), 0f, 1f);
                M3Text.Draw(Loc.F("Uploading ({0:P0})", progress), M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), progress);
                break;
            case UploadState.Uploaded:
                M3Text.Draw(message, M3TextStyle.Success, wrap: true);
                break;
            case UploadState.Duplicate:
                M3Text.Draw(Loc.T("This replay was already uploaded."), M3TextStyle.Success);
                break;
            case UploadState.Rejected:
                M3Text.Draw(message, M3TextStyle.Error, wrap: true);
                break;
            case UploadState.Failed:
                M3Text.Draw(message, M3TextStyle.Warning, wrap: true);
                break;
        }

        if (state is UploadState.Ready or UploadState.Failed)
        {
            var reason = loading ? Loc.T("Reading replay…") : Blocked(summary);
            var canUpload = reason == null;
            if (M3Widgets.Button("##upload", state == UploadState.Failed ? Loc.T("Retry") : Loc.T("Upload"), M3ButtonStyle.Tonal, FontAwesomeIcon.CloudUploadAlt, enabled: canUpload,
                tooltip: reason))
            {
                StartUpload(entry);
            }
        }
        else if (state is UploadState.Uploaded or UploadState.Duplicate)
        {
            DrawDelete(entry);
        }
    }

    private void DrawDelete(Entry entry)
    {
        if (_deleteErrors.TryGetValue(entry.Path, out var error))
            M3Text.Draw(error, M3TextStyle.Warning, wrap: true);
        if (M3Widgets.HoldButton("##delete", Loc.T("Delete local copy"), icon: FontAwesomeIcon.TrashAlt, enabled: !ReplayArchive.Busy(entry.Path),
            tooltip: Loc.T("Hold to delete this recording from your log folder. The uploaded copy is kept.")))
        {
            _pendingDelete = entry;
        }
    }

    private void ApplyDelete()
    {
        if (_pendingDelete is not { } entry)
            return;
        _pendingDelete = null;
        try
        {
            File.Delete(entry.Path);
            ReplayIndex.Forget(entry.Path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Service.Log($"[ReplayUploader] Failed to delete {entry.Path}: {ex.Message}");
            _deleteErrors[entry.Path] = Loc.T("Could not delete the recording. It may be open in another window.");
            return;
        }
        _deleteErrors.Remove(entry.Path);
        _deleted.Add(entry.Path);
        _entries.Remove(entry);
        Rebuild();
    }

    private static float ContentWidth() => MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);

    internal static string FormatSize(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / (1024f * 1024f):f1} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    private static readonly string[] Sections = [Loc.N("Recent"), Loc.N("Ultimate"), Loc.N("High End"), Loc.N("Missing Modules"), Loc.N("Errors")];
    private int _section;
    private readonly Dictionary<uint, List<Entry>> _groups = [];
    private readonly HashSet<uint> _collapsed = [];
    private readonly ConcurrentDictionary<Guid, byte> _clips = new();
    private readonly List<Entry> _recent = [];
    private Task<List<Entry>>? _scan;
    private CancellationTokenSource? _scanCancel;
    private bool _indexing;
    private Entry? _pendingDelete;
    private readonly HashSet<string> _deleted = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _deleteErrors = new(StringComparer.OrdinalIgnoreCase);

    private void RequestScan(bool all)
    {
        if (_scan != null)
        {
            _scanAll |= all;
            return;
        }
        var dir = _logDir();
        var active = _activeRecording();
        _scanAll = all;
        _scanTarget = dir.FullName;
        _scanCancel?.Dispose();
        _scanCancel = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token);
        var cancel = _scanCancel.Token;
        var previous = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in _entries)
            previous[e.Path] = e;
        _scan = Task.Run(() => Scan(dir, active, previous, cancel), cancel);
    }

    private void Refresh()
    {
        var dir = _logDir().FullName;
        if (_scanDirectory != dir)
        {
            _scanDirectory = dir;
            _entries.Clear();
            _scanned = _scannedAll = _indexing = false;
            Rebuild();
        }
        if (_scan is not { IsCompleted: true })
            return;
        var valid = _scanTarget == dir && _scan.IsCompletedSuccessfully;
        if (valid)
        {
            _entries.Clear();
            foreach (var e in _scan.Result)
                if (!_deleted.Contains(e.Path))
                    _entries.Add(e);
            Rebuild();
            _scanned = true;
            _scannedAll |= _scanAll;
        }
        _scan = null;
        _indexing = valid && _scanCancel is { IsCancellationRequested: false } && (_scanAll ? _entries.Exists(e => e.Index == null) : _recent.Exists(e => e.Index == null));
        if (_indexing)
        {
            var batch = new List<Entry>(_entries);
            var cancel = _scanCancel!.Token;
            _scan = Task.Run(() => IndexBatch(batch, cancel), cancel);
        }
        else
        {
            _scanCancel?.Dispose();
            _scanCancel = null;
        }
    }

    private void StopScan() => _scanCancel?.Cancel();

    private static List<Entry> Scan(DirectoryInfo dir, string? active, Dictionary<string, Entry> previous, CancellationToken cancel)
    {
        List<Entry> entries = [];
        foreach (var folder in new[] { dir, new(Path.Combine(dir.FullName, "Clears")), new(Path.Combine(dir.FullName, "Errors")) })
        {
            try
            {
                if (!folder.Exists)
                    continue;
                foreach (var file in folder.EnumerateFiles("*.log"))
                {
                    cancel.ThrowIfCancellationRequested();
                    if (ReplayIndex.Excluded(file.Name) || ReplayArchive.Busy(file.FullName) || string.Equals(file.FullName, active, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (previous.TryGetValue(file.FullName, out var old) && old.Matches(file))
                        entries.Add(old);
                    else
                        entries.Add(new(file) { Index = ReplayIndex.Load(file) });
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Service.Log($"Unable to list replays: {ex.Message}");
            }
        }
        entries.Sort(static (a, b) => b.LastWriteUtc.CompareTo(a.LastWriteUtc));
        return entries;
    }

    private static List<Entry> IndexBatch(List<Entry> entries, CancellationToken cancel)
    {
        var budget = 3;
        for (var i = 0; i < entries.Count && budget > 0; ++i)
        {
            var e = entries[i];
            if (e.Index != null)
                continue;
            --budget;
            try
            {
                cancel.ThrowIfCancellationRequested();
                var file = new FileInfo(e.Path);
                var info = ReplayParserLog.ReadInfo(e.Path, InfoMaxEntries);
                ReplaySummary? summary = null;
                string? error = null;
                if (info != null)
                {
                    float progress = 0;
                    var replay = ReplayParserLog.Parse(e.Path, ref progress, cancel, out error);
                    if (replay.Ops.Count > 0)
                        summary = ReplaySummary.Analyze(replay, info);
                }
                cancel.ThrowIfCancellationRequested();
                file.Refresh();
                if (file.Exists && e.Matches(file))
                    entries[i] = new(file) { Index = ReplayIndex.Save(file, summary, false, error != null) };
                else
                    entries.RemoveAt(i--);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Service.Log($"Replay indexing failed: {ex.Message}");
                entries.RemoveAt(i--);
            }
        }
        return entries;
    }

    private void Rebuild()
    {
        _recent.Clear();
        _groups.Clear();
        _clips.Clear();
        foreach (var e in _entries)
            if (e.Index?.Summary is { Clip: true } clip)
                _clips[clip.Session] = 1;
        foreach (var e in _entries)
        {
            var summary = e.Index?.Summary;
            if (summary is { Converted: true })
                continue;
            if (summary?.Clip != true && _recent.Count < RecentCount)
                _recent.Add(e);
            if (summary == null || _section == 0 || summary.Mixed)
                continue;
            var duty = ReplayDuty.Get(summary.Duty).ForFate(summary.Fate);
            if (duty.Excluded || !(_section switch { 1 => duty.Ultimate, 2 => duty.HighEnd, 3 => duty.Missing, 4 => summary.HasErrors, _ => false }))
                continue;
            if (Redundant(summary))
                continue;
            if (!_groups.TryGetValue(summary.Duty, out var list))
                _groups[summary.Duty] = list = [];
            list.Add(e);
        }
        foreach (var group in _groups.Values)
            group.Sort(static (a, b) =>
            {
                var order = Priority(b).CompareTo(Priority(a));
                return order != 0 ? order : b.LastWriteUtc.CompareTo(a.LastWriteUtc);
            });

        static int Priority(Entry entry) => entry.Index?.Summary is { } summary ? summary.Clip ? 3 : summary.Clear > 0 ? 2 : 1 : 0;
    }

    private bool Redundant(ReplaySummary s) => !s.Clip && !s.HasErrors && s.Pulls <= 1 && _clips.ContainsKey(s.Session);

    private string? Blocked(ReplaySummary? s)
    {
        if (s == null)
            return Loc.T("This file could not be read as a replay.");
        if (s.Mixed || s.Converted)
            return Loc.T("Only original recordings of a single duty can be submitted.");
        var duty = ReplayDuty.Get(s.Duty).ForFate(s.Fate);
        if (duty.Excluded)
            return Loc.T("Field operation and guildhest recordings are not needed.");
        if (!s.HasErrors && !duty.Eligible)
            return Loc.T("Only Ultimates, current high-end duties, incomplete modules and module errors are needed.");
        if (Redundant(s))
            return Loc.T("Use the extracted clear for this recording.");
        return null;
    }

    internal static string DutyName(uint cfcId, uint zone)
    {
        if (cfcId != 0 && Service.LuminaRow<ContentFinderCondition>(cfcId) is { } cfc && !cfc.Name.IsEmpty)
        {
            return ModuleViewer.FixCase(cfc.Name);
        }
        if (zone != 0 && Service.LuminaRow<TerritoryType>(zone)?.PlaceName.ValueNullable is { } place && !place.Name.IsEmpty)
        {
            return ModuleViewer.FixCase(place.Name);
        }
        return zone != 0 ? Loc.F("Zone {0}", zone) : Loc.T("Unknown location");
    }

    private void StartUpload(Entry entry)
    {
        var anonymize = _config.AnonymizeUploads;
        entry.Set(UploadState.Queued);
        var cancel = _cancel.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await _uploadThrottle.WaitAsync(cancel).ConfigureAwait(false);
            }
            catch (Exception)
            {
                return;
            }

            try
            {
                await Upload(entry, anonymize, cancel).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                entry.Set(UploadState.Failed, Loc.T("Upload was cancelled."));
            }
            catch (Exception ex)
            {
                Service.Log($"[ReplayUploader] Upload of {entry.Path} failed: {ex}");
                entry.Set(UploadState.Failed, Loc.T("Upload failed unexpectedly. Check dalamud.log for details."));
            }
            finally
            {
                try
                {
                    _uploadThrottle.Release();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }, cancel);
    }

    private sealed record class PreparedUpload(string UploadPath, TimeSpan Duration, bool Anonymized, bool Damaged);

    private PreparedUpload? Prepare(Entry entry, bool anonymize, CancellationToken cancel)
    {
        entry.Set(UploadState.Validating, Loc.T("Checking replay…"));
        var file = new FileInfo(entry.Path);
        if (!file.Exists || !entry.Matches(file) || ReplayArchive.Busy(entry.Path) || ReplayIndex.Excluded(file.Name) ||
            entry.Length < 64 || ReplayParserLog.ReadInfo(entry.Path, InfoMaxEntries) is not { } info)
        {
            entry.Set(UploadState.Rejected, Loc.T("Recording missing or changed. Refresh the list."));
            return null;
        }
        var replay = ReplayParserLog.Parse(entry.Path, ref entry.Progress, cancel, out var parseError);
        cancel.ThrowIfCancellationRequested();
        if (replay.Ops.Count == 0)
        {
            entry.Set(UploadState.Rejected, Loc.T("This replay has no readable entries."));
            return null;
        }
        var summary = ReplaySummary.Analyze(replay, info);
        if (Blocked(summary) is { } reason)
        {
            entry.Set(UploadState.Rejected, reason);
            return null;
        }
        var duration = TimeSpan.FromTicks(summary.End - summary.Start);
        entry.Set(UploadState.Validating, anonymize ? Loc.T("Making an anonymized copy…") : Loc.T("Preparing replay…"), 0.5f);
        try
        {
            return new(Reencode(replay, _tempDir, anonymize, summary), duration, anonymize, parseError != null);
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayUploader] Converting {entry.Path} for upload failed: {ex}");
            entry.Set(UploadState.Rejected, Loc.T("The replay could not be prepared for upload. Check dalamud.log for details."));
            return null;
        }
    }

    private async Task Upload(Entry entry, bool anonymize, CancellationToken cancel)
    {
        var prepared = Prepare(entry, anonymize, cancel);
        if (prepared == null)
        {
            return;
        }

        var uploadPath = prepared.UploadPath;
        var duration = prepared.Duration;
        var anonymized = prepared.Anonymized;
        try
        {
            var info = ReplayParserLog.ReadInfo(uploadPath, InfoMaxEntries);
            var uploadLength = new FileInfo(uploadPath).Length;
            if (info == null || ReadMagic(uploadPath) != ReplayLogFormatMagic.CompressedBinary)
            {
                entry.Set(UploadState.Rejected, Loc.T("The replay could not be prepared for upload."));
                return;
            }
            if (uploadLength > MaxUploadBytes)
            {
                entry.Set(UploadState.Rejected, Loc.F("The replay is larger than {0} MB and can't be uploaded.", MaxUploadBytes / (1024 * 1024)));
                return;
            }

            string hash;
            using (var hashStream = new FileStream(uploadPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(hashStream, cancel).ConfigureAwait(false));
            }

            entry.Set(UploadState.Uploading);
            var file = new FileStream(uploadPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);
            using var content = new StreamContent(new ProgressStream(file, entry), 81920);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Headers.ContentLength = uploadLength;
            using var request = new HttpRequestMessage(HttpMethod.Put, UploadEndpoint) { Content = content };
            request.Headers.Add("X-BMR-Sha256", hash);
            request.Headers.Add("X-BMR-Plugin-Version", typeof(ReplayUploader).Assembly.GetName().Version?.ToString() ?? "0");
            request.Headers.Add("X-BMR-Log-Version", info.Version.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Game-Version", info.GameVersion.Length > 0 ? info.GameVersion : "unknown");
            request.Headers.Add("X-BMR-CFC", info.CFCID.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Zone", info.Zone.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Start", info.Start.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Duration", ((int)duration.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Anonymized", anonymized ? "1" : "0");
            request.Headers.Add("X-BMR-Name", UploadName(entry.Path, anonymized, info));
            if (anonymized)
            {
                request.Headers.Add("X-BMR-Sanitized", "1");
            }
            request.Headers.Add("X-BMR-Damaged", prepared.Damaged ? "1" : "0");

            using var response = await _http.SendAsync(request, cancel).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK && entry.Index is { } index)
            {
                var original = new FileInfo(entry.Path);
                if (original.Exists && entry.Matches(original))
                    ReplayIndex.Save(original, index.Summary, true, index.Damaged);
            }
            switch (response.StatusCode)
            {
                case HttpStatusCode.Created:
                    entry.Set(UploadState.Uploaded, !prepared.Damaged ? Loc.T("Uploaded. Thank you!")
                        : Loc.T("Uploaded the readable part of this damaged log. Thank you!"));
                    break;
                case HttpStatusCode.OK:
                    entry.Set(UploadState.Duplicate);
                    break;
                case HttpStatusCode.TooManyRequests:
                    entry.Set(UploadState.Failed, Loc.T("Too many uploads right now. Try again in a minute."));
                    break;
                case HttpStatusCode.RequestTimeout:
                    entry.Set(UploadState.Failed, Loc.T("The upload timed out. Try again later."));
                    break;
                case >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError:
                    entry.Set(UploadState.Rejected, Loc.F("The server refused the replay: {0}.", ServerError(body) ?? response.ReasonPhrase ?? Loc.T("unknown reason")));
                    break;
                case HttpStatusCode.ServiceUnavailable when ServerError(body) == "maintenance":
                    entry.Set(UploadState.Failed, Loc.T("Uploader not currently available due to maintenance"));
                    _connection = ConnectionState.Unavailable;
                    break;
                default:
                    entry.Set(UploadState.Failed, Loc.F("The upload server is unavailable ({0}). Try again later.", (int)response.StatusCode));
                    break;
            }
        }
        catch (HttpRequestException ex)
        {
            Service.Log($"[ReplayUploader] Upload of {entry.Path} failed: {ex.Message}");
            entry.Set(UploadState.Failed, Loc.T("Could not reach the upload server. Check your connection and try again."));
        }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
        {
            entry.Set(UploadState.Failed, Loc.T("The upload timed out. Try again later."));
        }
        finally
        {
            try
            {
                File.Delete(uploadPath);
            }
            catch (Exception ex)
            {
                Service.Log($"[ReplayUploader] Failed to delete {uploadPath}: {ex.Message}");
            }
        }
    }

    private static string UploadName(string path, bool anonymized, ReplayParserLog.LogInfo info)
    {
        var raw = Path.GetFileNameWithoutExtension(path);
        if (anonymized)
        {
            var match = System.Text.RegularExpressions.Regex.Match(raw,
                @"^(.*?_[A-Z]{2,4}[0-9]{1,3})(?:_[^_]+)*?((?:_(?:U|LS|MI|NE))*_[0-9]{4}(?:_[0-9]{2}){5})",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
            raw = match.Success ? match.Groups[1].Value + match.Groups[2].Value
                : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Utils.StringToIdentifier(DutyName(info.CFCID, info.Zone))}_{info.Start:yyyy_MM_dd_HH_mm_ss}");
        }
        var chars = new char[raw.Length];
        for (var i = 0; i < raw.Length; ++i)
        {
            var c = raw[i];
            chars[i] = char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or ' ' or '.' ? c : '_';
        }
        var name = new string(chars).Trim(' ', '.');

        if (name.Length == 0)
        {
            name = "Replay";
        }
        return name.Length > MaxNameLength ? name[^MaxNameLength..] : name;
    }

    internal static FourCC ReadMagic(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Span<byte> header = stackalloc byte[4];
            return fs.Read(header) == header.Length ? new(header) : default;
        }
        catch (Exception)
        {
            return default;
        }
    }

    private static string Reencode(Replay replay, DirectoryInfo dir, bool anonymize, ReplaySummary summary)
    {
        dir.Create();
        var player = new ReplayPlayer(replay);
        player.WorldState.Frame.Timestamp = replay.Ops[0].Timestamp;
        using var recorder = new ReplayRecorder(player.WorldState, ReplayLogFormat.BinaryCompressed, false, dir, $"Upload_{Guid.NewGuid():N}", anonymize);
        if (anonymize)
        {
            using var source = File.OpenRead(replay.Path);
            recorder.SetUploadIds(BitConverter.ToUInt64(SHA256.HashData(SHA256.HashData(source))));
        }
        recorder.WriteSummary(summary);
        var flushed = false;
        foreach (var op in replay.Ops)
        {
            if (anonymize && op is NetworkState.OpServerIPC or NetworkState.OpIDScramble or NetworkState.OpLegacyIDScramble or WorldState.OpUserMarker)
            {
                continue;
            }
            player.WorldState.Execute(op);
            if (!flushed && op is WorldState.OpZoneChange)
            {
                recorder.Flush();
                flushed = true;
            }
        }
        return recorder.LogPath;
    }

    internal static string? ServerError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String ? error.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

using BossMod.Pathfinding;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

namespace BossMod;

public sealed class ReplayLibrary : IDisposable
{
    private const int PageSize = 50;
    private const int ServerPageSize = 200;

    private enum DownloadState
    {
        Idle,
        Unchecked,
        Checking,
        Opening,
        Downloading,
        Done,
        Invalid,
        OpenFailed,
        Failed
    }

    private sealed record class Status(string Text, M3Severity Severity);
    private sealed record class ListResponse(List<ListEntry>? Replays, string? Cursor);
    private sealed record class ListEntry(string? File, long Size, DateTimeOffset Uploaded, Dictionary<string, string>? Metadata);
    private sealed record class RedeemResponse(string? Token, string? Label);

    private sealed class Item
    {
        public required string File;
        public required string Path;
        public required string DisplayName;
        public required long Size;
        public required DateTimeOffset Uploaded;
        public required DateTime? Start;
        public required int DurationSeconds;
        public required string Sha256;
        public required string Duty;
        public required string SearchText;
        public required bool Damaged;
        public bool Clear;
        public uint Errors;
        public uint Crashes;
        public string Kind = "";
        public string Version = "";
        public float Progress;
        private readonly Lock _lock = new();
        private DownloadState _state;
        private string _message = "";
        private string? _savedPath;
        private CancellationTokenSource? _transfer;

        public void RefreshLocalState(bool exists)
        {
            lock (_lock)
            {
                if (_state is DownloadState.Downloading or DownloadState.Checking or DownloadState.Opening)
                {
                    return;
                }
                if (!exists && _state is DownloadState.Done or DownloadState.Invalid or DownloadState.OpenFailed)
                {
                    _state = DownloadState.Idle;
                }
                else if (exists && _state is DownloadState.Idle or DownloadState.Done)
                {
                    _state = DownloadState.Unchecked;
                }
            }
        }

        public void BeginDownload(CancellationTokenSource transfer)
        {
            lock (_lock)
            {
                _transfer = transfer;
                Progress = 0;
                _state = DownloadState.Downloading;
            }
        }

        public void CancelDownload()
        {
            lock (_lock)
            {
                _transfer?.Cancel();
            }
        }

        public void Set(DownloadState state, string message = "", string? savedPath = null)
        {
            lock (_lock)
            {
                _state = state;
                _transfer = null;
                _message = message;
                _savedPath = savedPath;
            }
        }

        public (DownloadState State, string Message, string? SavedPath) Snapshot()
        {
            lock (_lock)
            {
                return (_state, _message, _savedPath);
            }
        }
    }

    private static readonly DeveloperConfig _config = Service.Config.Get<DeveloperConfig>();
    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };
    private readonly Func<DirectoryInfo> _logDir;
    private readonly Action<string, Action<string?>> _openReplay;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _cancel = new();
    private readonly SemaphoreSlim _checks = new(2);
    private readonly ConcurrentDictionary<string, Item> _downloads = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Item> _cache = [with(StringComparer.OrdinalIgnoreCase)];
    private volatile List<Item>? _items;
    private List<Item>? _filteredSource;
    private readonly List<Item> _matches = [];
    private string? _cursor;
    private string? _folder;
    private volatile Status? _status;
    private volatile bool _busy;
    private bool _autoLoaded;
    private string? _token;
    private string _tokenSource = "";
    private string _inviteCode = "";
    private string _search = "";
    private int _shown = PageSize;

    public ReplayLibrary(Func<DirectoryInfo> logDir, Action<string, Action<string?>> openReplay)
    {
        _logDir = logDir;
        _openReplay = openReplay;
        _http = new() { Timeout = TimeSpan.FromMinutes(15) };
        _http.DefaultRequestHeaders.UserAgent.Add(new("BossModReborn", typeof(ReplayLibrary).Assembly.GetName().Version?.ToString() ?? "0"));
    }

    public void Dispose()
    {
        _cancel.Cancel();
        _http.Dispose();
        _cancel.Dispose();
    }

    public void Draw()
    {
        M3Text.Draw("Browse and download anonymized replays that players have uploaded. You need an invite code from the project maintainer to use this.", M3TextStyle.Muted, wrap: true);

        var token = Token();
        if (token == null)
        {
            DrawRedeem();
        }
        else
        {
            DrawLibrary(token);
        }

        if (_status is { } status)
        {
            M3Widgets.Banner("##library_status", status.Text, status.Severity, status.Severity == M3Severity.Error ? FontAwesomeIcon.ExclamationCircle : FontAwesomeIcon.InfoCircle);
        }
    }

    private static float ContentWidth() => MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);

    private string? Token()
    {
        if (_tokenSource != _config.ReplayLibraryKey)
        {
            _tokenSource = _config.ReplayLibraryKey;
            _token = _tokenSource.Length > 0 ? ProtectedText.Unprotect(_tokenSource) : null;
        }
        return _token;
    }

    private void SaveKey(string token, string label)
    {
        _config.ReplayLibraryKey = ProtectedText.Protect(token);
        _config.ReplayLibraryLabel = label;
        _config.Modified.Fire();
        _items = null;
        _autoLoaded = false;
    }

    private void ForgetKey(string message)
    {
        _config.ReplayLibraryKey = "";
        _config.ReplayLibraryLabel = "";
        _config.Modified.Fire();
        _items = null;
        _autoLoaded = false;
        _status = message.Length > 0 ? new(message, M3Severity.Warning) : null;
    }

    private void DrawRedeem()
    {
        M3Widgets.TextField("##invite_code", "Invite code", ref _inviteCode, ContentWidth(), 64);
        var flow = new M3Flow();
        var code = _inviteCode.Trim();
        if (ReplayManager.ActionButton(ref flow, "##redeem", _busy ? "Redeeming…" : "Redeem", M3ButtonStyle.Filled, FontAwesomeIcon.Key, !_busy && code.Length > 0))
        {
            _busy = true;
            _status = null;
            var cancel = _cancel.Token;
            _ = Task.Run(() => Redeem(code, cancel), cancel);
        }
    }

    private bool _clearsOnly, _errorsOnly;

    private void DrawLibrary(string token)
    {
        if (!_busy && (!_autoLoaded || _folder != TargetDirectory().FullName))
        {
            _autoLoaded = true;
            StartLoad(token);
        }

        var label = _config.ReplayLibraryLabel;
        M3Text.Draw(label.Length > 0 ? $"Signed in as {label}" : "Signed in", M3TextStyle.Label);
        var flow = new M3Flow();
        if (ReplayManager.ActionButton(ref flow, "##refresh", _busy ? "Loading…" : "Refresh", M3ButtonStyle.Tonal, FontAwesomeIcon.SyncAlt, !_busy))
        {
            StartLoad(token);
        }
        if (ReplayManager.ActionButton(ref flow, "##open_library", "Open folder", M3ButtonStyle.Outlined, FontAwesomeIcon.FolderOpen))
        {
            OpenFolder();
        }
        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.SignOutAlt, "Hold to forget key"));
        if (M3Widgets.HoldButton("##forget_key", "Hold to forget key", icon: FontAwesomeIcon.SignOutAlt, enabled: !_busy,
            tooltip: "Removes your library key from this PC. You will need a new invite code to use the library again."))
        {
            ForgetKey("");
            return;
        }

        var items = _items;
        if (items == null)
        {
            if (_busy)
            {
                M3Widgets.LinearProgressIndeterminate(new(ContentWidth(), 4f * M3.Scale));
            }
            return;
        }

        M3Widgets.Divider();
        if (M3Widgets.TextField("##library_search", "Search by duty, job or date", ref _search, ContentWidth(), 128))
        {
            _shown = PageSize;
            _filteredSource = null;
        }

        if (M3Widgets.Chip("##library_clears", "Clears", _clearsOnly))
        {
            _clearsOnly = !_clearsOnly;
            _filteredSource = null;
            _shown = PageSize;
        }
        ImGui.SameLine();
        if (M3Widgets.Chip("##library_errors", "Module errors", _errorsOnly))
        {
            _errorsOnly = !_errorsOnly;
            _filteredSource = null;
            _shown = PageSize;
        }
        if (_filteredSource != items)
        {
            _matches.Clear();
            var terms = _search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in items)
            {
                if ((!_clearsOnly || item.Clear) && (!_errorsOnly || item.Errors > 0 || item.Crashes > 0) && Matches(item, terms))
                {
                    _matches.Add(item);
                }
            }
            _filteredSource = items;
        }
        var matches = _matches.Count;
        var drawn = Math.Min(matches, _shown);
        for (var i = 0; i < drawn; ++i)
        {
            DrawItem(_matches[i], token);
        }

        M3Widgets.Divider();
        M3Text.Draw(matches == items.Count ? $"{items.Count} replays loaded" : $"{matches} of {items.Count} loaded replays match", M3TextStyle.Muted);
        if (drawn < matches && M3Widgets.Button("##show_more", $"Show {Math.Min(PageSize, matches - drawn)} more", M3ButtonStyle.Text, FontAwesomeIcon.ChevronDown))
        {
            _shown += PageSize;
        }
        if (!_busy && _cursor != null)
        {
            M3Text.Draw("More replays are available. Search and sorting only cover the pages loaded so far.", M3TextStyle.Muted, wrap: true);
            if (M3Widgets.Button("##continue", "Load next page", M3ButtonStyle.Tonal, FontAwesomeIcon.Download))
            {
                StartLoad(token, true);
            }
            if (!_busy && M3Widgets.Button("##load_all", "Load remaining pages", M3ButtonStyle.Text, FontAwesomeIcon.Download))
            {
                StartLoad(token, true, true);
            }
        }
    }

    private static bool Matches(Item item, string[] terms)
    {
        foreach (var term in terms)
        {
            if (!item.SearchText.Contains(term, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    private void DrawItem(Item item, string token)
    {
        using var id = ImRaii.PushId(item.File);
        M3Widgets.Divider();
        M3Text.Draw(item.Duty, M3TextStyle.Label);
        var start = item.Start is { } s ? s.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "unknown date";
        M3Text.Draw($"{start} · {FormatDuration(item.DurationSeconds)} · {ReplayUploader.FormatSize(item.Size)} · uploaded {item.Uploaded.ToLocalTime():yyyy-MM-dd}", M3TextStyle.Muted);
        M3Text.Draw(item.DisplayName, M3TextStyle.Faint, wrap: true);
        if (item.Kind.Length > 0)
            M3Text.Draw($"{item.Kind} · {item.Errors} errors · {item.Crashes} crashes · BMR {item.Version}", M3TextStyle.Muted, wrap: true);
        if (item.Damaged)
        {
            M3Text.Draw("This log was cut off or damaged when it was uploaded.", M3TextStyle.Warning, wrap: true);
        }

        var (state, message, savedPath) = item.Snapshot();
        switch (state)
        {
            case DownloadState.Unchecked:
                StartCheck(item, false);
                break;
            case DownloadState.Checking:
            case DownloadState.Opening:
                M3Text.Draw(message, M3TextStyle.Muted);
                break;
            case DownloadState.Downloading:
                var progress = Math.Clamp(Volatile.Read(ref item.Progress), 0f, 1f);
                M3Text.Draw($"Downloading ({progress:P0})", M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), progress);
                if (M3Widgets.Button("##cancel", "Cancel", M3ButtonStyle.Text, FontAwesomeIcon.Times))
                {
                    item.CancelDownload();
                }
                break;
            case DownloadState.Done:
                M3Text.Draw(message, M3TextStyle.Success, wrap: true);
                break;
            case DownloadState.Failed:
            case DownloadState.OpenFailed:
            case DownloadState.Invalid:
                M3Text.Draw(message, M3TextStyle.Error, wrap: true);
                break;
        }

        if (state is DownloadState.Idle or DownloadState.Failed or DownloadState.Invalid)
        {
            var label = state == DownloadState.Invalid ? "Repair" : state == DownloadState.Failed ? "Retry" : "Download";
            if (M3Widgets.Button("##download", label, M3ButtonStyle.Tonal, FontAwesomeIcon.Download))
            {
                if (_downloads.TryAdd(item.Path, item))
                {
                    var transfer = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token);
                    item.BeginDownload(transfer);
                    _ = Task.Run(() => Download(item, token, transfer, state == DownloadState.Invalid));
                }
            }
        }
        else if (state is DownloadState.Done or DownloadState.OpenFailed && savedPath != null)
        {
            if (M3Widgets.Button("##view", state == DownloadState.Done ? "View" : "Retry viewing", M3ButtonStyle.Tonal, FontAwesomeIcon.Play, tooltip: "Opens this replay in the replay viewer."))
            {
                StartCheck(item, true);
            }
        }
    }

    private static string FormatDuration(int seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{t.Minutes}m {t.Seconds:00}s";
    }

    private DirectoryInfo TargetDirectory()
    {
        var dir = _logDir();
        return _config.LibrarySubfolder ? new(Path.Combine(dir.FullName, "library")) : dir;
    }

    private void OpenFolder()
    {
        try
        {
            var dir = TargetDirectory();
            dir.Create();
            Process.Start(new ProcessStartInfo(dir.FullName) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayLibrary] Failed to open folder: {ex.Message}");
            _status = new("Could not open the folder. Open it manually.", M3Severity.Error);
        }
    }

    private void StartLoad(string token, bool resume = false, bool all = false)
    {
        _busy = true;
        _status = null;
        var cancel = _cancel.Token;
        var dir = TargetDirectory();
        var sharedFolder = !_config.LibrarySubfolder;
        if (_folder != dir.FullName)
        {
            _items = null;
            _folder = dir.FullName;
            resume = false;
        }
        if (!resume)
        {
            _cursor = null;
        }
        var minimum = resume ? (_items?.Count ?? 0) + 1 : Math.Max(1, _items?.Count ?? 0);
        _ = Task.Run(() => Load(token, dir, minimum, all, sharedFolder, cancel), cancel);
    }

    private async Task Redeem(string code, CancellationToken cancel)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, ReplayUploader.ServiceUrl + "/dev/redeem")
            {
                Content = new StringContent(JsonSerializer.Serialize(new { code }), Encoding.UTF8, "application/json")
            };
            using var response = await _http.SendAsync(request, cancel).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _status = new(ReplayUploader.ServerError(body) is { } error ? Capitalize(error) + "." : $"Redeeming failed ({(int)response.StatusCode}).", M3Severity.Error);
                return;
            }
            var result = JsonSerializer.Deserialize<RedeemResponse>(body, _json);
            if (result?.Token is not { Length: > 0 } token)
            {
                _status = new("The server sent an unexpected answer.", M3Severity.Error);
                return;
            }
            var label = result.Label ?? "";
            await Service.Framework.RunOnFrameworkThread(() =>
            {
                if (cancel.IsCancellationRequested)
                {
                    return;
                }
                SaveKey(token, label);
                _inviteCode = "";
                _status = new("Invite code redeemed. This key is now saved for your Windows user.", M3Severity.Success);
            }).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!cancel.IsCancellationRequested)
            {
                Service.Log($"[ReplayLibrary] Redeem failed: {ex.Message}");
                _status = new("Could not reach the replay server. Check your connection and try again.", M3Severity.Error);
            }
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task Load(string token, DirectoryInfo dir, int minimum, bool all, bool sharedFolder, CancellationToken cancel)
    {
        try
        {
            var items = _cursor != null && _items != null ? new List<Item>(_items) : [];
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items)
            {
                seen.Add(item.Path);
            }
            var cursor = _cursor;
            var nextPublish = Math.Max(ServerPageSize, items.Count * 2);
            do
            {
                var size = all ? 1000 : ServerPageSize;
                var url = ReplayUploader.ServiceUrl + $"/dev/replays?pageSize={size}" + (cursor != null ? "&cursor=" + Uri.EscapeDataString(cursor) : "");
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await _http.SendAsync(request, cancel).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await Revoke(token, cancel).ConfigureAwait(false);
                    return;
                }
                if (!response.IsSuccessStatusCode)
                {
                    _status = new($"Could not load the replay list ({(int)response.StatusCode}).", M3Severity.Error);
                    return;
                }
                var page = JsonSerializer.Deserialize<ListResponse>(body, _json);
                foreach (var entry in page?.Replays ?? [])
                {
                    if (CreateItem(entry, dir) is { } item)
                    {
                        if (sharedFolder)
                        {
                            item.Path = Path.Combine(dir.FullName, "Library_" + item.DisplayName);
                        }
                        if (seen.Contains(item.Path) ||
                            _downloads.TryGetValue(item.Path, out var other) && other.Sha256 != item.Sha256)
                        {
                            item.Path = Path.Combine(dir.FullName, $"{Path.GetFileNameWithoutExtension(item.Path)}-{item.Sha256[..8]}.log");
                        }
                        if (!seen.Add(item.Path))
                        {
                            continue;
                        }
                        if (_downloads.TryGetValue(item.Path, out var active))
                        {
                            item = active;
                        }
                        else
                        {
                            if (_cache.TryGetValue(item.Path, out var previous) && previous.Sha256 == item.Sha256 && previous.Uploaded == item.Uploaded)
                            {
                                item = previous;
                            }
                            item.RefreshLocalState(File.Exists(item.Path));
                        }
                        _cache[item.Path] = item;
                        items.Add(item);
                    }
                }
                if (cursor != null && cursor == page?.Cursor)
                {
                    throw new JsonException("The server repeated a replay cursor.");
                }
                cursor = page?.Cursor;
                if (cursor == null || !all && items.Count >= minimum || items.Count >= nextPublish)
                {
                    items.Sort(static (a, b) => b.Uploaded.CompareTo(a.Uploaded));
                    _cursor = cursor;
                    _items = [.. items];
                    nextPublish = items.Count * 2;
                }
            }
            while (cursor != null && (all || items.Count < minimum) && !cancel.IsCancellationRequested);
            foreach (var (path, item) in _cache)
            {
                if (!seen.Contains(path) && item.Snapshot().State is not (DownloadState.Downloading or DownloadState.Checking or DownloadState.Opening))
                {
                    _cache.Remove(path);
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!cancel.IsCancellationRequested)
            {
                Service.Log($"[ReplayLibrary] Loading the list failed: {ex.Message}");
                _status = new("Could not reach the replay server. Check your connection and try again.", M3Severity.Error);
            }
        }
        finally
        {
            _busy = false;
        }
    }

    private Task Revoke(string token, CancellationToken cancel) => Service.Framework.RunOnFrameworkThread(() =>
    {
        if (!cancel.IsCancellationRequested && Token() == token)
        {
            ForgetKey("Your key is no longer valid. Ask the project maintainer for a new invite code.");
        }
    });

    private static Item? CreateItem(ListEntry entry, DirectoryInfo dir)
    {
        if (entry.File is not { Length: > 0 } file || file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !file.EndsWith(".log", StringComparison.Ordinal))
        {
            return null;
        }
        var meta = entry.Metadata ?? [];
        var cfc = Number(meta, "cfc");
        var zone = Number(meta, "zone");
        DateTime? start = meta.TryGetValue("start", out var s) && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
        var duty = ReplayUploader.DutyName(cfc, zone);
        var clear = Number(meta, "clear") == 1;
        var errors = Number(meta, "errors");
        var crashes = Number(meta, "crashes");
        var kind = meta.ContainsKey("clear") ? Number(meta, "clip") == 1 ? "Clear pull" : clear ? "Clear · Full recording" : "Full recording" : "";
        var isDamaged = meta.TryGetValue("damaged", out var damaged) && damaged == "1";
        var sha = meta.GetValueOrDefault("sha256") ?? "";
        if (sha.Length == 0 && file.Length == 68)
        {
            sha = file[..64];
        }
        if (entry.Size is < 64 or > ReplayUploader.MaxUploadBytes || sha.Length != 64 || sha.AsSpan().ContainsAnyExcept("0123456789abcdefABCDEF".AsSpan()))
        {
            return null;
        }
        var name = meta.GetValueOrDefault("name");
        var display = name is { Length: > 0 and <= 151 } && !name.AsSpan().ContainsAnyExcept("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_ .-".AsSpan()) &&
            name.Trim(' ', '.') == name && !System.Text.RegularExpressions.Regex.IsMatch(name, @"^(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)
            ? name + ".log" : file;
        var item = new Item
        {
            File = file,
            Path = Path.Combine(dir.FullName, display),
            DisplayName = display,
            Size = entry.Size,
            Uploaded = entry.Uploaded,
            Start = start,
            DurationSeconds = (int)Number(meta, "duration"),
            Sha256 = sha,
            Duty = duty,
            Damaged = isDamaged,
            Clear = clear,
            Errors = errors,
            Crashes = crashes,
            Kind = kind,
            Version = meta.GetValueOrDefault("recordedVersion", "unknown"),
            SearchText = $"{duty} {kind} {(errors > 0 || crashes > 0 ? "errors" : "")} {display} {file} {start:yyyy-MM-dd}{(isDamaged ? " damaged" : "")}".ToLowerInvariant(),
        };
        return item;
    }

    private static uint Number(Dictionary<string, string> meta, string key)
        => meta.TryGetValue(key, out var v) && uint.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;

    private void StartCheck(Item item, bool open)
    {
        item.Set(DownloadState.Checking, "Verifying replay…");
        var cancel = _cancel.Token;
        _ = Task.Run(async () =>
        {
            await _checks.WaitAsync(cancel).ConfigureAwait(false);
            try
            {
                if (await CheckExisting(item, cancel).ConfigureAwait(false) && open)
                {
                    item.Set(DownloadState.Opening, "Opening replay…");
                    await Service.Framework.RunOnFrameworkThread(() =>
                    {
                        if (!cancel.IsCancellationRequested)
                        {
                            _openReplay(item.Path, error => item.Set(error == null ? DownloadState.Done : DownloadState.OpenFailed,
                                error == null ? "Replay verified." : $"Could not open replay. {error}", item.Path));
                        }
                    }).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!cancel.IsCancellationRequested)
            {
                Service.Log($"[ReplayLibrary] Verification failed: {ex.Message}");
                item.Set(DownloadState.Failed, "Could not read the local replay. Check the file and retry.");
            }
            finally
            {
                _checks.Release();
            }
        }, cancel);
    }

    private static async Task<bool> CheckExisting(Item item, CancellationToken cancel)
    {
        if (!File.Exists(item.Path))
        {
            item.Set(DownloadState.Idle);
            return false;
        }
        await using var file = new FileStream(item.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);
        if (file.Length != item.Size || ReplayUploader.ReadMagic(item.Path) != ReplayLogFormatMagic.CompressedBinary ||
            !string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(file, cancel).ConfigureAwait(false)), item.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            item.Set(DownloadState.Invalid, "The local file failed verification. Repair keeps a backup of it and downloads a fresh copy.");
            return false;
        }
        item.Set(DownloadState.Done, "Replay verified.", item.Path);
        return true;
    }

    private async Task Download(Item item, string token, CancellationTokenSource transfer, bool repair)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(transfer.Token);
        timeout.CancelAfter(TimeSpan.FromMinutes(15));
        var cancel = timeout.Token;
        var final = item.Path;
        var part = final + $".{Guid.NewGuid():N}.part";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(final)!);
            if (!repair && File.Exists(final))
            {
                await CheckExisting(item, cancel).ConfigureAwait(false);
                return;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, $"{ReplayUploader.ServiceUrl}/dev/replays/{Uri.EscapeDataString(item.File)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                item.Set(DownloadState.Failed, "Your key is no longer valid.");
                await Revoke(token, cancel).ConfigureAwait(false);
                return;
            }
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
                item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, response.StatusCode == HttpStatusCode.NotFound
                    ? "This replay is no longer on the server."
                    : $"Download failed: {ReplayUploader.ServerError(body) ?? ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture)}.");
                return;
            }

            if (response.Content.Headers.ContentLength is long total && total != item.Size)
            {
                item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, "Replay size changed. Refresh the list and retry.");
                return;
            }
            var invTotal = 1f / item.Size;
            long written = 0;
            using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            await using (var source = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false))
            await using (var target = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                var buffer = new byte[81920];
                while (true)
                {
                    idle.CancelAfter(TimeSpan.FromSeconds(60));
                    var read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
                    if (read == 0)
                    {
                        break;
                    }
                    if (written + read > item.Size)
                    {
                        item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, "Download exceeded the expected replay size.");
                        return;
                    }
                    hasher.AppendData(buffer, 0, read);
                    await target.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
                    written += read;
                    Volatile.Write(ref item.Progress, written * invTotal);
                }
            }

            if (ReplayUploader.ReadMagic(part) != ReplayLogFormatMagic.CompressedBinary)
            {
                item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, "The downloaded file is not a BossMod replay.");
                return;
            }
            if (written != item.Size || !string.Equals(Convert.ToHexStringLower(hasher.GetHashAndReset()), item.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, "The download was corrupted. Try again.");
                return;
            }
            cancel.ThrowIfCancellationRequested();
            if (repair && File.Exists(final))
            {
                File.Replace(part, final, final + $".{Guid.NewGuid():N}.bak");
            }
            else if (File.Exists(final))
            {
                await CheckExisting(item, cancel).ConfigureAwait(false);
                return;
            }
            else
            {
                File.Move(part, final);
            }
            item.Set(DownloadState.Done, $"Saved to {final}", final);
        }
        catch (OperationCanceledException)
        {
            item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, transfer.IsCancellationRequested ? "Download cancelled." : "Download timed out. Try again.");
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayLibrary] Download of {item.File} failed: {ex.Message}");
            item.Set(repair ? DownloadState.Invalid : DownloadState.Failed, ex is HttpRequestException
                ? "Could not reach the replay server. Try again."
                : "Could not save the file. Check the replay folder.");
        }
        finally
        {
            _downloads.TryRemove(final, out _);
            transfer.Dispose();
            try
            {
                if (File.Exists(part))
                {
                    File.Delete(part);
                }
            }
            catch (Exception ex)
            {
                Service.Log($"[ReplayLibrary] Failed to delete {part}: {ex.Message}");
            }
        }
    }

    private static string Capitalize(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;
}

internal static unsafe partial class ProtectedText
{
    private const string ProtectedPrefix = "dpapi:";
    private const string PlainPrefix = "plain:";
    private const uint UiForbidden = 0x1;
    private static readonly byte[] _entropy = "BossModReborn.ReplayLibrary"u8.ToArray();

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public uint Size;
        public byte* Data;
    }

    [LibraryImport("crypt32.dll", SetLastError = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptProtectData(DataBlob* dataIn, char* description, DataBlob* entropy, void* reserved, void* prompt, uint flags, DataBlob* dataOut);

    [LibraryImport("crypt32.dll", SetLastError = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptUnprotectData(DataBlob* dataIn, char** description, DataBlob* entropy, void* reserved, void* prompt, uint flags, DataBlob* dataOut);

    [LibraryImport("kernel32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint LocalFree(nint memory);

    public static string Protect(string text)
    {
        var plain = Encoding.UTF8.GetBytes(text);
        try
        {
            return Transform(plain, true) is { } result ? ProtectedPrefix + Convert.ToBase64String(result) : PlainPrefix + text;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return PlainPrefix + text;
        }
    }

    public static string? Unprotect(string stored)
    {
        if (stored.StartsWith(PlainPrefix, StringComparison.Ordinal))
        {
            return stored[PlainPrefix.Length..];
        }
        if (!stored.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
        {
            return null;
        }
        try
        {
            var result = Transform(Convert.FromBase64String(stored[ProtectedPrefix.Length..]), false);
            return result != null ? Encoding.UTF8.GetString(result) : null;
        }
        catch (Exception ex) when (ex is FormatException or DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    private static byte[]? Transform(byte[] input, bool protect)
    {
        fixed (byte* inputPtr = input)
        fixed (byte* entropyPtr = _entropy)
        {
            var inBlob = new DataBlob { Size = (uint)input.Length, Data = inputPtr };
            var entropyBlob = new DataBlob { Size = (uint)_entropy.Length, Data = entropyPtr };
            DataBlob outBlob = default;
            var ok = protect
                ? CryptProtectData(&inBlob, null, &entropyBlob, null, null, UiForbidden, &outBlob)
                : CryptUnprotectData(&inBlob, null, &entropyBlob, null, null, UiForbidden, &outBlob);
            if (!ok)
            {
                Service.Log($"[ReplayLibrary] Windows data protection failed with error {Marshal.GetLastPInvokeError()}");
                return null;
            }
            try
            {
                return new ReadOnlySpan<byte>(outBlob.Data, (int)outBlob.Size).ToArray();
            }
            finally
            {
                LocalFree((nint)outBlob.Data);
            }
        }
    }
}

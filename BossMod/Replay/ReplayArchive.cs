using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;

namespace BossMod;

internal sealed record ReplayIndex(long Bytes, long Modified, ReplaySummary? Summary, bool Uploaded, bool Damaged)
{
    private static string Cache(string path) => Path.Combine(Path.GetDirectoryName(path)!, ".bmr", Path.GetFileName(path) + ".json");

    public static ReplayIndex? Load(FileInfo file)
    {
        try
        {
            var cache = new FileInfo(Cache(file.FullName));
            if (cache is { Exists: true, Length: <= 32768 } && JsonSerializer.Deserialize<ReplayIndex>(File.ReadAllText(cache.FullName)) is { } entry
                && entry.Bytes == file.Length && entry.Modified == file.LastWriteTimeUtc.Ticks)
            {
                if (entry.Summary != null)
                    ReplaySummary.Read(JsonSerializer.Serialize(entry.Summary));
                return entry;
            }
        }
        catch (Exception ex)
        {
            Service.Log($"Failed to read replay index: {ex.Message}");
        }
        return null;
    }

    public static ReplayIndex Save(FileInfo file, ReplaySummary? summary, bool uploaded = false, bool damaged = false)
    {
        var entry = new ReplayIndex(file.Length, file.LastWriteTimeUtc.Ticks, summary, uploaded, damaged);
        try
        {
            var path = Cache(file.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + Guid.NewGuid().ToString("N");
            File.WriteAllText(temp, JsonSerializer.Serialize(entry));
            File.Move(temp, path, true);
        }
        catch (Exception ex)
        {
            Service.Log($"Failed to save replay index: {ex.Message}");
        }
        return entry;
    }

    public static void Forget(string path)
    {
        var cache = Cache(path);
        if (File.Exists(cache))
            File.Delete(cache);
    }

    public static bool Excluded(ReadOnlySpan<char> name)
    {
        if (name.Length > 32 && name[32] == '_' && Guid.TryParseExact(name[..32], "N", out _))
            name = name[33..];
        return name.StartsWith("Library_", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("BinaryCompressed_", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("BinaryUncompressed_", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("TextCondensed_", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("TextVerbose_", StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed class ReplayArchive : IDisposable
{
    private sealed record Work(string Path, ReplaySummary Summary, int Root, int Clears, int Errors);
    private readonly Channel<Work> _queue = Channel.CreateBounded<Work>(16);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _worker;
    private static readonly ConcurrentDictionary<string, byte> Pending = new(StringComparer.OrdinalIgnoreCase);
    public static bool Busy(string path) => Pending.ContainsKey(path);

    public ReplayArchive() => _worker = Task.Run(Process);

    public void Enqueue(string path, ReplaySummary summary, ReplayManagementConfig config)
    {
        Pending[path] = 1;
        if (!_queue.Writer.TryWrite(new(path, summary, config.MaxReplays, config.MaxClears, config.MaxErrors)))
        {
            Pending.TryRemove(path, out _);
            Service.Log("Replay queue full, kept the original recording.");
        }
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        if (!_worker.Wait(TimeSpan.FromSeconds(5)))
            _stop.Cancel();
        _ = _worker.ContinueWith(_ => _stop.Dispose(), TaskScheduler.Default);
    }

    private async Task Process()
    {
        await foreach (var item in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            var path = item.Path;
            var root = Path.GetDirectoryName(path)!;
            try
            {
                if (item.Summary.HasErrors)
                {
                    var errors = Directory.CreateDirectory(Path.Combine(root, "Errors"));
                    var target = Path.Combine(errors.FullName, Path.GetFileName(path));
                    if (File.Exists(target))
                        target = Path.Combine(errors.FullName, $"{Guid.NewGuid():N}_{Path.GetFileName(path)}");
                    Pending[target] = 1;
                    try { File.Move(path, target); path = target; }
                    catch { Pending.TryRemove(target, out _); throw; }
                }
                ReplayIndex.Save(new(path), item.Summary);
                try
                {
                    Extract(path, item.Summary, root, _stop.Token);
                }
                catch (Exception ex)
                {
                    Service.Log($"Could not extract a clear from {path}: {ex.Message}");
                }
                Trim(new(root), item.Root);
                Trim(new(Path.Combine(root, "Errors")), item.Errors);
                Trim(new(Path.Combine(root, "Clears")), item.Clears);
            }
            catch (Exception ex)
            {
                Service.Log($"Replay processing stopped. Original retained at {path}: {ex.Message}");
            }
            finally
            {
                Pending.TryRemove(item.Path, out _);
                Pending.TryRemove(path, out _);
            }
        }
    }

    private static void Trim(DirectoryInfo dir, int limit)
    {
        if (limit <= 0 || !dir.Exists)
            return;
        var files = new List<FileInfo>();
        foreach (var file in dir.EnumerateFiles("*.log"))
        {
            if (!ReplayIndex.Excluded(file.Name))
                files.Add(file);
        }
        if (files.Count <= limit)
            return;
        files.Sort(static (a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
        var kept = 0;
        foreach (var file in files)
        {
            var summary = ReplayIndex.Load(file)?.Summary;
            if (summary is { Converted: true } || summary == null && (Busy(file.FullName) || ReplayParserLog.ReadInfo(file.FullName, 1) == null))
                continue;
            if (++kept <= limit || Busy(file.FullName))
                continue;
            file.Delete();
            ReplayIndex.Forget(file.FullName);
        }
    }

    internal static void Extract(string path, ReplaySummary original, string root, CancellationToken cancel)
    {
        if (original.Mixed || original.Clip || original.PullStart <= original.Start || original.Clear <= original.PullStart || !ReplayDuty.Get(original.Duty).CanClear)
            return;
        var from = Math.Max(original.Start, original.PullStart - 5 * TimeSpan.TicksPerSecond);
        var until = Math.Min(original.End, original.Clear + 5 * TimeSpan.TicksPerSecond);
        var dir = Directory.CreateDirectory(Path.Combine(root, "Clears"));
        var staging = Directory.CreateDirectory(Path.Combine(dir.FullName, ".pending"));
        ReplayRecorder? recorder = null;
        ReplaySummary? clip = null;
        string? temp = null;
        long start = 0, end = 0;
        try
        {
            try
            {
                ReplayParserLog.StreamRecording(path, (ws, op) =>
                {
                    if (op is WorldState.OpFrameStart frame)
                    {
                        var time = frame.Frame.Timestamp.Ticks;
                        if (time > until)
                            return false;
                        if (time >= from && recorder == null && ws.CurrentCFCID == original.Duty)
                        {
                            if (time >= original.PullStart)
                                throw new InvalidDataException("Missing pre-pull state.");
                            ws.Execute(op);
                            start = end = time;
                            recorder = new(ws, ReplayLogFormat.BinaryCompressed, true, staging, original.Session.ToString("N"), false);
                            temp = recorder.LogPath;
                            foreach (var actor in ws.Actors)
                                if (actor.AggroPlayer)
                                    ws.Execute(new ActorState.OpAggroPlayer(actor.InstanceID, true));
                            return true;
                        }
                        end = time;
                    }
                    if (recorder != null && op is WorldState.OpDirectorUpdate { UpdateID: 0x40000005 })
                        throw new InvalidDataException("Previous wipe overlaps clear.");
                    ws.Execute(op);
                    return true;
                }, cancel);
                if (recorder == null || end < original.Clear - TimeSpan.TicksPerSecond)
                    throw new InvalidDataException("Recording ended before clear.");
                var faults = Array.FindAll(original.Faults, f => f.At >= start && f.At <= end);
                var crashes = Array.FindAll(faults, f => f.Crash).Length;
                clip = original with { Clip = true, Start = start, End = Math.Max(original.Clear, end), Pulls = 1, Wipes = 0,
                    Errors = faults.Length - crashes, Crashes = crashes, Faults = faults };
                recorder.WriteSummary(clip);
            }
            finally
            {
                recorder?.Dispose();
            }

            float progress = 0;
            var check = ReplayParserLog.Parse(temp!, ref progress, cancel, out var error);
            cancel.ThrowIfCancellationRequested();
            if (error != null || check.Summary?.Session != original.Session || check.Ops.Count == 0 ||
                ReplayParserLog.ReadInfo(temp!, 20000)?.CFCID != original.Duty || check.Actions.Count == 0)
                throw new InvalidDataException(error ?? "Clear verification failed.");
            var target = Path.Combine(dir.FullName, "Clear_" + Path.GetFileName(path));
            if (File.Exists(target))
                target = Path.Combine(dir.FullName, $"Clear_{original.Session:N}_{Path.GetFileName(path)}");
            Pending[target] = 1;
            try
            {
                File.Move(temp!, target);
                temp = null;
                ReplayIndex.Save(new(target), clip);
            }
            finally
            {
                Pending.TryRemove(target, out _);
            }
        }
        finally
        {
            if (temp != null)
                File.Delete(temp);
        }
    }
}

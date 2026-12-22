using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Threading;

namespace BossMod.Pathfinding;

[ConfigKey("developer")]
[ConfigDisplay(Name = "Developer settings", Order = 9)]
public sealed class DeveloperConfig : ConfigNode
{
    [PropertyDisplay("Obstacle maps: load from source")]
    public bool MapLoadFromSource;

    [PropertyDisplay("Obstacle maps: source path", tooltip: "Should be <repo root>/BossModReborn/Pathfinding/ObstacleMaps/maplist.json", depends: nameof(MapLoadFromSource))]
    public string MapSourcePath = "";

    [SectionStart("Replay packets", icon: Dalamud.Interface.FontAwesomeIcon.NetworkWired)]
    [PropertyDisplay("Record and store server packets in the replay")]
    public bool RecordServerPackets = false;

    [PropertyDisplay("Filter noisy server packets (movement, HP/MP, inventory) when recording", depends: nameof(RecordServerPackets))]
    public bool FilterNoisyServerPackets = false;

    [PropertyDisplay("Dump server packets into dalamud.log")]
    public bool DumpServerPackets = false;

    [PropertyDisplay("Ignore packets for other players when dumping to dalamud.log", depends: nameof(DumpServerPackets))]
    public bool DumpServerPacketsPlayerOnly = false;

    [PropertyDisplay("Dump client packets into dalamud.log")]
    public bool DumpClientPackets = false;

    [SectionStart("Replay library", icon: Dalamud.Interface.FontAwesomeIcon.Database)]
    [PropertyDisplay("Save downloaded replays in a 'library' subfolder", tooltip: "Keeps downloaded replays apart from your own recordings, so they don't count toward the replay limit and don't show up in the upload list.")]
    public bool LibrarySubfolder = true;

    public string ReplayLibraryKey = "";
    public string ReplayLibraryLabel = "";
}

public sealed class ObstacleMapManager : IDisposable
{
    public readonly record struct BitmapQuality(
        float BlockedFraction, // amount of cells blocked (higher = less navigable)
        float LargestPassableComponentFraction, // amount of valid cells clustered in one area (higher = more navigable)
        float TinyPassableComponentFraction, // amount of valid cells in tiny clusters (higher = more fragmented)
        float SpeckleFraction, // amount of isolated cells with no neighbors of the same type (higher = noiser)
        int PassableComponents // count of passable regions (higher = more fragmented)
    );

    private static readonly Lock _sharedLock = new();
    private static readonly ObstacleMapDatabase _sharedDatabase = new();
    private static string _sharedDatabaseKey = "";
    private static readonly Dictionary<string, WeakReference<Bitmap>> _bitmapCache = [];

    public readonly WorldState World;
    public ObstacleMapDatabase Database => _sharedDatabase;
    public string RootPath { get; private set; } = ""; // empty or ends with slash
    private readonly DeveloperConfig _config = Service.Config.Get<DeveloperConfig>();
    private readonly EventSubscriptions _subscriptions;
    private readonly List<(ObstacleMapDatabase.Entry entry, Bitmap data)> _entries = [];
    private sealed class TempMapHolder(ObstacleMapDatabase.Entry entry, Bitmap data)
    {
        public readonly ObstacleMapDatabase.Entry Entry = entry;
        public readonly Bitmap Data = data;
    }

    private readonly Lock _tempMapLock = new();
    private TempMapHolder? _tempMap;
    private Task? _generationTask;

    public bool LoadFromSource => _config.MapLoadFromSource;

    public ObstacleMapManager(WorldState ws)
    {
        World = ws;
        _subscriptions = new(
            _config.Modified.Subscribe(() => ReloadDatabase(false)),
            ws.CurrentZoneChanged.Subscribe(op => LoadMaps(op.Zone, op.CFCID))
        );
        ReloadDatabase(false);
    }

    public void Dispose()
    {
        ClearTempMap();
        _subscriptions.Dispose();
    }

    public (ObstacleMapDatabase.Entry? entry, Bitmap? data) Find(Vector3 pos)
    {
        var temp = Volatile.Read(ref _tempMap);
        if (temp != null && temp.Entry.Contains(pos))
        {
            return (temp.Entry, temp.Data);
        }
        foreach (var e in _entries)
        {
            if (e.entry.Contains(pos))
            {
                return e;
            }
        }

        return default;
    }
    public bool CanEditDatabase() => _config.MapLoadFromSource;
    public uint ZoneKey(ushort zoneId, ushort cfcId) => ((uint)zoneId << 16) | cfcId;
    public uint CurrentKey() => ZoneKey(World.CurrentZone, World.CurrentCFCID);
    public TaskStatus GenerationStatus => _generationTask?.Status ?? TaskStatus.RanToCompletion;
    public bool HasTempMap() => Volatile.Read(ref _tempMap) != null;

    public (string Filename, int Width, int Height)? TempMapMeta
    {
        get
        {
            var t = Volatile.Read(ref _tempMap);
            return t != null ? (t.Entry.Filename, t.Data.Width, t.Data.Height) : null;
        }
    }

    public bool TryCloneTempMap([NotNullWhen(true)] out ObstacleMapDatabase.Entry? entry, [NotNullWhen(true)] out Bitmap? bitmap)
    {
        lock (_tempMapLock)
        {
            if (_tempMap is not { } t)
            {
                entry = null;
                bitmap = null;
                return false;
            }

            entry = new ObstacleMapDatabase.Entry(t.Entry.MinBounds, t.Entry.MaxBounds, t.Entry.Origin, t.Entry.ViewWidth, t.Entry.ViewHeight, t.Entry.Filename);
            bitmap = t.Data.Clone();
            return true;
        }
    }

    public static BitmapQuality EvaluateBitmapQuality(Bitmap bitmap)
    {
        var totalCells = bitmap.Width * bitmap.Height;
        if (totalCells <= 0)
        {
            return new(1, 0, 1, 0, 0);
        }

        var blockedCells = 0;
        for (var y = 0; y < bitmap.Height; ++y)
        {
            for (var x = 0; x < bitmap.Width; ++x)
            {
                if (bitmap[x, y])
                {
                    ++blockedCells;
                }
            }
        }

        var passableCells = totalCells - blockedCells;
        var blockedFraction = (float)blockedCells / totalCells;
        if (passableCells <= 0)
        {
            return new(blockedFraction, 0, 1, 0, 0);
        }

        var visited = new bool[totalCells];
        var queue = new Queue<int>();
        var passableClusters = 0;
        var largestCluster = 0;
        var tinyPassableClusters = 0;
        var tinyThreshold = Math.Max(8, totalCells / 500); // ~0.2% map area

        int toIndex(int x, int y) => y * bitmap.Width + x;

        for (var y = 0; y < bitmap.Height; ++y)
        {
            for (var x = 0; x < bitmap.Width; ++x)
            {
                if (bitmap[x, y])
                {
                    continue; // blocked
                }

                var start = toIndex(x, y);
                if (visited[start])
                {
                    continue;
                }

                ++passableClusters;
                visited[start] = true;
                queue.Enqueue(start);
                var clusterSize = 0;

                while (queue.Count > 0)
                {
                    var idx = queue.Dequeue();
                    var cy = idx / bitmap.Width;
                    var cx = idx - cy * bitmap.Width;
                    ++clusterSize;

                    if (cx > 0)
                    {
                        var n = idx - 1;
                        if (!visited[n] && !bitmap[cx - 1, cy])
                        {
                            visited[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                    if (cx + 1 < bitmap.Width)
                    {
                        var n = idx + 1;
                        if (!visited[n] && !bitmap[cx + 1, cy])
                        {
                            visited[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                    if (cy > 0)
                    {
                        var n = idx - bitmap.Width;
                        if (!visited[n] && !bitmap[cx, cy - 1])
                        {
                            visited[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                    if (cy + 1 < bitmap.Height)
                    {
                        var n = idx + bitmap.Width;
                        if (!visited[n] && !bitmap[cx, cy + 1])
                        {
                            visited[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                }

                largestCluster = Math.Max(largestCluster, clusterSize);
                if (clusterSize <= tinyThreshold)
                {
                    tinyPassableClusters += clusterSize;
                }
            }
        }

        var isolatedCells = 0;
        for (var y = 0; y < bitmap.Height; ++y)
        {
            for (var x = 0; x < bitmap.Width; ++x)
            {
                var v = bitmap[x, y];
                var hasNeighbor = false;
                var hasSameNeighbor = false;

                if (x > 0)
                {
                    hasNeighbor = true;
                    hasSameNeighbor |= bitmap[x - 1, y] == v;
                }
                if (x + 1 < bitmap.Width)
                {
                    hasNeighbor = true;
                    hasSameNeighbor |= bitmap[x + 1, y] == v;
                }
                if (y > 0)
                {
                    hasNeighbor = true;
                    hasSameNeighbor |= bitmap[x, y - 1] == v;
                }
                if (y + 1 < bitmap.Height)
                {
                    hasNeighbor = true;
                    hasSameNeighbor |= bitmap[x, y + 1] == v;
                }

                if (hasNeighbor && !hasSameNeighbor)
                {
                    ++isolatedCells;
                }
            }
        }

        var largestPassableComponentFraction = (float)largestCluster / passableCells;
        var tinyPassableComponentFraction = (float)tinyPassableClusters / passableCells;
        var speckleFraction = (float)isolatedCells / totalCells;

        return new(blockedFraction, largestPassableComponentFraction, tinyPassableComponentFraction, speckleFraction, passableClusters);
    }

    public BitmapQuality? EvaluateTempMapQuality()
    {
        var t = Volatile.Read(ref _tempMap);
        return t != null ? EvaluateBitmapQuality(t.Data) : null;
    }

    public void ReloadDatabase() => ReloadDatabase(true);

    private void ReloadDatabase(bool force)
    {
        RootPath = _config.MapLoadFromSource ? _config.MapSourcePath[..(_config.MapSourcePath.LastIndexOfAny(['\\', '/']) + 1)] : "";
        var key = DatabaseKey();
        lock (_sharedLock)
        {
            if (force || key != _sharedDatabaseKey)
            {
                Service.Log($"Loading obstacle database from {(_config.MapLoadFromSource ? _config.MapSourcePath : "<embedded>")}");
                try
                {
                    using var dbStream = _config.MapLoadFromSource ? File.OpenRead(_config.MapSourcePath) : GetEmbeddedResource("maplist.json");
                    _sharedDatabase.Load(dbStream);
                    _sharedDatabaseKey = key;
                }
                catch (Exception ex)
                {
                    Service.Log($"Failed to load obstacle database: {ex}");
                    _sharedDatabase.Entries.Clear();
                    _sharedDatabaseKey = "";
                }
            }
        }

        LoadMaps(World.CurrentZone, World.CurrentCFCID);
    }

    public void SaveDatabase()
    {
        if (!_config.MapLoadFromSource)
        {
            return;
        }

        lock (_sharedLock)
        {
            Database.Save(_config.MapSourcePath);
            _sharedDatabaseKey = DatabaseKey();
        }
        LoadMaps(World.CurrentZone, World.CurrentCFCID);
    }

    private string DatabaseKey()
    {
        if (!_config.MapLoadFromSource)
        {
            return "<embedded>";
        }
        var path = _config.MapSourcePath;
        return File.Exists(path) ? $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}" : path;
    }

    private Bitmap LoadBitmap(string filename)
    {
        string key;
        if (_config.MapLoadFromSource)
        {
            var path = RootPath + filename;
            key = $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}";
        }
        else
        {
            key = "<embedded>" + filename;
        }

        lock (_sharedLock)
        {
            if (_bitmapCache.TryGetValue(key, out var weak) && weak.TryGetTarget(out var cached))
            {
                return cached;
            }
        }

        using var stream = _config.MapLoadFromSource ? File.OpenRead(RootPath + filename) : GetEmbeddedResource(filename);
        var bitmap = new Bitmap(stream);
        lock (_sharedLock)
        {
            List<string>? dead = null;
            foreach (var (k, w) in _bitmapCache)
            {
                if (!w.TryGetTarget(out _))
                {
                    (dead ??= []).Add(k);
                }
            }
            if (dead != null)
            {
                foreach (var k in dead)
                {
                    _bitmapCache.Remove(k);
                }
            }
            _bitmapCache[key] = new(bitmap);
        }
        return bitmap;
    }

    private void LoadMaps(ushort zoneId, ushort cfcId)
    {
        ClearTempMap();
        _entries.Clear();
        if (Database.Entries.TryGetValue(ZoneKey(zoneId, cfcId), out var entries))
        {
            foreach (var e in entries)
            {
                try
                {
                    _entries.Add((e, LoadBitmap(e.Filename)));
                }
                catch (Exception ex)
                {
                    Service.Log($"Failed to load map {e.Filename} from {(_config.MapLoadFromSource ? RootPath : "<embedded>")} for {zoneId}.{cfcId}: {ex}");
                }
            }
        }
    }

    public bool GenerateMap(Vector3 centerWorld, float radius, bool writeToFile, bool insertAtFront)
    {
        if (_generationTask is { IsCompleted: false })
        {
            return false;
        }

        if (writeToFile && !CanEditDatabase())
        {
            return false;
        }

        var zone = World.CurrentZone;
        var key = CurrentKey();
        var filename = writeToFile ? GeneratePersistentMapName() : Path.GetRandomFileName() + ".bmp";
        var rootPath = RootPath;
        _generationTask = Task.Run(async () =>
        {
            try
            {
                var minBounds = new Vector3(centerWorld.X - radius, -1024, centerWorld.Z - radius);
                var maxBounds = new Vector3(centerWorld.X + radius, 1024, centerWorld.Z + radius);
                var result = Mesh.NavBitmapBaker.Bake(zone, [centerWorld], minBounds, maxBounds);
                Service.Log($"Obstacle map baked for zone {zone}: {result.Bitmap.Width}x{result.Bitmap.Height}, {result.Triangles} triangles, {result.ReachedSpans} reachable spans, {result.SceneMs + result.RasterMs + result.FloodMs:f0}ms");
                var min = new Vector3(result.Min.X, -1024, result.Min.Z);
                var max = new Vector3(result.Max.X, 1024, result.Max.Z);
                var entry = new ObstacleMapDatabase.Entry(min, max, new(result.Min.XZ()), 60, 60, filename);
                if (writeToFile)
                {
                    result.Bitmap.Save(rootPath + filename);
                    await Service.Framework.RunOnFrameworkThread(() =>
                    {
                        var entryList = Database.Entries.GetOrAdd(key);
                        if (insertAtFront)
                        {
                            entryList.Insert(0, entry);
                        }
                        else
                        {
                            entryList.Add(entry);
                        }

                        SaveDatabase();
                    });
                }
                else
                {
                    lock (_tempMapLock)
                    {
                        Volatile.Write(ref _tempMap, new TempMapHolder(entry, result.Bitmap));
                    }
                }
            }
            catch (Exception ex)
            {
                Service.Log($"Obstacle map generation failed: {ex}");
                throw;
            }
        });
        return true;
    }

    public bool ClearTempMap()
    {
        lock (_tempMapLock)
        {
            var has = _tempMap != null;
            Volatile.Write(ref _tempMap, null);
            return has;
        }
    }

    private string GeneratePersistentMapName()
    {
        for (var i = 1; ; ++i)
        {
            var name = $"{World.CurrentZone}.{World.CurrentCFCID}.auto.{i}.bmp";
            if (!new FileInfo(RootPath + name).Exists)
            {
                return name;
            }
        }
    }

    private Stream GetEmbeddedResource(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream($"BossModReborn.Pathfinding.ObstacleMaps.{name}") ?? throw new InvalidDataException($"Missing embedded resource {name}");
}

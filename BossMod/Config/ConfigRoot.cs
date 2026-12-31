using System.Buffers;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace BossMod;

internal readonly record struct ConfigSetting(ConfigNodeState State, int Index)
{
    public ConfigFieldMetadata Field => State.Fields[Index];
    public string Path => State.Paths[Index];
    public string Name => State.Fields[Index].Name;
}

public sealed class ConfigRoot
{
    public const int Format = 1;
    public const string CommandOwner = "command";
    public const string LegacyOwner = "BossModReborn.Configuration.SetTransient";
    private const long SaveDelayMs = 250;
    private const long SaveMaxDelayMs = 2000;

    public Event Modified = new();
    public Event<string> Changed = new();
    public readonly Dictionary<Type, ConfigNode> _nodes = [];

    private readonly Lock _lock = new();
    private readonly Dictionary<ConfigNode, ConfigNodeState> _byNode = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, ConfigNodeState> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ConfigNodeState> _byFormerKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ConfigNodeState> _byTypeName = new(StringComparer.Ordinal);
    private readonly List<ConfigNodeState> _states = [];
    private readonly SortedDictionary<string, string> _unknownNodes = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, string> _unknownRoot = new(StringComparer.Ordinal);
    private string _profiles = "{}";

    private sealed class Override(object? userValue)
    {
        public readonly object? UserValue = userValue;
        public readonly List<(string Owner, object? Value, string? Json)> Stack = [];
    }

    private readonly Dictionary<ConfigSetting, Override> _overrides = [];
    private readonly List<ConfigSetting> _held = [];
    private volatile int _overrideCount;
    private volatile bool _dirty;
    private volatile bool _hasHeld;
    private long _firstDirty;
    private long _lastChange;
    private bool _readOnly;
    private string? _path;
    private ConfigFileWriter? _writer;
    private volatile List<string>? _problems;

    internal IReadOnlyList<ConfigNodeState> States => _states;

    private static long Now => Environment.TickCount64;

    public static void LogError(string message)
    {
        Service.Log($"[Config] {message}");
        Service.Logger?.Error($"[Config] {message}");
    }

    public void Initialize()
    {
        var defaults = new Dictionary<Type, ConfigNode>();
        GeneratedRegistries.RegisterConfigNodes((type, node) => defaults[type] = node);
        GeneratedRegistries.RegisterConfigNodes((type, node) => RegisterNode(type, node, defaults[type]));
        _states.Sort(static (a, b) => string.CompareOrdinal(a.Key, b.Key));
        foreach (var former in _byFormerKey.Keys)
        {
            if (_byKey.ContainsKey(former))
            {
                throw new InvalidOperationException($"Config node '{_byFormerKey[former].Key}' lists '{former}' as a former key, but it is still in use");
            }
        }
    }

    private void RegisterNode(Type type, ConfigNode node, ConfigNode defaults)
    {
        var state = new ConfigNodeState(node, defaults);
        ValidateKey(state);
        if (!_byKey.TryAdd(state.Key, state))
        {
            throw new InvalidOperationException($"Config nodes {type.FullName} and {_byKey[state.Key].Node.GetType().FullName} share the key '{state.Key}'");
        }
        if (state.Version - 1 != ConfigMigrations.Count(state.Key))
        {
            throw new InvalidOperationException($"Config node '{state.Key}' is version {state.Version} but has {ConfigMigrations.Count(state.Key)} migration steps");
        }

        foreach (var former in state.Meta.Former)
        {
            _byFormerKey.Add(former, state);
        }

        _states.Add(state);
        _byNode[node] = state;
        _nodes[type] = node;
        if (type.FullName is { } fullName)
        {
            _byTypeName[fullName] = state;
        }

        node.Modified.Subscribe(() => MarkDirty(state));
        node.Modified.Subscribe(Modified.Fire);
    }

    private static void ValidateKey(ConfigNodeState state)
    {
        var key = state.Key;
        var valid = key.Length > 0 && key[0] != '.' && key[^1] != '.';
        for (var i = 0; i < key.Length && valid; ++i)
        {
            var c = key[i];
            valid = c is >= 'a' and <= 'z' or >= '0' and <= '9' || c == '.' && key[i - 1] != '.';
        }
        if (!valid)
        {
            throw new InvalidOperationException($"Config key '{key}' must be lowercase letters and digits separated by dots");
        }
        foreach (var retired in state.Meta.Retired)
        {
            if (state.ByName.ContainsKey(retired) || state.ByFormerKey.ContainsKey(retired))
            {
                throw new InvalidOperationException($"Config node '{key}' reuses the retired key '{retired}'");
            }
        }
    }

    public T Get<T>() where T : ConfigNode => (T)_nodes[typeof(T)];
    public T Get<T>(Type derived) where T : ConfigNode => (T)_nodes[derived];
    public ConfigListener<T> GetAndSubscribe<T>(Action<T> modified) where T : ConfigNode => new(Get<T>(), modified);

    public void MarkChanged(ConfigNode node)
    {
        if (_byNode.TryGetValue(node, out var state))
        {
            MarkDirty(state);
        }
    }

    private void MarkDirty(ConfigNodeState state)
    {
        lock (_lock)
        {
            state.Dirty = true;
            var now = Now;
            if (!_dirty)
            {
                _firstDirty = now;
                _dirty = true;
            }
            _lastChange = now;
        }
    }

    public void LoadFromFile(FileInfo file)
    {
        _path = file.FullName;
        _writer = new(_path);
        var problems = new List<string>();
        if (ConfigFiles.RecoverFromDowngrade(_path, IsStandardText) is { } downgraded)
        {
            problems.Add($"An older version of BossMod Reborn replaced the settings file. The settings this version saved last were restored, and the older file was kept as {Path.GetFileName(downgraded)}.");
        }
        var loaded = TryLoad(_path, file, problems, true);
        if (!loaded)
        {
            var backup = ConfigFiles.BackupPath(_path);
            if (File.Exists(backup) && TryLoad(backup, file, problems, false))
            {
                problems.Add($"Loaded the backup {Path.GetFileName(backup)} instead.");
                MarkAllDirty();
            }
            else if (problems.Count > 0)
            {
                problems.Add("All settings were reset to their defaults.");
            }
        }

        if (problems.Count > 0)
        {
            _problems = problems;
        }
    }

    private static bool IsStandardText(string text)
    {
        using var document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("Format", out _);
    }

    private bool TryLoad(string path, FileInfo configFile, List<string> problems, bool quarantine)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        JsonDocument document;
        try
        {
            document = Serialization.ReadJson(path);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                document.Dispose();
                throw new JsonException("the file is not a JSON object");
            }
        }
        catch (Exception e)
        {
            LogError($"Could not read {path}: {e.Message}");
            var kept = quarantine ? ConfigFiles.Quarantine(path) : null;
            problems.Add(kept != null ? $"{Path.GetFileName(path)} could not be read; it was kept as {Path.GetFileName(kept)}." : $"{Path.GetFileName(path)} could not be read.");
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.TryGetProperty("Format", out _))
            {
                LoadStandard(root, path, problems);
            }
            else
            {
                try
                {
                    ImportLegacy(root, path, configFile, problems);
                }
                catch (Exception e)
                {
                    LogError($"Could not import {path}: {e}");
                    foreach (var state in _states)
                    {
                        state.ResetToDefaults();
                        state.Node.ValuesReplaced();
                    }
                    var kept = quarantine ? ConfigFiles.Quarantine(path) : null;
                    problems.Add(kept != null ? $"{Path.GetFileName(path)} could not be imported; it was kept as {Path.GetFileName(kept)}." : $"{Path.GetFileName(path)} could not be imported.");
                    return false;
                }
            }
        }
        return true;
    }

    private void LoadStandard(JsonElement root, string path, List<string> problems)
    {
        if (root.GetProperty("Format") is not { ValueKind: JsonValueKind.Number } jformat || !jformat.TryGetInt32(out var format) || format > Format)
        {
            _readOnly = true;
            problems.Add($"{Path.GetFileName(path)} was written by a newer version of BossMod Reborn. Settings you change won't be saved until you update.");
        }

        List<string>? failed = null;
        foreach (var prop in root.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "Format":
                    break;
                case "Profiles":
                    _profiles = ConfigValues.Compact(prop.Value);
                    break;
                case "Nodes" when prop.Value.ValueKind == JsonValueKind.Object:
                    foreach (var jnode in prop.Value.EnumerateObject())
                    {
                        if (_byFormerKey.TryGetValue(jnode.Name, out var state) && !LoadNode(state, jnode.Value))
                        {
                            (failed ??= []).Add(jnode.Name);
                        }
                    }
                    foreach (var jnode in prop.Value.EnumerateObject())
                    {
                        if (_byFormerKey.ContainsKey(jnode.Name))
                        {
                            continue;
                        }
                        if (!_byKey.TryGetValue(jnode.Name, out var state))
                        {
                            _unknownNodes[jnode.Name] = ConfigValues.Compact(jnode.Value);
                        }
                        else if (!LoadNode(state, jnode.Value))
                        {
                            (failed ??= []).Add(state.Key);
                        }
                    }
                    break;
                default:
                    _unknownRoot[prop.Name] = ConfigValues.Compact(prop.Value);
                    break;
            }
        }

        if (failed != null)
        {
            var kept = ConfigFiles.Quarantine(path, true);
            problems.Add($"These settings groups could not be loaded and were reset to their defaults: {string.Join(", ", failed)}.{(kept != null ? $" The file was kept as {Path.GetFileName(kept)}." : "")}");
        }
    }

    private bool LoadNode(ConfigNodeState state, JsonElement jnode)
    {
        try
        {
            if (jnode.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException("the node is not an object");
            }

            var version = jnode.TryGetProperty("Version", out var jver) && jver.ValueKind == JsonValueKind.Number && jver.TryGetInt32(out var v) ? v : 1;
            JsonDocument? migrated = null;
            if (version > state.Version)
            {
                state.Newer = ConfigValues.Compact(jnode);
                Service.Log($"[Config] '{state.Key}' is version {version}, newer than {state.Version}; it won't be saved this session");
            }
            else if (version < state.Version)
            {
                var node = System.Text.Json.Nodes.JsonNode.Parse(jnode.GetRawText())!;
                for (var ver = Math.Max(1, version); ver < state.Version; ++ver)
                {
                    node = ConfigMigrations.Run(state.Key, ver, node);
                }
                migrated = JsonDocument.Parse(node.ToJsonString());
                jnode = migrated.RootElement;
            }

            using (migrated)
            {
                foreach (var prop in jnode.EnumerateObject())
                {
                    if (prop.Name == "Version")
                    {
                        continue;
                    }
                    if (prop.Name == "Values")
                    {
                        ReadValues(state, prop.Value);
                    }
                    else
                    {
                        state.Extra[prop.Name] = ConfigValues.Compact(prop.Value);
                    }
                }
            }
            state.Node.ValuesReplaced();
            state.SnapshotStored();
            return true;
        }
        catch (Exception e)
        {
            LogError($"Could not load '{state.Key}': {e}");
            state.ResetToDefaults();
            state.Node.ValuesReplaced();
            return false;
        }
    }

    private static void ReadValues(ConfigNodeState state, JsonElement values)
    {
        if (values.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Values is not an object");
        }

        var seen = new bool[state.Fields.Length];
        List<JsonProperty>? rest = null;
        foreach (var prop in values.EnumerateObject())
        {
            if (state.ByName.TryGetValue(prop.Name, out var index))
            {
                ReadValue(state, index, prop.Value);
                seen[index] = true;
            }
            else
            {
                (rest ??= []).Add(prop);
            }
        }

        if (rest == null)
        {
            return;
        }

        foreach (var prop in rest)
        {
            if (state.ByFormerKey.TryGetValue(prop.Name, out var index))
            {
                if (!seen[index])
                {
                    ReadValue(state, index, prop.Value);
                    seen[index] = true;
                }
            }
            else
            {
                state.Unknown[prop.Name] = ConfigValues.Compact(prop.Value);
            }
        }
    }

    private static void ReadValue(ConfigNodeState state, int index, JsonElement element)
    {
        var field = state.Fields[index];
        object? value;
        try
        {
            value = element.Deserialize(field.FieldType, ConfigValues.Options);
        }
        catch (Exception e)
        {
            Service.Log($"[Config] {state.Paths[index]} has a value of the wrong type, using the default: {e.Message}");
            return;
        }

        field.Setter(state.Node, ConfigValues.Validate(state, index, value));
        state.Stored[index] = true;
    }

    private void ImportLegacy(JsonElement root, string path, FileInfo configFile, List<string> problems)
    {
        var payload = ConfigConverter.Schema.ConvertPayload(root, configFile, out var version);
        using var converted = JsonDocument.Parse(payload.ToJsonString());
        var ser = Serialization.BuildSerializationOptions();
        List<string>? partial = null;
        foreach (var jnode in converted.RootElement.EnumerateObject())
        {
            if (!_byTypeName.TryGetValue(jnode.Name, out var state))
            {
                Service.Log($"[Config] Dropped unknown node {jnode.Name} from the old settings file");
                continue;
            }

            try
            {
                state.Node.Deserialize(jnode.Value, ser);
            }
            catch (Exception e)
            {
                LogError($"Some settings in {state.Key} could not be imported: {e.Message}");
                (partial ??= []).Add(state.Key);
            }
        }

        foreach (var state in _states)
        {
            for (var i = 0; i < state.Fields.Length; ++i)
            {
                var field = state.Fields[i];
                field.Setter(state.Node, ConfigValues.Validate(state, i, field.Getter(state.Node)));
            }
            state.Node.ValuesReplaced();
            for (var i = 0; i < state.Fields.Length; ++i)
            {
                var json = state.CurrentJson(i);
                state.Stored[i] = json != state.DefaultJson(i);
                state.Last[i] = state.Stored[i] ? json : null;
            }
        }

        ConfigFiles.KeepPreStandardCopy(path);
        MarkAllDirty();
        Service.Log($"[Config] Imported the old settings file (version {version}); the original was kept as {Path.GetFileName(ConfigFiles.PreStandardPath(path))}");
        if (partial != null)
        {
            problems.Add($"Some settings in these groups could not be imported and use their defaults: {string.Join(", ", partial)}.");
        }
    }

    private void MarkAllDirty()
    {
        lock (_lock)
        {
            foreach (var state in _states)
            {
                state.Dirty = true;
            }
            _firstDirty = _lastChange = Now - SaveMaxDelayMs;
            _dirty = true;
        }
    }

    public void Update(bool uiItemActive)
    {
        if (_problems != null)
        {
            ShowProblems();
        }

        if (!_dirty && !_hasHeld || uiItemActive)
        {
            return;
        }

        if (_hasHeld)
        {
            CommitHeld();
        }

        var now = Now;
        if (_dirty && (now - _lastChange >= SaveDelayMs || now - _firstDirty >= SaveMaxDelayMs))
        {
            Save();
        }
    }

    public void Flush()
    {
        if (_hasHeld)
        {
            CommitHeld();
        }
        if (_dirty)
        {
            Save();
        }
        _writer?.WaitIdle(TimeSpan.FromSeconds(5));
    }

    private void ShowProblems()
    {
        var problems = Interlocked.Exchange(ref _problems, null);
        if (problems == null || Service.Notifications == null)
        {
            return;
        }

        foreach (var problem in problems)
        {
            LogError(problem);
        }
        Service.Notifications.AddNotification(new()
        {
            Title = "BossMod Reborn settings",
            Content = string.Join("\n", problems),
            MinimizedText = "Some settings could not be loaded.",
            Type = Dalamud.Interface.ImGuiNotification.NotificationType.Warning,
            InitialDuration = TimeSpan.FromSeconds(30),
        });
    }

    private void Save()
    {
        List<string>? changed = null;
        byte[] bytes;
        lock (_lock)
        {
            foreach (var state in _states)
            {
                if (state.Dirty)
                {
                    state.Dirty = false;
                    DetectChanges(state, ref changed);
                }
            }
            _dirty = false;
            bytes = _readOnly || _writer == null ? [] : Serialize();
        }

        RaiseChanged(changed);
        if (bytes.Length > 0)
        {
            _writer!.Enqueue(bytes);
        }
    }

    private void DetectChanges(ConfigNodeState state, ref List<string>? changed)
    {
        for (var i = 0; i < state.Fields.Length; ++i)
        {
            var json = state.CurrentJson(i);
            var key = new ConfigSetting(state, i);
            if (_overrideCount > 0 && _overrides.TryGetValue(key, out var entry))
            {
                if (json == entry.Stack[^1].Json)
                {
                    continue;
                }
                RemoveOverride(key);
            }
            else if (json == state.LastJson(i))
            {
                continue;
            }

            state.Stored[i] = true;
            state.Last[i] = json;
            (changed ??= []).Add(state.Paths[i]);
        }
    }

    private byte[] Serialize()
    {
        var buffer = new ArrayBufferWriter<byte>(64 * 1024);
        using (var writer = new Utf8JsonWriter(buffer, new() { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("Format", Format);
            writer.WritePropertyName("Nodes");
            writer.WriteStartObject();
            using var unknown = _unknownNodes.GetEnumerator();
            var hasUnknown = unknown.MoveNext();
            foreach (var state in _states)
            {
                while (hasUnknown && string.CompareOrdinal(unknown.Current.Key, state.Key) < 0)
                {
                    writer.WritePropertyName(unknown.Current.Key);
                    writer.WriteRawValue(unknown.Current.Value, true);
                    hasUnknown = unknown.MoveNext();
                }
                WriteNode(writer, state);
            }
            while (hasUnknown)
            {
                writer.WritePropertyName(unknown.Current.Key);
                writer.WriteRawValue(unknown.Current.Value, true);
                hasUnknown = unknown.MoveNext();
            }
            writer.WriteEndObject();
            writer.WritePropertyName("Profiles");
            writer.WriteRawValue(_profiles, true);
            foreach (var (key, raw) in _unknownRoot)
            {
                writer.WritePropertyName(key);
                writer.WriteRawValue(raw, true);
            }
            writer.WriteEndObject();
        }
        return buffer.WrittenSpan.ToArray();
    }

    private static void WriteNode(Utf8JsonWriter writer, ConfigNodeState state)
    {
        if (state.Newer != null)
        {
            writer.WritePropertyName(state.Key);
            writer.WriteRawValue(state.Newer, true);
            return;
        }

        var any = state.Unknown.Count > 0 || state.Extra.Count > 0;
        for (var i = 0; i < state.Stored.Length && !any; ++i)
        {
            any = state.Stored[i];
        }
        if (!any)
        {
            return;
        }

        writer.WritePropertyName(state.Key);
        writer.WriteStartObject();
        writer.WriteNumber("Version", state.Version);
        writer.WritePropertyName("Values");
        writer.WriteStartObject();
        using var unknown = state.Unknown.GetEnumerator();
        var hasUnknown = unknown.MoveNext();
        foreach (var i in state.SortedOrder)
        {
            if (!state.Stored[i])
            {
                continue;
            }
            var name = state.Fields[i].Name;
            while (hasUnknown && string.CompareOrdinal(unknown.Current.Key, name) < 0)
            {
                writer.WritePropertyName(unknown.Current.Key);
                writer.WriteRawValue(unknown.Current.Value, true);
                hasUnknown = unknown.MoveNext();
            }
            writer.WritePropertyName(name);
            writer.WriteRawValue(state.LastJson(i), true);
        }
        while (hasUnknown)
        {
            writer.WritePropertyName(unknown.Current.Key);
            writer.WriteRawValue(unknown.Current.Value, true);
            hasUnknown = unknown.MoveNext();
        }
        writer.WriteEndObject();
        foreach (var (key, raw) in state.Extra)
        {
            writer.WritePropertyName(key);
            writer.WriteRawValue(raw, true);
        }
        writer.WriteEndObject();
    }

    private void RaiseChanged(List<string>? paths)
    {
        if (paths == null)
        {
            return;
        }
        foreach (var path in paths)
        {
            Changed.Fire(path);
        }
    }

    internal bool TryGetSetting(ConfigNode node, ConfigFieldMetadata field, out ConfigSetting setting)
    {
        if (_byNode.TryGetValue(node, out var state) && state.ByField.TryGetValue(field, out var index))
        {
            setting = new(state, index);
            return true;
        }
        setting = default;
        return false;
    }

    internal ConfigNodeState? StateOf(ConfigNode node) => _byNode.GetValueOrDefault(node);

    internal ConfigNodeState? FindNode(string key) => _byKey.GetValueOrDefault(key);

    internal bool TryFind(string? path, out ConfigSetting setting)
    {
        setting = default;
        if (path == null)
        {
            return false;
        }

        var dot = path.LastIndexOf('.');
        if (dot <= 0)
        {
            return false;
        }

        var nodeKey = path[..dot];
        var name = path[(dot + 1)..];
        foreach (var state in _states)
        {
            if (!state.HasKey(nodeKey))
            {
                continue;
            }

            for (var i = 0; i < state.Fields.Length; ++i)
            {
                if (state.Fields[i].Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    setting = new(state, i);
                    return true;
                }
            }
            for (var i = 0; i < state.Fields.Length; ++i)
            {
                foreach (var former in state.Fields[i].FormerKeys)
                {
                    if (former.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        setting = new(state, i);
                        return true;
                    }
                }
            }
        }
        return false;
    }

    internal bool IsStored(ConfigSetting setting) => setting.State.Stored[setting.Index];

    internal bool IsStored(ConfigNode node, ConfigFieldMetadata field) => TryGetSetting(node, field, out var setting) && setting.State.Stored[setting.Index];

    internal string? OverrideOwner(ConfigSetting setting)
    {
        if (_overrideCount == 0)
        {
            return null;
        }
        lock (_lock)
        {
            return _overrides.TryGetValue(setting, out var entry) ? entry.Stack[^1].Owner : null;
        }
    }

    internal string? OverrideOwner(ConfigNode node, ConfigFieldMetadata field)
        => _overrideCount == 0 || !TryGetSetting(node, field, out var setting) ? null : OverrideOwner(setting);

    internal bool IsTransient(ConfigNode node, ConfigFieldMetadata field) => OverrideOwner(node, field) != null;

    internal object? GetValue(ConfigSetting setting) => setting.Field.Getter(setting.State.Node);

    internal void UserChanged(ConfigNode node, ConfigFieldMetadata field, bool held)
    {
        if (!TryGetSetting(node, field, out var setting))
        {
            return;
        }

        if (held)
        {
            lock (_lock)
            {
                if (!_held.Contains(setting))
                {
                    _held.Add(setting);
                }
                _hasHeld = true;
            }
            return;
        }

        Commit(setting);
    }

    private void CommitHeld()
    {
        ConfigSetting[] held;
        lock (_lock)
        {
            held = [.. _held];
            _held.Clear();
            _hasHeld = false;
        }
        foreach (var setting in held)
        {
            Commit(setting);
        }
    }

    private void Commit(ConfigSetting setting)
    {
        var (state, index) = setting;
        var field = setting.Field;
        lock (_lock)
        {
            var current = field.Getter(state.Node);
            var validated = ConfigValues.Validate(state, index, current);
            if (!ReferenceEquals(validated, current) && !Equals(validated, current))
            {
                field.Setter(state.Node, validated);
            }
            RemoveOverride(setting);
            state.Stored[index] = true;
            state.Last[index] = state.CurrentJson(index);
        }
        Changed.Fire(setting.Path);
    }

    internal bool Set(ConfigSetting setting, object? value)
    {
        var (state, index) = setting;
        lock (_lock)
        {
            RemoveOverride(setting);
            setting.Field.Setter(state.Node, ConfigValues.Validate(state, index, value));
            state.Node.ValuesReplaced();
            state.Stored[index] = true;
            state.Last[index] = state.CurrentJson(index);
        }
        state.Node.Modified.Fire();
        Changed.Fire(setting.Path);
        return true;
    }

    internal void Reset(ConfigSetting setting)
    {
        var (state, index) = setting;
        lock (_lock)
        {
            RemoveOverride(setting);
            setting.Field.Setter(state.Node, state.DefaultValue(index));
            state.Node.ValuesReplaced();
            state.Stored[index] = false;
            state.Last[index] = null;
        }
        state.Node.Modified.Fire();
        Changed.Fire(setting.Path);
    }

    internal void Reset(ConfigNode node, ConfigFieldMetadata field)
    {
        if (TryGetSetting(node, field, out var setting))
        {
            Reset(setting);
        }
    }

    internal void ResetNode(ConfigNodeState state)
    {
        lock (_lock)
        {
            for (var i = 0; i < state.Fields.Length; ++i)
            {
                RemoveOverride(new(state, i));
                state.Fields[i].Setter(state.Node, state.DefaultValue(i));
                state.Stored[i] = false;
                state.Last[i] = null;
            }
            state.Node.ValuesReplaced();
        }
        state.Node.Modified.Fire();
        foreach (var path in state.Paths)
        {
            Changed.Fire(path);
        }
    }

    internal bool SetTemporary(string owner, ConfigSetting setting, object? value)
    {
        var (state, index) = setting;
        List<string>? pending = null;
        var changed = true;
        lock (_lock)
        {
            if (state.Dirty)
            {
                DetectChanges(state, ref pending);
            }

            if (!_overrides.TryGetValue(setting, out var entry))
            {
                _overrides[setting] = entry = new(setting.Field.Getter(state.Node));
                _overrideCount = _overrides.Count;
            }

            var validated = ConfigValues.Validate(state, index, value);
            var json = ConfigValues.ToJson(setting.Field, validated);
            if (entry.Stack.Count > 0 && entry.Stack[^1].Owner == owner && entry.Stack[^1].Json == json && state.CurrentJson(index) == json)
            {
                changed = false;
            }
            else
            {
                entry.Stack.RemoveAll(e => e.Owner == owner);
                entry.Stack.Add((owner, validated, json));
                setting.Field.Setter(state.Node, validated);
            }
        }
        RaiseChanged(pending);
        if (!changed)
        {
            return true;
        }
        state.Node.Modified.Fire();
        Changed.Fire(setting.Path);
        return true;
    }

    public int ClearTemporary(string owner) => ClearTemporary(owner, null);

    internal bool ClearTemporary(string owner, ConfigSetting setting) => ClearTemporary(owner, (ConfigSetting?)setting) > 0;

    private int ClearTemporary(string owner, ConfigSetting? only)
    {
        if (_overrideCount == 0)
        {
            return 0;
        }

        List<ConfigSetting>? touched = null;
        var cleared = 0;
        lock (_lock)
        {
            List<ConfigSetting>? finished = null;
            foreach (var (setting, entry) in _overrides)
            {
                if (only is { } wanted && wanted != setting)
                {
                    continue;
                }

                var top = entry.Stack[^1];
                if (entry.Stack.RemoveAll(e => e.Owner == owner) == 0)
                {
                    continue;
                }

                ++cleared;
                var (state, index) = setting;
                if (state.CurrentJson(index) != top.Json)
                {
                    (finished ??= []).Add(setting);
                    continue;
                }

                if (entry.Stack.Count == 0)
                {
                    setting.Field.Setter(state.Node, entry.UserValue);
                    (finished ??= []).Add(setting);
                    (touched ??= []).Add(setting);
                }
                else if (top.Owner == owner)
                {
                    setting.Field.Setter(state.Node, entry.Stack[^1].Value);
                    (touched ??= []).Add(setting);
                }
            }

            if (finished != null)
            {
                foreach (var setting in finished)
                {
                    _overrides.Remove(setting);
                }
                _overrideCount = _overrides.Count;
            }
        }

        if (touched != null)
        {
            HashSet<ConfigNode> nodes = new(ReferenceEqualityComparer.Instance);
            foreach (var setting in touched)
            {
                nodes.Add(setting.State.Node);
            }
            foreach (var node in nodes)
            {
                node.Modified.Fire();
            }
            foreach (var setting in touched)
            {
                Changed.Fire(setting.Path);
            }
        }
        return cleared;
    }

    private void RemoveOverride(ConfigSetting setting)
    {
        if (_overrideCount > 0 && _overrides.Remove(setting))
        {
            _overrideCount = _overrides.Count;
        }
    }

    public List<string> ConsoleCommand(ReadOnlySpan<string> args, bool save = true, string owner = LegacyOwner)
    {
        List<string> result = [];
        if (!ResolveLegacy(args, result, out var setting))
        {
            return result;
        }

        if (args.Length == 2)
        {
            result.Add(ConfigValues.Format(setting.Field, GetValue(setting)));
            return result;
        }

        if (!ConfigValues.TryParse(setting.Field, args[2], out var value, out var error))
        {
            result.Add(error);
            return result;
        }

        if (save)
        {
            Set(setting, value);
        }
        else
        {
            SetTemporary(owner, setting, value);
        }
        return result;
    }

    public List<string> SetTransient(ReadOnlySpan<string> args, string owner = LegacyOwner)
    {
        List<string> result = [];
        if (!ResolveLegacy(args, result, out var setting))
        {
            return result;
        }

        if (args.Length < 3)
        {
            result.Add($"Missing value for {setting.Path}");
            return result;
        }

        if (!ConfigValues.TryParse(setting.Field, args[2], out var value, out var error))
        {
            result.Add(error);
            return result;
        }

        SetTemporary(owner, setting, value);
        return result;
    }

    private bool ResolveLegacy(ReadOnlySpan<string> args, List<string> result, out ConfigSetting setting)
    {
        setting = default;
        if (args.Length == 0)
        {
            result.Add($"Usage: /bmr {ConfigCommand.Usage}");
            return false;
        }

        ConfigNodeState? selected = null;
        List<ConfigNodeState> matching = [];
        foreach (var state in _states)
        {
            var name = state.Node.GetType().Name;
            if (name.Equals(args[0], StringComparison.OrdinalIgnoreCase) || state.HasKey(args[0]))
            {
                selected = state;
                break;
            }
            if (name.Contains(args[0], StringComparison.OrdinalIgnoreCase))
            {
                matching.Add(state);
            }
        }
        if (selected == null)
        {
            if (matching.Count != 1)
            {
                result.Add(matching.Count == 0 ? $"Config type '{args[0]}' not found." : $"Ambiguous config type '{args[0]}', pass a longer pattern.");
                foreach (var state in matching.Count == 0 ? _states : matching)
                {
                    result.Add($"- {state.Node.GetType().Name} ({state.Key})");
                }
                return false;
            }
            selected = matching[0];
        }

        if (args.Length == 1)
        {
            result.Add($"Valid fields for {selected.Key}:");
            foreach (var field in selected.Fields)
            {
                result.Add($"- {field.Name}");
            }
            return false;
        }

        var exact = -1;
        List<int> partial = [];
        for (var i = 0; i < selected.Fields.Length; ++i)
        {
            var name = selected.Fields[i].Name;
            if (name.Equals(args[1], StringComparison.OrdinalIgnoreCase))
            {
                exact = i;
                break;
            }
            if (name.Contains(args[1], StringComparison.OrdinalIgnoreCase))
            {
                partial.Add(i);
            }
        }
        if (exact < 0)
        {
            if (partial.Count != 1)
            {
                result.Add(partial.Count == 0 ? $"Field '{args[1]}' not found in {selected.Key}." : $"Ambiguous field name '{args[1]}', pass a longer pattern.");
                foreach (var i in partial)
                {
                    result.Add($"- {selected.Fields[i].Name}");
                }
                return false;
            }
            exact = partial[0];
        }

        setting = new(selected, exact);
        return true;
    }
}

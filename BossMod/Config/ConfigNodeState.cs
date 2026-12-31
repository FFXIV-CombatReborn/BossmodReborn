using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod;

internal sealed class ConfigNodeState
{
    public readonly ConfigNode Node;
    public readonly ConfigNode Defaults;
    public readonly ConfigTypeMetadata Meta;
    public readonly ConfigFieldMetadata[] Fields;
    public readonly string[] Paths;
    public readonly string?[] Last;
    public readonly bool[] Stored;
    public readonly int[] SortedOrder;
    public readonly Dictionary<string, int> ByName;
    public readonly Dictionary<string, int> ByFormerKey;
    public readonly Dictionary<ConfigFieldMetadata, int> ByField;
    public readonly SortedDictionary<string, string> Unknown = new(StringComparer.Ordinal);
    public readonly SortedDictionary<string, string> Extra = new(StringComparer.Ordinal);
    public string? Newer;
    public bool Dirty;

    public string Key => Meta.Key;
    public int Version => Meta.Version;

    public bool HasKey(string key) => Key.Equals(key, StringComparison.OrdinalIgnoreCase) || Array.Exists(Meta.Former, former => former.Equals(key, StringComparison.OrdinalIgnoreCase));

    public ConfigNodeState(ConfigNode node, ConfigNode defaults)
    {
        Node = node;
        Defaults = defaults;
        Meta = GeneratedConfigMetadata.Get(node);
        Fields = Meta.SerializableFields;
        var count = Fields.Length;
        Paths = new string[count];
        _defaultJson = new string?[count];
        Last = new string?[count];
        Stored = new bool[count];
        SortedOrder = new int[count];
        ByName = new(count, StringComparer.Ordinal);
        ByFormerKey = new(StringComparer.Ordinal);
        ByField = new(count, ReferenceEqualityComparer.Instance);
        for (var i = 0; i < count; ++i)
        {
            var field = Fields[i];
            Paths[i] = $"{Meta.Key}.{field.Name}";
            SortedOrder[i] = i;
            ByName[field.Name] = i;
            ByField[field] = i;
            foreach (var former in field.FormerKeys)
            {
                ByFormerKey[former] = i;
            }
        }

        var fields = Fields;
        Array.Sort(SortedOrder, (a, b) => string.CompareOrdinal(fields[a].Name, fields[b].Name));
    }

    private readonly string?[] _defaultJson;

    public string DefaultJson(int index) => _defaultJson[index] ??= ConfigValues.ToJson(Fields[index], Fields[index].Getter(Defaults)) ?? "null";

    public string LastJson(int index) => Last[index] ?? DefaultJson(index);

    public object? DefaultValue(int index) => ConfigValues.FromJson(Fields[index], DefaultJson(index));

    public string? CurrentJson(int index) => ConfigValues.ToJson(Fields[index], Fields[index].Getter(Node));

    public void SnapshotStored()
    {
        for (var i = 0; i < Fields.Length; ++i)
        {
            Last[i] = Stored[i] ? CurrentJson(i) : null;
        }
    }

    public void ResetToDefaults()
    {
        for (var i = 0; i < Fields.Length; ++i)
        {
            Fields[i].Setter(Node, DefaultValue(i));
            Stored[i] = false;
            Last[i] = null;
        }
        Unknown.Clear();
        Extra.Clear();
        Newer = null;
    }
}

internal static class ConfigValues
{
    public static readonly JsonSerializerOptions Options = new(Serialization.BuildSerializationOptions()) { WriteIndented = false };

    public static string? ToJson(ConfigFieldMetadata field, object? value)
        => JsonSerializer.Serialize(value, field.FieldType, Options);

    public static object? FromJson(ConfigFieldMetadata field, string? json)
        => json == null ? null : JsonSerializer.Deserialize(json, field.FieldType, Options);

    public static string Compact(JsonElement element) => JsonSerializer.Serialize(element, Options);

    public static object? Validate(ConfigNodeState state, int index, object? value)
    {
        var field = state.Fields[index];
        var type = field.FieldType;
        var underlying = Nullable.GetUnderlyingType(type);
        if (value == null)
        {
            return underlying != null ? null : EmptyCollection(type) ?? state.DefaultValue(index);
        }

        if (!(underlying ?? type).IsInstanceOfType(value))
        {
            return state.DefaultValue(index);
        }

        switch (value)
        {
            case float f:
                return float.IsFinite(f) ? (float)ClampAndRound(field, f) : state.DefaultValue(index);
            case double d:
                return double.IsFinite(d) ? ClampAndRound(field, d) : state.DefaultValue(index);
            case int i when field.Slider is { } slider && slider.Min <= slider.Max:
                return Math.Clamp(i, (int)MathF.Ceiling(slider.Min), (int)MathF.Floor(slider.Max));
            case Enum e:
                return IsDefined(e) ? value : state.DefaultValue(index);
            case Color c:
                return field.AllowTransparency ? c : Opaque(c);
            case Color[] colors when !field.AllowTransparency:
                var opaque = new Color[colors.Length];
                for (var i = 0; i < colors.Length; ++i)
                {
                    opaque[i] = Opaque(colors[i]);
                }
                return opaque;
        }
        return value;
    }

    public static bool TryParse(ConfigFieldMetadata field, string text, out object? value, out string error)
    {
        value = null;
        error = "";
        var type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
        var trimmed = text.Trim();
        try
        {
            if (type != field.FieldType && trimmed.Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (type == typeof(bool))
            {
                switch (trimmed.ToLowerInvariant())
                {
                    case "true" or "on" or "1" or "yes":
                        value = true;
                        return true;
                    case "false" or "off" or "0" or "no":
                        value = false;
                        return true;
                    default:
                        error = $"'{text}' is not true, false, on or off.";
                        return false;
                }
            }

            if (type == typeof(string))
            {
                value = text;
                return true;
            }

            if (type.IsEnum)
            {
                if (Enum.TryParse(type, trimmed, true, out var parsed))
                {
                    value = parsed;
                    return true;
                }
                error = $"'{text}' is not one of: {string.Join(", ", Enum.GetNames(type))}.";
                return false;
            }

            if (type.IsPrimitive || type == typeof(decimal))
            {
                value = Convert.ChangeType(trimmed, type, System.Globalization.CultureInfo.InvariantCulture);
                return true;
            }

            if (type == typeof(Color) && trimmed.Length > 0 && trimmed[0] != '"')
            {
                trimmed = $"\"{trimmed}\"";
            }

            value = JsonSerializer.Deserialize(trimmed, field.FieldType, Options);
            return true;
        }
        catch (Exception e)
        {
            error = $"'{text}' can't be read as {type.Name}: {e.Message}";
            return false;
        }
    }

    public static string Format(ConfigFieldMetadata field, object? value) => value switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => s,
        Enum e => e.ToString(),
        IFormattable f when value.GetType().IsPrimitive => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => ToJson(field, value) ?? "null"
    };

    public static bool Equal(ConfigFieldMetadata field, object? a, object? b)
        => a is null || a.GetType().IsPrimitive || a is Enum or string or Color ? Equals(a, b) : ToJson(field, a) == ToJson(field, b);

    private static double ClampAndRound(ConfigFieldMetadata field, double value)
    {
        if (field.Slider is { } slider && slider.Min <= slider.Max)
        {
            value = Math.Clamp(value, slider.Min, slider.Max);
        }

        if (field.Display is { Step: > 0f } display)
        {
            value = Math.Round(value, StepDecimals(display.Step), MidpointRounding.AwayFromZero);
        }
        return value;
    }

    private static int StepDecimals(float step)
    {
        var decimals = 0;
        var scaled = (double)(decimal)step;
        while (decimals < 6 && Math.Abs(scaled - Math.Round(scaled)) > 1e-9)
        {
            scaled *= 10;
            ++decimals;
        }
        return decimals;
    }

    private static Color Opaque(Color c) => new(c.ABGR | 0xFF000000u);

    private static bool IsDefined(Enum value)
    {
        var type = value.GetType();
        if (!type.IsDefined(typeof(FlagsAttribute), false))
        {
            return Enum.IsDefined(type, value);
        }

        ulong mask = 0;
        foreach (var defined in Enum.GetValues(type))
        {
            mask |= Bits(defined);
        }
        return (Bits(value) & ~mask) == 0;
    }

    private static ulong Bits(object value) => Type.GetTypeCode(Enum.GetUnderlyingType(value.GetType())) switch
    {
        TypeCode.SByte or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 => unchecked((ulong)Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture)),
        _ => Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture)
    };

    private static object? EmptyCollection(Type type)
    {
        if (type.IsArray)
        {
            return Array.CreateInstance(type.GetElementType()!, 0);
        }
        return type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null ? Activator.CreateInstance(type) : null;
    }
}

internal static class ConfigMigrations
{
    public delegate JsonNode Step(JsonNode node);

    private static readonly Dictionary<string, Step[]> _steps = new()
    {
        ["ai"] = [AI.AIPresetMigration.Run],
        ["encounter.m12slindwurm"] = [Dawntrail.Savage.M12SLindwurm.M12SLindwurmConfigMigration.Run]
    };

    public static JsonNode Run(string key, int fromVersion, JsonNode node)
        => _steps.TryGetValue(key, out var steps) && fromVersion - 1 < steps.Length
            ? steps[fromVersion - 1](node)
            : throw new InvalidOperationException($"No migration for '{key}' from version {fromVersion}");

    public static int Count(string key) => _steps.TryGetValue(key, out var steps) ? steps.Length : 0;
}

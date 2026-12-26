using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;

namespace BossMod.AI;

[Flags]
public enum AIModifierKeys
{
    None = 0,
    Shift = 1,
    Ctrl = 2,
    Alt = 4
}

public enum AICastHandling
{
    [PropertyDisplay("Leave it to the rotation")]
    Unmanaged,
    [PropertyDisplay("Cast while there's time to reach safety")]
    Leeway,
    [PropertyDisplay("Never stop casting")]
    Greedy,
    [PropertyDisplay("Finish the cast, then move")]
    FinishMove,
    [PropertyDisplay("Interrupt the cast to move")]
    DropMove,
    [PropertyDisplay("Finish the cast, then instants only")]
    FinishInstants,
    [PropertyDisplay("Interrupt the cast, then instants only")]
    DropInstants
}

readonly record struct AITarget(StrategyTarget Target, int Param, float Offset1, float Offset2);

readonly record struct AIHotkeyOverride(AIModifierKeys Keys, string Setting, string Value);

sealed class AISettings : IDisposable
{
    private static readonly ConfigTypeMetadata _metadata = GeneratedConfigMetadata.Get<AIConfig>();

    private readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIConfig _overridden = new();
    private readonly EventSubscription _modified;
    private AIModifierKeys _keys;
    private bool _dirty = true;

    public AIConfig Current { get; private set; }
    public int Version { get; private set; }

    public AISettings()
    {
        Current = _config;
        _modified = _config.Modified.Subscribe(() => _dirty = true);
    }

    public void Dispose() => _modified.Dispose();

    public void Update() => Update(_config.HotkeyOverrides.Length > 0 ? HeldKeys() : AIModifierKeys.None);

    internal void Update(AIModifierKeys keys)
    {
        if (!_dirty && keys == _keys)
        {
            return;
        }

        _dirty = false;
        _keys = keys;
        Current = Apply(keys);
        ++Version;
    }

    public static bool CanOverride(ConfigFieldMetadata field) => field is { Serializable: true, Display: not null } && field.FieldType != typeof(AIHotkeyOverride[]);

    private AIConfig Apply(AIModifierKeys keys)
    {
        var applied = false;
        foreach (var entry in _config.HotkeyOverrides)
        {
            if (entry.Keys == AIModifierKeys.None || (entry.Keys & keys) != entry.Keys || entry.Value == null
                || !_metadata.FieldsByName.TryGetValue(entry.Setting ?? "", out var field) || !CanOverride(field)
                || !Service.Config.TryGetSetting(_config, field, out var setting) || !ConfigValues.TryParse(field, entry.Value, out var value, out _))
            {
                continue;
            }

            if (!applied)
            {
                applied = true;
                foreach (var f in _metadata.SerializableFields)
                {
                    f.Setter(_overridden, f.Getter(_config));
                }
            }
            field.Setter(_overridden, ConfigValues.Validate(setting.State, setting.Index, value));
        }
        return applied ? _overridden : _config;
    }

    private static AIModifierKeys HeldKeys()
    {
        var io = ImGui.GetIO();
        var keys = AIModifierKeys.None;
        if (io.KeyShift)
        {
            keys |= AIModifierKeys.Shift;
        }
        if (io.KeyCtrl)
        {
            keys |= AIModifierKeys.Ctrl;
        }
        if (io.KeyAlt)
        {
            keys |= AIModifierKeys.Alt;
        }
        return keys;
    }
}

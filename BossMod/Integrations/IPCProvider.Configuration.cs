namespace BossMod;

sealed partial class IPCProvider
{
    private sealed record class SettingDescription(string Path, string Type, string Label, string Description, string Value, string Default, bool IsStored, string? OverriddenBy, float? Min, float? Max, string[]? Options);

    private void RegisterConfiguration()
    {
        var config = Service.Config;
        Register("Config.Get", (string? path) => config.TryFind(path, out var setting) ? ConfigValues.Format(setting.Field, config.GetValue(setting)) : null);
        Register("Config.Set", (string? path, string? value) => TryParseSetting(path, value, out var setting, out var parsed) && config.Set(setting, parsed), true);
        Register("Config.SetTemporary", (string? owner, string? path, string? value) =>
            !string.IsNullOrEmpty(owner) && TryParseSetting(path, value, out var setting, out var parsed) && config.SetTemporary(owner, setting, parsed), true);
        Register("Config.ClearTemporary", (string? owner) => string.IsNullOrEmpty(owner) ? 0 : config.ClearTemporary(owner), true);
        Register("Config.ClearTemporarySetting", (string? owner, string? path) => !string.IsNullOrEmpty(owner) && config.TryFind(path, out var setting) && config.ClearTemporary(owner, setting), true);
        Register("Config.Reset", (string? path) =>
        {
            if (!config.TryFind(path, out var setting))
            {
                return false;
            }
            config.Reset(setting);
            return true;
        }, true);
        Register("Config.GetNodes", () =>
        {
            List<string> result = [with(config.States.Count)];
            foreach (var state in config.States)
            {
                result.Add(state.Key);
            }
            return result;
        });
        Register("Config.GetSettings", (string? node) => node != null && config.FindNode(node.ToLowerInvariant()) is { } state ? new List<string>(state.Paths) : []);
        Register("Config.Describe", (string? path) => config.TryFind(path, out var setting) ? ToJson(Describe(config, setting)) : null);
        Track(config.Changed.Subscribe(Event<string>("Config.Changed")));

        var lastModified = DateTime.Now;
        Track(config.Modified.Subscribe(() => lastModified = DateTime.Now));
        Register("Configuration", (List<string>? args, bool save) => config.ConsoleCommand((args ?? []).AsSpan(), save, _caller), true);
        Register("Configuration.SetTransient", (List<string>? args) => config.SetTransient((args ?? []).AsSpan(), _caller), true);
        Register("Configuration.ClearTransient", () => config.ClearTemporary(_caller), true);
        Register("Configuration.LastModified", () => lastModified);
    }

    private static bool TryParseSetting(string? path, string? value, out ConfigSetting setting, out object? parsed)
    {
        parsed = null;
        return Service.Config.TryFind(path, out setting) && value != null && ConfigValues.TryParse(setting.Field, value, out parsed, out _);
    }

    private static SettingDescription Describe(ConfigRoot config, ConfigSetting setting)
    {
        var field = setting.Field;
        var type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
        return new(setting.Path, type.Name, field.Display?.Label ?? field.Name, field.Display?.Tooltip ?? "", ConfigValues.Format(field, config.GetValue(setting)),
            ConfigValues.Format(field, setting.State.DefaultValue(setting.Index)), config.IsStored(setting), config.OverrideOwner(setting), field.Slider?.Min, field.Slider?.Max, type.IsEnum ? Enum.GetNames(type) : null);
    }
}

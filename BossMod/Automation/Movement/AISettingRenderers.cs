using BossMod.Autorotation;
using BossMod.RebornUI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.AI;

public sealed class AILooseFollowRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
        => M3Widgets.RowCombo($"{Loc.T(attrs.Label)}###ai_loose_follow", ref ((AIConfig)node).LooseFollowSlot, PartyState.MaxPartySize, i => AIControls.SlotLabel(ws, i), Loc.T(attrs.Tooltip));
}

public sealed class AIFixedSpotRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
        => AITargetEditor.Draw("ai_fixed_spot", ref ((AIConfig)node).FixedSpot, ActionTargets.Area);
}

public sealed class AIUptimeTargetRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        M3Widgets.SectionLabel(Loc.T(attrs.Label));
        return AITargetEditor.Draw("ai_uptime_target", ref ((AIConfig)node).UptimeRangeTarget, ActionTargets.Hostile);
    }
}

static class AITargetEditor
{
    public static bool Draw(string id, ref AITarget target, ActionTargets supported)
    {
        using var scope = ImRaii.PushId(id);
        var edited = new StrategyValueTrack() { Target = target.Target, TargetParam = target.Param, Offset1 = target.Offset1, Offset2 = target.Offset2 };
        var modified = PlanEntryEditor.DrawTarget(edited, supported, null);
        if (edited.Target == StrategyTarget.EnemyByOID)
        {
            modified |= M3Widgets.RowNumber($"{Loc.T("Enemy data ID")}###OID", ref edited.TargetParam, 1, 0);
        }
        if (modified)
        {
            target = new(edited.Target, edited.TargetParam, edited.Offset1, edited.Offset2);
        }
        return modified;
    }
}

public sealed class AIHotkeyOverridesRenderer : PropertyRenderer
{
    private static readonly ConfigFieldMetadata[] _fields = Array.FindAll(GeneratedConfigMetadata.Get<AIConfig>().DisplayFields, AISettings.CanOverride);

    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var config = (AIConfig)node;
        var overrides = config.HotkeyOverrides;
        var modified = false;
        var removed = -1;
        for (var i = 0; i < overrides.Length; ++i)
        {
            using var scope = ImRaii.PushId(i);
            var entry = overrides[i];
            if (DrawEntry(config, ref entry, out var remove))
            {
                overrides = [.. overrides];
                overrides[i] = entry;
                modified = true;
            }
            if (remove)
            {
                removed = i;
            }
        }

        if (removed >= 0)
        {
            overrides = [.. overrides[..removed], .. overrides[(removed + 1)..]];
            modified = true;
        }

        if (M3Widgets.RowButton($"{Loc.T(attrs.Label)}###ai_hotkey_add", Loc.T("Add"), Loc.T(attrs.Tooltip), icon: FontAwesomeIcon.Plus))
        {
            overrides = [.. overrides, new(AIModifierKeys.Shift, nameof(AIConfig.ForbidMovement), "true")];
            modified = true;
        }

        if (modified)
        {
            config.HotkeyOverrides = overrides;
        }
        return modified;
    }

    private static bool DrawEntry(AIConfig config, ref AIHotkeyOverride entry, out bool remove)
    {
        var modified = false;
        var setting = entry.Setting;
        var index = Array.FindIndex(_fields, f => f.Name == setting);
        if (M3Widgets.RowCombo($"{Loc.T("Setting to change")}###setting", ref index, _fields.Length, static i => Loc.T(_fields[i].Display!.Label), search: true) && index >= 0)
        {
            entry = entry with { Setting = _fields[index].Name, Value = ConfigValues.Format(_fields[index], _fields[index].Getter(config)) };
            modified = true;
        }

        var keys = entry.Keys;
        var flow = new M3Flow();
        modified |= KeyChip(ref flow, "Shift", ref keys, AIModifierKeys.Shift);
        modified |= KeyChip(ref flow, "Ctrl", ref keys, AIModifierKeys.Ctrl);
        modified |= KeyChip(ref flow, "Alt", ref keys, AIModifierKeys.Alt);
        entry = entry with { Keys = keys };

        if (index >= 0 && DrawValue(_fields[index], entry.Value ?? "", out var changed))
        {
            entry = entry with { Value = changed };
            modified = true;
        }

        remove = M3Widgets.Button("##remove", Loc.T("Delete override"), icon: FontAwesomeIcon.Trash);
        ImGui.Dummy(new(0f, M3.Space1));
        return modified;
    }

    private static bool KeyChip(ref M3Flow flow, string label, ref AIModifierKeys keys, AIModifierKeys key)
    {
        flow.Next(M3Widgets.ChipWidth(label));
        var enabled = keys != key;
        if (!M3Widgets.Chip($"##{label}", label, (keys & key) != 0, enabled: enabled) || !enabled)
        {
            return false;
        }

        keys ^= key;
        return true;
    }

    private static bool DrawValue(ConfigFieldMetadata field, string value, out string changed)
    {
        changed = value;
        var label = $"{Loc.T("While held")}###value";
        var parsed = ConfigValues.TryParse(field, value, out var current, out _) ? current : null;
        var type = field.FieldType;
        if (type == typeof(bool))
        {
            var on = parsed is true;
            if (!M3Widgets.RowSwitch(label, ref on))
            {
                return false;
            }
            changed = ConfigValues.Format(field, on);
            return true;
        }

        if (type.IsEnum)
        {
            var option = parsed as Enum ?? (Enum)GeneratedEnumMetadata.Values(type).GetValue(0)!;
            if (!M3Widgets.RowCombo(label, type, ref option, itemLabel: v => UICombo.EnumString(type, v)))
            {
                return false;
            }
            changed = ConfigValues.Format(field, option);
            return true;
        }

        if (type == typeof(int))
        {
            var number = parsed is int v ? v : 0;
            if (!M3Widgets.RowNumber(label, ref number, 1, (int)(field.Slider?.Min ?? 0f), (int)(field.Slider?.Max ?? PartyState.MaxPartySize - 1)))
            {
                return false;
            }
            changed = ConfigValues.Format(field, number);
            return true;
        }

        if (type == typeof(float) || type == typeof(double))
        {
            var number = parsed switch { float f => f, double d => (float)d, _ => 0f };
            if (!M3Widgets.RowNumber(label, ref number, field.Display is { Step: > 0f } display ? display.Step : 0.1f, field.Slider?.Min ?? 0f, field.Slider?.Max ?? 30f))
            {
                return false;
            }
            changed = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }

        if (parsed is AITarget target)
        {
            if (!AITargetEditor.Draw("target", ref target, field.Name == nameof(AIConfig.FixedSpot) ? ActionTargets.Area : ActionTargets.Hostile))
            {
                return false;
            }
            changed = ConfigValues.Format(field, target);
            return true;
        }

        M3Text.Draw(value, M3TextStyle.Muted, true);
        return false;
    }
}

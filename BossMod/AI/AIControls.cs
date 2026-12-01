using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using RebornMaterial;

namespace BossMod.AI;

internal static class AIControls
{
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private static readonly ConfigTypeMetadata _metadata = GeneratedConfigMetadata.Get<AIConfig>();

    public static string Label(string field) => _metadata.FieldsByName[field].Display?.Label ?? field;

    public static string Tooltip(string field) => _metadata.FieldsByName[field].Display?.Tooltip ?? "";

    public static (string Text, M3Severity? Severity) Status(AIManager ai)
    {
        if (ai.Beh == null)
        {
            return ("Off", null);
        }

        if (_config.ForbidMovement)
        {
            return ("On, movement paused", M3Severity.Warning);
        }

        if (_config.MovementMode == AIMovementMode.PositionalOnly)
        {
            return ("On, positional only", M3Severity.Success);
        }

        if (ai.MasterSlot == PartyState.PlayerSlot)
        {
            return ("On, following you", M3Severity.Success);
        }

        var master = ai.WorldState.Party[ai.MasterSlot];
        return (master != null ? $"On, following {master.Name} (slot {ai.MasterSlot + 1})" : "On", M3Severity.Success);
    }

    public static string ShortStatus(AIManager ai)
        => ai.Beh == null ? "Off" : _config.ForbidMovement ? "Paused" : _config.MovementMode == AIMovementMode.PositionalOnly ? "Positional" : "On";

    public static void SetEnabled(AIManager ai, bool enabled)
    {
        if (enabled)
        {
            ai.SwitchToFollow(_config.FollowSlot);
        }
        else
        {
            ai.SwitchToIdle();
        }
    }

    public static string SlotLabel(WorldState ws, int slot)
    {
        if (slot == PartyState.PlayerSlot)
        {
            return $"Slot {slot + 1}: You";
        }

        var name = ws.Party[slot]?.Name;
        return name == null ? $"Slot {slot + 1}: empty" : $"Slot {slot + 1}: {name}";
    }

    public static int FollowedSlot(AIConfig config)
        => AIManager.Instance is { Beh: not null } ai ? ai.MasterSlot : Math.Clamp(config.FollowSlot, 0, PartyState.MaxPartySize - 1);

    public static void SetFollowSlot(AIConfig config, int slot)
    {
        config.FollowSlot = slot;
        if (AIManager.Instance is { Beh: not null } ai)
        {
            ai.SwitchToFollow(slot);
        }
    }

    public static bool FollowRow(string label, string? supporting, AIConfig config, WorldState ws, bool enabled = true)
    {
        var slot = FollowedSlot(config);
        if (!M3Widgets.RowCombo($"{label}###ai_follow", ref slot, PartyState.MaxPartySize, i => SlotLabel(ws, i), supporting, enabled: enabled))
        {
            return false;
        }

        SetFollowSlot(config, slot);
        return true;
    }

    public static bool ClassicFollowCombo(string label, AIConfig config, WorldState ws)
    {
        var slot = FollowedSlot(config);
        if (!ImGui.BeginCombo($"{label}###ai_follow", SlotLabel(ws, slot)))
        {
            return false;
        }

        var changed = false;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (ImGui.Selectable(SlotLabel(ws, i), i == slot))
            {
                SetFollowSlot(config, i);
                changed = true;
            }
        }
        ImGui.EndCombo();
        return changed;
    }

    public static void EnabledRow(AIManager ai, bool showStatus)
    {
        var on = ai.Beh != null;
        var supporting = !showStatus ? null : on ? Status(ai).Text : "Turn on to start following the selected party member. Also /bmrai on, or click the entry in the server info bar.";
        if (M3Widgets.RowSwitch("Automovement###ai_enabled", ref on, supporting))
        {
            SetEnabled(ai, on);
        }
    }

    public static void PresetRow(AIManager ai, string? supporting)
    {
        var (names, index) = PresetChoices(ai);
        if (M3Widgets.RowCombo("AI autorotation preset###ai_preset", ref index, names, supporting, search: names.Count > 12))
        {
            SelectPreset(ai, names, index);
        }
    }

    public static void ClassicPresetCombo(AIManager ai)
    {
        var (names, index) = PresetChoices(ai);
        if (ImGui.Combo("AI autorotation preset###ai_preset", ref index, [.. names], names.Count))
        {
            SelectPreset(ai, names, index);
        }
    }

    private static (List<string> Names, int Index) PresetChoices(AIManager ai)
    {
        var presets = ai.Autorot.Database.Presets.VisiblePresets;
        var current = _config.AIAutorotPresetName;
        var count = presets.Count;
        List<string> names = [with(count + 2)];
        names.Add("None");
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var name = presets[i].Name;
            names.Add(name);
            if (name == current)
            {
                index = i + 1;
            }
        }

        if (current != null && index == 0)
        {
            names.Add(current);
            index = names.Count - 1;
        }
        return (names, index);
    }

    private static void SelectPreset(AIManager ai, List<string> names, int index)
    {
        Preset? preset = null;
        if (index > 0)
        {
            var presets = ai.Autorot.Database.Presets.VisiblePresets;
            var count = presets.Count;
            for (var i = 0; i < count; ++i)
            {
                if (presets[i].Name == names[index])
                {
                    preset = presets[i];
                    break;
                }
            }

            if (preset == null)
            {
                return;
            }
        }

        ai.SetAIPreset(preset);
        _config.Modified.Fire();
    }
}

public sealed class AIFollowSlotRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var config = (AIConfig)node;
        if (M3.IsInitialized)
        {
            return AIControls.FollowRow(attrs.Label, attrs.Tooltip.Length > 0 ? attrs.Tooltip : null, config, ws);
        }

        ConfigUI.DrawHelp(attrs.Tooltip, nested);
        return AIControls.ClassicFollowCombo(attrs.Label, config, ws);
    }
}

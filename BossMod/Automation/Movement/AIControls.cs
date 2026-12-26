using BossMod.Autorotation;
using RebornMaterial;

namespace BossMod.AI;

internal static class AIControls
{
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private static readonly ConfigTypeMetadata _metadata = GeneratedConfigMetadata.Get<AIConfig>();

    public static string Label(string field) => Loc.T(_metadata.FieldsByName[field].Display?.Label ?? field);

    public static string Tooltip(string field) => Loc.T(_metadata.FieldsByName[field].Display?.Tooltip ?? "");

    public static bool DistanceThresholdRows(AIConfig config, bool enabled)
    {
        const string field = nameof(AIConfig.DistanceThresholds);
        M3Widgets.SectionLabel(Label(field));
        M3Tooltip.Hovered(Tooltip(field));
        var modified = DistanceThresholdRow(config, Role.Tank, Loc.T("Tank"), enabled);
        modified |= DistanceThresholdRow(config, Role.Healer, Loc.T("Healer"), enabled);
        modified |= DistanceThresholdRow(config, Role.Melee, Loc.T("Melee DPS"), enabled);
        modified |= DistanceThresholdRow(config, Role.Ranged, Loc.T("Ranged DPS"), enabled);
        return modified;
    }

    private static bool DistanceThresholdRow(AIConfig config, Role role, string label, bool enabled)
    {
        var (minimum, maximum) = config.TargetDistanceFor(role);
        if (!M3Widgets.RowRange($"{label}###ai_distance_{role}", ref minimum, ref maximum, 0f, TargetDistanceRange.Limit, "%.1f y", enabled: enabled, step: 0.5f))
        {
            return false;
        }

        config.SetTargetDistance(role, new(minimum, maximum));
        return true;
    }

    public static (string Text, M3Severity? Severity) Status(AIManager ai)
    {
        if (ai.Beh == null)
        {
            return (Loc.T("Off"), null);
        }

        if (_config.ForbidMovement)
        {
            return (Loc.T("On, movement paused"), M3Severity.Warning);
        }

        if (_config.MovementMode == AIMovementMode.PositionalOnly)
        {
            return (Loc.T("On, positional only"), M3Severity.Success);
        }

        if (ai.MasterSlot == PartyState.PlayerSlot)
        {
            return (Loc.T("On, following you"), M3Severity.Success);
        }

        var master = ai.WorldState.Party[ai.MasterSlot];
        return (master != null ? Loc.F("On, following {0} (slot {1})", master.Name, ai.MasterSlot + 1) : Loc.T("On"), M3Severity.Success);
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
            return Loc.F("Slot {0}: You", slot + 1);
        }

        var name = ws.Party[slot]?.Name;
        return name == null ? Loc.F("Slot {0}: empty", slot + 1) : Loc.F("Slot {0}: {1}", slot + 1, name);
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

    public static void EnabledRow(AIManager ai, bool showStatus)
    {
        var on = ai.Beh != null;
        var supporting = !showStatus ? null : on ? Status(ai).Text : Loc.T("Turn on to start following the selected party member. Also /bmrai on, or click the entry in the server info bar.");
        if (M3Widgets.RowSwitch($"{Loc.T("Automovement")}###ai_enabled", ref on, supporting))
        {
            SetEnabled(ai, on);
        }
    }

    public static void OverrideNote(AIConfig config)
    {
        List<string>? overridden = null;
        foreach (var field in _metadata.DisplayFields)
        {
            if (Service.Config.OverrideOwner(config, field) is { } owner)
            {
                (overridden ??= []).Add($"{Loc.T(field.Display!.Label)} = {ConfigValues.Format(field, field.Getter(config))} ({owner})");
            }
        }
        if (overridden == null)
        {
            return;
        }

        M3Text.Draw(Loc.F("Settings changed by other plugins for now: {0}", overridden.Count), M3TextStyle.Faint);
        M3Tooltip.Hovered(string.Join("\n", overridden));
    }
}

public sealed class AIFollowSlotRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var config = (AIConfig)node;
        return AIControls.FollowRow(Loc.T(attrs.Label), attrs.Tooltip.Length > 0 ? Loc.T(attrs.Tooltip) : null, config, ws);
    }
}

public sealed class AIDistanceThresholdsRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var config = (AIConfig)node;
        return AIControls.DistanceThresholdRows(config, config.FollowTarget && config.MovementMode == AIMovementMode.Full);
    }
}

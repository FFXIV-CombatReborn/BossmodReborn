using Dalamud.Bindings.ImGui;
using RebornMaterial;

namespace BossMod.Autorotation;

public static class UIStrategyValue
{
    public static readonly (string Name, float Value)[] PriorityBaselines =
    [
        ("Very Low", ActionQueue.Priority.VeryLow),
        ("Low", ActionQueue.Priority.Low),
        ("Medium", ActionQueue.Priority.Medium),
        ("High", ActionQueue.Priority.High),
        ("Very High", ActionQueue.Priority.VeryHigh),
    ];

    public static List<string> Preview(StrategyValue value, StrategyConfigTrack cfg, BossModuleRegistry.Info? moduleInfo)
    {
        switch (value)
        {
            case StrategyValueTrack t:
                var opt = cfg.Options[t.Option];
                return [
                    $"Option: {opt.UIName}",
                    $"Comment: {value.Comment}",
                    $"Priority: {(float.IsNaN(t.PriorityOverride) ? $"default ({opt.DefaultPriority:f})" : t.PriorityOverride.ToString("f"))}",
                    $"Target: {PreviewTarget(t, moduleInfo)}"
                ];
            default:
                return [];
        }
    }

    public static string PreviewTarget(StrategyValueTrack value, BossModuleRegistry.Info? moduleInfo)
    {
        var targetDetails = value.Target switch
        {
            StrategyTarget.PartyByAssignment => ((PartyRolesConfig.Assignment)value.TargetParam).ToString(),
            StrategyTarget.PartyWithLowestHP or StrategyTarget.PartyByFilter => PreviewParam((StrategyPartyFiltering)value.TargetParam),
            StrategyTarget.EnemyWithHighestPriority => $"{(StrategyEnemySelection)value.TargetParam}",
            StrategyTarget.EnemyByOID => $"{(moduleInfo?.ObjectIDType != null ? GeneratedEnumMetadata.ValueByRaw(moduleInfo.ObjectIDType, (uint)value.TargetParam).ToString() : "???")} (0x{value.TargetParam:X})",
            StrategyTarget.PointWaymark => $"{(Waymark)value.TargetParam}",
            _ => ""
        };
        var offsetDetails = value.Target == StrategyTarget.PointAbsolute ? $" {value.Offset1}x{value.Offset2}" : value.Offset1 != 0 ? $" + R{value.Offset1}, dir={value.Offset2}" : "";
        return (targetDetails.Length > 0 ? $"{TargetName(value.Target)} ({targetDetails})" : TargetName(value.Target)) + offsetDetails;
    }

    public static string TargetName(StrategyTarget target) => target switch
    {
        StrategyTarget.Automatic => Loc.T("Automatic"),
        StrategyTarget.Self => Loc.T("Yourself"),
        StrategyTarget.PartyByAssignment => Loc.T("Party member by role"),
        StrategyTarget.PartyWithLowestHP => Loc.T("Lowest HP party member"),
        StrategyTarget.PartyByFilter => Loc.T("Party members matching a filter"),
        StrategyTarget.EnemyWithHighestPriority => Loc.T("Highest priority enemy"),
        StrategyTarget.EnemyByOID => Loc.T("Specific enemy"),
        StrategyTarget.PointAbsolute => Loc.T("Fixed point"),
        StrategyTarget.PointCenter => Loc.T("Point near the arena center"),
        StrategyTarget.PointWaymark => Loc.T("Point near a waymark"),
        _ => target.ToString()
    };

    public static bool DrawEditorTrackOption(StrategyValueTrack value, StrategyConfigTrack cfg, int? level, string label = "Option")
    {
        var option = value.Option;
        var modified = M3Widgets.Combo($"##{label}_option", ref option, cfg.Options.Count, i => cfg.Options[i].UIName, ImGui.CalcItemWidth(),
            itemVisible: i => !(level < cfg.Options[i].MinLevel || level > cfg.Options[i].MaxLevel));
        if (modified)
        {
            value.Option = option;
        }

        var split = label.IndexOf("##", StringComparison.Ordinal);
        var display = split >= 0 ? label[..split] : label;
        if (display.Length > 0)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(display);
        }

        return modified;
    }

    public static bool AllowTarget(StrategyTarget t, ActionTargets supported, BossModuleRegistry.Info? moduleInfo) => (supported & ActionTargets.Area) != 0 || t switch
    {
        StrategyTarget.Self => (supported & ActionTargets.Self) != 0,
        StrategyTarget.PartyByAssignment => (supported & ActionTargets.Party) != 0,
        StrategyTarget.PartyWithLowestHP => (supported & ActionTargets.Party) != 0,
        StrategyTarget.EnemyWithHighestPriority => (supported & ActionTargets.Hostile) != 0,
        StrategyTarget.EnemyByOID => (supported & ActionTargets.Hostile) != 0 && moduleInfo != null,
        StrategyTarget.PointAbsolute or StrategyTarget.PointCenter or StrategyTarget.PointWaymark => false,
        _ => true
    };

    private static string PreviewParam(StrategyPartyFiltering pf)
    {
        string excludeIfSet(StrategyPartyFiltering flag, string value) => (pf & flag) != 0 ? $", exclude {value}" : "";
        return $"{((pf & StrategyPartyFiltering.IncludeSelf) != 0 ? "include" : "exclude")} self"
            + excludeIfSet(StrategyPartyFiltering.ExcludeTanks, "tanks")
            + excludeIfSet(StrategyPartyFiltering.ExcludeHealers, "healers")
            + excludeIfSet(StrategyPartyFiltering.ExcludeMelee, "melee")
            + excludeIfSet(StrategyPartyFiltering.ExcludeRanged, "ranged")
            + excludeIfSet(StrategyPartyFiltering.ExcludeNoPredictedDamage, "players not expecting damage");
    }
}

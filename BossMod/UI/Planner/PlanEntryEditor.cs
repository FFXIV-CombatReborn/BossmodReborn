using BossMod.Autorotation;
using RebornMaterial;

namespace BossMod.RebornUI;

public static class PlanEntryEditor
{
    private const string PriorityHelp = """
        Priority decides which candidate action BossMod presses first; use a base and add a small offset to order several actions.
        Very Low (1000): only when there is nothing else to press.
        Low (2000): won't delay any damage action.
        Medium (3000): next free oGCD slot, without delaying the GCD or important oGCDs.
        High (4000): next oGCD slot; won't delay the GCD but can break the rotation if used carelessly.
        Very High (5000): as soon as possible, delaying the GCD if needed.
        """;

    public static void Draw(ColumnPlannerTrack track, ColumnPlannerTrack.Element e)
    {
        var modified = false;
        switch (track)
        {
            case ColumnPlannerTrackStrategy strategy when e.Value is StrategyValueTrack value:
                M3Widgets.SectionLabel(Loc.T("Action"));
                modified |= DrawOption(strategy, value);
                modified |= DrawTarget(value, strategy.Config.Options[value.Option].SupportedTargets, strategy.ModuleInfo);
                modified |= M3Widgets.RowText($"{Loc.T("Comment")}###Comment", ref value.Comment, Loc.T("Optional note shown in tooltips"), maxLength: 512);
                break;
            case ColumnPlannerTrackTarget target when e.Value is StrategyValueTrack value:
                M3Widgets.SectionLabel(Loc.T("Target"));
                modified |= DrawTarget(value, ActionTargets.All, target.ModuleInfo);
                modified |= M3Widgets.RowText($"{Loc.T("Comment")}###Comment", ref value.Comment, Loc.T("Optional note shown in tooltips"), maxLength: 512);
                break;
        }

        M3Widgets.SectionLabel(Loc.T("Timing"));
        modified |= DrawTiming(track, e);

        if (track is ColumnPlannerTrackStrategy && e.Value is StrategyValueTrack priorityValue)
        {
            M3Widgets.SectionLabel(Loc.T("Advanced"));
            modified |= DrawPriority(priorityValue);
        }

        if (modified)
        {
            track.UpdateElement(e);
            track.Commit();
        }
    }

    private static bool DrawOption(ColumnPlannerTrackStrategy track, StrategyValueTrack value)
    {
        List<int> indices = [];
        List<string> labels = [];
        var current = -1;
        for (var i = 0; i < track.Config.Options.Count; ++i)
        {
            var opt = track.Config.Options[i];
            if (track.Level < opt.MinLevel || track.Level > opt.MaxLevel)
            {
                continue;
            }
            if (i == value.Option)
            {
                current = indices.Count;
            }
            indices.Add(i);
            labels.Add(opt.UIName);
        }
        if (current < 0)
        {
            current = indices.Count;
            indices.Add(value.Option);
            labels.Add(Loc.F("{0} (not available at level {1})", track.Config.Options[value.Option].UIName, track.Level));
        }

        var selected = track.Config.Options[value.Option];
        var supporting = selected.Cooldown > 0 || selected.Effect > 0 ? Loc.F("Cooldown {0:f0}s, effect {1:f0}s", selected.Cooldown, selected.Effect) : null;
        if (!M3Widgets.RowCombo($"{Loc.T("Option")}###Option", ref current, labels, supporting) || indices[current] == value.Option)
        {
            return false;
        }
        value.Option = indices[current];
        return true;
    }

    internal static bool DrawTarget(StrategyValueTrack value, ActionTargets supported, BossModuleRegistry.Info? moduleInfo)
    {
        var modified = false;
        List<StrategyTarget> targets = [];
        List<string> labels = [];
        var current = -1;
        for (var t = StrategyTarget.Automatic; t < StrategyTarget.Count; ++t)
        {
            if (t != value.Target && !UIStrategyValue.AllowTarget(t, supported, moduleInfo))
            {
                continue;
            }
            if (t == value.Target)
            {
                current = targets.Count;
            }
            targets.Add(t);
            labels.Add(UIStrategyValue.TargetName(t));
        }
        if (M3Widgets.RowCombo($"{Loc.T("Target")}###Target", ref current, labels) && targets[current] != value.Target)
        {
            value.Target = targets[current];
            value.TargetParam = 0;
            modified = true;
        }

        switch (value.Target)
        {
            case StrategyTarget.PartyByAssignment:
                modified |= ParamCombo<PartyRolesConfig.Assignment>(Loc.T("Role"), ref value.TargetParam);
                break;
            case StrategyTarget.PartyWithLowestHP:
            case StrategyTarget.PartyByFilter:
                if ((supported & ActionTargets.Self) != 0)
                {
                    modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.IncludeSelf, Loc.T("Allow yourself"), false);
                }
                modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.ExcludeTanks, Loc.T("Allow tanks"), true);
                modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.ExcludeHealers, Loc.T("Allow healers"), true);
                modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.ExcludeMelee, Loc.T("Allow melee"), true);
                modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.ExcludeRanged, Loc.T("Allow ranged"), true);
                modified |= ParamFlag(ref value.TargetParam, StrategyPartyFiltering.ExcludeNoPredictedDamage, Loc.T("Only players expected to take damage"), false);
                break;
            case StrategyTarget.EnemyWithHighestPriority:
                modified |= ParamCombo<StrategyEnemySelection>(Loc.T("Criterion"), ref value.TargetParam);
                break;
            case StrategyTarget.EnemyByOID when moduleInfo?.ObjectIDType != null:
                var oid = GeneratedEnumMetadata.ValueByRaw(moduleInfo.ObjectIDType, (uint)value.TargetParam);
                if (M3Widgets.RowCombo($"{Loc.T("Enemy")}###Enemy", moduleInfo.ObjectIDType, ref oid, search: true))
                {
                    value.TargetParam = (int)(uint)(object)oid;
                    modified = true;
                }
                break;
            case StrategyTarget.PointWaymark:
                modified |= ParamCombo<Waymark>(Loc.T("Waymark"), ref value.TargetParam);
                break;
        }

        if ((supported & ActionTargets.Area) != 0)
        {
            if (value.Target == StrategyTarget.PointAbsolute)
            {
                modified |= M3Widgets.RowNumber($"{Loc.T("X")}###X", ref value.Offset1, 0.5f, format: "%.1f");
                modified |= M3Widgets.RowNumber($"{Loc.T("Z")}###Z", ref value.Offset2, 0.5f, format: "%.1f");
            }
            else
            {
                modified |= M3Widgets.RowNumber($"{Loc.T("Offset")}###Offset", ref value.Offset1, 0.5f, 0, 30, "%.1f", "y", Loc.T("Distance from the target point"));
                modified |= M3Widgets.RowNumber($"{Loc.T("Direction")}###Direction", ref value.Offset2, 5f, -180, 180, "%.0f", "°", Loc.T("0 is south and it turns counter-clockwise: 90 east, 180 north, -90 west"));
            }
        }
        return modified;
    }

    private static bool ParamCombo<E>(string label, ref int param) where E : struct, Enum
    {
        var value = EnumCast.FromInt32<E>(param);
        if (!M3Widgets.RowCombo(label, ref value))
        {
            return false;
        }
        param = EnumCast.ToInt32(value);
        return true;
    }

    private static bool ParamFlag(ref int param, StrategyPartyFiltering flag, string label, bool inverted)
    {
        var on = ((StrategyPartyFiltering)param & flag) != 0 != inverted;
        if (!M3Widgets.RowSwitch(label, ref on))
        {
            return false;
        }
        param ^= (int)flag;
        return true;
    }

    private static bool DrawTiming(ColumnPlannerTrack track, ColumnPlannerTrack.Element e)
    {
        var modified = false;
        M3Text.Draw(track.TimingSummary(e), M3TextStyle.Muted, true);

        var start = e.Window.TimeSinceGlobalStart(track.Tree);
        if (M3Widgets.RowNumber($"{Loc.T("Press at")}###Press at", ref start, 0.5f, -30, track.Tree.TotalMaxTime, "%.1f", "s", Loc.T("Seconds after the pull")))
        {
            (e.Window.AttachNode, e.Window.Delay) = track.Tree.AbsoluteTimeToNodeAndDelay(start, track.PhaseBranches);
            modified = true;
        }

        var phaseId = e.Window.AttachNode.PhaseID;
        var phase = track.Tree.Phases[phaseId];
        var startPhase = e.Window.TimeSincePhaseStart();
        if (M3Widgets.RowNumber($"{Loc.T("Press at")}##phase", ref startPhase, 0.5f, 0, phase.MaxTime, "%.1f", "s", Loc.F("Seconds after {0} starts", phase.Name.Length > 0 ? phase.Name : Loc.F("phase {0}", phaseId + 1))))
        {
            (e.Window.AttachNode, e.Window.Delay) = track.Tree.PhaseTimeToNodeAndDelay(startPhase, phaseId, track.PhaseBranches);
            modified = true;
        }

        if (M3Widgets.RowNumber($"{Loc.T("Window")}###Window", ref e.WindowLength, 0.5f, 0.1f, 600f, "%.1f", "s", Loc.T("How long BossMod keeps trying to press it")))
        {
            e.WindowLength = Math.Max(e.WindowLength, 0.1f);
            modified = true;
        }

        if (M3Widgets.RowCombo($"{Loc.T("Condition")}###Condition", ref e.ConditionType, Loc.T("Only use this entry when the condition holds")))
        {
            modified = true;
        }
        if (e.ConditionType == StrategyCondition.AssignedRole)
        {
            var role = (PartyRolesConfig.Assignment)e.ConditionParam;
            if (M3Widgets.RowCombo($"{Loc.T("Role")}##condition", ref role, Loc.T("Your assigned party role")))
            {
                e.ConditionParam = (int)role;
                modified = true;
            }
        }

        var enabled = !e.Disabled;
        if (M3Widgets.RowSwitch($"{Loc.T("Enabled")}###Enabled", ref enabled, Loc.T("Disabled entries stay in the plan but are never pressed")))
        {
            e.Disabled = !enabled;
            modified = true;
        }
        return modified;
    }

    private static bool DrawPriority(StrategyValueTrack value)
    {
        var modified = false;
        var custom = !float.IsNaN(value.PriorityOverride);
        if (M3Widgets.RowSwitch($"{Loc.T("Custom priority")}###Custom priority", ref custom, out var hovered, Loc.T("Changes when BossMod presses this action compared to the rest of the rotation; hover for details")))
        {
            value.PriorityOverride = custom ? ActionQueue.Priority.Low : float.NaN;
            modified = true;
        }
        if (hovered)
        {
            M3Tooltip.Show(PriorityHelp);
        }
        if (!custom)
        {
            return modified;
        }

        var baselines = UIStrategyValue.PriorityBaselines;
        var upper = Array.FindIndex(baselines, b => b.Value > value.PriorityOverride);
        var index = upper switch
        {
            -1 => baselines.Length - 1,
            0 => 0,
            _ => upper - 1
        };
        var delta = value.PriorityOverride - baselines[index].Value;
        var names = Array.ConvertAll(baselines, b => b.Name);
        if (M3Widgets.RowCombo($"{Loc.T("Base priority")}###Base priority", ref index, names))
        {
            value.PriorityOverride = baselines[index].Value + delta;
            modified = true;
        }
        if (M3Widgets.RowNumber($"{Loc.T("Offset")}##priority", ref delta, 1f, -999f, 999f, "%.0f", supporting: Loc.T("Added to the base to order actions that share it")))
        {
            value.PriorityOverride = baselines[index].Value + delta;
            modified = true;
        }
        return modified;
    }
}

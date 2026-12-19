using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal sealed class PlansPage(PlanDatabase db, WorldState ws, Func<BossModuleRegistry.Info, string> dutyName)
{
    private string _search = "";
    private Type? _selected;
    private int _newJob = -1;
    private List<BossModuleRegistry.Info>? _encounters;
    private readonly Dictionary<Type, (string Name, string Duty)> _names = [];
    private static readonly string[] _jobLabels = Array.ConvertAll(PlanFactory.Jobs, j => j.ToString());

    public void Focus(Type encounter)
    {
        _selected = encounter;
        _search = "";
    }

    public void Draw()
    {
        var avail = ImGui.GetContentRegionAvail();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var listWidth = MathF.Min(340f * M3.Scale, avail.X * 0.42f);
        using (var child = ImRaii.Child("cdplans_list", new(listWidth, avail.Y), true))
        {
            if (child)
            {
                DrawList();
            }
        }
        ImGui.SameLine(0f, spacing);
        using (var child = ImRaii.Child("cdplans_detail", new(MathF.Max(1f, avail.X - listWidth - spacing), avail.Y), true))
        {
            if (child)
            {
                DrawDetail();
            }
        }
    }

    private List<BossModuleRegistry.Info> Encounters
    {
        get
        {
            if (_encounters == null)
            {
                _encounters = [];
                foreach (var info in BossModuleRegistry.RegisteredModules.Values)
                {
                    if (info.PlanLevel > 0)
                    {
                        _encounters.Add(info);
                    }
                }
                _encounters.Sort((a, b) => a.Expansion != b.Expansion ? a.Expansion.CompareTo(b.Expansion) : a.Category != b.Category ? a.Category.CompareTo(b.Category) : a.SortOrder.CompareTo(b.SortOrder));
            }
            return _encounters;
        }
    }

    private (string Name, string Duty) Names(BossModuleRegistry.Info info)
    {
        if (!_names.TryGetValue(info.ModuleType, out var names))
        {
            var boss = info.NameID != 0 ? ModuleViewer.BNpcName(info.NameID) : info.ModuleType.Name;
            names = _names[info.ModuleType] = (boss, dutyName(info));
        }
        return names;
    }

    private void DrawList()
    {
        M3Widgets.SearchField("##cdplans_search", Loc.T("Search fights"), ref _search, ImGui.GetContentRegionAvail().X);
        ImGui.Dummy(new(0f, M3.Space1));

        BossModuleInfo.Expansion? lastExpansion = null;
        foreach (var info in Encounters)
        {
            var (name, duty) = Names(info);
            if (_search.Length > 0 && !name.Contains(_search, StringComparison.OrdinalIgnoreCase) && !duty.Contains(_search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (lastExpansion != info.Expansion)
            {
                lastExpansion = info.Expansion;
                M3Widgets.SectionLabel(info.Expansion.ToString());
            }

            var (count, active) = PlanSummary(info.ModuleType);
            var suffix = count == 0 ? "" : active ? Loc.F("  ({0}, active)", count) : $"  ({count})";
            if (ImGui.Selectable($"{name}{suffix}##{info.ModuleType.FullName}", _selected == info.ModuleType))
            {
                _selected = info.ModuleType;
            }
            if (ImGui.IsItemHovered())
            {
                M3Tooltip.Show(duty);
            }
        }
    }

    private (int Count, bool Active) PlanSummary(Type encounter)
    {
        if (!db.Plans.TryGetValue(encounter, out var perClass))
        {
            return (0, false);
        }
        var count = 0;
        var active = false;
        foreach (var list in perClass.Values)
        {
            count += list.Plans.Count;
            active |= list.SelectedIndex >= 0;
        }
        return (count, active);
    }

    private void DrawDetail()
    {
        var info = _selected != null ? BossModuleRegistry.FindByType(_selected) : null;
        if (info == null)
        {
            M3Widgets.EmptyState("##cdplans_empty", Loc.T("Pick a fight"), Loc.T("Choose a fight on the left to see, create and edit its cooldown plans."), FontAwesomeIcon.CalendarAlt);
            return;
        }

        var (name, duty) = Names(info);
        M3Text.Draw(name, M3TextStyle.Heading);
        M3Text.Draw(Loc.F("{0} - plans are made at level {1}", duty, info.PlanLevel), M3TextStyle.Muted);
        ImGui.Dummy(new(0f, M3.Space2));

        DrawCreateRow(info);
        ImGui.Dummy(new(0f, M3.Space2));

        var any = false;
        foreach (var job in PlanFactory.Jobs)
        {
            var list = db.GetPlans(info.ModuleType, job);
            if (list.Plans.Count == 0)
            {
                continue;
            }
            any = true;
            M3Widgets.SectionLabel(job.ToString());
            for (var i = 0; i < list.Plans.Count; ++i)
            {
                if (DrawPlanRow(info, job, list, i))
                {
                    break;
                }
            }
        }

        if (!any)
        {
            M3Widgets.EmptyState("##cdplans_none", Loc.T("No plans yet"), Loc.T("Create a starter plan to get your job's mitigation placed on raid-wides and tank-busters, then adjust it in the editor."), FontAwesomeIcon.ClipboardList);
        }
    }

    private void DrawCreateRow(BossModuleRegistry.Info info)
    {
        if (_newJob < 0)
        {
            var playerClass = ws.Party.Player()?.Class ?? Class.None;
            _newJob = Math.Max(0, Array.IndexOf(PlanFactory.Jobs, playerClass));
        }

        M3Widgets.Combo("##cdplans_job", ref _newJob, _jobLabels, 110f * M3.Scale);
        ImGui.SameLine();
        if (M3Widgets.Button("##cdplans_starter", Loc.T("Starter plan"), M3ButtonStyle.Filled, FontAwesomeIcon.Magic, tooltip: Loc.T("Creates a plan with your job's mitigation already placed on raid-wides (and tank-busters for tanks)")))
        {
            CreatePlan(info, PlanFactory.Jobs[_newJob], true);
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##cdplans_new", Loc.T("Empty plan"), M3ButtonStyle.Tonal, FontAwesomeIcon.Plus, tooltip: Loc.T("Creates a plan with your job's utility tracks and no entries")))
        {
            CreatePlan(info, PlanFactory.Jobs[_newJob], false);
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##cdplans_import", Loc.T("Import"), M3ButtonStyle.Outlined, FontAwesomeIcon.Paste, tooltip: Loc.T("Imports a plan share string or plan JSON from the clipboard")))
        {
            Import();
        }
    }

    private void CreatePlan(BossModuleRegistry.Info info, Class job, bool starter)
    {
        var plan = PlanFactory.Create(info, job, PlanFactory.NextName(db, info.ModuleType, job));
        var added = 0;
        if (starter && PlanTemplates.BuildTree(plan) is { } tree)
        {
            added = PlanTemplates.AddStarterEntries(plan, tree);
        }
        AddPlan(plan);
        UIPlanDatabaseEditor.StartPlanEditor(db, plan);
        if (starter)
        {
            M3Snackbar.Show(added > 0 ? Loc.F("Placed {0} cooldowns on the fight's raid-wides and tank-busters", added) : Loc.T("No mitigation could be placed automatically for this job and fight"));
        }
    }

    private void AddPlan(Plan plan)
    {
        var list = db.GetPlans(plan.Encounter, plan.Class);
        db.ModifyPlan(null, plan);
        if (list.SelectedIndex < 0)
        {
            list.SelectedIndex = list.Plans.IndexOf(plan);
            db.ModifyManifest(plan.Encounter, plan.Class);
        }
    }

    private void Import()
    {
        var plan = PlanShare.Decode(M3Layout.ReadClipboard(), out var error);
        if (plan == null)
        {
            M3Snackbar.Show(error, severity: M3Severity.Error);
            return;
        }
        if (db.GetPlans(plan.Encounter, plan.Class).Plans.Exists(p => p.Name == plan.Name))
        {
            plan.Name = $"{plan.Name} (imported)";
        }
        AddPlan(plan);
        _selected = plan.Encounter;
        M3Snackbar.Show(Loc.F("Imported '{0}' for {1}", plan.Name, plan.Class), severity: M3Severity.Success);
    }

    private bool DrawPlanRow(BossModuleRegistry.Info info, Class job, PlanDatabase.PlanList list, int index)
    {
        var plan = list.Plans[index];
        var active = list.SelectedIndex == index;
        using var id = ImRaii.PushId(plan.Guid);
        if (M3Widgets.IconButton("##active", active ? FontAwesomeIcon.CheckCircle : FontAwesomeIcon.Circle, active ? Loc.T("Active plan; click to stop using it") : Loc.T("Use this plan for this fight"), tint: active ? M3.Scheme.Primary : null))
        {
            list.SelectedIndex = active ? -1 : index;
            db.ModifyManifest(info.ModuleType, job);
        }

        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(plan.Name);
        var (entries, readable) = PlanFactory.CountEntries(plan);
        ImGui.SameLine();
        M3Text.Draw(Loc.F("{0} entries, {1} readable by Rotation Solver Reborn", entries, readable), M3TextStyle.Faint);

        var buttons = 4;
        var size = ImGui.GetFrameHeight();
        ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX(), ImGui.GetContentRegionMax().X - buttons * (size + ImGui.GetStyle().ItemSpacing.X)));
        if (M3Widgets.IconButton("##edit", FontAwesomeIcon.Edit, Loc.T("Edit")))
        {
            UIPlanDatabaseEditor.StartPlanEditor(db, plan);
        }
        ImGui.SameLine();
        if (M3Widgets.IconButton("##dup", FontAwesomeIcon.Copy, Loc.T("Duplicate")))
        {
            db.ModifyPlan(null, PlanFactory.Duplicate(plan, $"{plan.Name} (copy)"));
            return true;
        }
        ImGui.SameLine();
        if (M3Widgets.IconButton("##export", FontAwesomeIcon.ShareAlt, Loc.T("Copy a share string to the clipboard")))
        {
            ImGui.SetClipboardText(PlanShare.Encode(plan));
            M3Snackbar.Show(Loc.F("Copied a share string for '{0}'", plan.Name));
        }
        ImGui.SameLine();
        if (M3Widgets.IconButton("##delete", FontAwesomeIcon.Trash, Loc.T("Delete (hold Shift and click)")))
        {
            if (ImGui.GetIO().KeyShift)
            {
                db.ModifyPlan(plan, null);
                return true;
            }
            M3Snackbar.Show(Loc.T("Hold Shift and click to delete a plan"));
        }
        return false;
    }
}

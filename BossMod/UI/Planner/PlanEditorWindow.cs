using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RebornMaterial;
using System.IO;
using System.Threading;

namespace BossMod.RebornUI;

public sealed class PlanEditorWindow : RebornPanelWindow
{
    private sealed class LoadProgress
    {
        public float Value;
    }

    private static M3Tab[] Tabs
    => [
        new(Loc.T("Timeline"), FontAwesomeIcon.Stream, Tooltip: Loc.T("Drag cooldowns along a timeline of the fight")),
        new(Loc.T("Mechanic sheet"), FontAwesomeIcon.Table, Tooltip: Loc.T("One row per mechanic and one column per cooldown; click a cell to place or remove that cooldown"))
    ];
    private static string[] ExecutorLabels => [Loc.T("Automatic"), "BossMod", "Rotation Solver Reborn"];
    private static M3DialogAction[] DeleteActions => [new(Loc.T("Cancel")), new(Loc.T("Delete"), M3ButtonStyle.Danger, FontAwesomeIcon.Trash)];
    private static M3DialogAction[] CloseActions => [new(Loc.T("Cancel")), new(Loc.T("Discard"), M3ButtonStyle.Danger, FontAwesomeIcon.Trash), new(Loc.T("Save and close"), M3ButtonStyle.Filled, FontAwesomeIcon.Save)];
    private static readonly WindowSizeConstraints _constraints = new() { MinimumSize = new(900, 500), MaximumSize = new(10000, 10000) };

    private readonly PlanDatabase _db;
    private Plan _original;
    private readonly StateMachine _stateMachine;
    private readonly Timeline _timeline = new();
    private readonly ColumnStateMachineBranch _colStates;
    private readonly CooldownPlannerColumns _planner;
    private readonly PlanSheetView _sheet;
    private readonly BossModuleRegistry.Info? _info;
    private readonly string _encounterName;
    private readonly LoadProgress _replayProgress = new();
    private Task<Replay>? _replayLoad;
    private CancellationTokenSource? _replayCancel;
    private string _replayFile = "";
    private Replay.Encounter? _replayEncounter;
    private List<FileInfo>? _replayFiles;
    private string _status = "";
    private M3Severity _statusSeverity;
    private int _tab;
    private bool _helpExpanded;
    private StateMachineTree.Node? _quickAddNode;
    private bool _openQuickAdd;
    private bool _openDelete;
    private bool _openClose;

    public PlanEditorWindow(PlanDatabase db, Plan plan, StateMachine sm) : base($"Cooldown plan###planeditor{plan.Guid}", "BMR - Cooldown Plan Editor", new(1400, 900), _constraints, true)
    {
        _db = db;
        _original = plan;
        _stateMachine = sm;
        _info = BossModuleRegistry.FindByType(plan.Encounter);
        _encounterName = _info is { NameID: not 0 } ? ModuleViewer.BNpcName(_info.NameID) : plan.Encounter.Name;

        var tree = new StateMachineTree(sm);
        var phaseBranches = new List<int>(new int[tree.Phases.Count]);
        _colStates = _timeline.Columns.Add(new ColumnStateMachineBranch(_timeline, tree, phaseBranches) { TextDisplay = ColumnStateMachine.NodeTextDisplay.Name, DrawUnnamedNodes = false, ShowPhaseLabels = true });
        _planner = _timeline.Columns.Add(new CooldownPlannerColumns(plan.MakeClone(), _timeline, tree, phaseBranches, true, [], default));
        _colStates.NodeIssue = _planner.NodeIssue;
        _colStates.NodeClicked = RequestQuickAdd;
        _sheet = new(db, _planner, RequestQuickAdd);

        _timeline.MinTime = -30;
        _timeline.MaxTime = tree.TotalMaxTime;
    }

    protected override void Dispose(bool disposing)
    {
        _replayCancel?.Cancel();
        base.Dispose(disposing);
    }

    protected override string Title => Loc.F("Cooldown plan: {0}", _planner.Plan.Name.Length > 0 ? _planner.Plan.Name : Loc.T("Unnamed plan"));

    protected override (string Text, Vector4? Color) Status
        => (Loc.F("{0} - {1} - level {2}", _encounterName, _planner.Plan.Class, _planner.Plan.Level) + (_planner.Modified ? Loc.T(" - unsaved changes") : ""), _planner.Modified ? M3.Scheme.Warning : null);

    protected override void OnCloseRequested()
    {
        if (_planner.Modified)
        {
            _openClose = true;
            Restore();
            return;
        }
        base.OnCloseRequested();
    }

    public override void PreOpenCheck()
    {
        RespectCloseHotkey = !_planner.Modified;
        WindowName = $"Cooldown plan: {_planner.Plan.Name} - {_encounterName} ({_planner.Plan.Class}){(_planner.Modified ? " *" : "")}###planeditor{_original.Guid}";
    }

    protected override void DrawContents()
    {
        if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
        {
            _planner.HandleShortcuts(_tab == 1 ? () => _sheet.HoveredPressTime : null);
        }
        UpdateReplayLoad();

        DrawActions();
        DrawStatus();

        var clicked = M3Navigation.Tabs("##views", Tabs, _tab);
        if (clicked >= 0)
        {
            _tab = clicked;
        }
        ImGui.Dummy(new(0, M3.Space1));

        var inspectorWidth = 400 * M3.Scale;
        var avail = ImGui.GetContentRegionAvail();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        using (var child = ImRaii.Child("##main", new(MathF.Max(100, avail.X - inspectorWidth - spacing), avail.Y), false, _tab == 1 ? ImGuiWindowFlags.None : ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (child)
            {
                DrawMainView();
            }
        }
        ImGui.SameLine(0, spacing);
        using (var child = ImRaii.Child("##inspector", new(inspectorWidth, avail.Y)))
        {
            if (child)
            {
                DrawInspector();
            }
        }

        DrawQuickAddMenu();
        DrawDeleteDialog();
        DrawCloseDialog();
    }

    private void DrawCloseDialog()
    {
        if (_openClose)
        {
            M3Dialog.Open("##confirmclose");
            _openClose = false;
        }
        using var dialog = M3Dialog.Begin("##confirmclose", Loc.T("Close without saving?"), Loc.F("'{0}' has changes that haven't been saved.", _planner.Plan.Name), FontAwesomeIcon.ExclamationTriangle, 420f);
        if (!dialog.IsOpen)
        {
            return;
        }
        switch (M3Dialog.Actions(CloseActions))
        {
            case 1:
                IsOpen = false;
                break;
            case 2:
                Save();
                IsOpen = false;
                break;
        }
    }

    private void DrawActions()
    {
        if (M3Widgets.Button("##save", Loc.T("Save"), M3ButtonStyle.Filled, FontAwesomeIcon.Save, enabled: _planner.Modified, tooltip: Loc.T("Saves the plan; it is used the next time the fight starts")))
        {
            Save();
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##revert", Loc.T("Revert"), M3ButtonStyle.Text, FontAwesomeIcon.UndoAlt, enabled: _planner.Modified, tooltip: Loc.T("Throws away every change since the last save")))
        {
            _planner.Reset(_original.MakeClone());
        }
        ImGui.SameLine();
        if (M3Widgets.IconButton("##undo", FontAwesomeIcon.Undo, Loc.T("Undo (Ctrl+Z)"), enabled: _planner.CanUndo))
        {
            _planner.Undo();
        }
        ImGui.SameLine();
        if (M3Widgets.IconButton("##redo", FontAwesomeIcon.Redo, Loc.T("Redo (Ctrl+Y)"), enabled: _planner.CanRedo))
        {
            _planner.Redo();
        }

        ImGui.SameLine(0, M3.Space3);
        if (M3Widgets.Button("##starter", Loc.T("Starter cooldowns"), M3ButtonStyle.Tonal, FontAwesomeIcon.Magic, tooltip: Loc.T("Places your job's mitigation on raid-wides (and tank-busters for tanks) that aren't covered yet")))
        {
            var added = _planner.AddStarterEntries();
            SetStatus(added > 0 ? Loc.F("Placed {0} cooldowns on uncovered raid-wides and tank-busters", added) : Loc.T("Nothing to add: every mechanic the job can mitigate is already covered, or the job has no mitigation tracks"), added > 0 ? M3Severity.Success : M3Severity.Info);
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##replay", Loc.T("Compare with replay"), M3ButtonStyle.Tonal, FontAwesomeIcon.History, tooltip: Loc.T("Shows your casts from a recorded pull next to the plan")))
        {
            _replayFiles = null;
            M3Menu.Open("##replays");
        }
        DrawReplayMenu();
        ImGui.SameLine();
        if (M3Widgets.Button("##replaytimings", Loc.T("Use replay timings"), M3ButtonStyle.Outlined, FontAwesomeIcon.Stopwatch, enabled: _replayEncounter != null, tooltip: _replayEncounter != null ? Loc.T("Makes the phase lengths match the loaded replay") : Loc.T("Load a replay first")))
        {
            ApplyReplayTimings();
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##party", Loc.T("Party view"), M3ButtonStyle.Outlined, FontAwesomeIcon.Users, tooltip: Loc.T("Shows the active plan of every job for this fight side by side on a timeline (read-only)")))
        {
            _ = new PlanPartyWindow(_db, _planner.Plan.MakeClone(), _stateMachine);
        }

        ImGui.SameLine(0, M3.Space3);
        if (M3Widgets.Button("##tracks", Loc.T("Tracks"), M3ButtonStyle.Outlined, FontAwesomeIcon.LayerGroup, tooltip: Loc.T("Add or remove the modules whose tracks appear in this plan")))
        {
            M3Menu.Open("##modules");
        }
        DrawModulesMenu();
        ImGui.SameLine();
        if (M3Widgets.Button("##columns", Loc.T("Columns"), M3ButtonStyle.Outlined, FontAwesomeIcon.Columns, tooltip: Loc.T("Show or hide individual tracks on the timeline")))
        {
            M3Menu.Open("##columns");
        }
        DrawColumnsMenu();

        ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX(), ImGui.GetContentRegionMax().X - ImGui.GetFrameHeight()));
        if (M3Widgets.IconButton("##more", FontAwesomeIcon.EllipsisV, Loc.T("Share, import or delete")))
        {
            M3Menu.Open("##more");
        }
        DrawMoreMenu();
    }

    private void DrawStatus()
    {
        ImGui.Dummy(new(0, M3.Space1));
        if (_planner.UncoveredCount == 0 && _planner.IssueCount == 0)
        {
            M3Widgets.Pill("##ok", Loc.T("No problems found"), M3.Scheme.Success, FontAwesomeIcon.CheckCircle);
        }
        else
        {
            if (_planner.UncoveredCount > 0)
            {
                M3Widgets.Pill("##uncovered", Loc.F("{0} mechanics without mitigation", _planner.UncoveredCount), M3.Scheme.Error, FontAwesomeIcon.ExclamationCircle, Loc.T("Raid-wides (and tank-busters for tanks) with nothing planned; they have red rings on the timeline and 'none' in the sheet"));
            }
            if (_planner.IssueCount > 0)
            {
                if (_planner.UncoveredCount > 0)
                {
                    ImGui.SameLine();
                }
                M3Widgets.Pill("##issues", Loc.F("{0} entries with warnings", _planner.IssueCount), M3.Scheme.Warning, FontAwesomeIcon.ExclamationTriangle, Loc.T("Entries used before their cooldown is ready or above the plan's level; they have red outlines"));
            }
        }

        if (_replayLoad != null)
        {
            ImGui.SameLine(0, M3.Space3);
            ImGui.AlignTextToFramePadding();
            M3Text.Draw(Loc.F("Loading {0}...", _replayFile), M3TextStyle.Muted);
            ImGui.SameLine();
            M3Widgets.LinearProgress(new(160 * M3.Scale, 4 * M3.Scale), _replayProgress.Value);
        }
        else if (_status.Length > 0)
        {
            ImGui.SameLine(0, M3.Space3);
            ImGui.AlignTextToFramePadding();
            M3Text.Draw(_status, _statusSeverity switch
            {
                M3Severity.Error => M3TextStyle.Error,
                M3Severity.Warning => M3TextStyle.Warning,
                M3Severity.Success => M3TextStyle.Success,
                _ => M3TextStyle.Muted
            });
        }
        ImGui.Dummy(new(0, M3.Space1));
    }

    private void SetStatus(string text, M3Severity severity = M3Severity.Info)
    {
        _status = text;
        _statusSeverity = severity;
    }

    private void DrawMainView()
    {
        if (_tab == 1)
        {
            _sheet.Draw();
            return;
        }
        _timeline.MaxTime = _colStates.Tree.TotalMaxTime;
        _timeline.Draw();
    }

    private void DrawInspector()
    {
        using (var card = M3Card.Begin("selection", Loc.T("Selected entry"), FontAwesomeIcon.MousePointer, M3.Scheme.Primary))
        {
            DrawSelection();
        }
        using (var card = M3Card.Begin("plan", Loc.T("Plan"), FontAwesomeIcon.ClipboardList, M3.Scheme.Secondary))
        {
            DrawPlanSettings();
        }
        using (var card = M3Card.Begin("phases", Loc.T("Phases"), FontAwesomeIcon.ListOl, M3.Scheme.Tertiary, subtitle: Loc.T("Expected length of each phase, and which mechanic order to show")))
        {
            DrawPhases();
        }
        using (var card = M3ExpandableCard.Begin("help", Loc.T("How to use the editor"), ref _helpExpanded, FontAwesomeIcon.QuestionCircle))
        {
            if (card.Expanded)
            {
                DrawHelp();
            }
        }
    }

    private void DrawSelection()
    {
        var selection = _planner.Selection;
        if (selection.Count == 0)
        {
            M3Text.Draw(Loc.T("Click an entry to edit it, drag in a track to create one, or click a mechanic to add a cooldown for it."), M3TextStyle.Muted, true);
            return;
        }

        if (selection.Count > 1)
        {
            M3Text.Draw(Loc.F("{0} entries selected", selection.Count), M3TextStyle.Title);
            ImGui.Dummy(new(0, M3.Space1));
            if (M3Widgets.Button("##dupmany", Loc.T("Duplicate"), M3ButtonStyle.Tonal, FontAwesomeIcon.Copy))
            {
                _planner.DuplicateSelection();
            }
            ImGui.SameLine();
            if (M3Widgets.Button("##disablemany", Loc.T("Disable"), M3ButtonStyle.Outlined, FontAwesomeIcon.EyeSlash))
            {
                _planner.SetSelectionDisabled(true);
            }
            ImGui.SameLine();
            if (M3Widgets.Button("##enablemany", Loc.T("Enable"), M3ButtonStyle.Outlined, FontAwesomeIcon.Eye))
            {
                _planner.SetSelectionDisabled(false);
            }
            ImGui.SameLine();
            if (M3Widgets.Button("##deletemany", Loc.T("Delete"), M3ButtonStyle.Danger, FontAwesomeIcon.Trash))
            {
                _planner.DeleteSelection();
            }
            return;
        }

        var (track, element) = selection[0];
        M3Text.Draw(track.Describe(element), M3TextStyle.Title);
        if (element.Issue != null)
        {
            M3Text.Draw(element.Issue, M3TextStyle.Warning, true);
        }
        ImGui.Dummy(new(0, M3.Space1));
        PlanEntryEditor.Draw(track, element);
        ImGui.Dummy(new(0, M3.Space1));
        if (M3Widgets.Button("##dup", Loc.T("Duplicate"), M3ButtonStyle.Tonal, FontAwesomeIcon.Copy, tooltip: Loc.T("Ctrl+D")))
        {
            _planner.DuplicateSelection();
        }
        ImGui.SameLine();
        if (M3Widgets.Button("##delete", Loc.T("Delete"), M3ButtonStyle.Danger, FontAwesomeIcon.Trash, tooltip: Loc.T("Delete key")))
        {
            _planner.DeleteSelection();
        }
    }

    private void DrawPlanSettings()
    {
        var plan = _planner.Plan;
        var width = ImGui.GetContentRegionAvail().X;
        M3Text.Draw(Loc.T("Name"), M3TextStyle.Label);
        if (M3TextField.Draw("##name", Loc.T("Plan name"), ref plan.Name, width))
        {
            _planner.NotifyPlanChanged();
        }

        ImGui.Dummy(new(0, M3.Space1));
        M3Text.Draw(Loc.T("Who presses planned actions"), M3TextStyle.Label);
        ImGui.SameLine();
        M3Widgets.HelpMarker(Loc.T("Only one plugin should press the planned actions.\nAutomatic: Rotation Solver Reborn while its autorotation is on, otherwise BossMod.\nBossMod: BossMod presses them and Rotation Solver Reborn isn't told about them.\nRotation Solver Reborn: BossMod only reports them over IPC and never presses them itself."));
        var executor = (int)plan.Executor;
        if (M3Widgets.Combo("##executor", ref executor, ExecutorLabels, width))
        {
            plan.Executor = (PlanExecutor)executor;
            _planner.NotifyPlanChanged();
        }
    }

    private void DrawPhases()
    {
        var tree = _planner.Tree;
        var fieldWidth = M3Widgets.NumberFieldWidth("0000.0", true, "s");
        for (var i = 0; i < tree.Phases.Count; ++i)
        {
            var phase = tree.Phases[i];
            using var id = ImRaii.PushId(i);
            ImGui.AlignTextToFramePadding();
            M3Text.Draw(phase.Name.Length > 0 ? phase.Name : Loc.F("Phase {0}", i + 1));
            ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX(), ImGui.GetContentRegionAvail().X + ImGui.GetCursorPosX() - fieldWidth));
            var duration = phase.Duration;
            if (M3Widgets.NumberField("##duration", ref duration, fieldWidth, 1f, 0f, phase.MaxTime, "%.1f", "s"))
            {
                _planner.SetPhaseDuration(i, duration);
            }

            var branches = phase.StartingNode.NumBranches;
            if (branches > 1)
            {
                var segments = new M3Segment[branches];
                for (var b = 0; b < branches; ++b)
                {
                    segments[b] = new(Loc.F("Order {0}", (char)('A' + b)), Tooltip: Loc.T("This phase has alternative mechanic orders; pick which one to show"));
                }
                var picked = M3Widgets.SegmentedButtons("##branch", segments, _planner.PhaseBranches[i], ImGui.GetContentRegionAvail().X);
                if (picked >= 0 && picked != _planner.PhaseBranches[i])
                {
                    _planner.SetPhaseBranch(i, picked);
                }
            }
        }
    }

    private static void DrawHelp()
    {
        M3Text.Bullet(Loc.T("Click a mechanic to add a cooldown just before it."));
        M3Text.Bullet(Loc.T("Timeline: drag in a track to create an entry, drag an entry to move it (it snaps to mechanics; hold Alt to place it freely) and drag its bottom edge to resize the window."));
        M3Text.Bullet(Loc.T("Click to select, Ctrl+click to select several. Right-click disables an entry, Shift+right-click deletes it."));
        M3Text.Bullet(Loc.T("Ctrl+Z / Ctrl+Y undo and redo, Ctrl+C / Ctrl+V copy and paste at the mouse, Ctrl+D duplicates, Delete removes the selection."));
        M3Text.Bullet(Loc.T("Mechanic sheet: a dot is a cooldown pressed for that mechanic, a line means one pressed earlier is still active, and a grey cell means the action would still be on cooldown. Click a cell to add or remove, Ctrl+click to select, right-click for other options. Ctrl+V pastes before the mechanic under the mouse."));
        M3Text.Bullet(Loc.T("An orange corner marks entries Rotation Solver Reborn can't read; those are only pressed while BossMod presses planned actions."));
    }

    private void RequestQuickAdd(StateMachineTree.Node node)
    {
        _quickAddNode = node;
        _openQuickAdd = true;
    }

    private void DrawQuickAddMenu()
    {
        if (_openQuickAdd)
        {
            M3Menu.Open("##quickadd");
            _openQuickAdd = false;
        }
        using var menu = M3Menu.Begin("##quickadd");
        if (!menu.IsOpen || _quickAddNode == null)
        {
            return;
        }

        var node = _quickAddNode;
        var hit = _planner.Tree.Phases[node.PhaseID].StartTime + node.Time;
        var name = node.State.Name.Length > 0 ? node.State.Name : Loc.F("state {0:X}", node.State.ID);
        M3Menu.Heading(Loc.F("Before '{0}'{1} at {2:f1}s", name, ColumnStateMachine.HintTags(node.State.EndHint), hit));

        var anySuggested = false;
        foreach (var cols in _planner.StrategyColumns)
        {
            foreach (var col in cols)
            {
                for (var oi = 1; oi < col.Config.Options.Count; ++oi)
                {
                    var opt = col.Config.Options[oi];
                    if (col.Level < opt.MinLevel || col.Level > opt.MaxLevel || !MitigationCatalog.Covers(MitigationCatalog.Classify(col.Config, oi), node.State.EndHint, _planner.Plan.Class))
                    {
                        continue;
                    }
                    anySuggested = true;
                    if (M3Menu.Item($"##s{col.GetHashCode()}_{oi}", $"{col.Config.UIName}: {opt.UIName}", FontAwesomeIcon.ShieldAlt))
                    {
                        _planner.AddForMechanic(col, oi, node);
                    }
                }
            }
        }
        if (!anySuggested)
        {
            M3Text.Draw(Loc.T("No mitigation suggestions for this mechanic"), M3TextStyle.Faint);
        }

        M3Menu.Divider();
        var modules = _planner.StrategyColumns;
        for (var mi = 0; mi < modules.Count; ++mi)
        {
            if (modules[mi].Count == 0)
            {
                continue;
            }
            using var sub = M3Menu.BeginSub($"##m{mi}", _planner.ModuleName(mi));
            if (!sub.IsOpen)
            {
                continue;
            }
            foreach (var col in modules[mi])
            {
                for (var oi = 1; oi < col.Config.Options.Count; ++oi)
                {
                    var opt = col.Config.Options[oi];
                    if (col.Level >= opt.MinLevel && col.Level <= opt.MaxLevel && M3Menu.Item($"##a{col.GetHashCode()}_{oi}", $"{col.Config.UIName}: {opt.UIName}"))
                    {
                        _planner.AddForMechanic(col, oi, node);
                    }
                }
            }
        }
    }

    private void DrawModulesMenu()
    {
        using var menu = M3Menu.Begin("##modules");
        if (!menu.IsOpen)
        {
            return;
        }

        var plan = _planner.Plan;
        Action? post = null;
        M3Menu.Heading(Loc.T("In this plan (hold Shift to remove)"));
        var shift = ImGui.GetIO().KeyShift;
        for (var i = 0; i < plan.Modules.Count; ++i)
        {
            var m = plan.Modules[i];
            using var id = ImRaii.PushId(i);
            var index = i;
            var canUp = i > 0 && plan.Modules[i - 1].Definition.Order == m.Definition.Order;
            var canDown = i < plan.Modules.Count - 1 && plan.Modules[i + 1].Definition.Order == m.Definition.Order;
            if (M3Widgets.IconButton("##up", FontAwesomeIcon.ArrowUp, Loc.T("Move up"), enabled: canUp))
            {
                post += () => _planner.SwapModules(index, false);
            }
            ImGui.SameLine();
            if (M3Widgets.IconButton("##down", FontAwesomeIcon.ArrowDown, Loc.T("Move down"), enabled: canDown))
            {
                post += () => _planner.SwapModules(index, true);
            }
            ImGui.SameLine();
            var added = true;
            if (M3Widgets.LabeledCheckbox(m.Definition.DisplayName, ref added, shift, tooltip: shift ? null : Loc.T("Hold Shift to remove")) && !added)
            {
                post += () => _planner.RemoveModule(index);
            }
            DescribeOnHover(m.Type, m.Definition);
        }

        M3Menu.Divider();
        M3Menu.Heading(Loc.T("Available"));
        foreach (var (mt, m) in RotationModuleRegistry.OrderedModules)
        {
            if (m.Definition.RelatedBossModule != null && m.Definition.RelatedBossModule != plan.Encounter || !m.Definition.Classes[(int)plan.Class] || plan.Modules.Exists(pm => pm.Type == mt))
            {
                continue;
            }
            var added = false;
            var type = mt;
            var entry = m;
            if (M3Widgets.LabeledCheckbox(m.Definition.DisplayName, ref added) && added)
            {
                post += () => _planner.AddModule(type, entry);
            }
            DescribeOnHover(mt, m.Definition);
        }
        post?.Invoke();
    }

    private static void DescribeOnHover(Type type, RotationModuleDefinition definition)
    {
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            return;
        }
        using var tooltip = ImRaii.Tooltip();
        if (tooltip.Alive)
        {
            UIRotationModule.DescribeModule(type, definition);
        }
    }

    private void DrawColumnsMenu()
    {
        using var menu = M3Menu.Begin("##columns");
        if (!menu.IsOpen)
        {
            return;
        }
        var modules = _planner.StrategyColumns;
        for (var mi = 0; mi < modules.Count; ++mi)
        {
            using var sub = M3Menu.BeginSub($"##c{mi}", _planner.ModuleName(mi));
            if (!sub.IsOpen)
            {
                continue;
            }
            foreach (var col in modules[mi])
            {
                var visible = CooldownPlannerColumns.IsTrackVisible(col);
                if (M3Widgets.LabeledCheckbox(col.Name, ref visible))
                {
                    _planner.SetTrackVisible(col, visible);
                }
            }
        }
    }

    private void DrawMoreMenu()
    {
        using var menu = M3Menu.Begin("##more");
        if (!menu.IsOpen)
        {
            return;
        }
        if (M3Menu.Item("##share", Loc.T("Copy share string"), FontAwesomeIcon.ShareAlt, tooltip: Loc.T("A short string other players can import from the Cooldown plans page")))
        {
            ImGui.SetClipboardText(PlanShare.Encode(_planner.Plan));
            SetStatus(Loc.T("Copied a share string to the clipboard"), M3Severity.Success);
        }
        if (M3Menu.Item("##json", Loc.T("Copy JSON"), FontAwesomeIcon.Code))
        {
            ImGui.SetClipboardText(PlanShare.EncodeJson(_planner.Plan));
            SetStatus(Loc.T("Copied the plan's JSON to the clipboard"), M3Severity.Success);
        }
        if (M3Menu.Item("##paste", Loc.T("Replace from clipboard"), FontAwesomeIcon.Paste, tooltip: Loc.T("Replaces this plan with a share string or plan JSON from the clipboard; undo brings it back")))
        {
            var error = _planner.ImportFromClipboard();
            SetStatus(error ?? Loc.T("Replaced the plan with the one from the clipboard"), error != null ? M3Severity.Error : M3Severity.Success);
        }
        M3Menu.Divider();
        if (M3Menu.Item("##deleteplan", Loc.T("Delete plan..."), FontAwesomeIcon.Trash))
        {
            _openDelete = true;
        }
    }

    private void DrawDeleteDialog()
    {
        if (_openDelete)
        {
            M3Dialog.Open("##confirmdelete");
            _openDelete = false;
        }
        using var dialog = M3Dialog.Begin("##confirmdelete", Loc.T("Delete this plan?"), Loc.F("'{0}' for {1} will be removed from the plan database. This can't be undone.", _original.Name, _original.Class), FontAwesomeIcon.Trash);
        if (!dialog.IsOpen)
        {
            return;
        }
        if (M3Dialog.Actions(DeleteActions) == 1)
        {
            _db.ModifyPlan(_original, null);
            IsOpen = false;
        }
    }

    private void DrawReplayMenu()
    {
        using var menu = M3Menu.Begin("##replays");
        if (!menu.IsOpen)
        {
            return;
        }
        var dir = UIPlanDatabaseEditor.ReplayDirectory;
        if (dir == null || !dir.Exists)
        {
            M3Text.Draw(Loc.T("The replay folder doesn't exist yet. Record a pull of this fight first."), M3TextStyle.Muted);
            return;
        }
        if (_replayFiles == null)
        {
            List<FileInfo> files = [.. dir.EnumerateFiles("*.log", new EnumerationOptions { RecurseSubdirectories = true })];
            files.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
            if (files.Count > 40)
            {
                files.RemoveRange(40, files.Count - 40);
            }
            _replayFiles = files;
        }
        if (_replayFiles.Count == 0)
        {
            M3Text.Draw(Loc.T("No replays found. Record a pull of this fight first."), M3TextStyle.Muted);
            return;
        }
        M3Menu.Heading(Loc.T("Recent replays"));
        for (var i = 0; i < _replayFiles.Count; ++i)
        {
            var file = _replayFiles[i];
            if (M3Menu.Item($"##r{i}", Path.GetRelativePath(dir.FullName, file.FullName), FontAwesomeIcon.FileAlt, shortcut: file.LastWriteTime.ToString("g")))
            {
                StartReplayLoad(file);
            }
        }
    }

    private void StartReplayLoad(FileInfo file)
    {
        _replayCancel?.Cancel();
        _replayCancel = new();
        var token = _replayCancel.Token;
        _replayProgress.Value = 0;
        _replayFile = file.Name;
        var progress = _replayProgress;
        _replayLoad = Task.Run(() => ReplayParserLog.Parse(file.FullName, ref progress.Value, token), token);
    }

    private void UpdateReplayLoad()
    {
        if (_replayLoad is not { IsCompleted: true } task)
        {
            return;
        }
        _replayLoad = null;
        if (!task.IsCompletedSuccessfully)
        {
            SetStatus(Loc.F("Couldn't load {0}", _replayFile), M3Severity.Error);
            return;
        }

        var replay = task.Result;
        Replay.Encounter? best = null;
        Replay.Participant? player = null;
        foreach (var enc in replay.Encounters)
        {
            if (enc.OID != _info?.PrimaryActorOID)
            {
                continue;
            }
            foreach (var (p, cls, _) in enc.PartyMembers)
            {
                if (cls == _planner.Plan.Class && (best == null || enc.Time.Duration > best.Time.Duration))
                {
                    best = enc;
                    player = p;
                }
            }
        }

        if (best == null || player == null)
        {
            SetStatus(Loc.F("{0} has no pull of this fight with a {1}", _replayFile, _planner.Plan.Class), M3Severity.Warning);
            return;
        }

        _replayEncounter = best;
        List<Replay.Action> actions = [];
        foreach (var a in replay.EncounterActions(best))
        {
            if (a.Source == player)
            {
                actions.Add(a);
            }
        }
        _planner.SetComparison(actions, best.Time.Start);
        SetStatus(Loc.F("Showing your casts (white dots on the timeline) from a {0:f0}s pull in {1}", best.Time.Duration, _replayFile), M3Severity.Success);
    }

    private void ApplyReplayTimings()
    {
        if (_replayEncounter == null)
        {
            return;
        }
        var durations = new List<float>(_colStates.Tree.Phases.Count);
        foreach (var p in _colStates.Tree.Phases)
        {
            durations.Add(p.Duration);
        }
        var phaseStart = _replayEncounter.Time.Start;
        List<Replay.EncounterPhase> phases = [.. _replayEncounter.Phases];
        phases.Sort((a, b) => a.ID.CompareTo(b.ID));
        foreach (var phase in phases)
        {
            if (phase.ID >= 0 && phase.ID < durations.Count)
            {
                durations[phase.ID] = (float)(phase.Exit - phaseStart).TotalSeconds;
            }
            phaseStart = phase.Exit;
        }
        _planner.ApplyPhaseDurations(durations);
        SetStatus(Loc.T("Phase lengths now match the replay"), M3Severity.Success);
    }

    private void Save()
    {
        var newPlan = _planner.Plan.MakeClone();
        var stillStored = _db.GetPlans(_original.Encounter, _original.Class).Plans.Contains(_original);
        _db.ModifyPlan(stillStored ? _original : null, newPlan);
        _original = newPlan;
        _planner.Modified = false;
        SetStatus(Loc.F("Saved '{0}'", newPlan.Name), M3Severity.Success);
    }
}

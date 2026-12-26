using BossMod.Autorotation;
using BossMod.Replays.Visualization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod;

public sealed class CooldownPlannerColumns : Timeline.ColumnGroup
{
    public readonly record struct SelectedElement(ColumnPlannerTrack Track, ColumnPlannerTrack.Element Element);
    private readonly record struct ClipboardEntry(Type? ModuleType, StrategyConfigTrack? Config, StrategyValue Value, float Start, float Window, bool Disabled, StrategyCondition Condition, int ConditionParam);

    public bool Modified;
    public Plan Plan;
    public readonly bool ReadOnly;
    public readonly List<SelectedElement> Selection = [];
    private readonly StateMachineTree _tree;
    private readonly List<int> _phaseBranches;
    private readonly bool _syncTimings;
    private List<Replay.Action> _playerActions;
    private DateTime _encStart;
    private readonly List<List<ColumnPlannerTrackStrategy>> _colsStrategy = [];
    private readonly ColumnPlannerTrackTarget _colTarget;
    private readonly float _trackWidth = 50f * ImGuiHelpers.GlobalScale;
    private readonly List<Plan> _history = [];
    private int _historyIndex = -1;
    private DateTime _lastHistoryPush;
    private List<ClipboardEntry> _clipboard = [];
    private readonly HashSet<StateMachineTree.Node> _uncovered = [];
    private bool _syncing;

    public Class PlanClass => Plan.Class;
    public StateMachineTree Tree => _tree;
    public List<int> PhaseBranches => _phaseBranches;
    public bool CanUndo => _historyIndex > 0;
    public bool CanRedo => _historyIndex >= 0 && _historyIndex < _history.Count - 1;
    public bool HasClipboard => _clipboard.Count > 0;
    public int UncoveredCount => _uncovered.Count;
    public int IssueCount { get; private set; }
    public bool HasComparison => _playerActions.Count > 0;

    public CooldownPlannerColumns(Plan plan, Timeline timeline, StateMachineTree tree, List<int> phaseBranches, bool syncTimings, List<Replay.Action> playerActions, DateTime encStart, bool readOnly = false)
        : base(timeline)
    {
        Plan = plan;
        ReadOnly = readOnly;
        _tree = tree;
        _phaseBranches = phaseBranches;
        _syncTimings = syncTimings;
        _playerActions = playerActions;
        _encStart = encStart;
        _colTarget = Add(new ColumnPlannerTrackTarget(timeline, tree, phaseBranches, BossModuleRegistry.FindByType(plan.Encounter)));
        _colTarget.Width = _trackWidth;
        _colTarget.NotifyModified = OnModifiedTargets;
        WireTrack(_colTarget);
        SyncCreateImport();
        PushHistory(false);
    }

    public void DrawCommonControls()
    {
        if (UIMisc.M3Button("Tracks"))
        {
            ImGui.OpenPopup("modules");
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Add or remove the modules whose tracks appear in this plan");
        }
        ImGui.SameLine();
        if (UIMisc.M3Button("Columns"))
        {
            ImGui.OpenPopup("columns");
        }
        ImGui.SameLine();
        if (UIMisc.M3Button("Copy share string"))
        {
            ImGui.SetClipboardText(PlanShare.Encode(Plan));
        }
        ImGui.SameLine();
        if (UIMisc.M3Button("Copy JSON"))
        {
            ImGui.SetClipboardText(PlanShare.EncodeJson(Plan));
        }
        ImGui.SameLine();
        if (UIMisc.M3Button("Paste plan"))
        {
            ImportFromClipboard();
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Replaces this plan with a share string or plan JSON from the clipboard");
        }
        ImGui.SameLine();
        if (M3Widgets.TextField("##plan_name", "Name", ref Plan.Name, 150 * ImGuiHelpers.GlobalScale, 255))
        {
            OnPlanChanged();
        }
        DrawModulesPopup();
        DrawColumnsPopup();
    }

    private void DrawModulesPopup()
    {
        using var popup = ImRaii.Popup("modules");
        if (!popup)
        {
            return;
        }

        var disableRemove = !ImGui.GetIO().KeyShift;
        Action? post = null;
        for (var i = 0; i < Plan.Modules.Count; ++i)
        {
            var m = Plan.Modules[i];
            if (i != 0 && Plan.Modules[i - 1].Definition.Order != m.Definition.Order)
            {
                ImGui.Separator();
            }

            using (ImRaii.Disabled(i == 0 || Plan.Modules[i - 1].Definition.Order != m.Definition.Order))
            {
                if (UIMisc.IconButton(Dalamud.Interface.FontAwesomeIcon.ArrowUp, $"up{i}"))
                {
                    post += SwapModulesAction(i, false);
                }
            }
            ImGui.SameLine();
            using (ImRaii.Disabled(i == Plan.Modules.Count - 1 || Plan.Modules[i + 1].Definition.Order != m.Definition.Order))
            {
                if (UIMisc.IconButton(Dalamud.Interface.FontAwesomeIcon.ArrowDown, $"down{i}"))
                {
                    post += SwapModulesAction(i, true);
                }
            }
            ImGui.SameLine();
            var added = true;
            using (ImRaii.Disabled(disableRemove))
            {
                if (UIMisc.Checkbox(m.Definition.DisplayName, ref added))
                {
                    post += RemoveModuleAction(i);
                }
            }
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            {
                using var tooltip = ImRaii.Tooltip();
                if (tooltip.Alive)
                {
                    ImGui.TextUnformatted("Hold shift to remove");
                    UIRotationModule.DescribeModule(m.Type, m.Definition);
                }
            }
        }
        ImGui.Separator();
        foreach (var (mt, m) in RotationModuleRegistry.OrderedModules)
        {
            if (m.Definition.RelatedBossModule != null && m.Definition.RelatedBossModule != Plan.Encounter || !m.Definition.Classes[(int)Plan.Class] || Plan.Modules.Exists(pm => pm.Type == mt))
            {
                continue;
            }

            var added = false;
            if (UIMisc.Checkbox(m.Definition.DisplayName, ref added))
            {
                post += AddModuleAction(mt, m);
            }
            if (ImGui.IsItemHovered())
            {
                using var tooltip = ImRaii.Tooltip();
                if (tooltip.Alive)
                {
                    UIRotationModule.DescribeModule(mt, m.Definition);
                }
            }
        }
        post?.Invoke();
    }

    private void DrawColumnsPopup()
    {
        using var popup = ImRaii.Popup("columns");
        if (!popup)
        {
            return;
        }
        for (var i = 0; i < Plan.Modules.Count && i < _colsStrategy.Count; ++i)
        {
            using var sub = M3Menu.BeginSub($"##strategy_columns_{i}", Plan.Modules[i].Definition.DisplayName);
            if (sub.IsOpen)
            {
                foreach (var col in _colsStrategy[i])
                {
                    var visible = col.Width > 0;
                    if (UIMisc.Checkbox(col.Name, ref visible))
                    {
                        col.Width = visible ? _trackWidth : 0;
                    }
                }
            }
        }
    }

    public void SetPhaseDuration(int index, float duration)
    {
        var phase = _tree.Phases[index];
        duration = Math.Clamp(duration, 0, phase.MaxTime);
        while (Plan.PhaseDurations.Count <= index)
        {
            Plan.PhaseDurations.Add(_tree.Phases[Plan.PhaseDurations.Count].Duration);
        }
        Plan.PhaseDurations[index] = duration;
        phase.Duration = duration;
        ApplyTimingsToColumns();
        OnPlanChanged();
    }

    public void ApplyPhaseDurations(List<float> durations)
    {
        for (var i = 0; i < durations.Count && i < _tree.Phases.Count; ++i)
        {
            while (Plan.PhaseDurations.Count <= i)
            {
                Plan.PhaseDurations.Add(_tree.Phases[Plan.PhaseDurations.Count].Duration);
            }
            Plan.PhaseDurations[i] = Math.Clamp(durations[i], 0, _tree.Phases[i].MaxTime);
        }
        ApplyTimingsToColumns();
        OnPlanChanged();
    }

    private void ApplyTimingsToColumns()
    {
        if (!_syncTimings)
        {
            return;
        }
        _tree.ApplyTimings(Plan.PhaseDurations);
        Timeline.MaxTime = _tree.TotalMaxTime;
        foreach (var cols in _colsStrategy)
        {
            foreach (var col in cols)
            {
                col.UpdateAllElements();
            }
        }
        _colTarget.UpdateAllElements();
    }

    public void SetComparison(List<Replay.Action> actions, DateTime encStart)
    {
        _playerActions = actions;
        _encStart = encStart;
        Selection.Clear();
        SyncCreateImport();
    }

    public int AddStarterEntries()
    {
        var added = PlanTemplates.AddStarterEntries(Plan, _tree);
        if (added > 0)
        {
            Selection.Clear();
            SyncCreateImport();
            OnPlanChanged();
        }
        return added;
    }

    public string? ImportFromClipboard()
    {
        var plan = PlanShare.Decode(ImGui.GetClipboardText() ?? "", out var error);
        if (plan == null)
        {
            Service.Log($"Failed to import: {error}");
            return error;
        }
        if (plan.Class != Plan.Class || plan.Encounter != Plan.Encounter)
        {
            var message = $"That plan is for {plan.Class} {plan.Encounter.Name}, not {Plan.Class} {Plan.Encounter.Name}";
            Service.Log($"Failed to import: {message}");
            return message;
        }
        plan.Guid = Plan.Guid;
        Plan = plan;
        Selection.Clear();
        SyncCreateImport();
        OnPlanChanged();
        return null;
    }

    public void SyncCreateImport()
    {
        _syncing = true;
        List<Plan.Entry> targeting = [.. Plan.Targeting];
        for (var i = Plan.PhaseDurations.Count; i < _tree.Phases.Count; ++i)
        {
            Plan.PhaseDurations.Add(_tree.Phases[i].Duration);
        }

        if (_syncTimings)
        {
            _tree.ApplyTimings(Plan.PhaseDurations);
        }

        foreach (var cols in _colsStrategy)
        {
            foreach (var col in cols)
            {
                Columns.Remove(col);
            }
        }
        _colsStrategy.Clear();

        for (var i = 0; i < Plan.Modules.Count; ++i)
        {
            AddStrategyColumns(i);
        }

        while (_colTarget.Elements.Count > 0)
        {
            _colTarget.RemoveElement(0);
        }
        foreach (var o in targeting)
        {
            var state = _tree.Nodes.GetValueOrDefault(o.StateID);
            if (state != null)
            {
                _colTarget.AddElement(state, o.TimeSinceActivation, o.WindowLength, o.Disabled, (StrategyValueTrack)o.Value, o.ConditionType, o.ConditionParam);
            }
        }
        Plan.Targeting.Clear();
        Plan.Targeting.AddRange(targeting);
        _syncing = false;
        RefreshChecks();
    }

    public void Reset(Plan plan)
    {
        Plan = plan;
        Selection.Clear();
        SyncCreateImport();
        ApplyTimingsToColumns();
        _history.Clear();
        _historyIndex = -1;
        PushHistory(false);
        Modified = false;
    }

    public void HideEmptyTracks()
    {
        foreach (var cols in _colsStrategy)
        {
            foreach (var col in cols)
            {
                if (col.Elements.Count == 0)
                {
                    col.Width = 0;
                }
            }
        }
        if (_colTarget.Elements.Count == 0)
        {
            _colTarget.Width = 0;
        }
    }

    public void Undo()
    {
        if (CanUndo)
        {
            Restore(_history[--_historyIndex]);
        }
    }

    public void Redo()
    {
        if (CanRedo)
        {
            Restore(_history[++_historyIndex]);
        }
    }

    private void Restore(Plan snapshot)
    {
        var guid = Plan.Guid;
        Plan = snapshot.MakeClone();
        Plan.Guid = guid;
        Selection.Clear();
        SyncCreateImport();
        ApplyTimingsToColumns();
        Modified = true;
        _lastHistoryPush = default;
    }

    private void PushHistory(bool coalesce = true)
    {
        var now = DateTime.Now;
        if (coalesce && _historyIndex > 0 && _historyIndex == _history.Count - 1 && (now - _lastHistoryPush).TotalSeconds < 0.6)
        {
            _history[_historyIndex] = Plan.MakeClone();
        }
        else
        {
            if (_historyIndex < _history.Count - 1)
            {
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
            }
            _history.Add(Plan.MakeClone());
            if (_history.Count > 100)
            {
                _history.RemoveAt(0);
            }
            _historyIndex = _history.Count - 1;
        }
        _lastHistoryPush = now;
    }

    private void OnPlanChanged()
    {
        if (_syncing)
        {
            return;
        }
        Modified = true;
        PushHistory();
        RefreshChecks();
    }

    public void HandleShortcuts(Func<float?>? pasteTime = null)
    {
        if (ReadOnly || ImGui.GetIO().WantTextInput)
        {
            return;
        }
        var io = ImGui.GetIO();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z))
        {
            if (io.KeyShift)
            {
                Redo();
            }
            else
            {
                Undo();
            }
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Y))
        {
            Redo();
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.C))
        {
            CopySelection();
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.V))
        {
            PasteAtCursor(pasteTime);
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.D))
        {
            DuplicateSelection();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Delete))
        {
            DeleteSelection();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            Selection.Clear();
        }
    }

    public void CopySelection()
    {
        if (Selection.Count == 0)
        {
            return;
        }
        var clipboard = new List<ClipboardEntry>(Selection.Count);
        foreach (var s in Selection)
        {
            clipboard.Add(new(
                s.Track as ColumnPlannerTrackStrategy is { } st ? FindModuleType(st) : null,
                (s.Track as ColumnPlannerTrackStrategy)?.Config,
                s.Element.Value with { },
                s.Element.Window.TimeSinceGlobalStart(_tree),
                s.Element.WindowLength,
                s.Element.Disabled,
                s.Element.ConditionType,
                s.Element.ConditionParam));
        }
        _clipboard = clipboard;
    }

    private float ClipboardMinStart()
    {
        var min = float.MaxValue;
        foreach (var c in _clipboard)
        {
            min = Math.Min(min, c.Start);
        }
        return min;
    }

    public void PasteAtCursor(Func<float?>? pasteTime = null)
    {
        if (_clipboard.Count == 0)
        {
            return;
        }
        var minStart = ClipboardMinStart();
        if (pasteTime != null)
        {
            Paste(pasteTime() ?? minStart + 10);
            return;
        }
        var mouse = ImGui.GetMousePos();
        var tl = Timeline.ScreenClientTL;
        var overCanvas = mouse.X >= tl.X && mouse.Y >= tl.Y && mouse.Y <= tl.Y + Timeline.Height;
        Paste(overCanvas ? Timeline.ScreenCoordToTime(mouse.Y) : minStart + 10);
    }

    public void DuplicateSelection()
    {
        if (Selection.Count == 0)
        {
            return;
        }
        var offset = 5f;
        var start = float.MaxValue;
        foreach (var s in Selection)
        {
            offset = Math.Max(offset, s.Element.CooldownLength);
            start = Math.Min(start, s.Element.Window.TimeSinceGlobalStart(_tree));
        }
        CopySelection();
        Paste(start + offset);
    }

    private void Paste(float at)
    {
        var minStart = ClipboardMinStart();
        Selection.Clear();
        HashSet<ColumnPlannerTrack> touched = [];
        foreach (var c in _clipboard)
        {
            ColumnPlannerTrack? track = c.Config == null ? _colTarget : FindTrack(c.ModuleType, c.Config);
            if (track == null)
            {
                continue;
            }
            var start = Math.Clamp(at + c.Start - minStart, Timeline.MinTime, _tree.TotalMaxTime);
            var e = track.AddElementAt(start, c.Window, c.Value with { }, c.Disabled, c.Condition, c.ConditionParam);
            Selection.Add(new(track, e));
            touched.Add(track);
        }
        foreach (var t in touched)
        {
            t.Commit();
        }
    }

    public void DeleteSelection()
    {
        foreach (var s in Selection.ToArray())
        {
            s.Track.RemoveElement(s.Element);
        }
        Selection.Clear();
    }

    public void SetSelectionDisabled(bool disabled)
    {
        HashSet<ColumnPlannerTrack> touched = [];
        foreach (var s in Selection)
        {
            s.Element.Disabled = disabled;
            s.Track.UpdateElement(s.Element);
            touched.Add(s.Track);
        }
        foreach (var t in touched)
        {
            t.Commit();
        }
    }

    public float PressTimeFor(StateMachineTree.Node node)
    {
        var phaseStart = _tree.Phases[node.PhaseID].StartTime;
        return Math.Max(phaseStart + node.Time - PlanTemplates.LeadTime, phaseStart);
    }

    public ColumnPlannerTrack.Element AddForMechanic(ColumnPlannerTrackStrategy col, int option, StateMachineTree.Node node)
    {
        var hit = _tree.Phases[node.PhaseID].StartTime + node.Time;
        var start = PressTimeFor(node);
        var e = col.AddElementAt(start, Math.Max(hit - start, 0.5f), new StrategyValueTrack() { Option = option });
        if (col.Width <= 0)
        {
            col.Width = _trackWidth;
        }
        col.Commit();
        Selection.Clear();
        Selection.Add(new(col, e));
        return e;
    }

    public void RemoveElement(ColumnPlannerTrack track, ColumnPlannerTrack.Element e)
    {
        Selection.RemoveAll(s => s.Element == e);
        track.RemoveElement(e);
    }

    public void SelectElement(ColumnPlannerTrack track, ColumnPlannerTrack.Element e, bool additive) => OnSelect(track, e, additive);

    public bool IsSelected(ColumnPlannerTrack.Element e) => Selection.Exists(s => s.Element == e);

    public IReadOnlyList<List<ColumnPlannerTrackStrategy>> StrategyColumns => _colsStrategy;

    public string ModuleName(int index) => index < Plan.Modules.Count ? Plan.Modules[index].Definition.DisplayName : "";

    public void NotifyPlanChanged() => OnPlanChanged();

    public void SetPhaseBranch(int phase, int branch)
    {
        _phaseBranches[phase] = branch;
        RefreshChecks();
    }

    public void AddModule(Type type, RotationModuleRegistry.Entry md) => AddModuleAction(type, md)();

    public void RemoveModule(int index) => RemoveModuleAction(index)();

    public void SwapModules(int index, bool next) => SwapModulesAction(index, next)();

    public static bool IsTrackVisible(ColumnPlannerTrack track) => track.Width > 0;

    public void SetTrackVisible(ColumnPlannerTrack track, bool visible) => track.Width = visible ? _trackWidth : 0;

    public string? NodeIssue(StateMachineTree.Node node) => _uncovered.Contains(node) ? "No mitigation is planned to cover this mechanic" : null;

    private void RefreshChecks()
    {
        var issues = 0;
        foreach (var cols in _colsStrategy)
        {
            foreach (var col in cols)
            {
                col.UpdateIssues();
                foreach (var e in col.Elements)
                {
                    if (e.Issue != null)
                    {
                        ++issues;
                    }
                }
            }
        }
        _colTarget.UpdateIssues();
        IssueCount = issues;
        RecomputeCoverage();
    }

    private void RecomputeCoverage()
    {
        _uncovered.Clear();
        var hasParty = false;
        var hasPersonal = false;
        List<(float Start, float End, MitigationCatalog.Kind Kind)> windows = [];
        foreach (var cols in _colsStrategy)
        {
            foreach (var col in cols)
            {
                for (var oi = 1; oi < col.Config.Options.Count; ++oi)
                {
                    var opt = col.Config.Options[oi];
                    if (col.Level < opt.MinLevel || col.Level > opt.MaxLevel)
                    {
                        continue;
                    }
                    var kind = MitigationCatalog.Classify(col.Config, oi);
                    hasParty |= kind == MitigationCatalog.Kind.Party;
                    hasPersonal |= kind == MitigationCatalog.Kind.Personal;
                }
                foreach (var e in col.Elements)
                {
                    var kind = col.Kind(e);
                    if (kind == MitigationCatalog.Kind.None || !col.IsVisible(e))
                    {
                        continue;
                    }
                    var start = e.Window.TimeSinceGlobalStart(_tree);
                    windows.Add((start, start + Math.Max(e.Window.Duration, e.EffectLength), kind));
                }
            }
        }

        var tank = Plan.Class.GetRole() == Role.Tank;
        foreach (var (time, node) in PlanTemplates.Mechanics(_tree, _phaseBranches))
        {
            var hint = node.State.EndHint;
            var tankbuster = tank && (hint & StateMachine.StateHint.Tankbuster) != 0 && (hasPersonal || hasParty);
            var raidwide = (hint & StateMachine.StateHint.Raidwide) != 0 && hasParty;
            if (!tankbuster && !raidwide)
            {
                continue;
            }
            var covered = windows.Exists(w => w.Start <= time && time <= w.End && (tankbuster || w.Kind == MitigationCatalog.Kind.Party));
            if (!covered)
            {
                _uncovered.Add(node);
            }
        }
    }

    private float SnapTime(float t)
    {
        var best = t;
        var bestPx = 6f * ImGuiHelpers.GlobalScale;
        foreach (var (time, _) in PlanTemplates.Mechanics(_tree, _phaseBranches))
        {
            foreach (var candidate in (ReadOnlySpan<float>)[time, time - PlanTemplates.LeadTime])
            {
                var px = Math.Abs(Timeline.TimeDeltaToScreenDelta(candidate - t));
                if (px < bestPx)
                {
                    bestPx = px;
                    best = candidate;
                }
            }
        }
        return best;
    }

    private void WireTrack(ColumnPlannerTrack track)
    {
        track.ReadOnly = ReadOnly;
        track.Select = OnSelect;
        track.IsSelected = e => Selection.Exists(s => s.Element == e);
        track.SnapTime = SnapTime;
    }

    private void OnSelect(ColumnPlannerTrack track, ColumnPlannerTrack.Element? element, bool additive)
    {
        if (!additive)
        {
            Selection.Clear();
        }
        if (element == null)
        {
            return;
        }
        var index = Selection.FindIndex(s => s.Element == element);
        if (index < 0)
        {
            Selection.Add(new(track, element));
        }
        else if (additive)
        {
            Selection.RemoveAt(index);
        }
    }

    private Type? FindModuleType(ColumnPlannerTrackStrategy track)
    {
        for (var i = 0; i < _colsStrategy.Count; ++i)
        {
            if (_colsStrategy[i].Contains(track))
            {
                return Plan.Modules[i].Type;
            }
        }
        return null;
    }

    private ColumnPlannerTrackStrategy? FindTrack(Type? moduleType, StrategyConfigTrack config)
    {
        for (var i = 0; i < _colsStrategy.Count && i < Plan.Modules.Count; ++i)
        {
            if (Plan.Modules[i].Type != moduleType)
            {
                continue;
            }
            foreach (var col in _colsStrategy[i])
            {
                if (col.Config == config)
                {
                    return col;
                }
            }
        }
        return null;
    }

    private Action AddModuleAction(Type type, RotationModuleRegistry.Entry md) => () =>
    {
        var index = Plan.AddModule(type, md.Definition, md.Builder);
        AddStrategyColumns(index);
        OnPlanChanged();
    };

    private Action RemoveModuleAction(int index) => () =>
    {
        Plan.Modules.RemoveAt(index);
        foreach (var col in _colsStrategy[index])
        {
            Columns.Remove(col);
        }
        _colsStrategy.RemoveAt(index);
        Selection.RemoveAll(s => !Columns.Contains(s.Track));
        OnPlanChanged();
    };

    private Action SwapModulesAction(int i, bool next) => () =>
    {
        var j = next ? i + 1 : i - 1;
        var (colsFirst, colsSecond) = next ? (_colsStrategy[i], _colsStrategy[j]) : (_colsStrategy[j], _colsStrategy[i]);
        (Plan.Modules[i], Plan.Modules[j]) = (Plan.Modules[j], Plan.Modules[i]);
        (_colsStrategy[i], _colsStrategy[j]) = (_colsStrategy[j], _colsStrategy[i]);
        if (_colsStrategy[i].Count > 0 && _colsStrategy[j].Count > 0)
        {
            var iCol = Columns.IndexOf(colsFirst[0]);
            for (var k = 0; k < colsSecond.Count; ++k)
            {
                Columns[iCol++] = colsSecond[k];
            }
            for (var k = 0; k < colsFirst.Count; ++k)
            {
                Columns[iCol++] = colsFirst[k];
            }
        }
        OnPlanChanged();
    };

    private void AddStrategyColumns(int index)
    {
        var moduleInfo = BossModuleRegistry.FindByType(Plan.Encounter);
        var insertionPoint = FindInsertionPoint(index);
        List<ColumnPlannerTrackStrategy> cols = [];
        _colsStrategy.Insert(index, cols);
        var m = Plan.Modules[index];
        var uiOrder = new List<int>(m.Tracks.Count);
        for (var i = 0; i < m.Tracks.Count; ++i)
        {
            uiOrder.Add(i);
        }
        uiOrder.Sort((b, a) => m.Definition.Configs[a].UIPriority.CompareTo(m.Definition.Configs[b].UIPriority));

        foreach (var i in uiOrder)
        {
            if (m.Definition.Configs[i] is not StrategyConfigTrack config)
            {
                continue;
            }

            var validOptionCount = 0;
            for (var oi = 0; oi < config.Options.Count; ++oi)
            {
                var opt = config.Options[oi];
                if (Plan.Level >= opt.MinLevel && Plan.Level <= opt.MaxLevel)
                {
                    ++validOptionCount;
                }
            }
            if (validOptionCount <= 1)
            {
                continue;
            }

            var col = AddBefore(new ColumnPlannerTrackStrategy(Timeline, _tree, _phaseBranches, config, Plan.Level, moduleInfo, (StrategyValueTrack)m.Defaults[i]) { ModuleName = m.Definition.DisplayName }, insertionPoint);
            col.Width = config.UIPriority >= 0 || m.Tracks[i].Count > 0 ? _trackWidth : 0;
            col.NotifyModified = () => OnModifiedStrategy(m, i, col);
            WireTrack(col);
            foreach (var entry in m.Tracks[i])
            {
                var state = _tree.Nodes.GetValueOrDefault(entry.StateID);
                if (state != null)
                {
                    col.AddElement(state, entry.TimeSinceActivation, entry.WindowLength, entry.Disabled, entry.Value, entry.ConditionType, entry.ConditionParam);
                }
            }
            foreach (var a in _playerActions)
            {
                if (config.AssociatedActions.Contains(a.ID))
                {
                    col.AddHistoryEntryDot(_encStart, a.Timestamp, $"{a.ID} -> {ReplayUtils.ParticipantString(a.MainTarget, a.Timestamp)} #{a.GlobalSequence}", Colors.TextColor1).AddActionTooltip(a);
                }
            }
            col.UpdateIssues();
            cols.Add(col);
        }
    }

    private Timeline.Column FindInsertionPoint(int index)
    {
        for (; index < _colsStrategy.Count; ++index)
        {
            if (_colsStrategy[index].Count > 0)
            {
                return _colsStrategy[index][0];
            }
        }
        return _colTarget;
    }

    private void OnModifiedStrategy(Plan.Module mod, int index, ColumnPlannerTrackStrategy track)
    {
        mod.Defaults[index] = track.DefaultOverride;
        var entries = mod.Tracks[index];
        entries.Clear();
        foreach (var e in track.Elements)
        {
            AddEntry(entries, e);
        }
        OnPlanChanged();
    }

    private void OnModifiedTargets()
    {
        if (_syncing)
        {
            return;
        }
        Plan.Targeting.Clear();
        foreach (var e in _colTarget.Elements)
        {
            AddEntry(Plan.Targeting, e);
        }
        OnPlanChanged();
    }

    private static void AddEntry(List<Plan.Entry> list, ColumnPlannerTrack.Element elem)
        => list.Add(new(elem.Value with { }) { StateID = elem.Window.AttachNode.State.ID, TimeSinceActivation = elem.Window.Delay, WindowLength = elem.WindowLength, Disabled = elem.Disabled, ConditionParam = elem.ConditionParam, ConditionType = elem.ConditionType });
}

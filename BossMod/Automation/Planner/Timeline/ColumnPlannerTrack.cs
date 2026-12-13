using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;

namespace BossMod;

public abstract class ColumnPlannerTrack(Timeline timeline, StateMachineTree tree, List<int> phaseBranches, string name) : ColumnGenericHistory(timeline, tree, phaseBranches, name)
{
    public sealed class Element(Entry window, float windowLength, bool disabled, StrategyValue value, StrategyCondition condType, int condParam)
    {
        public Entry Window = window;
        public Entry? Effect;
        public Entry? Cooldown;
        public float WindowLength = windowLength;
        public float EffectLength;
        public float CooldownLength;
        public bool Disabled = disabled;
        public StrategyValue Value = value;
        public StrategyCondition ConditionType = condType;
        public int ConditionParam = condParam;
        public string? Issue;
        public float TotalVisualLength => Math.Max(EffectLength, Window.Duration + CooldownLength);
    }

    private sealed class EditState(Element element, bool editingEnd, float rawStart)
    {
        public Element Element = element;
        public bool EditingEnd = editingEnd;
        public float RawStart = rawStart;
    }

    public Action NotifyModified = () => { };
    public Action<ColumnPlannerTrack, Element?, bool>? Select;
    public Func<Element, bool>? IsSelected;
    public Func<float, float>? SnapTime;
    public bool ReadOnly;
    public List<Element> Elements = [];
    private EditState? _edit;

    public override void Draw()
    {
        if (!ReadOnly)
        {
            HandleInput();
        }

        DrawEntries();
        DrawOverlays();

        if (_edit != null)
        {
            HoverElement(_edit.Element);
        }
        else
        {
            var mousePos = ImGui.GetMousePos();
            if (ScreenPosInTrack(mousePos))
            {
                for (var ei = 0; ei < Elements.Count; ++ei)
                {
                    var e = Elements[ei];
                    if (ScreenPosInElement(mousePos, e))
                    {
                        HoverElement(e);
                    }
                }
            }
            DrawHover();
        }
    }

    private void HandleInput()
    {
        var lclickPos = ImGui.GetIO().MouseClickedPos[0];
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left) && ScreenPosInTrack(lclickPos))
        {
            if (_edit == null)
            {
                var toEdit = Elements.Find(e => ScreenPosInElement(lclickPos, e));
                if (toEdit == null)
                {
                    var (node, delay) = Tree.AbsoluteTimeToNodeAndDelay(Timeline.ScreenCoordToTime(lclickPos.Y), PhaseBranches);
                    toEdit = AddElement(node, delay, 0, false, GetDefaultValue(), default, 0);
                }
                var editingEnd = Math.Abs(lclickPos.Y - Timeline.TimeToScreenCoord(toEdit.Window.TimeSinceGlobalStart(Tree) + toEdit.Window.Duration)) < 5;
                _edit = new(toEdit, editingEnd, toEdit.Window.TimeSinceGlobalStart(Tree));
                if (_edit.EditingEnd)
                {
                    toEdit.WindowLength = toEdit.Window.Duration;
                }
                Select?.Invoke(this, toEdit, false);
            }

            var dt = Timeline.ScreenDeltaToTimeDelta(ImGui.GetIO().MouseDelta.Y);
            if (_edit.EditingEnd)
            {
                _edit.Element.WindowLength += dt;
            }
            else
            {
                _edit.RawStart += dt;
                var start = ImGui.GetIO().KeyAlt || SnapTime == null ? _edit.RawStart : SnapTime(_edit.RawStart);
                (_edit.Element.Window.AttachNode, _edit.Element.Window.Delay) = Tree.AbsoluteTimeToNodeAndDelay(start, PhaseBranches);
            }
            UpdateElement(_edit.Element);
        }
        else if (_edit != null)
        {
            var minTime = _edit.Element.Window.AttachNode.PhaseID == 0 && _edit.Element.Window.AttachNode.Predecessor == null ? Timeline.MinTime : 0;
            if (_edit.EditingEnd)
            {
                _edit.Element.WindowLength = Math.Max(MathF.Round(_edit.Element.WindowLength, 1), 0.1f);
            }
            else
            {
                _edit.Element.Window.Delay = Math.Max(MathF.Round(_edit.Element.Window.Delay, 1), minTime);
            }
            UpdateElement(_edit.Element);
            _edit = null;
            OnModified();
        }

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left) && ScreenPosInTrack(lclickPos))
        {
            Select?.Invoke(this, Elements.Find(e => ScreenPosInElement(lclickPos, e)), ImGui.GetIO().KeyCtrl);
        }

        var rclickPos = ImGui.GetIO().MouseClickedPos[1];
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right) && ScreenPosInTrack(rclickPos))
        {
            var clickedElemIndex = Elements.FindIndex(e => e != _edit?.Element && ScreenPosInElement(rclickPos, e));
            if (clickedElemIndex >= 0)
            {
                if (ImGui.IsKeyDown(ImGuiKey.ModShift))
                {
                    RemoveElement(clickedElemIndex);
                }
                else
                {
                    Elements[clickedElemIndex].Disabled ^= true;
                    UpdateElement(Elements[clickedElemIndex]);
                    OnModified();
                }
            }
        }
    }

    private void DrawOverlays()
    {
        var drawlist = ImGui.GetWindowDrawList();
        var x0 = Timeline.ColumnOffsetToScreenCoord(Width / 2 - 6);
        var x1 = Timeline.ColumnOffsetToScreenCoord(Width / 2 + 6);
        foreach (var e in Elements)
        {
            if (!IsEntryVisible(e.Window))
            {
                continue;
            }
            var t = e.Window.TimeSinceGlobalStart(Tree);
            var y0 = Timeline.TimeToScreenCoord(t);
            var y1 = Timeline.TimeToScreenCoord(t + Math.Max(e.Window.Duration, 0.2f));
            if (e.Issue != null)
            {
                drawlist.AddRect(new(x0, y0), new(x1, y1), Colors.TextColor2, 0, ImDrawFlags.None, 2);
            }
            if (IsSelected?.Invoke(e) ?? false)
            {
                drawlist.AddRect(new(x0 - 2, y0 - 2), new(x1 + 2, y1 + 2), Colors.TextColor1, 0, ImDrawFlags.None, 2);
            }
            DrawElementBadge(e, new(x0, y0));
        }
    }

    protected virtual void DrawElementBadge(Element e, Vector2 topLeft) { }

    public override void Update()
    {
        foreach (var e in Elements)
        {
            var fk = FilterKey(e);
            var visible = fk == null || Timeline.ActiveFilters.Contains(fk);
            e.Window.Visible = visible;
            e.Effect?.Visible = visible;
            e.Cooldown?.Visible = visible;
        }
    }

    public Element AddElement(StateMachineTree.Node attachNode, float delay, float windowLength, bool disabled, StrategyValue value, StrategyCondition condType, int condParam)
    {
        var w = new Entry(Entry.Type.Range, attachNode, delay, windowLength, "", Timeline.Colors.PlannerWindow[0]);
        Entries.Add(w);
        var e = new Element(w, windowLength, disabled, value, condType, condParam);
        Elements.Add(e);
        UpdateElement(e);
        return e;
    }

    public Element AddElementAt(float absoluteStart, float windowLength, StrategyValue value, bool disabled = false, StrategyCondition condType = default, int condParam = 0)
    {
        var (node, delay) = Tree.AbsoluteTimeToNodeAndDelay(absoluteStart, PhaseBranches);
        return AddElement(node, delay, windowLength, disabled, value, condType, condParam);
    }

    public void RemoveElement(int index)
    {
        var e = Elements[index];
        Entries.Remove(e.Window);
        if (e.Effect != null)
        {
            Entries.Remove(e.Effect);
        }
        if (e.Cooldown != null)
        {
            Entries.Remove(e.Cooldown);
        }
        if (_edit?.Element == e)
        {
            _edit = null;
        }
        Elements.RemoveAt(index);
        OnModified();
    }

    public void RemoveElement(Element e)
    {
        var index = Elements.IndexOf(e);
        if (index >= 0)
        {
            RemoveElement(index);
        }
    }

    public void UpdateAllElements()
    {
        foreach (var e in Elements)
        {
            UpdateElement(e);
        }
    }

    public void Commit() => OnModified();

    public bool IsVisible(Element e) => IsEntryVisible(e.Window);

    public virtual string Describe(Element e) => Name;

    protected abstract StrategyValueTrack GetDefaultValue();
    protected abstract void RefreshElement(Element e);
    protected abstract List<string> DescribeElement(Element e);

    protected virtual string? ElementIssue(Element e) => null;

    public void UpdateIssues()
    {
        var keyed = new List<(float Time, int Index, Element Element)>(Elements.Count);
        for (var i = 0; i < Elements.Count; ++i)
        {
            var e = Elements[i];
            if (!e.Disabled)
            {
                keyed.Add((e.Window.TimeSinceGlobalStart(Tree), i, e));
            }
        }
        keyed.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Index.CompareTo(b.Index));
        var sorted = new List<Element>(keyed.Count);
        foreach (var k in keyed)
        {
            sorted.Add(k.Element);
        }
        foreach (var e in Elements)
        {
            e.Issue = ElementIssue(e);
        }
        for (var i = 1; i < sorted.Count; ++i)
        {
            var prev = sorted[i - 1];
            var cur = sorted[i];
            if (prev.CooldownLength <= 0 || !SameBranch(prev, cur))
            {
                continue;
            }
            var early = prev.Window.TimeSinceGlobalStart(Tree) + prev.CooldownLength - cur.Window.TimeSinceGlobalStart(Tree);
            if (early > 0.05f)
            {
                cur.Issue ??= $"Used again {early:f1}s before its cooldown is ready (if the action has charges, this may be fine)";
            }
        }
    }

    private bool SameBranch(Element a, Element b) => IsEntryVisible(a.Window) && IsEntryVisible(b.Window);

    public string TimingSummary(Element e)
    {
        var press = e.Window.TimeSinceGlobalStart(Tree);
        var next = e.Window.AttachNode;
        var nextTime = Tree.Phases[next.PhaseID].StartTime + next.Time;
        var nextName = next.State.Name.Length > 0 ? next.State.Name : $"state {next.State.ID:X}";
        return $"Pressed {nextTime - press:f1}s before '{nextName}'{ColumnStateMachine.HintTags(next.State.EndHint)}";
    }

    protected bool ScreenPosInElement(Vector2 pos, Element e)
    {
        if (!IsEntryVisible(e.Window))
        {
            return false;
        }

        var tStart = e.Window.TimeSinceGlobalStart(Tree);
        var yMin = Timeline.TimeToScreenCoord(tStart);
        var yMax = Timeline.TimeToScreenCoord(tStart + e.TotalVisualLength);
        return pos.Y >= (yMin - 4) && pos.Y <= (yMax + 4);
    }

    public void UpdateElement(Element element)
    {
        if (element.Disabled)
        {
            element.Window.Color = Timeline.Colors.PlannerCooldown;
            element.EffectLength = 0;
            element.CooldownLength = 0;
        }
        else
        {
            RefreshElement(element);
        }

        var maxWindow = Math.Max(0, Tree.Phases[element.Window.AttachNode.PhaseID].Duration - element.Window.TimeSincePhaseStart());
        element.Window.Duration = Math.Min(element.WindowLength, maxWindow);

        var effectDuration = element.EffectLength - element.Window.Duration;
        if (effectDuration > 0)
        {
            if (element.Effect == null)
            {
                element.Effect = new Entry(Entry.Type.Range, element.Window.AttachNode, 0, 0, "", Timeline.Colors.PlannerEffect);
                Entries.Add(element.Effect);
            }
            element.Effect.AttachNode = element.Window.AttachNode;
            element.Effect.Delay = element.Window.Delay + element.Window.Duration;
            element.Effect.Duration = effectDuration;
        }
        else if (element.Effect != null)
        {
            Entries.Remove(element.Effect);
            element.Effect = null;
        }

        var cooldownDuration = element.CooldownLength - Math.Max(effectDuration, 0);
        if (cooldownDuration > 0)
        {
            if (element.Cooldown == null)
            {
                element.Cooldown = new Entry(Entry.Type.Range, element.Window.AttachNode, 0, 0, "", Timeline.Colors.PlannerCooldown);
                Entries.Add(element.Cooldown);
            }
            element.Cooldown.AttachNode = element.Window.AttachNode;
            element.Cooldown.Delay = element.Window.Delay + Math.Max(element.Window.Duration, element.EffectLength);
            element.Cooldown.Duration = cooldownDuration;
        }
        else if (element.Cooldown != null)
        {
            Entries.Remove(element.Cooldown);
            element.Cooldown = null;
        }
    }

    private void HoverElement(Element element)
    {
        var tStart = element.Window.TimeSinceGlobalStart(Tree);
        var tooltip = DescribeElement(element);
        if (element.ConditionType == StrategyCondition.AssignedRole)
        {
            tooltip.Add($"If: Role = {(PartyRolesConfig.Assignment)element.ConditionParam}");
        }
        tooltip.Add($"Press at: {tStart:f1}s ({element.Window.TimeSincePhaseStart():f1}s since phase start)");
        tooltip.Add(TimingSummary(element));
        tooltip.Add($"Window: {element.WindowLength:f1}s");
        if (element.Issue != null)
        {
            tooltip.Add($"Warning: {element.Issue}");
        }
        if (element.Disabled)
        {
            tooltip.Add("*** DISABLED *** (right-click to reenable, shift-right-click to delete)");
        }
        else if (!ReadOnly)
        {
            tooltip.Add("Click to select, drag to move, right-click to disable, shift-right-click to delete");
        }

        Timeline.AddTooltip(tooltip);
        Timeline.HighlightTime(tStart);
        Timeline.HighlightTime(tStart + element.Window.Duration);
        Timeline.HighlightTime(tStart + element.EffectLength);
        Timeline.HighlightTime(tStart + element.Window.Duration + element.CooldownLength);
    }

    private void OnModified()
    {
        UpdateIssues();
        NotifyModified();
        Timeline.UpdateFilters();
    }

    protected static string? FilterKey(Element e) => e.ConditionType switch
    {
        StrategyCondition.AssignedRole => $"Role = {(PartyRolesConfig.Assignment)e.ConditionParam}",
        _ => null
    };

    public override IEnumerable<string> GetSupportedFilters()
    {
        foreach (var e in Elements)
        {
            if (e.ConditionType != default)
            {
                yield return FilterKey(e)!;
            }
        }
    }
}

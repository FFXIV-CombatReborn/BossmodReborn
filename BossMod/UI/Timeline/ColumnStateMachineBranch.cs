namespace BossMod;

public sealed class ColumnStateMachineBranch(Timeline timeline, StateMachineTree tree, List<int> phaseBranches) : ColumnStateMachine(timeline, tree)
{
    public bool ShowPhaseLabels;

    private static string BranchLabel(int branch) => ((char)('A' + branch)).ToString();

    public override void Update() => Width = PixelsPerBranch;

    public override void Draw()
    {
        var phases = Tree.Phases;
        var drawlist = Dalamud.Bindings.ImGui.ImGui.GetWindowDrawList();
        for (var pi = 0; pi < phases.Count && pi < phaseBranches.Count; ++pi)
        {
            var phase = phases[pi];
            if (ShowPhaseLabels)
            {
                var start = Timeline.ColumnCoordsToScreenCoords(0, phase.StartTime);
                var label = phase.StartingNode.NumBranches > 1 ? $"{phase.Name} (branch {BranchLabel(phaseBranches[pi])})" : phase.Name;
                var labelSize = Dalamud.Bindings.ImGui.ImGui.CalcTextSize(label);
                drawlist.AddLine(start, start + new Vector2(Width, 0), Colors.TextColor13);
                drawlist.AddText(start + new Vector2(Math.Max(2, Width - labelSize.X - 4), -labelSize.Y - 1), Colors.TextColor13, label);
            }
            var branch = phaseBranches[pi];
            foreach (var node in phase.BranchNodes(branch))
            {
                if (node.Time >= phase.Duration)
                {
                    break;
                }

                DrawNode(node, true);
            }
        }
    }
}

using BossMod.Autorotation;

namespace BossMod;

public sealed class ColumnPlannerTrackTarget(Timeline timeline, StateMachineTree tree, List<int> phaseBranches, BossModuleRegistry.Info? moduleInfo) : ColumnPlannerTrack(timeline, tree, phaseBranches, "Target")
{
    public BossModuleRegistry.Info? ModuleInfo => moduleInfo;

    protected override StrategyValueTrack GetDefaultValue() => new();

    protected override void RefreshElement(Element e) => e.Window.Color = Timeline.Colors.PlannerWindow[0];

    protected override List<string> DescribeElement(Element e) => [
            $"Comment: {e.Value.Comment}",
            $"Target: {UIStrategyValue.PreviewTarget((StrategyValueTrack)e.Value, moduleInfo)}"
        ];
}

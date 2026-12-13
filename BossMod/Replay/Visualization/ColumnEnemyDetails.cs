using Dalamud.Bindings.ImGui;

namespace BossMod.Replays.Visualization;

// a set of columns describing various properties of a single enemy (casts, target, statuses, etc.)
public sealed class ColumnEnemyDetails : Timeline.ColumnGroup
{
    private readonly Replay.Participant _enemy;
    private readonly ColumnEnemyCasts _casts;
    private readonly ColumnActorStatuses _statuses;
    private readonly ColumnActorHP _hp;
    private readonly ColumnSeparator _separator;

    public bool AnyVisible => _casts.Visible || _statuses.Visible || _hp.Visible;

    public ColumnEnemyDetails(Timeline timeline, StateMachineTree tree, List<int> phaseBranches, Replay replay, Replay.Encounter enc, Replay.Participant enemy)
        : base(timeline)
    {
        //Name = ReplayUtils.ParticipantString(enemy);
        _enemy = enemy;
        _casts = Add(new ColumnEnemyCasts(timeline, tree, phaseBranches, replay, enc, enemy));
        _statuses = Add(new ColumnActorStatuses(timeline, tree, phaseBranches, replay, enc, enemy));
        _hp = Add(new ColumnActorHP(timeline, tree, phaseBranches, replay, enc, enemy));
        _separator = Add(new ColumnSeparator(timeline));
    }

    public void DrawConfig(UITree tree)
    {
        var startTime = _enemy.WorldExistence.Count > 0 ? _enemy.WorldExistence[0].Start : default;
        foreach (var n in tree.Node(ReplayUtils.ParticipantString(_enemy, startTime)))
        {
            DrawColumnToggle(_casts, "Casts");
            DrawColumnToggle(_hp, "HP");
            foreach (var _1 in tree.Node("Statuses"))
            {
                _statuses.DrawConfig(tree);
            }
        }
        _separator.Width = AnyVisible ? 1 : 0;
    }

    private void DrawColumnToggle(IToggleableColumn col, string name)
    {
        var visible = col.Visible;
        if (ImGui.Checkbox(name, ref visible))
        {
            col.Visible = visible;
        }
    }
}

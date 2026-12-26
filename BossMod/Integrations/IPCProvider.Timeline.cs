using BossMod.Autorotation;

namespace BossMod;

sealed partial class IPCProvider
{
    private sealed record class TimelineState(string Module, int PhaseIndex, string PhaseName, uint StateID, string StateName, string[] EndHints, float TimeSincePull, float TimeInPhase, float TimeInState,
        float Duration, float EndsIn);

    private readonly record struct UpcomingState(uint StateID, string Name, string[] EndHints, float Duration, float EndsIn);

    private void RegisterTimeline(PlanManager planner)
    {
        RegisterTransition("Timeline.NextRaidwideIn", StateMachine.StateHint.Raidwide);
        RegisterTransition("Timeline.NextTankbusterIn", StateMachine.StateHint.Tankbuster);
        RegisterTransition("Timeline.NextKnockbackIn", StateMachine.StateHint.Knockback);
        RegisterTransition("Timeline.NextDowntimeIn", StateMachine.StateHint.DowntimeStart);
        RegisterTransition("Timeline.NextDowntimeEndIn", StateMachine.StateHint.DowntimeEnd);
        RegisterTransition("Timeline.NextPositioningIn", StateMachine.StateHint.PositioningStart);
        RegisterTransition("Timeline.NextPositioningEndIn", StateMachine.StateHint.PositioningEnd);
        RegisterTransition("Timeline.NextVulnerableIn", StateMachine.StateHint.VulnerableStart);
        RegisterTransition("Timeline.NextVulnerableEndIn", StateMachine.StateHint.VulnerableEnd);

        Register("Timeline.IsDowntime", () => CurrentStateData(planner)?.Downtime.Active ?? false);
        Register("Timeline.IsPositioning", () => CurrentStateData(planner)?.Positioning.Active ?? false);
        Register("Timeline.IsVulnerable", () => CurrentStateData(planner)?.Vulnerable.Active ?? false);

        Register("Timeline.GetState", () =>
        {
            if (_bossmod.ActiveModule is not { StateMachine: { ActiveState: { } state } sm } module)
            {
                return null;
            }
            return ToJson(new TimelineState(TypeName(module), sm.ActivePhaseIndex, sm.ActivePhase?.Name ?? "", state.ID, state.Name, HintNames(state.EndHint), sm.TimeSinceActivation, sm.TimeSincePhaseEnter,
                sm.TimeSinceTransition, state.Duration, state.Duration - sm.TimeSinceTransition));
        });
        Register("Timeline.GetUpcoming", (float lookAheadSeconds) =>
        {
            List<UpcomingState> result = [];
            if (_bossmod.ActiveModule is { StateMachine: { ActiveState: not null } sm })
            {
                var start = -sm.TimeSinceTransition;
                for (var next = sm.ActiveState; next != null && start <= lookAheadSeconds; next = next.NextStates?.Length == 1 ? next.NextStates[0] : null)
                {
                    start += next.Duration;
                    result.Add(new(next.ID, next.Name, HintNames(next.EndHint), next.Duration, start));
                }
            }
            return ToJson(result);
        });
    }

    private void RegisterTransition(string name, StateMachine.StateHint hint) => Register(name, () => SecondsUntil(_bossmod.ActiveModule?.StateMachine.NextTransitionWithFlag(hint) ?? DateTime.MaxValue));

    private PlanExecution.StateData? CurrentStateData(PlanManager planner)
        => _bossmod.ActiveModule is { StateMachine.ActiveState: not null } module && planner.Planner is { } execution && execution.Module == module ? execution.FindCurrentStateData() : null;

    private static string[] HintNames(StateMachine.StateHint hints)
    {
        List<string> result = [];
        foreach (var hint in Enum.GetValues<StateMachine.StateHint>())
        {
            if (hint != StateMachine.StateHint.None && (hints & hint) != 0)
            {
                result.Add(hint.ToString());
            }
        }
        return [.. result];
    }
}

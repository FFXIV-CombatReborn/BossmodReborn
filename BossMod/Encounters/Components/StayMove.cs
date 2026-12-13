namespace BossMod.Components;

// component for mechanics that either require players to move or stay still
// priorities can be used to simplify implementation when e.g. status changes at different stages of the mechanic (eg if prep status is replaced with pyretic, we want to allow them to happen in any sequence)
public class StayMove(BossModule module, double maxTimeToShowHint = 1e3d) : BossComponent(module)
{
    public enum Requirement { None, Stay, Stay2, Move }
    public readonly struct PlayerState(Requirement requirement, DateTime activation, int priority = 0, DateTime finish = default)
    {
        public readonly Requirement Requirement = requirement;
        public readonly DateTime Activation = activation;
        public readonly DateTime Finish = finish;
        public readonly int Priority = priority;
    }

    public readonly PlayerState[] PlayerStates = new PlayerState[PartyState.MaxAllies];
    public readonly double MaxTimeToShowHint = maxTimeToShowHint;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        ref readonly var state = ref PlayerStates[slot];
        var moving = actor.Position != actor.PrevPosition || actor.PosRot.Y != actor.PrevPosRot.Y;
        switch (state.Requirement)
        {
            case Requirement.Stay:
                if (state.Activation <= WorldState.FutureTime(MaxTimeToShowHint))
                {
                    hints.Add("Stop everything!", moving || actor.CastInfo != null || actor.TargetID != default);
                }
                break;
            case Requirement.Stay2:
                if (state.Activation <= WorldState.FutureTime(MaxTimeToShowHint))
                {
                    hints.Add("Don't move!", moving);
                }
                break;
            case Requirement.Move:
                if (state.Activation <= WorldState.FutureTime(MaxTimeToShowHint))
                {
                    hints.Add("Move!", !moving);
                }
                break;

        }
        if (actor.IsDead && state.Requirement != Requirement.None)
        {
            PlayerStates[slot] = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        ref readonly var state = ref PlayerStates[slot];
        if (state.Activation == default)
        {
            return;
        }
        switch (state.Requirement)
        {
            case Requirement.Stay:
                hints.AddSpecialMode(AIHints.SpecialMode.Pyretic, state.Activation, state.Finish);
                break;
            case Requirement.Stay2:
                hints.AddSpecialMode(AIHints.SpecialMode.NoMovement, state.Activation, state.Finish);
                break;
            case Requirement.Move:
                hints.AddSpecialMode(AIHints.SpecialMode.Freezing, state.Activation, state.Finish);
                break;
        }
    }

    // update player state, if current priority is same or lower
    protected void SetState(int slot, ref readonly PlayerState state)
    {
        if (slot >= 0 && PlayerStates[slot].Priority <= state.Priority)
        {
            PlayerStates[slot] = state;
        }
    }

    protected void ClearState(int slot, int priority = int.MaxValue)
    {
        if (slot >= 0 && PlayerStates[slot].Priority <= priority)
        {
            PlayerStates[slot] = default;
        }
    }
}

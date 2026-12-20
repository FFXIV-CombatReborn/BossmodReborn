using BossMod.AI;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterMovement(AIHints hints, MovementOverride movement, AIManager ai)
    {
        var aiConfig = Service.Config.Get<AIConfig>();
        Register("Hints.ForceCancelCastMechanicAI", () => ai.Controller.ForceCancelCastMechanicAI);
        Register("Hints.ForceCancelCastOtherAI", () => ai.Controller.ForceCancelCastOtherAI);
        Register("Movement.IsMoving", () => hints.ForcedMovement != null || hints.HoldCasts);
        Register("Movement.IsMoveRequested", movement.IsMoveRequested);
        Register("AI.PauseMovement", (bool pause) => aiConfig.ForbidMovement = pause);
        Register("AI.NaviTargetPos", () =>
        {
            var pos = ai.Controller.NaviTargetPos;
            return pos.HasValue ? new Vector3(pos.Value.X, 0, pos.Value.Z) : (Vector3?)null;
        });
        Register("AI.IsNavigating", () => ai.Controller.NaviTargetPos != null);
        Register("AI.PlayerSpeed", () => ai.WorldState.Client.MoveSpeed);
        Register("AI.GetMovementMode", () => aiConfig.EffectiveMovementMode.ToString());
        Register("AI.IsMovementModeOverridden", () => aiConfig.MovementModeOverride != null);
        Register("AI.SetMovementModeOverride", (string mode) =>
        {
            if (!Enum.TryParse<AIMovementMode>(mode, true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return false;
            }

            aiConfig.MovementModeOverride = parsed;
            return true;
        });
        Register("AI.ClearMovementModeOverride", () =>
        {
            if (aiConfig.MovementModeOverride == null)
            {
                return false;
            }

            aiConfig.MovementModeOverride = null;
            return true;
        });
    }
}

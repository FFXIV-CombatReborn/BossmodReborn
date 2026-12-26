using BossMod.AI;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterMovement(AIHints hints, MovementOverride movement, AIManager ai)
    {
        var config = Service.Config;
        var aiConfig = config.Get<AIConfig>();
        var pause = AISetting(nameof(AIConfig.ForbidMovement));
        var mode = AISetting(nameof(AIConfig.MovementMode));

        Register("Movement.IsMoving", () => hints.ForcedMovement != null || hints.HoldCasts);
        Register("Movement.IsMoveRequested", movement.IsMoveRequested);
        Register("Hints.ForceCancelCastMechanicAI", () => ai.Controller.ForceCancelCastMechanicAI);
        Register("Hints.ForceCancelCastOtherAI", () => ai.Controller.ForceCancelCastOtherAI);

        Register("AI.IsEnabled", () => ai.Beh != null);
        Register("AI.SetEnabled", (bool enabled) =>
        {
            if (enabled == (ai.Beh != null))
            {
                return false;
            }
            AIControls.SetEnabled(ai, enabled);
            return true;
        }, true);
        Register("AI.GetStatus", () => AIControls.ShortStatus(ai));
        Register("AI.GetFollowedID", () => ai.Beh != null ? ai.WorldState.Party.Members[ai.MasterSlot].InstanceId : 0ul);
        Register("AI.Follow", (ulong playerID) =>
        {
            var slot = ai.WorldState.Party.FindSlot(playerID);
            if (slot is < 0 or >= PartyState.MaxPartySize || ai.WorldState.Party[slot] == null)
            {
                return false;
            }
            ai.SwitchToFollow(slot);
            return true;
        }, true);

        Register("AI.IsMovementPaused", () => aiConfig.ForbidMovement);
        Register("AI.PauseMovement", (bool paused) => paused ? config.SetTemporary(_caller, pause, true) : config.ClearTemporary(_caller, pause), true);
        Register("AI.GetMovementMode", () => aiConfig.MovementMode.ToString());
        Register("AI.IsMovementModeOverridden", () => config.OverrideOwner(mode) != null);
        Register("AI.SetMovementModeOverride", (string? name) => Enum.TryParse<AIMovementMode>(name, true, out var parsed) && Enum.IsDefined(parsed) && config.SetTemporary(_caller, mode, parsed), true);
        Register("AI.ClearMovementModeOverride", () => config.ClearTemporary(_caller, mode), true);

        Register("AI.IsNavigating", () => ai.Controller.NaviTargetPos != null);
        Register("AI.NaviTargetPos", () => ai.Controller.NaviTargetPos?.ToVec3(Player?.PosRot.Y ?? 0f));
        Register("AI.NaviLeeway", () => ai.Controller.NaviLeewaySeconds);
        Register("AI.ForceMovementIn", () => ai.ForceMovementIn);
        Register("AI.PlayerSpeed", () => ai.WorldState.Client.MoveSpeed);

        ConfigSetting AISetting(string field) => config.TryGetSetting(aiConfig, GeneratedConfigMetadata.Get<AIConfig>().FieldsByName[field], out var setting) ? setting : throw new InvalidOperationException($"Missing AI setting {field}");
    }
}

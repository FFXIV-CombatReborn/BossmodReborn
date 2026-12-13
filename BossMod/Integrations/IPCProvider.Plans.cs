using BossMod.Autorotation;
using System.Text.Json;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterPlans(BossModuleManager bossmod, PlanManager autorotation)
    {
        // Cooldown Planner IPC endpoints for external plugin integration (RSR)
        // returns a JSON-serialized array of PlanExecution.PlannedAction entries, resolved along the currently active plan branch
        Register("Plan.GetUpcomingActions", (float lookAheadSeconds) =>
        {
            var planner = autorotation.Planner;
            if (planner == null || autorotation.BossModPressesPlannedActions)
            {
                return "[]";
            }

            var actions = planner.GetUpcomingPlannedActions(bossmod.WorldState, autorotation.PlayerSlot, lookAheadSeconds);
            return JsonSerializer.Serialize(actions);
        });

        // push notification: fired whenever the active plan changes
        var plannedActionsChangedProvider = Service.PluginInterface.GetIpcProvider<object>("BossMod.Plan.ActionsChanged");
        void OnPlannedActionsChanged() => plannedActionsChangedProvider.SendMessage();
        autorotation.PlannedActionsChanged += OnPlannedActionsChanged;
        _disposeActions += () => autorotation.PlannedActionsChanged -= OnPlannedActionsChanged;
    }
}

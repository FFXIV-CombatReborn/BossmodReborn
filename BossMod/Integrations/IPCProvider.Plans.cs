using BossMod.Autorotation;

namespace BossMod;

sealed partial class IPCProvider
{
    private sealed record class PlanDescription(string Guid, string Name, string ModuleType, Class Class, int Level, PlanExecutor Executor, bool Selected);

    private void RegisterPlans(PlanManager planner)
    {
        var plans = planner.Plans;
        Register("Plan.GetUpcomingActions", (float lookAheadSeconds) => planner.Planner is { } execution && !planner.PlanSuspended && !planner.BossModPressesPlannedActions
            ? ToJson(execution.GetUpcomingPlannedActions(_bossmod.WorldState, planner.PlayerSlot, lookAheadSeconds)) : "[]");
        Register("Plan.IsExecutedByBossMod", () => planner.BossModPressesPlannedActions);

        var actionsChanged = Event("Plan.ActionsChanged");
        planner.PlannedActionsChanged += actionsChanged;
        _unregister.Add(() => planner.PlannedActionsChanged -= actionsChanged);

        Register("Plan.IsSuspended", () => planner.PlanSuspended);
        Register("Plan.GetSuspendReason", () => planner.SuspendReason);
        Register("Plan.SetSuspended", (bool suspended) => SetPlanSuspended(planner, suspended), true);

        Register("Plan.GetActive", () => planner.Planner?.Plan is { } plan ? ToJson(Describe(plan, true)) : null);
        Register("Plan.GetAll", (string? moduleType, uint classJob) =>
        {
            List<PlanDescription> result = [];
            if (FindPlanList(plans, moduleType, classJob, out _) is { } list)
            {
                for (var i = 0; i < list.Plans.Count; ++i)
                {
                    result.Add(Describe(list.Plans[i], i == list.SelectedIndex));
                }
            }
            return ToJson(result);
        });
        Register("Plan.Get", (string? guid) => FindPlan(plans, guid) is { } plan ? PlanShare.EncodeJson(plan) : null);
        Register("Plan.Select", (string? moduleType, uint classJob, string? guid) =>
        {
            if (FindPlanList(plans, moduleType, classJob, out var module) is not { } list)
            {
                return false;
            }

            var index = string.IsNullOrEmpty(guid) ? -1 : list.Plans.FindIndex(p => p.Guid == guid);
            if (index < 0 && !string.IsNullOrEmpty(guid))
            {
                return false;
            }

            if (index != list.SelectedIndex)
            {
                list.SelectedIndex = index;
                plans.ModifyManifest(module!, (Class)classJob);
            }
            return true;
        }, true);
        Register("Plan.Import", (string? serialized, bool select) =>
        {
            if (serialized == null || PlanShare.Decode(serialized, out _) is not { } plan)
            {
                return null;
            }

            var list = plans.GetPlans(plan.Encounter, plan.Class);
            if (list.Plans.Exists(p => p.Name == plan.Name))
            {
                plan.Name = $"{plan.Name} (imported)";
            }
            plans.ModifyPlan(null, plan);
            if (select)
            {
                list.SelectedIndex = list.Plans.IndexOf(plan);
                plans.ModifyManifest(plan.Encounter, plan.Class);
            }
            return plan.Guid;
        }, true);
        Register("Plan.Delete", (string? guid) =>
        {
            if (FindPlan(plans, guid) is not { } plan)
            {
                return false;
            }

            plans.ModifyPlan(plan, null);
            return true;
        }, true);
    }

    private bool SetPlanSuspended(PlanManager planner, bool suspended)
    {
        if (planner.PlanSuspended == suspended)
        {
            return false;
        }

        if (suspended)
        {
            planner.Suspend($"Suspended by {_caller}");
        }
        else
        {
            planner.PlanSuspended = false;
        }
        return true;
    }

    private static PlanDescription Describe(Plan plan, bool selected) => new(plan.Guid, plan.Name, plan.Encounter.FullName ?? plan.Encounter.Name, plan.Class, plan.Level, plan.Executor, selected);

    private static PlanDatabase.PlanList? FindPlanList(PlanDatabase plans, string? moduleType, uint classJob, out Type? module)
    {
        module = moduleType != null ? BossModuleRegistry.FindByTypeName(moduleType)?.ModuleType : null;
        var cls = ParseClass(classJob);
        return module != null && cls != Class.None ? plans.GetPlans(module, cls) : null;
    }

    private static Plan? FindPlan(PlanDatabase plans, string? guid)
    {
        if (string.IsNullOrEmpty(guid))
        {
            return null;
        }

        foreach (var classes in plans.Plans.Values)
        {
            foreach (var list in classes.Values)
            {
                if (list.Plans.Find(p => p.Guid == guid) is { } plan)
                {
                    return plan;
                }
            }
        }
        return null;
    }
}

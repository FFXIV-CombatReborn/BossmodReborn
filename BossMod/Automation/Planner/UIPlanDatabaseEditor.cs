using Dalamud.Bindings.ImGui;
using RebornMaterial;

namespace BossMod.Autorotation;

public sealed class UIPlanDatabaseEditor
{
    public static System.IO.DirectoryInfo? ReplayDirectory;

    // utility: draw combo that allows selecting a plan from a list; used in variety of contexts
    public static int DrawPlanCombo(PlanDatabase.PlanList list, int selected, string label)
    {
        var index = selected >= 0 && selected < list.Plans.Count ? selected + 1 : 0;
        if (M3Widgets.Combo($"###{label}", ref index, list.Plans.Count + 1, i => i == 0 ? "<none>" : list.Plans[i - 1].Name, 150 * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale))
        {
            selected = index - 1;
        }

        var split = label.IndexOf("##", StringComparison.Ordinal);
        var display = split >= 0 ? label[..split] : label;
        if (display.Length > 0)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(display);
        }

        return selected;
    }

    public static void StartPlanEditor(PlanDatabase db, Plan plan, StateMachine sm)
    {
        _ = new RebornUI.PlanEditorWindow(db, plan, sm);
    }

    public static void StartPlanEditor(PlanDatabase db, Plan plan)
    {
        var m = BossModuleRegistry.CreateModuleForConfigPlanning(plan.Encounter);
        if (m != null)
        {
            StartPlanEditor(db, plan, m.StateMachine);
        }
    }
}

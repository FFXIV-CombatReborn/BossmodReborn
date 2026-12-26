using Dalamud.Bindings.ImGui;

namespace BossMod.Dawntrail.Savage.M06SSugarRiot;

[ConfigKey("encounter.m06ssugarriot")]
[ConfigDisplay(Order = 0x110, Parent = typeof(DawntrailConfig))]
public sealed class M06SSugarRiotConfig() : ConfigNode
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector (NA/EU)")]
        Hector,
        [PropertyDisplay("Toxic Friends (NA/EU)")]
        Toxic,
        [PropertyDisplay("Game8 (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR,
        [PropertyDisplay("Latte")]
        Latte
    }

    public enum WTFDIGAdds
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Cleavemaxxing (NA/EU)")]
        Cleave,
        [PropertyDisplay("Game8 (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR,
        [PropertyDisplay("Hector/Toxic")]
        Toxic,
        [PropertyDisplay("Latte")]
        Latte,
        [PropertyDisplay("Yukizuri")]
        Yukizuri
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/72/m6s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG Adds", depends: nameof(UseWTFDIG))]
    public WTFDIGAdds WTFDIGAddsStrategy = WTFDIGAdds.Default;

    public WTFDIGAdds Adds => WTFDIGAddsStrategy != WTFDIGAdds.Default ? WTFDIGAddsStrategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Game8 => WTFDIGAdds.Game8,
        WTFDIGStrat.MR => WTFDIGAdds.MR,
        WTFDIGStrat.Latte => WTFDIGAdds.Latte,
        _ => WTFDIGAdds.Cleave
    };

    [PropertyDisplay("Enable custom priority list", tooltip: "If disabled the add phase priority list below will not be used.")]
    public bool EnablePriorityList = true;

    [PropertyDisplay("Add phase target priorities (from highest to lowest)")]
    [PropertyStringOrder(["Sugar Riot", "Mu P1", "Yan P1", "Gimme Cat P1", "Mu P2", "Feather Ray NW", "Feather Ray NE", "Yan P3", "Gimme Cat P3", "Jabberwock P3",
        "Feather Ray SW", "Feather Ray SE", "Mu P4", "Gimme Cat P4", "Jabberwock P4", "Yan P4"])]
    public int[] AddsPriorityOrder = [15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0];

    public override void DrawCustom(UITree tree, WorldState ws)
    {
        foreach (var field in GeneratedConfigMetadata.Get(this).Fields)
        {
            var labelAttr = field.Display;
            var reorderAttr = field.StringOrder;
            if (labelAttr == null || reorderAttr == null || field.FieldType != typeof(int[]))
            {
                continue;
            }

            var indices = (int[]?)field.Getter(this);
            var values = reorderAttr.Values;
            if (indices == null || indices.Length != values.Length)
            {
                continue;
            }

            ImGui.TextUnformatted(labelAttr.Label + ":");
            var lenI = indices.Length;
            for (var i = 0; i < lenI; ++i)
            {
                var str = values[indices[i]];
                ImGui.PushID(i);

                if (UIMisc.IconButton(Dalamud.Interface.FontAwesomeIcon.ArrowUp, $"###up{i}") && i > 0)
                {
                    (indices[i - 1], indices[i]) = (indices[i], indices[i - 1]);
                    Modified.Fire();
                }

                ImGui.SameLine();
                if (UIMisc.IconButton(Dalamud.Interface.FontAwesomeIcon.ArrowDown, $"###down{i}") && i < indices.Length - 1)
                {
                    (indices[i + 1], indices[i]) = (indices[i], indices[i + 1]);
                    Modified.Fire();
                }
                ImGui.SameLine();
                ImGui.TextUnformatted(str);
                ImGui.PopID();
            }
        }
    }
}

using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Stormblood.Ultimate.UCOB;

[ConfigKey("encounter.ucob")]
[ConfigDisplay(Order = 0x200, Parent = typeof(StormbloodConfig))]
public sealed class UCOBConfig() : ConfigNode()
{
    [PropertyDisplay("Use NAUR strats (naurffxiv.com/ultimate/ucob)", tooltip: "Overrides the settings below with NAUR: tanks and one healer out of the first Fireball stack for LB, THMR quickmarch spots (G1 left: MT/H1/M1/R1, G2 right: OT/H2/M2/R2), Heavensfall towers R1-R4 under Nael then CW, L1-L4 CCW. The same quickmarch spots drive Heavensfall dives, Tenstrike and Grand Octet. In the adds phase the phys ranged (by job) takes the west neurolink hatch, the caster flexes. Needs party roles to be assigned.")]
    public bool UseNAUR;

    [PropertyDisplay("P1 Fireball 1: hint tanks and one healer to stay out of the stack", separator: true)]
    public bool P1Fireball1LBHints = true;

    [PropertyDisplay("P3 Quickmarch/Heavensfall Trio: safespot assignments (assuming bahamut is relative north/up, group L goes left; L1/R1 closest to bosses)")]
    [GroupDetails(["L1", "L2", "L3", "L4", "R1", "R2", "R3", "R4"])]
    [GroupPreset("Hector: THMR", [0, 4, 1, 5, 2, 6, 3, 7])]
    [GroupPreset("LPDU: HTTH/RMMR", [1, 2, 0, 3, 5, 6, 4, 7])]
    public GroupAssignmentUnique P3QuickmarchTrioAssignments = new() { Assignments = [0, 4, 1, 5, 2, 6, 3, 7] };

    [PropertyDisplay("P3 Heavensfall Trio: tower priority, CW starting from nael")]
    [GroupDetails(["0", "1", "2", "3", "4", "5", "6", "7"])]
    [GroupPreset("Hector: THMR, G1 CCW, G2 CW", [7, 0, 6, 1, 5, 2, 4, 3])]
    public GroupAssignmentUnique P3HeavensfallTrioTowers = new() { Assignments = [7, 0, 6, 1, 5, 2, 4, 3] };

    [SectionStart("AI-only settings")]
    [PropertyDisplay("P1: players assigned to soak Plummet (for LB)", renderer: typeof(RolesRenderer))]
    public BitMask P1PlummetTargets = new();

    public bool Fireball1LBHints => UseNAUR || P1Fireball1LBHints;
    public GroupAssignmentUnique QuickmarchTrioAssignments => UseNAUR ? UCOBNaur.Quickmarch : P3QuickmarchTrioAssignments;
    public GroupAssignmentUnique HeavensfallTrioTowers => UseNAUR ? UCOBNaur.HeavensfallTowers : P3HeavensfallTrioTowers;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1Fireball1LBHints) or nameof(P3QuickmarchTrioAssignments) or nameof(P3HeavensfallTrioTowers) => false,
        _ => true
    };
}

public sealed class RolesRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var cfg = (UCOBConfig)node;

        if (attrs.Tooltip.Length > 0)
        {
            UIMisc.HelpMarker(attrs.Tooltip);
            ImGui.SameLine();
        }

        var modified = false;

        foreach (var _ in tree.Node(attrs.Label, false))
        {
            using (ImRaii.PushIndent())
            {
                for (var i = 2; i < 8; ++i)
                {
                    var assignment = (PartyRolesConfig.Assignment)i;
                    var isChecked = cfg.P1PlummetTargets[i];
                    if (UIMisc.Checkbox($"{assignment}###plummet{i}", ref isChecked))
                    {
                        if (isChecked)
                        {
                            cfg.P1PlummetTargets.Set(i);
                        }
                        else
                        {
                            cfg.P1PlummetTargets.Clear(i);
                        }
                        modified = true;
                    }
                    if (i < 7)
                    {
                        ImGui.SameLine();
                    }
                }
            }
        }

        return modified;
    }
}

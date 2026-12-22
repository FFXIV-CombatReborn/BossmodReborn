namespace BossMod.Shadowbringers.Ultimate.TEA;

public sealed class GroupAssignmentFourUnique : GroupAssignment
{
    public static GroupAssignmentFourUnique Default()
    {
        var r = new GroupAssignmentFourUnique();
        r[PartyRolesConfig.Assignment.M1] = 3;
        r[PartyRolesConfig.Assignment.M2] = 2;
        r[PartyRolesConfig.Assignment.R1] = 1;
        r[PartyRolesConfig.Assignment.R2] = 0;
        r[PartyRolesConfig.Assignment.MT] = r[PartyRolesConfig.Assignment.OT] = r[PartyRolesConfig.Assignment.H1] = r[PartyRolesConfig.Assignment.H2] = 4;
        return r;
    }

    public override bool Validate()
    {
        var assigned = new int[5];

        for (var i = 0; i < (int)PartyRolesConfig.Assignment.Unassigned; ++i)
        {
            if (Assignments[i] >= 0)
            {
                ++assigned[Assignments[i]];
            }
        }

        // TODO: implement doll skip, i don't know what people do with dolls there
        //if (assigned.Sum() == 0)
        //    return true;

        return assigned[0] == 1 && assigned[1] == 1 && assigned[2] == 1 && assigned[3] == 1;
    }
}

[ConfigKey("encounter.tea")]
[ConfigDisplay(Order = 0x200, Parent = typeof(ShadowbringersConfig))]
public sealed class TEAConfig() : ConfigNode()
{
    [PropertyDisplay("Use NAUR strats (Elinabin, naurffxiv.com/ultimate/tea)", tooltip: "Overrides the assignment settings below with NAUR: dolls M1 SW / M2 SE / R1 NW / R2 NE, limit cut W->NE for 1/2/5/6, nisi pairs MT-M1 / OT-R2 / H1-R1 / H2-M2, FFA far tethers in Temporal Stasis (BJ side wall, CC side marker), tanks + Shared Sentence left of True Heart in Inception, H1 south / H2 north Alpha Sword baits, plus position hints for the P1 proteans and the P2 opening clock, missile/mine baits and Super Jump. G1 is MT/H1/M1/R1. Needs party roles to be assigned.")]
    public bool UseNAUR;

    [PropertyDisplay("P1: Doll assignments (middle tornado = relative south)", separator: true)]
    [GroupDetails(["NW", "NE", "SE", "SW", "Ignore"])]
    [GroupPreset("NA standard", [4, 4, 4, 4, 3, 2, 1, 0])]
    //[GroupPreset("Ignore dolls", [4, 4, 4, 4, 4, 4, 4, 4])]
    public GroupAssignmentFourUnique P1DollAssignments = GroupAssignmentFourUnique.Default();

    [PropertyDisplay("P1: Mark other players' dolls as forbidden", tooltip: "Requires a valid configuration for 'Doll assignments' (the text must not be yellow).\n\nWill prevent you from attacking with a cast if you have 'Use custom queueing' enabled in the Action Tweaks settings.\n\nIf necessary, you can use actions on forbidden targets by pressing the action twice quickly.")]
    public bool P1DollPullSafety = true;

    public enum P2Intermission
    {
        [PropertyDisplay("Don't show any hints")]
        None,

        [PropertyDisplay("Always show W->NE hints")]
        AlwaysFirst,

        [PropertyDisplay("W->NE for 1/2/5/6, E->SW for 3/4/7/8")]
        FirstForOddPairs,
    }

    [PropertyDisplay("Intermission: safespot hints")]
    public P2Intermission P2IntermissionHints = P2Intermission.FirstForOddPairs;

    [PropertyDisplay("P2: nisi pair assignments")]
    [GroupDetails(["Pair 1", "Pair 2", "Pair 3", "Pair 4"])]
    [GroupPreset("Melee together", [0, 1, 2, 3, 0, 1, 2, 3])]
    [GroupPreset("DD CCW", [0, 2, 1, 3, 1, 0, 2, 3])]
    public GroupAssignmentDDSupportPairs P2NisiPairs = GroupAssignmentDDSupportPairs.DefaultMeleeTogether();

    public GroupAssignmentFourUnique DollAssignments => UseNAUR ? TEANaur.Dolls : P1DollAssignments;
    public P2Intermission IntermissionHints => UseNAUR ? P2Intermission.FirstForOddPairs : P2IntermissionHints;
    public GroupAssignmentDDSupportPairs NisiPairs => UseNAUR ? TEANaur.NisiPairs : P2NisiPairs;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1DollAssignments) or nameof(P2IntermissionHints) or nameof(P2NisiPairs) => false,
        _ => true
    };
}

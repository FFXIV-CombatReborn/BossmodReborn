namespace BossMod.Stormblood.Ultimate.UWU;

[ConfigDisplay(Order = 0x210, Parent = typeof(StormbloodConfig))]
public sealed class UWUConfig() : ConfigNode()
{
    [PropertyDisplay("Beyond Limits puddle assignments")]
    [GroupDetails(["Garuda", "Ifrit", "Titan"])]
    [GroupPreset("H1 -> R2 -> M1", [-1, -1, 0, -1, 2, -1, -1, 1])]
    public GroupAssignment3 BeyondLimits = new() { Assignments = [-1, -1, 0, -1, 2, -1, -1, 1] };

    [PropertyDisplay("P1: Thermal Low cleanse order")]
    [GroupDetails(["1", "2", "3"])]
    [GroupPreset("M1 -> M2 -> OT", [-1, 2, -1, -1, 0, 1, -1, -1])]
    public GroupAssignment3 P1Friction = new() { Assignments = [-1, 2, -1, -1, 0, 1, -1, -1] };

    [PropertyDisplay("P1: Show hints for fast awaken (during Friction)")]
    public bool P1FastAwaken;

    [PropertyDisplay("Show fixed location for Mistral Song 2")]
    public bool P1MistralSongFixedLocation = true;

    [PropertyDisplay("Mistral Song 2 location X")]
    [PropertySlider(80, 120, Speed = 0.1f)]
    public float P1MistralSongX = 107f;

    [PropertyDisplay("Mistral Song 2 location Z")]
    [PropertySlider(80, 120, Speed = 0.1f)]
    public float P1MistralSongZ = 107f;

    [PropertyDisplay("P1: Mistral Song 2 strategy")]
    public MistralSong2Strategy P1MistralSong2 = MistralSong2Strategy.NA;

    public enum MistralSong2Strategy
    {
        [PropertyDisplay("NA: MT takes the first sister clockwise from north, OT the other, party stacks SE")]
        NA,

        [PropertyDisplay("Party outranges both sisters")]
        Outrange,
    }

    [PropertyDisplay("P1: Mesohigh east interceptor", tooltip: "Needs to have one Thermal Low stack; falls back to any DPS with one stack")]
    public PartyRolesConfig.Assignment P1MesohighEast = PartyRolesConfig.Assignment.R2;

    [PropertyDisplay("P2: Infernal Nail kill order")]
    public NailKillOrder P2NailOrder = NailKillOrder.ZNails;

    public enum NailKillOrder
    {
        [PropertyDisplay("Z nails (NA): far pair first, close pair last, intercardinal before cardinal")]
        ZNails,

        [PropertyDisplay("Any order")]
        Any,
    }

    [PropertyDisplay("Titan gaols priorities (close < far)")]
    [GroupDetails(["0", "1", "2", "3", "4", "5", "6", "7"])]
    public GroupAssignmentUnique P3GaolPriorities = DefaultGaolPriorities();

    // D1 > D2 > ST > D3 > D4 > H1 > H2 (JP macro naming: D1/D2 melee, D3 ranged, D4 caster); MT last
    private static GroupAssignmentUnique DefaultGaolPriorities()
    {
        GroupAssignmentUnique r = new();
        r[PartyRolesConfig.Assignment.M1] = 0;
        r[PartyRolesConfig.Assignment.M2] = 1;
        r[PartyRolesConfig.Assignment.OT] = 2;
        r[PartyRolesConfig.Assignment.R1] = 3;
        r[PartyRolesConfig.Assignment.R2] = 4;
        r[PartyRolesConfig.Assignment.H1] = 5;
        r[PartyRolesConfig.Assignment.H2] = 6;
        r[PartyRolesConfig.Assignment.MT] = 7;
        return r;
    }

    [PropertyDisplay("Titan gaols: use head markers 1-3 (automarker) when present", tooltip: "Falls back to the priorities above")]
    public bool P3GaolsUseSigns = true;

    [PropertyDisplay("Ultima primal summon: eruption baiters")]
    public EruptionBaiters P4EruptionBaiters = EruptionBaiters.R1R2;

    public enum EruptionBaiters
    {
        [PropertyDisplay("R1 + R2 (NA)")]
        R1R2,

        [PropertyDisplay("H2 + R1")]
        H2R1,
    }

    [PropertyDisplay("Ultimate Annihilation: orb soaks")]
    public AnnihilationOrbs P4AnnihilationOrbs = AnnihilationOrbs.Orbs2211;

    public enum AnnihilationOrbs
    {
        [PropertyDisplay("2-2-1-1: both tanks soak orbs 1-2, MT soaks 3-4")]
        Orbs2211,

        [PropertyDisplay("2-2-2-2: both tanks soak every orb")]
        Orbs2222,
    }

    [PropertyDisplay("Aetheric Boom: orb soaks")]
    public AethericBoomOrbs P5AethericBoom = AethericBoomOrbs.Standard;

    public enum AethericBoomOrbs
    {
        [PropertyDisplay("Standard (NA): party SE > NE, tanks SW > NW")]
        Standard,

        [PropertyDisplay("Tank booms: party SE, MT SW > NW, OT NE > NW")]
        TankBooms,
    }

    [PropertyDisplay("AI: use limit breaks", tooltip: "Caster, healer and melee LB3 in the intermission by the Beyond Limits holders, tank LB3 on Ultima")]
    public bool AutoLimitBreaks = false;
}

// exactly one role assigned to each of three groups, everyone else unassigned
public sealed class GroupAssignment3 : GroupAssignment
{
    public override bool Validate()
    {
        Span<int> counts = stackalloc int[3];
        counts.Clear();
        var len = Assignments.Length;
        for (var i = 0; i < len; ++i)
        {
            var group = Assignments[i];
            if (group is < -1 or > 2)
            {
                return false;
            }
            if (group >= 0)
            {
                ++counts[group];
            }
        }
        return counts[0] == 1 && counts[1] == 1 && counts[2] == 1;
    }
}

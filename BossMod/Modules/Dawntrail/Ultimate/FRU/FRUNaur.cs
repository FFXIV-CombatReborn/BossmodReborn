namespace BossMod.Dawntrail.Ultimate.FRU;

static class FRUNaur
{
    public static readonly GroupAssignmentUnique Clocks = new() { Assignments = [0, 2, 6, 4, 5, 3, 7, 1] };
    public static readonly GroupAssignmentUnique UtopianSkyInitialSpots = new() { Assignments = [0, 1, 6, 4, 5, 3, 7, 2] };
    public static readonly GroupAssignmentUnique FallOfFaithLightParty = new() { Assignments = [3, 4, 1, 6, 2, 5, 0, 7] };
    public static readonly GroupAssignmentUnique FallOfFaithRole = new() { Assignments = [2, 3, 0, 1, 4, 5, 6, 7] };
    public static readonly GroupAssignmentUnique Explosions = new() { Assignments = [0, 1, 2, 4, 5, 6, 7, 3] };
    public static readonly GroupAssignmentUnique DiamondDustCardinals = new() { Assignments = [0, 1, 3, 2, 7, 6, 4, 5] };
    public static readonly GroupAssignmentLightParties LightParties = GroupAssignmentLightParties.DefaultLightParties();
    public static readonly GroupAssignmentUnique LightRampant = new() { Assignments = [2, 3, 0, 1, 6, 7, 4, 5] };
    public static readonly GroupAssignmentUnique IntermissionClocks = new() { Assignments = [0, 2, 5, 3, 6, 4, 7, 1] };
    public static readonly GroupAssignmentDDSupportPairs UltimateRelativity = new() { Assignments = [2, 3, 1, 0, 2, 3, 1, 0] };
    public static readonly GroupAssignmentUnique Apocalypse = GroupAssignmentUnique.DefaultRoles();
    public static readonly GroupAssignmentUnique CrystallizeTimeClaws = new() { Assignments = [2, 0, 3, 1, 4, 6, 5, 7] };
    public static readonly GroupAssignmentUnique PolarizingStrikes = new() { Assignments = [0, 4, 3, 7, 1, 5, 2, 6] };

    public static bool IsGroup1(PartyRolesConfig.Assignment assignment) => assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;
    public static bool IsSupport(PartyRolesConfig.Assignment assignment) => assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;

    public static PartyRolesConfig.Assignment Assignment(BossModule module, int slot)
        => slot is >= 0 and < PartyState.MaxPartySize ? Service.Config.Get<PartyRolesConfig>()[module.Raid.Members[slot].ContentId] : PartyRolesConfig.Assignment.Unassigned;

    public static string Direction(WDir offset)
    {
        if (offset == default)
        {
            return "center";
        }

        var index = (int)MathF.Round(Angle.FromDirection(offset).Deg / 45f) & 7;
        return index switch
        {
            0 => "S (C)",
            1 => "SE (3)",
            2 => "E (B)",
            3 => "NE (2)",
            4 => "N (A)",
            5 => "NW (1)",
            6 => "W (D)",
            _ => "SW (4)"
        };
    }

    public static string ClockSpot(int clockspot) => clockspot switch
    {
        0 => "N (A)",
        1 => "NE (2)",
        2 => "E (B)",
        3 => "SE (3)",
        4 => "S (C)",
        5 => "SW (4)",
        6 => "W (D)",
        7 => "NW (1)",
        _ => "?"
    };

    public static void DrawSpot(MiniArena arena, WPos pos) => arena.ZoneCircleOutline(pos, 1f, Colors.Safe);
}

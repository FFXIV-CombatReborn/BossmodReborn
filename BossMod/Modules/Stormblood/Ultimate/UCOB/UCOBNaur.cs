namespace BossMod.Stormblood.Ultimate.UCOB;

static class UCOBNaur
{
    public static readonly GroupAssignmentUnique Quickmarch = new() { Assignments = [0, 4, 1, 5, 2, 6, 3, 7] };
    public static readonly GroupAssignmentUnique HeavensfallTowers = new() { Assignments = [7, 0, 6, 1, 5, 2, 4, 3] };

    public static PartyRolesConfig.Assignment PhysRangedAssignment(PartyState party, PartyRolesConfig.Assignment[] assignments)
    {
        var r1Phys = false;
        var r2Phys = false;
        for (var i = 0; i < assignments.Length; ++i)
        {
            var isPhys = party[i]?.Class.GetClassCategory() == ClassCategory.PhysRanged;
            if (assignments[i] == PartyRolesConfig.Assignment.R1)
            {
                r1Phys = isPhys;
            }
            else if (assignments[i] == PartyRolesConfig.Assignment.R2)
            {
                r2Phys = isPhys;
            }
        }
        return r2Phys && !r1Phys ? PartyRolesConfig.Assignment.R2 : PartyRolesConfig.Assignment.R1;
    }
}

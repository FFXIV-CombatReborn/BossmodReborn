namespace BossMod.Stormblood.Ultimate.UWU;

static class UWUNaur
{
    public static readonly GroupAssignment3 Friction = new() { Assignments = [-1, 2, -1, -1, 0, 1, -1, -1] };

    public static PartyRolesConfig.Assignment CasterAssignment(PartyState party)
    {
        var assignments = Service.Config.Get<PartyRolesConfig>().AssignmentsPerSlot(party);
        var r1Caster = false;
        var r2Caster = false;
        for (var i = 0; i < assignments.Length; ++i)
        {
            var isCaster = party[i]?.Class.GetClassCategory() == ClassCategory.Caster;
            if (assignments[i] == PartyRolesConfig.Assignment.R1)
            {
                r1Caster = isCaster;
            }
            else if (assignments[i] == PartyRolesConfig.Assignment.R2)
            {
                r2Caster = isCaster;
            }
        }
        return r2Caster && !r1Caster ? PartyRolesConfig.Assignment.R2 : PartyRolesConfig.Assignment.R1;
    }

    public static GroupAssignment3 BeyondLimits(PartyState party)
    {
        var caster = CasterAssignment(party);
        return new() { Assignments = [-1, -1, 0, -1, 2, -1, caster == PartyRolesConfig.Assignment.R1 ? 1 : -1, caster == PartyRolesConfig.Assignment.R2 ? 1 : -1] };
    }
}

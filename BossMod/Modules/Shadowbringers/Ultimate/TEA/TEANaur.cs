namespace BossMod.Shadowbringers.Ultimate.TEA;

static class TEANaur
{
    public static readonly GroupAssignmentFourUnique Dolls = new() { Assignments = [4, 4, 4, 4, 3, 2, 0, 1] };
    public static readonly GroupAssignmentDDSupportPairs NisiPairs = new() { Assignments = [0, 1, 2, 3, 0, 3, 2, 1] };

    public static PartyRolesConfig.Assignment Assignment(BossModule module, int slot)
        => slot is >= 0 and < PartyState.MaxPartySize ? Service.Config.Get<PartyRolesConfig>()[module.Raid.Members[slot].ContentId] : PartyRolesConfig.Assignment.Unassigned;
}

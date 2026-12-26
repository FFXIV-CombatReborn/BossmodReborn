namespace BossMod;

sealed partial class IPCProvider
{
    private readonly record struct PartyMember(int Slot, ulong ContentID, ulong ID, string Name, Class Class, PartyRolesConfig.Assignment Assignment);

    private void RegisterParty()
    {
        var roles = Service.Config.Get<PartyRolesConfig>();
        var party = _bossmod.WorldState.Party;
        Register("PartyRoles.GetAll", () =>
        {
            List<PartyMember> result = [];
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                ref var m = ref party.Members[i];
                if (m.IsValid())
                {
                    result.Add(new(i, m.ContentId, m.InstanceId, party[i]?.Name ?? "", party[i]?.Class ?? Class.None, roles[m.ContentId]));
                }
            }
            return ToJson(result);
        });
        Register("PartyRoles.Get", (ulong contentID) => roles[contentID].ToString());
        Register("PartyRoles.Set", (ulong contentID, string? assignment) =>
        {
            if (contentID == 0 || !Enum.TryParse<PartyRolesConfig.Assignment>(assignment, true, out var role) || !Enum.IsDefined(role))
            {
                return false;
            }

            if (roles[contentID] == role)
            {
                return true;
            }

            if (role == PartyRolesConfig.Assignment.Unassigned)
            {
                roles.Assignments.Remove(contentID);
            }
            else
            {
                roles.Assignments[contentID] = role;
            }
            roles.Modified.Fire();
            return true;
        }, true);
        Register("PartyRoles.AutoAssign", () =>
        {
            if (Player == null)
            {
                return false;
            }

            roles.AutoAssignRoles(party);
            return true;
        }, true);

        var cooldowns = _bossmod.RaidCooldowns;
        Register("RaidCooldowns.NextDamageBuffIn", cooldowns.NextDamageBuffIn2);
        Register("RaidCooldowns.DamageBuffLeft", () => Player is { } player ? cooldowns.DamageBuffLeft(player, _bossmod.WorldState.Actors.Find(player.TargetID)) : 0f);
    }
}

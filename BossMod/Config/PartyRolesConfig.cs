using System.Text.Json;

namespace BossMod;

[ConfigDisplay(Name = "Party roles assignment", Order = 2)]
public class PartyRolesConfig : ConfigNode
{
    public enum Assignment { MT, OT, H1, H2, M1, M2, R1, R2, Unassigned }

    [PropertyDisplay("Automatically assign roles on zone change")]
    public bool AutoAssignOnDutyEnter = true;

    [PropertyDisplay("Preferred auto-assigned role", tooltip: "Used only when roles are auto-assigned, either with the auto-assign button or on zone change. If your job fits this role, auto-assign prefers to give it to you; otherwise roles are assigned as usual.")]
    public Assignment PreferredAutoAssignedRole = Assignment.Unassigned;

    public Dictionary<ulong, Assignment> Assignments = [];

    private static readonly Class[] _defaultMainTankPriority = [Class.WAR, Class.PLD, Class.DRK, Class.GNB];
    private static readonly Class[] _defaultOffTankPriority = [Class.GNB, Class.DRK, Class.PLD, Class.WAR];

    public Class[] MainTankPriority = [.. _defaultMainTankPriority];
    public Class[] OffTankPriority = [.. _defaultOffTankPriority];

    public Assignment this[ulong contentID] => contentID != 0 ? Assignments.GetValueOrDefault(contentID, Assignment.Unassigned) : Assignment.Unassigned;

    // return either array of assigned roles per party slot (if each role is assigned exactly once) or empty array (if assignments are invalid)
    public Assignment[] AssignmentsPerSlot(PartyState party)
    {
        var counts = new int[(int)Assignment.Unassigned];
        var res = Utils.MakeArray(PartyState.MaxPartySize, Assignment.Unassigned);
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var r = this[party.Members[i].ContentId];
            if (r == Assignment.Unassigned)
            {
                return [];
            }

            if (counts[(int)r]++ > 0)
            {
                return [];
            }

            res[i] = r;
        }
        return res;
    }

    // return either array of party slots per assigned role (if each role is assigned exactly once) or empty array (if assignments are invalid)
    public int[] SlotsPerAssignment(PartyState party)
    {
        var res = Utils.MakeArray((int)Assignment.Unassigned, PartyState.MaxPartySize);
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var r = this[party.Members[i].ContentId];
            if (r == Assignment.Unassigned)
            {
                return [];
            }

            if (res[(int)r] != PartyState.MaxPartySize)
            {
                return [];
            }

            res[(int)r] = i;
        }
        return res;
    }

    // return array of effective roles per party slot
    public Role[] EffectiveRolePerSlot(PartyState party)
    {
        var res = new Role[PartyState.MaxPartySize];
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            res[i] = this[party.Members[i].ContentId] switch
            {
                Assignment.MT or Assignment.OT => Role.Tank,
                Assignment.H1 or Assignment.H2 => Role.Healer,
                Assignment.M1 or Assignment.M2 => Role.Melee,
                Assignment.R1 or Assignment.R2 => Role.Ranged,
                _ => party[i]?.Role ?? Role.None
            };
        }
        return res;
    }

    public void AutoAssignRoles(PartyState party)
    {
        List<Candidate> members = [];
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            ref var m = ref party.Members[i];
            if (m.ContentId == 0)
            {
                continue;
            }

            Assignments.Remove(m.ContentId);
            if (party[i] is { } actor)
            {
                members.Add(new(m.ContentId, i, actor.Class, actor.Role));
            }
        }

        var preference = BuildPreferredAutoAssignContext(party, members);

        List<Candidate> tanks = [];
        List<Candidate> healers = [];
        List<Candidate> melee = [];
        List<Candidate> ranged = [];

        var countMembers = members.Count;
        for (var i = 0; i < countMembers; ++i)
        {
            var member = members[i];
            if (preference.ForceMeleePromotion && member.ContentId == preference.PlayerContentId)
            {
                melee.Add(member);
            }
            else if (member.Role == Role.Tank)
            {
                tanks.Add(member);
            }
            else if (member.Role == Role.Healer)
            {
                healers.Add(member);
            }
            else if (member.Role == Role.Melee)
            {
                melee.Add(member);
            }
            else if (member.Role == Role.Ranged)
            {
                ranged.Add(member);
            }
        }

        OrderTanksForAssignment(tanks);
        PlayerToPreferredSlot(tanks, preference, Assignment.MT, Assignment.OT);
        AssignRolesRespectingPreference(tanks, preference, Assignment.MT, Assignment.OT);

        healers.Sort(static (a, b) => ComparePriority(GetHealerPriority(a.Job), GetHealerPriority(b.Job), a, b));
        PlayerToPreferredSlot(healers, preference, Assignment.H1, Assignment.H2);
        AssignRolesRespectingPreference(healers, preference, Assignment.H1, Assignment.H2);

        ranged.Sort(static (a, b) => ComparePriority(GetRangedPriority(a.Job), GetRangedPriority(b.Job), a, b));

        var playerStaysRanged = preference.HasPreference && preference.Preference is Assignment.R1 or Assignment.R2;
        while (melee.Count < 2 && ranged.Count > 2)
        {
            var index = PickRangedForMelee(ranged, playerStaysRanged ? preference.PlayerContentId : 0);
            if (index < 0)
            {
                break;
            }
            melee.Add(ranged[index]);
            ranged.RemoveAt(index);
        }

        PlayerToPreferredSlot(melee, preference, Assignment.M1, Assignment.M2);
        PlayerToPreferredSlot(ranged, preference, Assignment.R1, Assignment.R2);

        AssignRolesRespectingPreference(melee, preference, Assignment.M1, Assignment.M2);
        AssignRolesRespectingPreference(ranged, preference, Assignment.R1, Assignment.R2);

        Modified.Fire();
    }

    private readonly record struct Candidate(ulong ContentId, int Slot, Class Job, Role Role);

    private readonly record struct PreferredAutoAssignContext(bool HasPreference, ulong PlayerContentId, Assignment Preference, bool ForceMeleePromotion);

    private static int ComparePriority(int priorityA, int priorityB, in Candidate a, in Candidate b)
    {
        var cmp = priorityA.CompareTo(priorityB);
        return cmp != 0 ? cmp : a.Slot.CompareTo(b.Slot);
    }

    private static int PickRangedForMelee(List<Candidate> ranged, ulong keepContentId)
    {
        var count = ranged.Count;
        for (var i = 0; i < count; ++i)
        {
            var r = ranged[i];
            if (r.Job == Class.RDM && r.ContentId != keepContentId)
            {
                return i;
            }
        }
        for (var i = count - 1; i >= 0; --i)
        {
            if (ranged[i].ContentId != keepContentId)
            {
                return i;
            }
        }
        return -1;
    }

    private PreferredAutoAssignContext BuildPreferredAutoAssignContext(PartyState party, List<Candidate> members)
    {
        var pref = PreferredAutoAssignedRole;
        var prefFamily = GetRoleFamilyForPreferredAssignment(pref);
        if (prefFamily == null)
        {
            return default;
        }

        var playerCid = party.Members[PartyState.PlayerSlot].ContentId;
        if (playerCid == default)
        {
            return default;
        }

        var playerIdx = members.FindIndex(m => m.ContentId == playerCid);
        if (playerIdx < 0)
        {
            return default;
        }

        var playerEntry = members[playerIdx];

        var rangedCount = 0;
        var meleeCount = 0;
        var memberCount = members.Count;
        for (var i = 0; i < memberCount; ++i)
        {
            var role = members[i].Role;
            if (role == Role.Ranged)
            {
                ++rangedCount;
            }
            else if (role == Role.Melee)
            {
                ++meleeCount;
            }
        }

        var forceMeleePromotion = playerEntry.Role == Role.Ranged
            && pref is Assignment.M1 or Assignment.M2
            && rangedCount >= 3
            && meleeCount < 2;

        if (playerEntry.Role != prefFamily && !forceMeleePromotion)
        {
            return default;
        }

        return new PreferredAutoAssignContext(true, playerCid, pref, forceMeleePromotion);
    }

    private static Role? GetRoleFamilyForPreferredAssignment(Assignment a) => a switch
    {
        Assignment.MT or Assignment.OT => Role.Tank,
        Assignment.H1 or Assignment.H2 => Role.Healer,
        Assignment.M1 or Assignment.M2 => Role.Melee,
        Assignment.R1 or Assignment.R2 => Role.Ranged,
        _ => null
    };

    private static void PlayerToPreferredSlot(List<Candidate> roleFamily, PreferredAutoAssignContext preference, Assignment primary, Assignment secondary)
    {
        if (!preference.HasPreference)
        {
            return;
        }

        int targetIndex;
        if (preference.Preference == primary)
        {
            targetIndex = 0;
        }
        else if (preference.Preference == secondary)
        {
            targetIndex = 1;
        }
        else
        {
            return;
        }

        var currentIndex = roleFamily.FindIndex(m => m.ContentId == preference.PlayerContentId);
        if (currentIndex < 0 || targetIndex >= roleFamily.Count || currentIndex == targetIndex)
        {
            return;
        }

        var entry = roleFamily[currentIndex];
        roleFamily.RemoveAt(currentIndex);
        roleFamily.Insert(targetIndex, entry);
    }

    private void AssignRolesRespectingPreference(List<Candidate> roleFamily, PreferredAutoAssignContext preference, Assignment primary, Assignment secondary)
    {
        if (roleFamily.Count == 0)
        {
            return;
        }

        if (roleFamily.Count == 1)
        {
            var playerWantsSecondary = preference.HasPreference
                && preference.Preference == secondary
                && roleFamily[0].ContentId == preference.PlayerContentId;
            Assignments[roleFamily[0].ContentId] = playerWantsSecondary ? secondary : primary;
            return;
        }

        Assignments[roleFamily[0].ContentId] = primary;
        Assignments[roleFamily[1].ContentId] = secondary;
    }

    private void OrderTanksForAssignment(List<Candidate> tanks)
    {
        if (tanks.Count < 2)
        {
            return;
        }

        var mainOrder = MainTankPriority;
        var offOrder = OffTankPriority;
        tanks.Sort((a, b) => ComparePriority(GetTankPriority(a.Job, mainOrder), GetTankPriority(b.Job, mainOrder), a, b));
        var mt = tanks[0];
        tanks.RemoveAt(0);

        tanks.Sort((a, b) => ComparePriority(GetTankPriority(a.Job, offOrder), GetTankPriority(b.Job, offOrder), a, b));
        tanks.Insert(0, mt);
    }

    private static int GetTankPriority(Class job, Class[] order)
    {
        var canonical = job switch
        {
            Class.MRD => Class.WAR,
            Class.GLA => Class.PLD,
            _ => job
        };
        var idx = Array.IndexOf(order, canonical);
        return idx >= 0 ? idx : 99;
    }

    private static int GetHealerPriority(Class job) => job switch
    {
        Class.WHM or Class.CNJ => 1,
        Class.AST => 2,
        Class.SCH => 3,
        Class.SGE => 4,
        _ => 99
    };

    private static int GetRangedPriority(Class job) => job switch
    {
        // R1 priority: MCH > BRD > DNC > casters
        Class.MCH => 1,
        Class.BRD or Class.ARC => 2,
        Class.DNC => 3,
        // casters
        Class.BLM or Class.THM => 4,
        Class.SMN or Class.ACN => 5,
        Class.RDM => 6,
        Class.PCT => 7,
        Class.BLU => 8,
        _ => 99
    };

    public override void Deserialize(JsonElement j, JsonSerializerOptions ser)
    {
        base.Deserialize(j, ser);
        MainTankPriority = NormalizeTankPriority(MainTankPriority, _defaultMainTankPriority);
        OffTankPriority = NormalizeTankPriority(OffTankPriority, _defaultOffTankPriority);
        Assignments.Remove(0);
    }

    private static Class[] NormalizeTankPriority(Class[]? order, Class[] defaults)
    {
        List<Class> result = [with(defaults.Length)];
        if (order != null)
        {
            foreach (var job in order)
            {
                if (Array.IndexOf(defaults, job) >= 0 && !result.Contains(job))
                {
                    result.Add(job);
                }
            }
        }
        foreach (var job in defaults)
        {
            if (!result.Contains(job))
            {
                result.Add(job);
            }
        }
        return [.. result];
    }
}

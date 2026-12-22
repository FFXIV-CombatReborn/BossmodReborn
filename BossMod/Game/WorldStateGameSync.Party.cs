using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.Interop;

namespace BossMod;

sealed partial class WorldStateGameSync
{
    private unsafe void UpdateParty()
    {
        var replay = Service.Condition[ConditionFlag.DutyRecorderPlayback];
        var group = GroupManager.Instance()->GetGroup(replay);

        // update party members
        var playerMember = UpdatePartyPlayer(replay, group);
        UpdatePartyNormal(group, playerMember);
        UpdatePartyAlliance(group);
        UpdatePartyNPCs();

        // update limit break
        var lb = LimitBreakController.Instance();
        if (_ws.Party.LimitBreakCur != lb->CurrentUnits || _ws.Party.LimitBreakMax != lb->BarUnits)
        {
            _ws.Execute(new PartyState.OpLimitBreakChange(lb->CurrentUnits, lb->BarUnits));
        }
    }

    // returns player contentID
    private unsafe ulong UpdatePartyPlayer(bool recorderPlaybackMode, GroupManager.Group* group)
    {
        // in worldstate, player is always in slot #0
        // in game, there are several considerations:
        // - PlayerState contains character data as long as player is logged in; in playback mode, it contains actual logged-in player rather than replay's POV
        // - objecttable entry #0 is always a player; in playback mode, it contains POV object; however, sometimes that object can be non-existent (eg during zone transitions)
        // - group manager contains player's entry at arbitrary position; it can be set before player's object is created, and it's not present while solo
        var player = PartyState.EmptySlot;

        var pc = (Character*)GameObjectManager.Instance()->Objects.IndexSorted[0].Value;
        if (pc != null && !pc->IsCharacter())
        {
            Service.Log($"[WSG] Object #0 is not a character, this should never happen");
            pc = null;
        }

        if (!recorderPlaybackMode)
        {
            // in normal mode, the primary data source is playerstate
            var ui = UIState.Instance();
            if (ui->PlayerState.IsLoaded)
            {
                var inCutscene = Service.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Service.Condition[ConditionFlag.WatchingCutscene78] || Service.Condition[ConditionFlag.Occupied33] || Service.Condition[ConditionFlag.BetweenAreas] || Service.Condition[ConditionFlag.OccupiedInQuestEvent];
                player = new(ui->PlayerState.ContentId, ui->PlayerState.EntityId, inCutscene);
                if (pc != null && (pc->ContentId != player.ContentId || pc->EntityId != player.InstanceId))
                {
                    Service.Log($"[WSG] Object #0 is valid ({pc->AccountId:X}.{pc->ContentId:X}, {pc->EntityId:X8} '{pc->NameString}') but different from playerstate ({player})");
                }
            }
            else
            {
                // player not logged in, just do some sanity checks
                if (pc != null)
                {
                    Service.Log($"[WSG] Object #0 is valid ({pc->AccountId:X}.{pc->ContentId:X}, {pc->EntityId:X8} '{pc->NameString}') while player is not logged in");
                }

                if (group != null && group->MemberCount > 0)
                {
                    Service.Log($"[WGS] Group is non-empty while player is not logged in");
                }
            }
        }
        else
        {
            // in playback mode, the primary data source is object #0
            if (pc != null)
            {
                player = new(pc->ContentId, pc->EntityId, false);
            }
            // else: just assume there's no player for now...
        }

        // in duty support, GetPartyMemberByEntityId returns null, even for the player ID
        var member = player.InstanceId != default ? group->GetPartyMemberByEntityId((uint)player.InstanceId) : null;

        if (member != null)
        {
            player.InCutscene |= (member->Flags & 0x10) != default;
        }

        UpdatePartySlot(PartyState.PlayerSlot, player);
        return member == null ? player.ContentId : member->ContentId;
    }

    private unsafe void UpdatePartyNormal(GroupManager.Group* group, ulong playerContentId)
    {
        if (group == null)
        {
            return;
        }
        var members = _ws.Party.Members.AsSpan();
        // first iterate over previous members, search for match in game state, and reconcile differences - update or remove
        for (var i = PartyState.PlayerSlot + 1; i < PartyState.MaxPartySize; ++i)
        {
            ref var m = ref members[i];
            var cid = m.ContentId;
            if (cid != 0ul)
            {
                // clear the current POV's previous slot after a replay viewpoint change, so the former POV can be added below
                var member = cid == playerContentId ? null : group->GetPartyMemberByContentId(cid);
                UpdatePartySlot(i, BuildPartyMember(member));
            }
            else if (m.InstanceId is var iid && iid != 0ul)
            {
                // slot was occupied by trust or player's beastmaster pet => see if it's still in party
                if (!HasBuddy(iid))
                {
                    UpdatePartySlot(i, PartyState.EmptySlot); // buddy/pet is no longer in party => clear slot
                }
                // else: no reason to update...
            }
            // else: slot was empty, skip
        }

        // now iterate through game state and add new members; note that there's no need to update existing, it was done in the previous loop
        var countM = group->MemberCount;
        for (var i = 0; i < countM; ++i)
        {
            var member = group->PartyMembers.GetPointer(i);
            var id = member->ContentId;
            if (id != playerContentId)
            {
                var index = -1;
                for (var j = 0; j < PartyState.MaxAllies; ++j)
                {
                    if (members[j].ContentId == id)
                    {
                        index = j;
                        break;
                    }
                }
                if (index < 0)
                {
                    AddPartyMember(BuildPartyMember(member));
                }
            }
            // else: member is either a player (it was handled by a different function) or already exists in party state
        }
        // consider buddies as party members too
        var ui = UIState.Instance();
        ref var dutyhelpers = ref ui->Buddy.DutyHelperInfo;
        var len = dutyhelpers.ENpcIds.Length;
        for (var i = 0; i < len; ++i)
        {
            var instanceID = dutyhelpers.DutyHelpers[i].EntityId;
            if (instanceID != InvalidEntityId && _ws.Party.FindSlot(instanceID) < 0)
            {
                AddPartyMember(new(0, instanceID, false));
            }
            // else: buddy is non-existent or already updated, skip
        }
    }

    private unsafe void UpdatePartyAlliance(GroupManager.Group* group)
    {
        if (group == null)
        {
            return;
        }

        // note: we don't support small-group alliance (should we?)
        // unlike normal party, game's alliance slots never change, so we just keep 1:1 mapping
        var isNormalAlliance = group->IsAlliance && !group->IsSmallGroupAlliance;
        for (var i = PartyState.MaxPartySize; i < PartyState.MaxAllianceSize; ++i)
        {
            var member = isNormalAlliance ? group->AllianceMembers.GetPointer(i - PartyState.MaxPartySize) : null;
            if (member != null && !member->IsValidAllianceMember())
            {
                member = null;
            }

            UpdatePartySlot(i, BuildPartyMember(member));
        }

        var allianceIndex = isNormalAlliance && group->GetAllianceGroupIndexBySlot(0) is < 3 and var index ? index : -1;
        if (_ws.Party.AllianceIndex != allianceIndex)
        {
            _ws.Execute(new PartyState.OpAllianceIndex(allianceIndex));
        }
    }

    private void UpdatePartyNPCs()
    {
        ref var pet = ref _ws.Client.ActivePet;
        var petid = pet.InstanceID;

        for (var i = PartyState.MaxAllianceSize; i < PartyState.MaxAllies; ++i)
        {
            ref var m = ref _ws.Party.Members[i];
            var id = m.InstanceId;
            if (id != 0ul)
            {
                var actor = _ws.Actors.Find(id);
                if (actor == null || !actor.IsFriendlyNPC && id != petid)
                {
                    UpdatePartySlot(i, PartyState.EmptySlot);
                }
            }
        }

        foreach (var actor in _ws.Actors)
        {
            if (!actor.IsFriendlyNPC)
            {
                continue;
            }
            var id = actor.InstanceID;

            if (_ws.Party.FindSlot(id) == -1)
            {
                var slot = FindFreePartySlot(PartyState.MaxAllianceSize, PartyState.MaxAllies);
                if (slot > 0)
                {
                    UpdatePartySlot(slot, new PartyState.Member(0ul, id, false));
                }
                // else
                //     Service.Log($"[WorldState]  slot for allied NPC {actor.InstanceID:X}");
            }
        }

        // add the player's beastmaster pet since it is useful for some crucible mechanics, TODO: consider adding all beastmaster pets?
        if (_ws.Party[0]?.Class == Class.BST && petid != InvalidEntityId && _ws.Party.FindSlot(petid) == -1)
        {
            var slot = FindFreePartySlot(1, PartyState.MaxAllies);
            if (slot > 0)
            {
                UpdatePartySlot(slot, new PartyState.Member(0ul, petid, false));
            }
        }
    }

    private unsafe bool HasBuddy(ulong instanceID)
    {
        var ui = UIState.Instance();
        var len = ui->Buddy.DutyHelperInfo.ENpcIds.Length;
        for (var i = 0; i < len; ++i)
        {
            if (ui->Buddy.DutyHelperInfo.DutyHelpers[i].EntityId == instanceID)
            {
                return true;
            }
        }

        return false;
    }

    private int FindFreePartySlot(int firstSlot, int lastSlot)
    {
        for (var i = firstSlot; i < lastSlot; ++i)
        {
            if (!_ws.Party.Members[i].IsValid())
            {
                return i;
            }
        }

        return -1;
    }

    private unsafe PartyState.Member BuildPartyMember(PartyMember* m) => m != null ? new(m->ContentId, m->EntityId, (m->Flags & 0x10) != 0) : PartyState.EmptySlot;

    private void AddPartyMember(PartyState.Member m)
    {
        var freeSlot = FindFreePartySlot(1, PartyState.MaxPartySize);
        if (freeSlot >= 0)
        {
            _ws.Execute(new PartyState.OpModify(freeSlot, m));
        }
        // else
        //     Service.Log($"[WorldState] Failed to find empty slot for party member {m.ContentId:X}:{m.InstanceId:X}");
    }

    private void UpdatePartySlot(int slot, PartyState.Member m)
    {
        if (_ws.Party.Members[slot] != m)
        {
            _ws.Execute(new PartyState.OpModify(slot, m));
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct CharacterContainer
    {
        [FieldOffset(0x8)] public Character* Character;
    }
}

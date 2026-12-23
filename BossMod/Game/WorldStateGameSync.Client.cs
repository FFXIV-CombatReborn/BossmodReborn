using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace BossMod;

sealed partial class WorldStateGameSync
{
    private unsafe void UpdateWaymarks()
    {
        var wm = Waymark.A;
        foreach (ref var marker in MarkingController.Instance()->FieldMarkers)
        {
            Vector3? pos = marker.Active ? new(marker.X * Thousandth, marker.Y * Thousandth, marker.Z * Thousandth) : null;
            if (_ws.Waymarks[wm] != pos)
            {
                _ws.Execute(new WaymarkState.OpWaymarkChange(wm, pos));
            }

            ++wm;
        }

        var sgn = Sign.Attack1;
        foreach (ref var marker in MarkingController.Instance()->Markers)
        {
            var id = SanitizedObjectID(marker.Id);
            if (_ws.Waymarks[sgn] != id)
            {
                _ws.Execute(new WaymarkState.OpSignChange(sgn, id));
            }

            ++sgn;
        }
    }

    private unsafe void UpdateClient()
    {
        var countdownAgent = AgentCountDownSettingDialog.Instance();
        float? countdown = countdownAgent != null && countdownAgent->Active ? countdownAgent->TimeRemaining : null;
        if (_ws.Client.CountdownRemaining != countdown)
        {
            _ws.Execute(new ClientState.OpCountdownChange(countdown));
        }

        var actionManager = ActionManager.Instance();
        if (_ws.Client.AnimationLock != actionManager->AnimationLock)
        {
            _ws.Execute(new ClientState.OpAnimationLockChange(actionManager->AnimationLock));
        }

        var combo = new ClientState.Combo(actionManager->Combo.Action, actionManager->Combo.Timer);
        if (_ws.Client.ComboState != combo)
        {
            _ws.Execute(new ClientState.OpComboChange(combo));
        }

        var uiState = UIState.Instance();
        ref var playerstate = ref uiState->PlayerState;
        var stats = new ClientState.Stats(playerstate.Attributes[45], playerstate.Attributes[46], playerstate.Attributes[47]);
        if (_ws.Client.PlayerStats != stats)
        {
            _ws.Execute(new ClientState.OpPlayerStatsChange(stats));
        }

        var pc = (Character*)GameObjectManager.Instance()->Objects.IndexSorted[0].Value;
        if (pc != null)
        {
            var baseSpeed = ControlEx.Instance()->BaseMoveSpeed;
            var c8 = new CharacterContainer() { Character = pc };
            var factor = _calculateMoveSpeedMulti((ContainerInterface*)&c8);
            var speed = baseSpeed * factor;
            if (_ws.Client.MoveSpeed != speed)
            {
                _ws.Execute(new ClientState.OpMoveSpeedChange(speed));
            }
        }

        var isFlying = pc != null && (pc->MoveController.IsFlying() || pc->MoveController.IsDiving());
        if (isFlying != _ws.Client.Flying)
        {
            _ws.Execute(new ClientState.OpFlyingChange(isFlying));
        }

        Span<Cooldown> cooldowns = stackalloc Cooldown[_ws.Client.Cooldowns.Length];
        _amex.GetCooldowns(cooldowns);
        if (!MemoryExtensions.SequenceEqual(_ws.Client.Cooldowns.AsSpan(), cooldowns))
        {
            if (cooldowns.IndexOfAnyExcept(default(Cooldown)) < 0)
            {
                _ws.Execute(new ClientState.OpCooldown(true, []));
            }
            else
            {
                _ws.Execute(new ClientState.OpCooldown(false, CalcCooldownDifference(cooldowns, _ws.Client.Cooldowns.AsSpan())));
            }
        }

        Span<ClientState.DutyAction> dutyActions = stackalloc ClientState.DutyAction[5];
        _amex.GetDutyActions(dutyActions);
        if (!MemoryExtensions.SequenceEqual(_ws.Client.DutyActions.AsSpan(), dutyActions))
        {
            _ws.Execute(new ClientState.OpDutyActionsChange(dutyActions.ToArray()));
        }

        var bozjaState = PublicContentBozja.GetState();
        if (bozjaState != null)
        {
            Span<byte> bozjaHolster = stackalloc byte[_ws.Client.BozjaHolster.Length];
            bozjaHolster.Clear();
            var actions = bozjaState->HolsterActions;
            var len = actions.Length;
            for (var i = 0; i < len; ++i)
            {
                var action = actions[i];
                if (action != 0)
                {
                    ++bozjaHolster[action];
                }
            }
            if (!MemoryExtensions.SequenceEqual(_ws.Client.BozjaHolster.AsSpan(), bozjaHolster))
            {
                _ws.Execute(new ClientState.OpBozjaHolsterChange(CalcBozjaHolster(bozjaHolster)));
            }
            _hadBozjaHolster = true;
        }
        else if (_hadBozjaHolster)
        {
            _ws.Execute(new ClientState.OpBozjaHolsterChange([]));
            _hadBozjaHolster = false;
        }
        if (!MemoryExtensions.SequenceEqual(_ws.Client.BlueMageSpells.AsSpan(), actionManager->BlueMageActions))
        {
            _ws.Execute(new ClientState.OpBlueMageSpellsChange([.. actionManager->BlueMageActions]));
        }
        if (!MemoryExtensions.SequenceEqual(_ws.Client.BeastmasterBeasts.AsSpan(), actionManager->BeastmasterPets))
        {
            _ws.Execute(new ClientState.OpBeastmasterBeastsChanged(actionManager->BeastmasterPets.ToArray()));
        }

        var levels = uiState->PlayerState.ClassJobLevels;
        if (!MemoryExtensions.SequenceEqual(_ws.Client.ClassJobLevels.AsSpan(), levels))
        {
            _ws.Execute(new ClientState.OpClassJobLevelsChange([.. levels]));
        }

        var curFate = FateManager.Instance()->CurrentFate;
        ClientState.Fate activeFate = curFate != null ? new(curFate->FateId, curFate->Location, curFate->Radius, curFate->Progress, curFate->HandInCount, Utils.ReadField<uint>(curFate, 0x14)) : default;
        if (_ws.Client.ActiveFate != activeFate)
        {
            _ws.Execute(new ClientState.OpActiveFateChange(activeFate));
        }

        ref var petinfo = ref uiState->Buddy.PetInfo;
        var pet = new ClientState.Pet(petinfo.Pet->EntityId, petinfo.Order, petinfo.Stance);
        if (_ws.Client.ActivePet != pet)
        {
            _ws.Execute(new ClientState.OpActivePetChange(pet));
        }

        ref var chocoinfo = ref uiState->Buddy.CompanionInfo;
        var chocobo = new ClientState.Companion(chocoinfo.Companion->EntityId, chocoinfo.ActiveCommand, chocoinfo.TimeLeft, PlayerState.Instance()->IsPlayerStateFlagSet(PlayerStateFlag.IsBuddyInStable));
        if (_ws.Client.ActiveCompanion != chocobo)
        {
            _ws.Execute(new ClientState.OpActiveCompanionChange(chocobo));
        }

        var focusTarget = TargetSystem.Instance()->FocusTarget;
        var focusTargetId = focusTarget != null ? SanitizedObjectID(focusTarget->GetGameObjectId()) : default;
        if (_ws.Client.FocusTargetId != focusTargetId)
        {
            _ws.Execute(new ClientState.OpFocusTargetChange(focusTargetId));
        }

        var forcedMovementDir = MovementOverride.ForcedMovementDirection->Radians();
        if (_ws.Client.ForcedMovementDirection != forcedMovementDir)
        {
            _ws.Execute(new ClientState.OpForcedMovementDirectionChange(forcedMovementDir));
        }

        var contentKeyValue = uiState->PlayerState.ContentKeyValueData;
        Span<uint> ckValues =
        [
            contentKeyValue[0].Item1,
            contentKeyValue[0].Item2,
            contentKeyValue[1].Item1,
            contentKeyValue[1].Item2,
            contentKeyValue[2].Item1,
            contentKeyValue[2].Item2
        ];
        if (!ckValues.SequenceEqual(_ws.Client.ContentKeyValueData))
        {
            _ws.Execute(new ClientState.OpContentKVDataChange(ckValues.ToArray()));
        }

        ref var hate = ref uiState->Hate;
        var hatePrimary = hate.HateTargetId;
        ref readonly var previousHate = ref _ws.Client.CurrentTargetHate;
        if (hatePrimary != 0 || hate.HateArrayLength != 0 || previousHate.InstanceID != 0 || previousHate.Targets[0] != default)
        {
            Span<ClientState.Hate> hateTargets = stackalloc ClientState.Hate[32];
            hateTargets.Clear();
            var hateCount = Math.Clamp(hate.HateArrayLength, 0, hateTargets.Length);
            for (var i = 0; i < hateCount; ++i)
            {
                ref var h = ref hate.HateInfo[i];
                hateTargets[i] = new(h.EntityId, h.Enmity);
            }

            if (hatePrimary != previousHate.InstanceID || !hateTargets.SequenceEqual(previousHate.Targets))
            {
                _ws.Execute(new ClientState.OpHateChange(hatePrimary, hateTargets.ToArray()));
            }
        }

        var timers = actionManager->ProcTimers[1..];
        if (!MemoryExtensions.SequenceEqual(timers, _ws.Client.ProcTimers))
        {
            _ws.Execute(new ClientState.OpProcTimersChange(timers.ToArray()));
        }

        void updateQuantity(uint itemId, uint count)
        {
            if (itemId == default)
            {
                return;
            }

            if (count != _ws.Client.GetInventoryItemQuantity(itemId))
            {
                _ws.Execute(new ClientState.OpInventoryChange(itemId, count));
            }
        }

        if (_needInventoryUpdate)
        {
            var im = InventoryManager.Instance();
            // update tracked items
            foreach (var id in ActionDefinitions.Instance.SupportedItems)
            {
                var count = im->GetInventoryItemCount(id % 500000u, id > 1000000u, checkEquipped: false, checkArmory: false);
                updateQuantity(id, (uint)count);
            }
            _needInventoryUpdate = false;
            _needKeyItemUpdate = true;
        }

        if (_needKeyItemUpdate)
        {
            // update all key items (smaller set)
            var ic = InventoryManager.Instance()->GetInventoryContainer(InventoryType.KeyItems);
            if (ic == null || !ic->IsLoaded)
            {
                return;
            }

            var heldKeyItems = new HashSet<uint>();
            foreach (var i in _ws.Client.Inventory.Keys)
            {
                if (i > 2000000)
                {
                    heldKeyItems.Add(i);
                }
            }

            for (var i = 0; i < ic->Size; ++i)
            {
                var keyItem = ic->GetInventorySlot(i);
                if (keyItem != null)
                {
                    var iid = keyItem->GetItemId();
                    heldKeyItems.Remove(iid);
                    updateQuantity(iid, keyItem->GetQuantity());
                }
            }
            // delete items that disappeared from the inventory (e.g. after fate handin)
            foreach (var remaining in heldKeyItems)
            {
                updateQuantity(remaining, 0);
            }
            _needKeyItemUpdate = false;
        }
    }

    private unsafe void UpdateDeepDungeon()
    {
        var dd = EventFramework.Instance()->GetInstanceContentDeepDungeon();
        if (dd != null)
        {
            var currentId = (DeepDungeonState.DungeonType)dd->DeepDungeonId;
            var fullUpdate = currentId != _ws.DeepDungeon.DungeonId;

            // TODO: dd->ActiveLayoutIndex is named incorrectly, i don't actually know what it does (both RoomA and RoomC get ActiveLayoutIndex=0)
            byte tileset = dd->LayoutInitializationType switch
            {
                1 => 0,
                2 => 1,
                5 => 2,
                _ => 0xFF
            };

            var progress = new DeepDungeonState.DungeonProgress(dd->Floor, tileset, dd->WeaponLevel, dd->ArmorLevel, dd->SyncedGearLevel, dd->HoardCount, dd->ReturnProgress, dd->PassageProgress, (Utils.ReadField<byte>(dd, 0x20C6) & 1) != 0);
            if (fullUpdate || progress != _ws.DeepDungeon.Progress)
            {
                _ws.Execute(new DeepDungeonState.OpProgressChange(currentId, progress));
            }

            if (fullUpdate || !MemoryExtensions.SequenceEqual(_ws.DeepDungeon.Rooms.AsSpan(), dd->MapData))
            {
                _ws.Execute(new DeepDungeonState.OpMapDataChange(dd->MapData.ToArray()));
            }

            Span<DeepDungeonState.PartyMember> party = stackalloc DeepDungeonState.PartyMember[DeepDungeonState.NumPartyMembers];
            for (var i = 0; i < DeepDungeonState.NumPartyMembers; ++i)
            {
                ref var p = ref dd->Party[i];
                party[i] = new(SanitizedObjectID(p.EntityId), SanitizeDeepDungeonRoom(p.RoomIndex));
            }
            if (fullUpdate || !MemoryExtensions.SequenceEqual(_ws.DeepDungeon.Party.AsSpan(), party))
            {
                _ws.Execute(new DeepDungeonState.OpPartyStateChange(party.ToArray()));
            }

            Span<DeepDungeonState.PomanderState> pomanders = stackalloc DeepDungeonState.PomanderState[DeepDungeonState.NumPomanderSlots];
            for (var i = 0; i < DeepDungeonState.NumPomanderSlots; ++i)
            {
                ref var item = ref dd->Items[i];
                pomanders[i] = new(item.Count, item.Flags);
            }
            if (fullUpdate || !MemoryExtensions.SequenceEqual(_ws.DeepDungeon.Pomanders.AsSpan(), pomanders))
            {
                _ws.Execute(new DeepDungeonState.OpPomandersChange(pomanders.ToArray()));
            }

            Span<DeepDungeonState.Chest> chests = stackalloc DeepDungeonState.Chest[DeepDungeonState.NumChests];
            for (var i = 0; i < DeepDungeonState.NumChests; ++i)
            {
                ref var c = ref dd->Chests[i];
                chests[i] = new(c.ChestType, SanitizeDeepDungeonRoom(c.RoomIndex));
            }
            if (fullUpdate || !MemoryExtensions.SequenceEqual(_ws.DeepDungeon.Chests.AsSpan(), chests))
            {
                _ws.Execute(new DeepDungeonState.OpChestsChange(chests.ToArray()));
            }

            if (fullUpdate || !MemoryExtensions.SequenceEqual(_ws.DeepDungeon.Magicite.AsSpan(), dd->Magicite))
            {
                _ws.Execute(new DeepDungeonState.OpMagiciteChange(dd->Magicite.ToArray()));
            }
        }
        else if (_ws.DeepDungeon.DungeonId != DeepDungeonState.DungeonType.None)
        {
            // exiting deep dungeon, clean up all state
            _ws.Execute(new DeepDungeonState.OpProgressChange(DeepDungeonState.DungeonType.None, default));
        }
        // else: we were and still are outside deep dungeon, nothing to do
    }

    private byte SanitizeDeepDungeonRoom(sbyte room) => room < 0 ? (byte)0 : (byte)room;
    private ulong SanitizedObjectID(ulong raw) => raw != InvalidEntityId ? raw : 0u;

    private List<(int, Cooldown)> CalcCooldownDifference(Span<Cooldown> values, ReadOnlySpan<Cooldown> reference)
    {
        var max = Math.Min(values.Length, reference.Length);
        var res = new List<(int, Cooldown)>(8);
        for (var i = 0; i < max; ++i)
        {
            ref var value = ref values[i];
            if (value != reference[i])
            {
                res.Add((i, value));
            }
        }
        return res;
    }

    private List<(BozjaHolsterID, byte)> CalcBozjaHolster(Span<byte> contents)
    {
        var len = contents.Length;
        var res = new List<(BozjaHolsterID, byte)>(len);
        for (var i = 0; i < len; ++i)
        {
            ref var content = ref contents[i];
            if (content != 0)
            {
                res.Add(((BozjaHolsterID)i, content));
            }
        }
        return res;
    }

    private unsafe ClientState.Gauge GaugeData()
    {
        var mgr = JobGaugeManager.Instance();
        var curGauge = mgr->CurrentGauge;
        if (curGauge == null)
        {
            return default;
        }
        var readHigh = (Class)mgr->ClassJobId is Class.DRK or Class.AST or Class.BLM or Class.RDM or Class.RPR or Class.VPR or Class.BST;
        return new(Utils.ReadField<ulong>(curGauge, 8), readHigh ? Utils.ReadField<ulong>(curGauge, 16) : 0ul);
    }
}

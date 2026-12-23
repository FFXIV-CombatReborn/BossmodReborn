using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;
using FFXIVClientStructs.Interop;

namespace BossMod;

sealed partial class WorldStateGameSync
{
    private unsafe void UpdateActors()
    {
        var mgr = GameObjectManager.Instance();

        // as of 7.5, actors can now have their SpawnIndex reassigned between frames without being destroyed/reused instanceid
        // so we have to process deletion events first, then creation events; otherwise if an actor is moved to an earlier SpawnIndex, we get data corruption
        // i.e. two copies of the same actor at different indices, then subsequent iterations attempt to delete both actors, throwing an exception on the second attempt
        var len = _actorsByIndex.Length;
        for (var i = 0; i < len; ++i)
        {
            var actor = _actorsByIndex[i];
            if (actor == null)
            {
                continue;
            }

            var obj = ValidObject(mgr, i);

            if (obj == null || actor.InstanceID != obj->EntityId || actor.IsDestroyed)
            {
                _actorsByIndex[i] = null;
                _actorNamesByIndex[i].Text = null;
                _actorVisibilityCache[i] = default;
                RemoveActor(actor);
            }
        }

        var playerObj = mgr->Objects.IndexSorted[0].Value;
        var nowMs = Environment.TickCount64;
        var nowTicks = _ws.CurrentTime.Ticks;
        for (var i = 0; i < len; ++i)
        {
            var actor = _actorsByIndex[i];
            var obj = ValidObject(mgr, i);
            if (obj != null)
            {
                UpdateActor(obj, i, actor, playerObj, nowMs, nowTicks);
            }
        }

        foreach (var (id, ops) in _actorOps)
        {
            Service.Log($"[WorldState] {ops.Count} actor events for unknown entity {id:X}");
        }

        _actorOps.Clear();
    }

    private static unsafe GameObject* ValidObject(GameObjectManager* mgr, int index)
    {
        var obj = mgr->Objects.IndexSorted[index].Value;
        return obj != null && obj->EntityId != InvalidEntityId && (obj->EntityId & 0xFF000000) != 0xFF000000 ? obj : null;
    }

    private void RemoveActor(Actor actor)
    {
        var id = actor.InstanceID;
        DispatchActorEvents(id);
        _ws.Execute(new ActorState.OpDestroy(id));
    }

    private struct ActorNameCacheEntry
    {
        public byte[]? Buffer;
        public int ByteLength;
        public string? Text;
    }

    private unsafe string ReadActorName(GameObject* obj, int index)
    {
        ReadOnlySpan<byte> raw = obj->Name;
        var terminator = raw.IndexOf((byte)0);
        var bytes = terminator >= 0 ? raw[..terminator] : raw;

        ref var cache = ref _actorNamesByIndex[index];
        var saved = cache.Buffer ??= new byte[raw.Length];
        var bLength = bytes.Length;
        if (cache.Text != null && cache.ByteLength == bLength && bytes.SequenceEqual(saved.AsSpan(0, bLength)))
        {
            return cache.Text;
        }

        cache.Text = null;
        bytes.CopyTo(saved);
        cache.ByteLength = bytes.Length;
        var text = Encoding.UTF8.GetString(saved.AsSpan(0, cache.ByteLength));
        cache.Text = text;
        return text;
    }

    private unsafe void UpdateActor(GameObject* obj, int index, Actor? act, GameObject* playerObj, long nowMs, long nowTicks)
    {
        var chr = obj->IsCharacter() ? (Character*)obj : null;
        var name = ReadActorName(obj, index);
        var nameID = chr != null ? chr->NameId : 0;
        var classID = chr != null ? (Class)chr->ClassJob : Class.None;
        var level = chr != null ? chr->Level : 0;
        var posRot = new Vector4(*obj->GetPosition(), obj->Rotation);
        var hpmp = new ActorHPMP();
        var inCombat = false;
        if (chr != null)
        {
            hpmp.CurHP = chr->Health;
            hpmp.MaxHP = chr->MaxHealth;
            hpmp.Shield = (uint)(chr->ShieldValue * 0.01f * hpmp.MaxHP);
            hpmp.CurMP = chr->Mana;
            hpmp.MaxMP = chr->MaxMana;
            inCombat = chr->InCombat;
        }
        var targetable = obj->GetIsTargetable();
        var renderflags = (int)obj->RenderFlags;
        var friendly = chr == null || ActionManager.ClassifyTarget(chr) != ActionManager.TargetCategory.Enemy;
        var isDead = obj->IsDead();
        var hasAggro = _playerEnmity.IndexOf(obj->EntityId) >= 0;
        var target = chr != null ? SanitizedObjectID(chr->GetTargetId()) : 0ul; // note: when changing targets, we want to see changes immediately rather than wait for server response
        var modelState = chr != null ? new ActorModelState(chr->Timeline.ModelState, chr->Timeline.AnimationState[0], chr->Timeline.AnimationState[1]) : default;
        var eventState = obj->EventState;
        var radius = obj->GetRadius();
        var mountId = chr != null ? chr->Mount.MountId : 0u;
        var forayInfoPtr = chr != null ? chr->GetForayInfo() : null;
        var forayInfo = forayInfoPtr == null ? default : new ActorForayInfo(forayInfoPtr->Level, forayInfoPtr->Element);
        var isOpenTreasure = obj->ObjectKind == ObjectKind.Treasure && (((Treasure*)obj)->Flags & Treasure.TreasureFlags.Opened) != 0;

        // currently we don't care about Actors that are not targetable, not an enemy or more than 50 yalms away because the raycasting is stupidly expensive
        // targetable returns true even if the actor is not actually targetable due to being too far away
        var visibility = !isDead && targetable && act?.Type == ActorType.Enemy ? DetermineVisibility(obj, index, playerObj, nowMs) : Visibility.Unknown;

        if (act == null)
        {
            var type = (ActorType)(((int)obj->ObjectKind << 8) + obj->SubKind);
            _ws.Execute(new ActorState.OpCreate(obj->EntityId, obj->BaseId, index, obj->LayoutId, name, nameID, type, classID, level, posRot, radius, hpmp, targetable, friendly, SanitizedObjectID(obj->OwnerId), obj->FateId, renderflags));
            act = _actorsByIndex[index] = _ws.Actors.Find(obj->EntityId)!;

            // note: for now, we continue relying on network messages for tether changes, since sometimes multiple changes can happen in a single frame, and some components rely on seeing all of them...
            var tether = chr != null ? new ActorTetherInfo(chr->Vfx.Tethers[0].Id, SanitizedObjectID(chr->Vfx.Tethers[0].TargetId)) : default;
            if (tether.ID != default)
            {
                _ws.Execute(new ActorState.OpTether(act.InstanceID, tether));
            }
        }
        else
        {
            var id = act.InstanceID;
            if (act.NameID != nameID || act.Name != name)
            {
                _ws.Execute(new ActorState.OpRename(id, name, nameID));
            }

            if (act.Class != classID || act.Level != level)
            {
                _ws.Execute(new ActorState.OpClassChange(id, classID, level));
            }

            if (act.PosRot != posRot)
            {
                _ws.Execute(new ActorState.OpMove(id, posRot));
            }

            if (act.HitboxRadius != radius)
            {
                _ws.Execute(new ActorState.OpSizeChange(id, radius));
            }

            if (act.HPMP != hpmp)
            {
                _ws.Execute(new ActorState.OpHPMP(id, hpmp));
            }

            if (act.IsTargetable != targetable)
            {
                _ws.Execute(new ActorState.OpTargetable(id, targetable));
            }

            if (act.IsAlly != friendly)
            {
                _ws.Execute(new ActorState.OpAlly(id, friendly));
            }

            if (act.Renderflags != renderflags)
            {
                _ws.Execute(new ActorState.OpRenderflags(id, renderflags));
            }
        }
        var instanceID = act.InstanceID;
        if (act.IsDead != isDead)
        {
            _ws.Execute(new ActorState.OpDead(instanceID, isDead));
        }

        if (act.InCombat != inCombat)
        {
            _ws.Execute(new ActorState.OpCombat(instanceID, inCombat));
        }
        if (!act.IsOpenTreasure && isOpenTreasure)
        {
            _ws.Execute(new ActorState.OpEventOpenTreasure(instanceID));
        }

        if (act.AggroPlayer != hasAggro)
        {
            _ws.Execute(new ActorState.OpAggroPlayer(instanceID, hasAggro));
        }

        if (act.ModelState != modelState)
        {
            _ws.Execute(new ActorState.OpModelState(instanceID, modelState));
        }

        if (act.EventState != eventState)
        {
            _ws.Execute(new ActorState.OpEventState(instanceID, eventState));
        }

        if (act.TargetID != target)
        {
            _ws.Execute(new ActorState.OpTarget(instanceID, target));
        }

        if (act.MountId != mountId)
        {
            _ws.Execute(new ActorState.OpMount(instanceID, mountId));
        }

        if (act.ForayInfo != forayInfo)
        {
            _ws.Execute(new ActorState.OpForayInfo(instanceID, forayInfo));
        }
        if (act.Visibility != visibility)
        {
            _ws.Execute(new ActorState.OpVisibility(instanceID, visibility));
        }

        DispatchActorEvents(instanceID);

        UpdateActorCastInfo(act, chr);

        var sm = chr != null ? chr->GetStatusManager() : null;
        if (sm != null)
        {
            var count = sm->NumValidStatuses;
            for (var i = 0; i < count; ++i)
            {
                // note: sometimes (Ocean Fishing) remaining-time is weird (I assume too large?) and causes exception in AddSeconds - so we just clamp it to some reasonable range
                // note: self-cast buffs with duration X will have duration -X until EffectResult (~0.6s later); see autorotation for more details
                ref var s = ref sm->Status[i];
                if (s.StatusId != default)
                {
                    var dur = Math.Min(Math.Abs(s.RemainingTime), 100000f);
                    var expireAt = new DateTime(nowTicks + (long)(dur * TimeSpan.TicksPerSecond));
                    ActorStatus curStatus = new(s.StatusId, s.Param, expireAt, SanitizedObjectID(s.SourceObject));
                    UpdateActorStatus(act, i, ref curStatus);
                }
                else if (act.Statuses[i].ID != default)
                {
                    ActorStatus curStatus = default;
                    UpdateActorStatus(act, i, ref curStatus);
                }
            }
        }

        var aeh = chr != null ? chr->GetActionEffectHandler() : null;
        if (aeh != null)
        {
            var len = aeh->IncomingEffects.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var eff = ref aeh->IncomingEffects[i];
                ref readonly var prev = ref act.IncomingEffectSlots[i];
                if ((prev.GlobalSequence, prev.TargetIndex) != (eff.GlobalSequence != 0 ? (eff.GlobalSequence, eff.TargetIndex) : (0, 0)))
                {
                    var effects = new ActionEffects();
                    for (var j = 0; j < ActionEffects.MaxCount; ++j)
                    {
                        effects[j] = *(ulong*)eff.Effects.Effects.GetPointer(j);
                    }

                    _ws.Execute(new ActorState.OpIncomingEffect(act.InstanceID, i, new(eff.GlobalSequence, eff.TargetIndex, eff.Source, new((ActionType)eff.ActionType, eff.ActionId), effects)));
                }
            }
        }
    }

    private unsafe void UpdateActorCastInfo(Actor act, Character* chr)
    {
        var current = chr != null ? chr->GetCastInfo() : null;
        if (current == null)
        {
            return; // was not casting and is not casting
        }

        var previous = act.CastInfo;
        var havePacketLocation = _lastCastPositions.Remove(act.InstanceID, out var packetLocation);

        if (!current->IsCasting)
        {
            if (previous != null)
            {
                _ws.Execute(new ActorState.OpCastInfo(act.InstanceID, null));
            }

            return;
        }

        var action = new ActionID((ActionType)current->ActionType, current->ActionId);

        var target = SanitizedObjectID(current->TargetId);
        var elapsed = current->CurrentCastTime;
        var total = current->BaseCastTime;

        if (previous != null && previous.Action == action && previous.TargetID == target && previous.TotalTime == total && Math.Abs(elapsed - previous.ElapsedTime) < 0.2f)
        {
            // continuing casting same spell
            // TODO: consider *not* ignoring elapsed differences, these probably mean we're doing something wrong...
            previous.ElapsedTime = elapsed;
            if (havePacketLocation)
            {
                previous.Location = packetLocation;
            }
            return;
        }

        var sameCast = previous != null && previous.Action == action && elapsed >= previous.ElapsedTime;
        var location = havePacketLocation ? packetLocation
            : sameCast ? previous!.Location
            : _ws.Actors.Find(target)?.PosRot.XYZ() ?? current->TargetLocation;
        _ws.Execute(new ActorState.OpCastInfo(act.InstanceID, new ActorCastInfo
        {
            Action = action,
            TargetID = target,
            Rotation = chr->CastRotation.Radians(),
            Location = location,
            ElapsedTime = elapsed,
            TotalTime = total,
            Interruptible = current->Interruptible
        }));
    }

    private unsafe Visibility DetermineVisibility(GameObject* obj, int index, GameObject* playerObj, long now)
    {
        if (playerObj == null)
        {
            return Visibility.Unknown;
        }

        if (playerObj == obj)
        {
            return Visibility.Visible;
        }

        var sourcePos = playerObj->Position;
        var targetPos = obj->Position;
        ref var cache = ref _actorVisibilityCache[index];
        if (cache.NextCheckMs != 0 && now < cache.NextCheckMs && Vector3.DistanceSquared(sourcePos, cache.PlayerPos) <= 0.01f && Vector3.DistanceSquared(targetPos, cache.TargetPos) <= 0.01f)
        {
            return cache.Value;
        }

        sourcePos.Y += 2f;
        targetPos.Y += 2f;
        var offset = targetPos - sourcePos;
        var distanceSq = offset.SqrMagnitude;
        Visibility result;
        if (distanceSq > 2500f)
        {
            result = Visibility.Blocked;
        }
        else if (distanceSq <= 1e-5f)
        {
            result = Visibility.Visible;
        }
        else
        {
            var distance = MathF.Sqrt(distanceSq);
            var direction = offset / distance;
            result = BGCollisionModule.RaycastMaterialFilter(sourcePos, direction, out _, distance) ? Visibility.Blocked : Visibility.Visible;
        }

        cache.PlayerPos = playerObj->Position;
        cache.TargetPos = obj->Position;
        cache.Value = result;
        cache.NextCheckMs = now + 250;
        return result;
    }

    private void UpdateActorStatus(Actor act, int index, ref readonly ActorStatus value)
    {
        // note: some statuses have non-zero remaining time but never tick down (e.g. FC buffs); currently we ignore that fact, to avoid log spam...
        // note: RemainingTime is not monotonously decreasing (I assume because it is really calculated by game and frametime fluctuates...), we ignore 'slight' duration increases (<1 sec)
        ref readonly var prev = ref act.Statuses[index];
        if (prev.ID == value.ID && prev.SourceID == value.SourceID && prev.Extra == value.Extra && (value.ExpireAt.Ticks - prev.ExpireAt.Ticks) <= TimeSpan.TicksPerSecond)
        {
            act.Statuses[index].ExpireAt = value.ExpireAt;
            return;
        }

        // update status info
        _ws.Execute(new ActorState.OpStatus(act.InstanceID, index, value));
    }

    private void DispatchActorEvents(ulong instanceID)
    {
        var ops = _actorOps.GetValueOrDefault(instanceID);
        if (ops == null)
        {
            return;
        }

        var count = ops.Count;
        for (var i = 0; i < count; ++i)
        {
            _ws.Execute(ops[i]);
        }
        _actorOps.Remove(instanceID);
    }
}

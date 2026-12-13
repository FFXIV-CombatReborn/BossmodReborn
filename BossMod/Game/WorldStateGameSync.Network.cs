using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace BossMod;

sealed partial class WorldStateGameSync
{
    private static bool IsNoisyServerPacket(Network.ServerIPC.PacketID id) => id is
        Network.ServerIPC.PacketID.ActorMove or
        Network.ServerIPC.PacketID.ActorSetPos or
        Network.ServerIPC.PacketID.UpdateHate or
        Network.ServerIPC.PacketID.UpdateHater or
        Network.ServerIPC.PacketID.UpdateHpMpTp or
        Network.ServerIPC.PacketID.UpdateClassInfo or
        Network.ServerIPC.PacketID.PlayerStats or
        Network.ServerIPC.PacketID.CharaVisualEffect or
        Network.ServerIPC.PacketID.ItemInfo or
        Network.ServerIPC.PacketID.ContainerInfo;

    private unsafe void ServerIPCReceived(DateTime sendTimestamp, uint sourceServerActor, uint targetServerActor, ushort opcode, uint epoch, Span<byte> payload)
    {
        var id = _opcodeMap.ID(opcode);
        var record = _netConfig.Data.RecordServerPackets && (!_netConfig.Data.FilterNoisyServerPackets || !IsNoisyServerPacket(id));
        var dump = _netConfig.Data.DumpServerPackets && (!_netConfig.Data.DumpServerPacketsPlayerOnly || sourceServerActor == UIState.Instance()->PlayerState.EntityId);
        if (!record && !dump)
        {
            return;
        }

        var ipc = new NetworkState.ServerIPC(id, opcode, epoch, sourceServerActor, sendTimestamp, [.. payload]);
        if (record)
        {
            _globalOps.Add(new NetworkState.OpServerIPC(ipc));
        }

        if (dump)
        {
            _decoder.LogNode(_decoder.Decode(ipc, DateTime.UtcNow), "");
        }
    }

    private void ClientIPCSent(uint opcode, Span<byte> payload)
    {
        if (_netConfig.Data.DumpClientPackets)
        {
            var sb = new StringBuilder($"Client IPC [0x{opcode:X4}]: data=");
            foreach (var b in payload)
            {
                sb.Append($"{b:X2}");
            }

            _decoder.LogNode(new(sb.ToString()), "");
        }
    }

    private void OnActionRequested(ClientActionRequest arg) => _globalOps.Add(new ClientState.OpActionRequest(arg));

    private void OnActionEffect(ulong casterID, ActorCastEvent info) => _actorOps.GetOrAdd(casterID).Add(new ActorState.OpCastEvent(casterID, info));

    private void OnEffectResult(ulong targetID, uint seq, int targetIndex) => _actorOps.GetOrAdd(targetID).Add(new ActorState.OpEffectResult(targetID, seq, targetIndex));

    private unsafe void ProcessPacketActorCastDetour(uint casterId, Network.ServerIPC.ActorCast* packet)
    {
        _lastCastPositions[casterId] = Network.PacketDecoder.IntToFloatCoords(packet->PosX, packet->PosY, packet->PosZ);
        _processPacketActorCastHook.Original(casterId, packet);
    }

    private unsafe void ProcessPacketEffectResultDetour(uint targetID, byte* packet, byte replaying)
    {
        var count = packet[0];
        var p = (Network.ServerIPC.EffectResultEntry*)(packet + 4);
        for (var i = 0; i < count; ++i)
        {
            OnEffectResult(targetID, p->RelatedActionSequence, p->RelatedTargetIndex);
            ++p;
        }
        _processPacketEffectResultHook.Original(targetID, packet, replaying);
    }

    private unsafe void ProcessPacketEffectResultBasicDetour(uint targetID, byte* packet, byte replaying)
    {
        var count = packet[0];
        var p = (Network.ServerIPC.EffectResultBasicEntry*)(packet + 4);
        for (var i = 0; i < count; ++i)
        {
            OnEffectResult(targetID, p->RelatedActionSequence, p->RelatedTargetIndex);
            ++p;
        }
        _processPacketEffectResultBasicHook.Original(targetID, packet, replaying);
    }

    private void ProcessPacketActorControlDetour(uint actorID, uint category, uint p1, uint p2, uint p3, uint p4, uint p5, uint p6, uint p7, uint p8, ulong targetID, byte replaying)
    {
        _processPacketActorControlHook.Original(actorID, category, p1, p2, p3, p4, p5, p6, p7, p8, targetID, replaying);
        switch ((Network.ServerIPC.ActorControlCategory)category)
        {
            case Network.ServerIPC.ActorControlCategory.TargetIcon:
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpIcon(actorID, p1 - Network.IDScramble.Delta, SanitizedObjectID(p2)));
                break;
            case Network.ServerIPC.ActorControlCategory.TargetVFX:
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpVFX(actorID, p1, p2));
                break;
            case Network.ServerIPC.ActorControlCategory.Tether:
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpTether(actorID, new(p2, SanitizedObjectID(p3))));
                break;
            case Network.ServerIPC.ActorControlCategory.TetherCancel:
                // note: this seems to clear tether only if existing matches p2
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpTether(actorID, default));
                break;
            case Network.ServerIPC.ActorControlCategory.EObjSetState:
                // p2 is unused (seems to be director id?), p3==1 means housing (?) item instead of event obj, p4 is housing item id
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpEventObjectStateChange(actorID, (ushort)p1));
                break;
            case Network.ServerIPC.ActorControlCategory.EObjAnimation:
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpEventObjectAnimation(actorID, (ushort)p1, (ushort)p2));
                break;
            case Network.ServerIPC.ActorControlCategory.PlayActionTimeline:
                _actorOps.GetOrAdd(actorID).Add(new ActorState.OpPlayActionTimelineEvent(actorID, (ushort)p1));
                break;
            case Network.ServerIPC.ActorControlCategory.ActionRejected:
                _globalOps.Add(new ClientState.OpActionReject(new(new((ActionType)p2, p3), p6, p4 * 0.01f, p5 * 0.01f, p1)));
                break;
            case Network.ServerIPC.ActorControlCategory.DirectorUpdate:
                _globalOps.Add(new WorldState.OpDirectorUpdate(p1, p2, p3, p4, p5, p6));
                break;
            case Network.ServerIPC.ActorControlCategory.FateReceiveItem:
                _needInventoryUpdate = true;
                break;
        }
    }

    private unsafe void ProcessPacketNpcYellDetour(Network.ServerIPC.NpcYell* packet)
    {
        _processPacketNpcYellHook.Original(packet);
        _actorOps.GetOrAdd(packet->SourceID).Add(new ActorState.OpEventNpcYell(packet->SourceID, packet->Message));
    }

    private unsafe void ProcessMapEffectDetour(void* self, uint index, ushort s1, ushort s2)
    {
        // note: this function is only executed for incoming packets that pass some checks (validation that currently active director is what is expected) - don't think it's a big deal?
        _processMapEffectHook.Original(self, index, s1, s2);
        _globalOps.Add(new WorldState.OpMapEffect((byte)index, s1 | ((uint)s2 << 16)));
    }

    private unsafe void ProcessPacketRSVDataDetour(byte* packet)
    {
        _processPacketRSVDataHook.Original(packet);
        _globalOps.Add(new WorldState.OpRSVData(MemoryHelper.ReadStringNullTerminated((nint)(packet + 4)), MemoryHelper.ReadString((nint)(packet + 0x34), *(int*)packet)));
    }

    private unsafe void* ProcessSystemLogMessageDetour(uint entityId, uint messageId, int* args, byte argCount)
    {
        var res = _processSystemLogMessageHook.Original(entityId, messageId, args, argCount);
        _globalOps.Add(new WorldState.OpSystemLogMessage(messageId, new Span<int>(args, argCount).ToArray()));
        return res;
    }

    private unsafe void* ProcessPacketFateInfoDetour(ulong fateId, long startTimestamp, ulong durationSecs)
    {
        var res = _processPacketFateInfoHook.Original(fateId, startTimestamp, durationSecs);
        _globalOps.Add(new ClientState.OpFateInfo((uint)fateId, DateTimeOffset.FromUnixTimeSeconds(startTimestamp).UtcDateTime));
        return res;
    }

    private unsafe void ProcessPacketFateTradeDetour(void* a1, ulong a2)
    {
        _processPacketFateTradeHook.Original(a1, a2);
        _needInventoryUpdate = true;
    }

    private unsafe void ProcessMapEffect1Detour(ContentDirector* director, byte* packet)
    {
        _processMapEffect1Hook.Original(director, packet);
        ProcessMapEffect(packet, 10, 18);
    }

    private unsafe void ProcessMapEffect2Detour(ContentDirector* director, byte* packet)
    {
        _processMapEffect2Hook.Original(director, packet);
        ProcessMapEffect(packet, 18, 34);
    }

    private unsafe void ProcessMapEffect3Detour(ContentDirector* director, byte* packet)
    {
        _processMapEffect3Hook.Original(director, packet);
        ProcessMapEffect(packet, 26, 50);
    }

    private unsafe void ProcessMapEffect(byte* data, byte offLow, byte offIndex)
    {
        var count = *data;
        for (var i = 0; i < count; ++i)
        {
            var low = *(ushort*)(data + 2 * i + offLow);
            var high = *(ushort*)(data + 2 * i + 2);
            var index = data[i + offIndex];
            _globalOps.Add(new WorldState.OpMapEffect(index, low | ((uint)high << 16)));
        }
    }

    private unsafe void ProcessLegacyMapEffectDetour(EventFramework* fwk, EventId eventId, byte seq, byte unk, byte* data, ulong length)
    {
        _processLegacyMapEffectHook!.Original(fwk, eventId, seq, unk, data, length);
        _globalOps.Add(new WorldState.OpLegacyMapEffect(seq, unk, new Span<byte>(data, (int)length).ToArray()));
    }

    private unsafe void InventoryAckDetour(InventoryManager* mgr, uint a1, void* a2)
    {
        _inventoryAckHook.Original(mgr, a1, a2);
        _needInventoryUpdate = true;
    }

    private unsafe void ProcessPlayActionTimelineSyncDetour(Network.ServerIPC.PlayActionTimelineSync* data)
    {
        _processPlayActionTimelineSyncHook.Original(data);
        List<(ulong, ushort)> actions = [];

        uint owner = default;
        for (var i = 0; i < 10; ++i)
        {
            var id = data->EntityIds[i];
            if (id == 0xE0000000)
            {
                break;
            }
            if (owner == default)
            {
                owner = id;
            }

            actions.Add((id, data->TimelineIds[i]));
        }

        if (owner > 0)
        {
            _actorOps.GetOrAdd(owner).Add(new ActorState.OpPlayActionTimelineSync(owner, actions));
        }
    }

    private unsafe uint GetActionInRangeOrLoSDetour(uint actionId, GameObject* sourceObject, GameObject* targetObject)
    {
        var res = _getActionInRangeOrLoSHook!.Original(actionId, sourceObject, targetObject);
        if (res is 562 && sourceObject->EntityId == UIState.Instance()->PlayerState.EntityId)
        {
            _globalOps.Add(new ClientState.OpActionFailedLoS(actionId, SanitizedObjectID(targetObject->EntityId)));
        }

        return res;
    }
}

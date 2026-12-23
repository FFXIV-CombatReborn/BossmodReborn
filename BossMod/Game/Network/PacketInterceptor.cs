namespace BossMod.Network;

[StructLayout(LayoutKind.Explicit, Pack = 1)]
unsafe struct ReceivedIPCPacket
{
    [FieldOffset(0x20)] public uint SourceActor;
    [FieldOffset(0x24)] public uint TargetActor;
    [FieldOffset(0x30)] public ulong PacketSize;
    [FieldOffset(0x38)] public ServerIPC.IPCHeader* PacketData;
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
unsafe struct ReceivedPacket
{
    [FieldOffset(0x10)] public ReceivedIPCPacket* IPC;
    [FieldOffset(0x18)] public long SendTimestamp;
}

[StructLayout(LayoutKind.Explicit, Size = 0x10)]
unsafe struct SentIPCHeader
{
    [FieldOffset(0x00)] public uint Opcode;
    [FieldOffset(0x08)] public ulong PayloadSize; // 0x10 (payload header) + actual data size
}

internal sealed class PacketInterceptor : IDisposable
{
    public delegate void ServerIPCReceivedDelegate(DateTime sendTimestamp, uint sourceServerActor, uint targetServerActor, ushort opcode, uint epoch, Span<byte> payload);
    public event ServerIPCReceivedDelegate? ServerIPCReceived;

    public delegate void ClientIPCSentDelegate(uint opcode, Span<byte> payload);
    public event ClientIPCSentDelegate? ClientIPCSent;

    [return: MarshalAs(UnmanagedType.U1)]
    private unsafe delegate bool FetchReceivedPacketDelegate(void* self, ReceivedPacket* outData);
    private readonly HookAddress<FetchReceivedPacketDelegate>? _fetchHook;

    private unsafe delegate byte SendPacketDelegate(void* self, SentIPCHeader* packet, int* a3, byte a4);
    private readonly HookAddress<SendPacketDelegate>? _sendHook;

    public bool ActiveRecv
    {
        get => _fetchHook?.Enabled ?? false;
        set
        {
            if (_fetchHook == null)
            {
                Service.Log($"[NPI] Recv hook not found!");
            }
            else
            {
                _fetchHook.Enabled = value;
            }
        }
    }

    public bool ActiveSend
    {
        get => _sendHook?.Enabled ?? false;
        set
        {
            if (_sendHook == null)
            {
                Service.Log($"[NPI] Send hook not found!");
            }
            else
            {
                _sendHook.Enabled = value;
            }
        }
    }

    public unsafe PacketInterceptor()
    {
        // alternative signatures - seem to be changing from build to build:
        // - E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 48 8D 35
        // - E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 44 0F B6 64 24
        var foundFetchAddress = Service.SigScanner.TryScanText("E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 48 8D 4C 24 ?? FF 15", out var fetchAddress)
            || Service.SigScanner.TryScanText("E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 44 0F B6 64 24", out fetchAddress);
        if (foundFetchAddress)
        {
            _fetchHook = new(fetchAddress, FetchReceivedPacketDetour, false);
        }

        if (Service.SigScanner.TryScanText("48 89 5C 24 ?? 48 89 74 24 ?? 4C 89 64 24 ?? 55 41 56 41 57 48 8B EC 48 83 EC 70", out var sendAddress))
        {
            _sendHook = new(sendAddress, SendPacketDetour, false);
        }

        // potentially useful sigs from dalamud:
        // server ipc handler: 40 53 56 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 ?? 8B F2 --- void(void* self, uint targetId, void* dataPtr)
    }

    public void Dispose()
    {
        _fetchHook?.Dispose();
        _sendHook?.Dispose();
    }

    private unsafe bool FetchReceivedPacketDetour(void* self, ReceivedPacket* outData)
    {
        var previous = outData->IPC;
        var res = _fetchHook!.Original(self, outData);
        var ipc = outData->IPC;
        if (ipc != null && (res || ipc != previous) && ipc->PacketData != null && ipc->PacketSize >= (ulong)sizeof(ServerIPC.IPCHeader))
        {
            try
            {
                ServerIPCReceived?.Invoke(
                    DateTimeOffset.FromUnixTimeMilliseconds(outData->SendTimestamp).DateTime,
                    ipc->SourceActor,
                    ipc->TargetActor,
                    ipc->PacketData->MessageType,
                    ipc->PacketData->Epoch,
                    new(ipc->PacketData + 1, (int)ipc->PacketSize - sizeof(ServerIPC.IPCHeader)));
            }
            catch (Exception ex)
            {
                Service.Log($"[NPI] Failed to handle received packet: {ex}");
            }
        }
        return res;
    }

    private unsafe byte SendPacketDetour(void* self, SentIPCHeader* packet, int* a3, byte a4)
    {
        if (packet->PayloadSize >= 0x10)
        {
            try
            {
                ClientIPCSent?.Invoke(packet->Opcode, new((byte*)packet + 0x20, (int)packet->PayloadSize - 0x10));
            }
            catch (Exception ex)
            {
                Service.Log($"[NPI] Failed to handle sent packet: {ex}");
            }
        }
        return _sendHook!.Original(self, packet, a3, a4);
    }
}

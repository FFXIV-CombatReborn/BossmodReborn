namespace BossMod.Network;

// map betweek network message opcodes (which are randomized every build) to more-or-less stable indices
public sealed class OpcodeMap
{
    public readonly List<int> OpcodeToID = [];
    public readonly List<int> IDToOpcode = [];

    public ServerIPC.PacketID ID(int opcode) => (ServerIPC.PacketID)(opcode >= 0 && opcode < OpcodeToID.Count ? OpcodeToID[opcode] : -1);
    public int Opcode(ServerIPC.PacketID id) => (int)id >= 0 && (int)id < IDToOpcode.Count ? IDToOpcode[(int)id] : -1;

    public unsafe OpcodeMap()
    {
        // look for an internal tracing function - it's a giant switch on opcode that calls virtual function corresponding to the opcode; we use vf indices as 'opcode index'
        // function starts with:
        // mov rax, [r8+10h]
        // mov r10, [rax+38h]
        // movzx eax, word ptr [r10+2]
        // add eax, -<min_case>
        // cmp eax, <max_case-min_case>
        // ja <default_off>
        // lea r11, <__ImageBase_off>
        // cdqe
        // mov r9d, ds::<jumptable_rva>[r11+rax*4]
        if (!Service.SigScanner.TryScanText("49 8B 40 10  4C 8B 50 38  41 0F B7 42 02  83 C0 ??  3D ?? ?? ?? ??  0F 87 ?? ?? ?? ??  4C 8D 1D ?? ?? ?? ??  48 98  45 8B 8C 83 ?? ?? ?? ??", out var address))
        {
            Service.Log("[OpcodeMap] Opcode switch not found, packet names will be unavailable");
            return;
        }

        var func = (byte*)address;
        var minCase = -*(sbyte*)(func + 15);
        var jumptableSize = *(int*)(func + 17) + 1;
        var defaultAddr = ReadRVA(func + 23);
        var imagebase = ReadRVA(func + 30);
        var jumptable = (int*)(imagebase + *(int*)(func + 40));
        for (var i = 0; i < jumptableSize; ++i)
        {
            var bodyAddr = imagebase + jumptable[i];
            if (bodyAddr == defaultAddr)
            {
                continue;
            }

            var opcode = minCase + i;
            var index = ReadIndexForCaseBody(bodyAddr);
            if (index < 0)
            {
                Service.Log($"[OpcodeMap] Unexpected body for opcode {opcode}");
            }
            else
            {
                AddMapping(opcode, index);
            }
        }
    }

    private static unsafe byte* ReadRVA(byte* p) => p + 4 + *(int*)p;

    // assume each case has the following body:
    // mov rax, [rcx]
    // lea r9, [r10+10h]
    // jmp qword ptr [rax+<vfoff>]
    private static readonly byte[] BodyPrefix = [0x48, 0x8B, 0x01, 0x4D, 0x8D, 0x4A, 0x10, 0x48, 0xFF];
    private static unsafe int ReadIndexForCaseBody(byte* bodyAddr)
    {
        var len = BodyPrefix.Length;
        for (var i = 0; i < len; ++i)
        {
            if (bodyAddr[i] != BodyPrefix[i])
            {
                return -1;
            }
        }

        var vtoff = bodyAddr[len] switch
        {
            0x60 => *(bodyAddr + len + 1),
            0xA0 => *(int*)(bodyAddr + len + 1),
            _ => -1
        };
        if (vtoff < 0x10 || (vtoff & 7) != 0)
        {
            return -1; // first two vfs are dtor and exec, vtable contains qwords
        }

        return (vtoff >> 3) - 2;
    }

    private void AddMapping(int opcode, int id)
    {
        if (!AddEntry(OpcodeToID, opcode, id))
        {
            Service.Log($"[OpcodeMap] Trying to define several mappings for opcode {opcode} ({ID(opcode)} and ({(ServerIPC.PacketID)id})");
        }

        if (!AddEntry(IDToOpcode, id, opcode))
        {
            Service.Log($"[OpcodeMap] Trying to map multiple opcodes to same index {(ServerIPC.PacketID)id} ({IDToOpcode[id]} and {opcode})");
        }
    }

    private static bool AddEntry(List<int> list, int index, int value)
    {
        if (list.Count <= index)
        {
            var needed = index + 1 - list.Count;
            for (var k = 0; k < needed; ++k)
            {
                list.Add(-1);
            }
        }
        if (list[index] != -1)
        {
            return false;
        }

        list[index] = value;
        return true;
    }
}

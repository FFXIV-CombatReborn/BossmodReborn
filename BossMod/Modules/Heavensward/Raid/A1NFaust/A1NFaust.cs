namespace BossMod.Heavensward.Raid.A1NFaust;

public enum OID : uint
{
    Boss = 0x1160, // R1.500, x1
    Actor1e9c26 = 0x1E9C26, // R2.000, x1, EventObj type
    Actor1e9c28 = 0x1E9C28, // R2.000, x1, EventObj type
    HeartOfTheFather = 0xD25, // R0.500, x10
    Actor1e9c27 = 0x1E9C27, // R2.000, x1, EventObj type
    Actor1e9943 = 0x1E9943, // R2.000, x1, EventObj type
    Actor1e9c2a = 0x1E9C2A, // R2.000, x1, EventObj type
    Actor1e9c2c = 0x1E9C2C, // R2.000, x1, EventObj type
    Actor1e9c29 = 0x1E9C29, // R2.000, x1, EventObj type
    Actor1e989c = 0x1E989C, // R2.000, x1, EventObj type
    Actor1e989f = 0x1E989F, // R2.000, x1, EventObj type
    Actor1e9c13 = 0x1E9C13, // R2.000, x1, EventObj type
    Actor1e989d = 0x1E989D, // R2.000, x1, EventObj type
    Actor1e9c25 = 0x1E9C25, // R2.000, x1, EventObj type
    Actor1e9c2b = 0x1E9C2B, // R2.000, x1, EventObj type
    Actor1e989e = 0x1E989E, // R2.000, x1, EventObj type
    Actor1e86e0 = 0x1E86E0, // R2.000, x1, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x3, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x2, EventObj type
    Actor1e9c4d = 0x1E9C4D, // R2.000, x1, EventObj type
    SturmDoll = 0x1161, // R1.000, x0 (spawn during fight)
}

public enum AID : uint
{
    SteamRelease = 4828, // D25->self, no cast, range 4+R ?-degree cone
    AutoAttack = 871, // Boss/SturmDoll->player, no cast, single-target
    Kaltstrahl = 4370, // Boss->self, no cast, range 6+R ?-degree cone
    PressureIncrease = 4371, // Boss->self, no cast, single-target
    KaltstrahlAdd = 4372, // SturmDoll->self, no cast, range 6+R ?-degree cone
}
public enum SID : uint
{
    Invincibility = 1570, // none->player, extra=0x0
    DamageUp = 443, // Boss->Boss, extra=0x1/0x2/0x3
}

sealed class Kaltstrahl(BossModule module) : Components.Cleave(module, (uint)AID.Kaltstrahl, new AOEShapeCone(7.5f, 45f.Degrees()));
sealed class KaltstrahlAdd(BossModule module) : Components.Cleave(module, (uint)AID.KaltstrahlAdd, new AOEShapeCone(7f, 45f.Degrees()), [(uint)OID.SturmDoll]);
sealed class SturmDoll(BossModule module) : Components.Adds(module, (uint)OID.SturmDoll);

sealed class A1NFaustStates : StateMachineBuilder
{
    public A1NFaustStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Kaltstrahl>()
            .ActivateOnEnter<KaltstrahlAdd>()
            .ActivateOnEnter<SturmDoll>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 112, NameID = 3745, SortOrder = 1)]
public sealed class A1NFaust(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, -58.25f), new ArenaBoundsRect(11f, 17f));

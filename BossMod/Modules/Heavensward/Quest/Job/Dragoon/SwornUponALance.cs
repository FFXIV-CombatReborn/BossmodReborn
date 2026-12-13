namespace BossMod.Heavensward.Quest.Job.SwornUponALance;

public enum OID : uint
{
    Boss = 0x10FE,
    HordeRunner = 0x10FC,
    HordeAevis = 0x10FD
}

public enum AID : uint
{
    Foreburst = 920, // Foreburst, single-target
    Lunge = 737, // Lunge, single-target
    ElectricVelitation = 738, // 5y circle
    BlazingTrail = 4272 // 20.4y line, 11y wide
}

sealed class ElectricVelitation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricVelitation, 5f);
sealed class BlazingTrail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlazingTrail, new AOEShapeRect(20.4f, 5.5f));
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.HordeRunner, (uint)OID.HordeAevis], 1);

sealed class SwornUponALanceStates : StateMachineBuilder
{
    public SwornUponALanceStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ElectricVelitation>()
            .ActivateOnEnter<BlazingTrail>()
            .ActivateOnEnter<Adds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 67228, NameID = 3339)]
public sealed class SwornUponALance(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

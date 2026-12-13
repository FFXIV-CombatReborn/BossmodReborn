namespace BossMod.RealmReborn.Quest.Job.IntoTheDragonsMaw;

public enum OID : uint
{
    Boss = 0x637,
    DragonsEye = 0x638
}

public enum AID : uint
{
    AutoAttack = 871, // attack, single-target

    LifeSurge = 83, // SerPaulecrainColdfire->self, no cast, single-target
    Heartstopper = 866, // 3.55y line, 3y wide
    SkydragonDive = 1064, // 5y circle
    Jump = 1318, // 3y circle
    TheDragonsCurse = 1320 // the Dragon's Curse, single-target
}

sealed class Heartstopper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heartstopper, new AOEShapeRect(3.55f, 1.5f));
sealed class SkydragonDive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SkydragonDive, 5f);
sealed class Jump(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Jump, 3f);
sealed class DragonsEye(BossModule module) : Components.Adds(module, (uint)OID.DragonsEye, 1);

sealed class IntoTheDragonsMawStates : StateMachineBuilder
{
    public IntoTheDragonsMawStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Heartstopper>()
            .ActivateOnEnter<SkydragonDive>()
            .ActivateOnEnter<Jump>()
            .ActivateOnEnter<DragonsEye>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 66608, NameID = 1394)]
public sealed class IntoTheDragonsMaw(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

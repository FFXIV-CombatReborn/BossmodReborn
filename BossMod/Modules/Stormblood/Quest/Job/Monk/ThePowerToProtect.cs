namespace BossMod.Stormblood.Quest.Job.Monk.ThePowerToProtect;

public enum OID : uint
{
    Boss = 0x1BCB, // R5.400, x1
    CorpseBrigadeKnuckledancer = 0x1C0C, // R0.500, x2 (spawn during fight)
    CorpseBrigadeBowdancer = 0x1C0D, // R0.500, x2 (spawn during fight)
    HeweraldIronaxe = 0x1C01, // R0.500, x1
    CorpseBrigadeFiredancer = 0x1C00, // R0.500, x0 (spawn during fight)
    CorpseBrigadeBowdancer1 = 0x1BFF, // R0.500, x0 (spawn during fight)
    CorpseBrigadeKnuckledancer1 = 0x1BFE, // R0.500, x0 (spawn during fight)
    CorpseBrigadeBarber = 0x1BFD, // R0.500, x0 (spawn during fight)
    SalvagedSlasher = 0x1C1F, // R1.050, x0 (spawn during fight)
    CorpseBrigadeVanguard = 0x1C02, // R2.000, x0 (spawn during fight)
    FireII = 0x1EA4C6,
}

public enum AID : uint
{
    IronTempest = 1003, // HeweraldIronaxe->self, 3.5s cast, range 5+R circle
    FireII = 2175, // CorpseBrigadeFiredancer->location, 2.5s cast, range 5 circle
    Overpower = 720, // HeweraldIronaxe->self, 2.5s cast, range 6+R 90-degree cone
    Rive = 1135, // HeweraldIronaxe->self, 2.5s cast, range 30+R width 2 rect
    DiffractiveLaser = 8348, // Boss->location, 4.0s cast, range 5 circle
}

public enum SID : uint
{
    ExtremeCaution = 1269 // Boss->player, extra=0x0

}

class ExtremeCaution(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ExtremeCaution && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Stay, status.ExpireAt);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ExtremeCaution && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}
class IronTempest(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronTempest, 5.5f);
class FireII(BossModule module) : Components.VoidzoneAtCastTarget(module, 5, (uint)AID.FireII, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.FireII), 0);
class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(6.5f, 45.Degrees()));
class Rive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rive, new AOEShapeRect(30.5f, 1));
class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, 5);

class IoStates : StateMachineBuilder
{
    public IoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<IronTempest>()
            .ActivateOnEnter<FireII>()
            .ActivateOnEnter<Overpower>()
            .ActivateOnEnter<Rive>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<ExtremeCaution>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 67966, NameID = 5667)]
public class Io(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public static readonly ArenaBoundsCustom arena = new([new PolygonCustom([new(101.93f, -666.63f), new(94.49f, -639.63f), new(50.64f, -652.38f), new(57.58f, -679.32f)])]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var a in WorldState.Actors)
        {
            if (!a.IsAlly)
            {
                Arena.Actor(a);
            }
        }
    }
}


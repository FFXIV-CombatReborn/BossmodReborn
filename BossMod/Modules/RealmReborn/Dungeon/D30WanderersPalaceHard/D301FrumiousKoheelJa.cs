namespace BossMod.RealmReborn.Dungeon.D30WanderersPalaceHard.D301FrumiousKoheelJa;

public enum OID : uint
{
    Boss = 0xDCA, // R=3.600
    SacredSpear = 0xDCB, // R=0.600
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    Batterhorn = 3211, // Boss->self, no cast, range 5+R ?-degree cone
    FireAngon = 3212, // Boss->players, no cast, range 4 circle
    BlazingAngonVisual = 3213, // Boss->location, 1.0s cast, single-target
    BurningMemories = 3214, // Boss->location, 2.5s cast, range 5 circle
    BlazingAngon = 3216 // SacredSpear->self, no cast, range 50+R circle
}

sealed class Batterhorn(BossModule module) : Components.Cleave(module, (uint)AID.Batterhorn, new AOEShapeCone(8.6f, 45f.Degrees()));
sealed class BurningMemories(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BurningMemories, 5f);
sealed class SacredSpear(BossModule module) : Components.Adds(module, (uint)OID.SacredSpear, 1);

sealed class D301FrumiousKoheelJaStates : StateMachineBuilder
{
    public D301FrumiousKoheelJaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Batterhorn>()
            .ActivateOnEnter<BurningMemories>()
            .ActivateOnEnter<SacredSpear>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 30, NameID = 3091)]
public sealed class D301FrumiousKoheelJa(WorldState ws, Actor primary) : BossModule(ws, primary, new(125f, 107.75f), new ArenaBoundsSquare(19f));

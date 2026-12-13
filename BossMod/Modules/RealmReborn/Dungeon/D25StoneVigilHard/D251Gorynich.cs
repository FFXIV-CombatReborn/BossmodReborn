namespace BossMod.RealmReborn.Dungeon.D25StoneVigilHard.D251Gorynich;

public enum OID : uint
{
    Boss = 0xBB6, // R=5.300
    VigilHeir = 0xBB7 // R=1.000
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    AutoAttackAdd = 872, // VigilHeir->player, no cast, single-target
    Rake = 2293, // Boss->player, 3.0s cast, single-target
    TheLionsBreath = 2294, // Boss->self, 3.0s cast, range 6+R ?-degree cone
    Swinge = 2295, // Boss->self, 3.0s cast, range 40+R ?-degree cone
    Agony = 2296, // VigilHeir->self, 3.0s cast, range 20+R 60.000-degree cone
    AgonyAOE = 2297 // VigilHeir->self, 3.0s cast, range 15 circle
}

public enum TetherID : uint
{
    Tether5 = 5, // VigilHeir->Boss
}

sealed class Rake(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Rake);
sealed class TheLionsBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheLionsBreath, new AOEShapeCone(11.3f, 60f.Degrees()));
sealed class Swinge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Swinge, new AOEShapeCone(45.3f, 30f.Degrees()));
sealed class AgonyAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AgonyAOE, 15f);
sealed class VigilHeir(BossModule module) : Components.Adds(module, (uint)OID.VigilHeir, 1);

sealed class D251GorynichStates : StateMachineBuilder
{
    public D251GorynichStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Rake>()
            .ActivateOnEnter<TheLionsBreath>()
            .ActivateOnEnter<Swinge>()
            .ActivateOnEnter<AgonyAOE>()
            .ActivateOnEnter<VigilHeir>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 25, NameID = 2778)]
public sealed class D251Gorynich(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-86.5f, -11.5f), new(-44.5f, -11.5f), new(-44.5f, 14.5f), new(-37.5f, 16.5f), new(-37.5f, 29f), new(-41.5f, 34f), new(-80f, 34.5f), new(-83f, 33.5f), new(-86.5f, 28.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

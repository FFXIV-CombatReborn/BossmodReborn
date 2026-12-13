namespace BossMod.RealmReborn.Dungeon.D19HaukkeManorHard.D192Ash;

public enum OID : uint
{
    Boss = 0x96F, // R=1.500
    TaurusMinion = 0x970, // R=1.680
    AbyssalLance = 0x971, // R=1.000
    AbyssalScythe = 0x972, // R=1.000
    PlanarFissure = 0x977, // R=0.500
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // TaurusMinion->player, no cast, single-target
    AbyssalSwing = 1701, // Boss->self, no cast, range 8+R ?-degree cone
    AbyssalTransfixion = 1702, // Boss->player, 1.0s cast, single-target, Paralysis
    TenebrousMissile = 1704, // Boss->location, 1.0s cast, range 4 circle
    AbyssalCharge = 1706, // AbyssalLance->self, 3.0s cast, range 40+R width 4 rect
    DeathScythe = 1707, // AbyssalScythe->self, no cast, range 4+R circle
    Dismember = 1708, // Helper->self, 4.0s cast, range 35+R width 8 rect
    VoidMiasma = 1709 // PlanarFissure->players, no cast, range 3 circle
}

public enum SID : uint
{
    Paralysis = 17, // Abyssal Transfixion
}

sealed class AbyssalSwing(BossModule module) : Components.Cleave(module, (uint)AID.AbyssalSwing, new AOEShapeCone(9.5f, 60f.Degrees()));
sealed class TenebrousMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TenebrousMissile, 4f);
sealed class AbyssalCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalCharge, new AOEShapeRect(40f, 2f));
sealed class Dismember(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Dismember, new AOEShapeRect(35f, 4f));
sealed class VoidMiasma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidMiasma, 3f);

sealed class DeathScythe(BossModule module) : Components.Voidzone(module, 5f, AliveSources)
{
    private static List<Actor> AliveSources(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.AbyssalScythe);
        var count = enemies.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDeadOrDestroyed)
            {
                res.Add(e);
            }
        }
        return res;
    }
}

sealed class D192AshStates : StateMachineBuilder
{
    public D192AshStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AbyssalSwing>()
            .ActivateOnEnter<TenebrousMissile>()
            .ActivateOnEnter<AbyssalCharge>()
            .ActivateOnEnter<Dismember>()
            .ActivateOnEnter<VoidMiasma>()
            .ActivateOnEnter<DeathScythe>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 19, NameID = 2341)]
public sealed class D192Ash(WorldState ws, Actor primary) : BossModule(ws, primary, new(-2f, 0.5f), new ArenaBoundsRect(19f, 9.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.TaurusMinion));
    }
}

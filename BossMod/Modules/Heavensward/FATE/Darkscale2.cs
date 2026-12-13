namespace BossMod.Heavensward.FATE.Darkscale2;

public enum OID : uint
{
    Thuban = 0x12F2, // R3.740, x1
    Rastaban = 0x12F3, // R3.850, x1
    Etamin = 0x12F4, // R3.200, x1
    Helper = 0x233C,
    Vedrfolnir = 0x12F5
}

public enum AID : uint
{
    AutoAttack = 870, // Thuban/Rastaban/Etamin->Vedrfolnir, no cast, single-target
    OriginalSin = 4702, // Thuban->Vedrfolnir, no cast, single-target
    TripleHelix = 4553, // Rastaban->self, 3.0s cast, range 6+R circle
    RipperClaw = 5137, // Etamin->self, 3.0s cast, range 5+R ?-degree cone
    ParadiseLost = 4522, // Thuban->self, 3.0s cast, range 6+R 90-degree cone
    Headwind = 4554, // Rastaban->self, 3.0s cast, range 6+R 90-degree cone
    Fireball = 5138 // Etamin->location, 4.0s cast, range 6 circle
}

sealed class TripleHelix(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TripleHelix, 9.85f);
sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(8.2f, 60f.Degrees())); // angle is a guess
sealed class ParadiseLost(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ParadiseLost, new AOEShapeCone(9.74f, 45f.Degrees()));
sealed class Headwind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Headwind, new AOEShapeCone(9.85f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);

sealed class Darkscale2States : StateMachineBuilder
{
    public Darkscale2States(Darkscale2 module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TripleHelix>()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<ParadiseLost>()
            .ActivateOnEnter<Headwind>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<Darkscale1.DragonBabysitter>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && module.Boss2 is { IsDeadOrDestroyed: true } && module.Boss3 is { IsDeadOrDestroyed: true };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", PrimaryActorOID = (uint)OID.Etamin, GroupType = BossModuleInfo.GroupType.Fate, GroupID = 869, NameID = 3982)]
public sealed class Darkscale2(WorldState ws, Actor primary) : BossModule(ws, primary, new(-202.19f, -504.73f), new ArenaBoundsCircle(25f))
{
    public Actor? Boss2;
    public Actor? Boss3;

    protected override void UpdateModule()
    {
        if (Boss2 == null && Enemies((uint)OID.Rastaban) is var r && r.Count != 0)
        {
            Boss2 = r[0];
        }

        if (Boss3 == null && Enemies((uint)OID.Thuban) is var t && t.Count != 0)
        {
            Boss3 = t[0];
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actor(Boss2);
        Arena.Actor(Boss3);
        Arena.Actors(Enemies((uint)OID.Vedrfolnir), Colors.Object);
    }
}

namespace BossMod.RealmReborn.Dungeon.D30WanderersPalaceHard.D302SlithyZoloolJa;

public enum OID : uint
{
    Boss = 0xDCC, // R=1.800
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    Firespit = 3217, // Boss->player, 2.0s cast, single-target
    Groundburst = 3218, // Boss->player, no cast, range 3 circle
    Toad = 3219, // Boss->self, 2.5s cast, Toad on a player
    SacredStandard = 3220, // Boss->self, 3.0s cast, single-target
    StandardRetrieval = 3221, // Boss->self, 3.0s cast, single-target
    GripOfFury = 3222, // Helper->player, no cast, single-target
    GripOfFire = 3223, // Helper->player, no cast, single-target
    GripOfFens = 3224, // Helper->player, no cast, single-target
    GripOfFerrum = 3225, // Helper->player, no cast, single-target
    Fire = 3497 // Boss->player, 1.0s cast, single-target
}

public enum SID : uint
{
    DamageUp = 61, // Helper->player, extra=0x0
}

sealed class Firespit(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Firespit);
sealed class Toad(BossModule module) : Components.CastHint(module, (uint)AID.Toad, "Random player turns into a toad");

sealed class D302SlithyZoloolJaStates : StateMachineBuilder
{
    public D302SlithyZoloolJaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Firespit>()
            .ActivateOnEnter<Toad>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 30, NameID = 3093)]
public sealed class D302SlithyZoloolJa(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(29.5f, -252f), new(56.5f, -252f), new(62f, -247f), new(62f, -216.5f), new(57.5f, -212f), new(28f, -212f), new(24f, -216.5f), new(24f, -247.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

namespace BossMod.RealmReborn.Dungeon.D27SastashaHard.D272CaptainMadison;

public enum OID : uint
{
    Boss = 0xCBB, // R=2.000
    CaptainsGuard = 0xCBC, // R=0.500
    CaptainsBoy = 0x0CBD, // R=0.500
    CaptainsLeech = 0xCBE, // R=0.500
    CaptainsSlave = 0xCBF, // R=0.500
    ReaverParrot = 0xCCC // R0.420, x1
}

public enum AID : uint
{
    Water = 971, // CBE->player, 1.0s cast, single-target
    AutoAttack = 870, // CBD/Boss/CBC->player, no cast, single-target
    Hornswaggle = 3062, // Boss->self, no cast, range 5+R ?-degree cone
    Scuttle = 3063, // Boss->location, no cast, single-target
    Keelhaul = 3064, // Boss->self, no cast, range 12+R 120-degree cone, knockback 10
    Aim = 3065, // Boss->self, no cast, single-target
    Musket = 3066, // Boss->player, no cast, single-target
    Rive = 1299, // CBD->self, 2.5s cast, range 30+R width 2 rect
    Bloodstain = 1099, // CBC->self, 2.5s cast, range 5 circle
    Thunder = 968, // CBE->player, 1.0s cast, single-target
    Tackle = 3068 // CBF->player, no cast, single-target
}

public enum SID : uint
{
    Grappled = 608, // CaptainsSlave->player, extra=0x64
}

class Bloodstain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Bloodstain, 5f);

// TODO: Confirm angle
// instant frontal cone, so show it as an ongoing cleave instead of waiting on a cast that never happens
class Hornswaggle(BossModule module) : Components.Cleave(module, (uint)AID.Hornswaggle, new AOEShapeCone(7f, 45f.Degrees()));

sealed class Keelhaul(BossModule module) : Components.Cleave(module, (uint)AID.Keelhaul, new AOEShapeCone(14f, 60f.Degrees()));

class Rive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rive, new AOEShapeRect(30.5f, 1f));

class Water(BossModule module) : Components.SingleTargetInstant(module, (uint)AID.Water, 1f);

class CaptainMadisonAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.CaptainsGuard, (uint)OID.CaptainsBoy, (uint)OID.CaptainsLeech, (uint)OID.CaptainsSlave]);

class D272CaptainMadisonStates : StateMachineBuilder
{
    public D272CaptainMadisonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CaptainMadisonAdds>()
            .ActivateOnEnter<Hornswaggle>()
            .ActivateOnEnter<Keelhaul>()
            .ActivateOnEnter<Rive>()
            .ActivateOnEnter<Water>()
            .ActivateOnEnter<Bloodstain>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.CFC, Contributors = "Zaventh", GroupID = 28, NameID = 3015)]
public class D272CaptainMadison(WorldState ws, Actor primary) : BossModule(ws, primary, new(-103f, 136f), new ArenaBoundsRect(18f, 20f));

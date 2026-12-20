namespace BossMod.Shadowbringers.Foray.Skirmish.ThubanTheTerrible;

public enum OID : uint
{
    Boss = 0x3333 // R14.400, x1
}

public enum AID : uint
{
    AutoAttack = 21264, // Boss->player, no cast, single-target

    Spin = 24724, // Boss->self, 4.0s cast, range 29 120-degree cone
    Meteor = 24725, // Boss->self, 6.0s cast, range 40 circle
    Scorch = 24726, // Boss->location, 5.0s cast, range 6 circle
    GreatBallOfFire = 24727 // Boss->self, 5.0s cast, range 45 width 16 rect
}

sealed class Spin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spin, new AOEShapeCone(29f, 60f.Degrees()));
sealed class Scorch(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Scorch, 6f);
sealed class GreatBallOfFire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GreatBallOfFire, new AOEShapeRect(45f, 8f));
sealed class Meteor(BossModule module) : Components.RaidwideCast(module, (uint)AID.Meteor);

sealed class ThubanTheTerribleStates : StateMachineBuilder
{
    public ThubanTheTerribleStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Spin>()
            .ActivateOnEnter<Scorch>()
            .ActivateOnEnter<GreatBallOfFire>()
            .ActivateOnEnter<Meteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1726u)]
public sealed class ThubanTheTerrible(WorldState ws, Actor primary) : OpenWorldFate(ws, primary);

namespace BossMod.Shadowbringers.Foray.Skirmish.StillOnlyCountsAsOne;

public enum OID : uint
{
    Boss = 0x33CA, // R16.000, x1
    Clarricie = 0x339A // R0.500, x1
}

public enum AID : uint
{
    AutoAttackBoss = 21264, // Boss->player, no cast, single-target
    AutoAttackClarricie = 21263, // Clarricie->player, no cast, single-target

    Siphon = 24834, // Boss->self, 6.0s cast, range 60 60-degree cone
    Rear = 24855, // Boss->self, 4.0s cast, range 20 circle
    RockOfAges = 25012, // Boss->location, 3.0s cast, range 5 circle
    TuskCharge = 25027, // Boss->location, 4.0s cast, width 20 rect charge
    RunWild = 25029 // Clarricie->Boss, 4.0s cast, single-target, interruptible, buffs Lyuba
}

public enum SID : uint
{
    RunningWild = 2284 // Clarricie->Boss, extra=0x0
}

sealed class Siphon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Siphon, new AOEShapeCone(60f, 30f.Degrees()));
sealed class Rear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rear, 20f);
sealed class RockOfAges(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockOfAges, 5f);
sealed class TuskCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.TuskCharge, 10f);
sealed class RunWild(BossModule module) : Components.CastInterruptHint(module, (uint)AID.RunWild);

sealed class StillOnlyCountsAsOneStates : StateMachineBuilder
{
    public StillOnlyCountsAsOneStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Siphon>()
            .ActivateOnEnter<Rear>()
            .ActivateOnEnter<RockOfAges>()
            .ActivateOnEnter<TuskCharge>()
            .ActivateOnEnter<RunWild>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1734u)]
public sealed class StillOnlyCountsAsOne(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Clarricie));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Clarricie => 2,
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

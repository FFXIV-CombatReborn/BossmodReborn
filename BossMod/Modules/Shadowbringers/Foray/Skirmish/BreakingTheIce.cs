namespace BossMod.Shadowbringers.Foray.Skirmish.BreakingTheIce;

public enum OID : uint
{
    Boss = 0x3332, // R5.040, x1
    FourthLegionMage = 0x3335, // R0.500, x1
    IcePillar = 0x33E4, // R0.800, x4
    IceFamiliar = 0x33F5 // R1.200, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 21264, // Boss->player, no cast, single-target
    MagickedMark = 24952, // FourthLegionMage->player, 3.0s cast, single-target

    AccumulateIceBoss = 25317, // Boss->player, 5.0s cast, range 40 ?-degree cone
    AccumulateIcePillar = 25318, // IcePillar->self, 1.0s cast, range 40 45-degree cone
    ColdWave = 24761, // Boss->location, 3.0s cast, range 8 circle
    IceGuillotine = 24762, // Boss->self, 3.0s cast, range 10 120-degree cone
    Icethrower = 25319, // Boss->self, 10.0s cast, range 40 circle, interruptible
    BandOfIce = 25320 // IceFamiliar->location, 3.0s cast, range 5 circle
}

sealed class AccumulateIceBoss(BossModule module) : Components.BaitAwayCast(module, (uint)AID.AccumulateIceBoss, new AOEShapeCone(40f, 22.5f.Degrees()), endsOnCastEvent: true);
sealed class AccumulateIcePillar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AccumulateIcePillar, new AOEShapeCone(40f, 22.5f.Degrees()));
sealed class ColdWave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ColdWave, 8f);
sealed class IceGuillotine(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IceGuillotine, new AOEShapeCone(10f, 60f.Degrees()));
sealed class Icethrower(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Icethrower);
sealed class BandOfIce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BandOfIce, 5f);

sealed class BreakingTheIceStates : StateMachineBuilder
{
    public BreakingTheIceStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AccumulateIceBoss>()
            .ActivateOnEnter<AccumulateIcePillar>()
            .ActivateOnEnter<ColdWave>()
            .ActivateOnEnter<IceGuillotine>()
            .ActivateOnEnter<Icethrower>()
            .ActivateOnEnter<BandOfIce>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1723u)]
public sealed class BreakingTheIce(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.FourthLegionMage, (uint)OID.IceFamiliar];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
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
                (uint)OID.FourthLegionMage or (uint)OID.IceFamiliar => 2,
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

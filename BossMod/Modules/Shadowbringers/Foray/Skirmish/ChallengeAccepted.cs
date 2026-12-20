namespace BossMod.Shadowbringers.Foray.Skirmish.ChallengeAccepted;

public enum OID : uint
{
    Pagaga = 0x334C, // R0.500, x1
    BerdaTheYounger = 0x334D, // R2.875, x1
    ObdaTheYounger = 0x334E // R2.875, x1
}

public enum AID : uint
{
    AutoAttackPagaga = 21260, // Pagaga->player, no cast, single-target
    AutoAttack = 21263, // BerdaTheYounger/ObdaTheYounger->player, no cast, single-target

    FastBlade = 24798, // Pagaga->player, no cast, single-target
    SavageBlade = 24799, // Pagaga->player, no cast, single-target
    RippingBlade = 24800, // Pagaga->player, no cast, single-target
    BloodCyclone = 24801, // Pagaga->self, 3.0s cast, range 5 circle
    BeastCode = 24802, // Pagaga->player, no cast, single-target, applies Prey

    SwoopingFrenzy = 24804, // BerdaTheYounger/ObdaTheYounger->location, no cast, range 12 circle
    Freefall = 24805, // BerdaTheYounger/ObdaTheYounger->location, 3.0s cast, range 8 circle
    AlpineDraft = 24806, // BerdaTheYounger/ObdaTheYounger->self, 3.0s cast, range 45 width 5 rect
    GoldenTalons = 24807 // BerdaTheYounger/ObdaTheYounger->self, 3.0s cast, range 8 90-degree cone
}

public enum SID : uint
{
    Hubris = 2603, // none->Pagaga/BerdaTheYounger/ObdaTheYounger, extra=0x2
    Prey = 2645 // Pagaga->player, extra=0x0
}

sealed class BloodCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BloodCyclone, 5f);
sealed class Freefall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Freefall, 8f);
sealed class AlpineDraft(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AlpineDraft, new AOEShapeRect(45f, 2.5f));
sealed class GoldenTalons(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GoldenTalons, new AOEShapeCone(8f, 45f.Degrees()));

sealed class ChallengeAcceptedStates : StateMachineBuilder
{
    public ChallengeAcceptedStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<Freefall>()
            .ActivateOnEnter<AlpineDraft>()
            .ActivateOnEnter<GoldenTalons>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1725u, PrimaryActorOID = (uint)OID.Pagaga)]
public sealed class ChallengeAccepted(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.BerdaTheYounger, (uint)OID.ObdaTheYounger];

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
                (uint)OID.Pagaga or (uint)OID.BerdaTheYounger or (uint)OID.ObdaTheYounger => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

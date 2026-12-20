namespace BossMod.Shadowbringers.Foray.Skirmish.OfBeastsAndBraggadocio;

public enum OID : uint
{
    Pagaga = 0x3396, // R0.500, x1
    TamedBandersnatch = 0x33B1, // R3.000, x1
    TamedTorama = 0x33B2 // R3.570, x1
}

public enum AID : uint
{
    AutoAttackPagaga = 21260, // Pagaga->player, no cast, single-target
    AutoAttackBandersnatch = 21263, // TamedBandersnatch->player, no cast, single-target
    AutoAttackTorama = 21264, // TamedTorama->player, no cast, single-target

    FastBlade = 24925, // Pagaga->player, no cast, single-target
    SavageBlade = 24926, // Pagaga->player, no cast, single-target
    RippingBlade = 24927, // Pagaga->player, no cast, single-target
    BloodCyclone = 24928, // Pagaga->self, 3.0s cast, range 5 circle
    RunWild = 24929, // Pagaga->self, 3.0s cast, range 80 circle, buffs pets

    CatchingClaws = 24930, // TamedBandersnatch->self, 3.0s cast, range 9 90-degree cone
    BestialFire = 24931, // TamedBandersnatch->location, 3.0s cast, range 5 circle

    Megablaster = 24932, // TamedTorama->self, 3.0s cast, range 12 90-degree cone
    ChargedWhisker = 24933 // TamedTorama->self, 3.0s cast, range 7 circle
}

sealed class BloodCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BloodCyclone, 5f);
sealed class CatchingClaws(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CatchingClaws, new AOEShapeCone(9f, 45f.Degrees()));
sealed class BestialFire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BestialFire, 5f);
sealed class Megablaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Megablaster, new AOEShapeCone(12f, 45f.Degrees()));
sealed class ChargedWhisker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ChargedWhisker, 7f);

sealed class OfBeastsAndBraggadocioStates : StateMachineBuilder
{
    public OfBeastsAndBraggadocioStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<CatchingClaws>()
            .ActivateOnEnter<BestialFire>()
            .ActivateOnEnter<Megablaster>()
            .ActivateOnEnter<ChargedWhisker>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1717u, PrimaryActorOID = (uint)OID.Pagaga)]
public sealed class OfBeastsAndBraggadocio(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.TamedBandersnatch, (uint)OID.TamedTorama];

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
                (uint)OID.Pagaga or (uint)OID.TamedBandersnatch or (uint)OID.TamedTorama => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

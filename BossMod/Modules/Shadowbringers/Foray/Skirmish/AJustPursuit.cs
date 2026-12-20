namespace BossMod.Shadowbringers.Foray.Skirmish.AJustPursuit;

public enum OID : uint
{
    Boss = 0x3362, // R2.700, x1
    Yamatsumi = 0x3399 // R0.500, x1
}

public enum AID : uint
{
    AutoAttack = 21263, // Boss->player, no cast, single-target

    Illumination = 25009, // Yamatsumi->player, 3.0s cast, single-target
    MightOfTheTengu = 25023, // Boss->player, 3.0s cast, single-target
    CloutOfTheTengu = 25024, // Boss->self, 5.0s cast, range 40 circle
    WileOfTheTengu = 25025, // Boss->self, 6.0s cast, range 40 circle, applies Bleeding
    YamaKagura = 25026 // Boss->self, 4.0s cast, range 40 width 6 rect
}

public enum SID : uint
{
    Bleeding = 2432 // Boss->player, extra=0x0
}

sealed class YamaKagura(BossModule module) : Components.SimpleAOEs(module, (uint)AID.YamaKagura, new AOEShapeRect(40f, 3f));
sealed class MightOfTheTengu(BossModule module) : Components.SingleTargetCast(module, (uint)AID.MightOfTheTengu);
sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.CloutOfTheTengu, (uint)AID.WileOfTheTengu]);

sealed class AJustPursuitStates : StateMachineBuilder
{
    public AJustPursuitStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<YamaKagura>()
            .ActivateOnEnter<MightOfTheTengu>()
            .ActivateOnEnter<Raidwides>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1728u)]
public sealed class AJustPursuit(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Yamatsumi));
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
                (uint)OID.Boss or (uint)OID.Yamatsumi => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

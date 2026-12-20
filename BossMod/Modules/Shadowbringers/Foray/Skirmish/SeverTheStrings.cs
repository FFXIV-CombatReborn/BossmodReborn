namespace BossMod.Shadowbringers.Foray.Skirmish.SeverTheStrings;

public enum OID : uint
{
    Boss = 0x3374, // R0.500, x1
    Archaeodemon = 0x3375 // R1.950, x6 (spawn during fight)
}

public enum AID : uint
{
    AutoAttackAdd = 21264, // Archaeodemon->player, no cast, single-target

    CursedFlameshot = 25057, // Boss->player, 1.0s cast, single-target
    CursedIceblade = 25058, // Boss->player, 1.0s cast, single-target
    CursedLevinbolt = 25059, // Boss->player, 1.0s cast, single-target

    Karma = 25055, // Archaeodemon->self, 5.0s cast, range 30 90-degree cone
    UnholyDarkness = 25056 // Archaeodemon->location, 4.0s cast, range 8 circle
}

public enum SID : uint
{
    Invincibility = 775 // none->Boss, extra=0x0
}

sealed class Karma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Karma, new AOEShapeCone(30f, 45f.Degrees()));
sealed class UnholyDarkness(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UnholyDarkness, 8f);
sealed class Invincibility(BossModule module) : Components.InvincibleStatus(module, (uint)SID.Invincibility);

sealed class SeverTheStringsStates : StateMachineBuilder
{
    public SeverTheStringsStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Karma>()
            .ActivateOnEnter<UnholyDarkness>()
            .ActivateOnEnter<Invincibility>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1732u)]
public sealed class SeverTheStrings(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Archaeodemon];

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
                (uint)OID.Archaeodemon => 2,
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

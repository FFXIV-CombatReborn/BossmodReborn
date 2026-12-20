namespace BossMod.Shadowbringers.Foray.Skirmish.MeanSpirited;

public enum OID : uint
{
    Boss = 0x32FF, // R0.500, x1
    ShikigamiYoki = 0x3300, // R4.000, x1
    ShikigamiKoja = 0x3301, // R1.200, x0 (spawn during fight)
    FourthLegionMystic = 0x335E // R0.500, x2
}

public enum AID : uint
{
    AutoAttack = 21264, // ShikigamiYoki/ShikigamiKoja->player, no cast, single-target

    LunarMansion = 24677, // ShikigamiYoki->self, 4.0s cast, range 12 circle
    Kanabo = 24678, // ShikigamiYoki->self, 3.0s cast, range 40 60-degree cone
    Illumination = 24680, // Boss/FourthLegionMystic->player, 3.0s cast, single-target
    LobeRunner = 24682 // ShikigamiKoja->self, 3.0s cast, range 5 120-degree cone
}

sealed class LunarMansion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LunarMansion, 12f);
sealed class Kanabo(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Kanabo, new AOEShapeCone(40f, 30f.Degrees()));
sealed class LobeRunner(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LobeRunner, new AOEShapeCone(5f, 60f.Degrees()));

sealed class MeanSpiritedStates : StateMachineBuilder
{
    public MeanSpiritedStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<LunarMansion>()
            .ActivateOnEnter<Kanabo>()
            .ActivateOnEnter<LobeRunner>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1736u)]
public sealed class MeanSpirited(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.ShikigamiYoki, (uint)OID.ShikigamiKoja, (uint)OID.FourthLegionMystic];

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
                (uint)OID.ShikigamiYoki or (uint)OID.ShikigamiKoja or (uint)OID.FourthLegionMystic => 2,
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

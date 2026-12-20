namespace BossMod.Shadowbringers.Foray.Skirmish.SeeqAndYouWillFind;

public enum OID : uint
{
    Daguza = 0x3338, // R1.500, x1
    RedCometII = 0x3339, // R1.980, x1
    RedChocobo = 0x33DD // R1.100, x5
}

public enum AID : uint
{
    AutoAttack = 21264, // Daguza/RedCometII/RedChocobo->player, no cast, single-target

    Lunge = 24765, // Daguza->self, 3.0s cast, range 4 width 3 rect
    ChocoKick = 24767, // RedCometII->player, 4.0s cast, single-target
    ChocoMeteorStorm = 24763, // RedCometII->self, 5.0s cast, single-target
    ChocoMeteor = 24769, // RedCometII->location, 7.0s cast, range 60 circle, proximity
    ChocoComet1 = 24768, // RedChocobo->location, 3.0s cast, range 5 circle
    ChocoComet2 = 24770 // RedCometII->location, 3.0s cast, range 5 circle
}

sealed class Lunge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class ChocoComet(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ChocoComet1, (uint)AID.ChocoComet2], 5f);
sealed class ChocoMeteor(BossModule module) : Components.ProximityAOEs(module, (uint)AID.ChocoMeteor, 20f);

sealed class SeeqAndYouWillFindStates : StateMachineBuilder
{
    public SeeqAndYouWillFindStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<ChocoComet>()
            .ActivateOnEnter<ChocoMeteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1735u, PrimaryActorOID = (uint)OID.Daguza)]
public sealed class SeeqAndYouWillFind(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.RedCometII, (uint)OID.RedChocobo];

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
                (uint)OID.RedCometII => 2,
                (uint)OID.Daguza or (uint)OID.RedChocobo => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

namespace BossMod.Shadowbringers.Foray.Skirmish.DeadlyDivination;

public enum OID : uint
{
    Yamatsumi = 0x3397, // R0.500, x1
    ShikigamiSharin = 0x33A8, // R2.000, x1
    FourthLegionMystic = 0x33A9 // R0.500, x3
}

public enum AID : uint
{
    AutoAttack = 21264, // ShikigamiSharin->player, no cast, single-target
    Illumination = 24934, // Yamatsumi/FourthLegionMystic->player, 3.0s cast, single-target
    CrimsonMandate = 24950 // ShikigamiSharin->self, 3.0s cast, range 15 width 4 cross
}

sealed class CrimsonMandate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrimsonMandate, new AOEShapeCross(15f, 2f));

sealed class DeadlyDivinationStates : StateMachineBuilder
{
    public DeadlyDivinationStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrimsonMandate>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1720u, PrimaryActorOID = (uint)OID.Yamatsumi)]
public sealed class DeadlyDivination(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.ShikigamiSharin, (uint)OID.FourthLegionMystic];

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
                (uint)OID.ShikigamiSharin or (uint)OID.FourthLegionMystic => 2,
                (uint)OID.Yamatsumi => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

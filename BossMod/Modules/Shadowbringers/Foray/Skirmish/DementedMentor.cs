namespace BossMod.Shadowbringers.Foray.Skirmish.DementedMentor;

public enum OID : uint
{
    Lovro = 0x33A0, // R0.500, x1
    Meryall = 0x32F3 // R0.500, x1
}

public enum AID : uint
{
    JoltII = 24938, // Lovro->player, no cast, single-target
    VeraeroII = 24941, // Lovro->location, 3.0s cast, range 5 circle
    Piercer = 24943, // Lovro->location, 2.5s cast, range 5 circle
    DeadlyMomentum = 24944 // Lovro->Meryall, no cast, single-target
}

sealed class VeraeroIIPiercer(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.VeraeroII, (uint)AID.Piercer], 5f);

sealed class DementedMentorStates : StateMachineBuilder
{
    public DementedMentorStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VeraeroIIPiercer>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1731u, PrimaryActorOID = (uint)OID.Lovro)]
public sealed class DementedMentor(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Lovro => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

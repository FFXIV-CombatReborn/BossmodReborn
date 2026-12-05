namespace BossMod.Heavensward.Alliance.A25Calofisteri;

class A25CalofisteriStates : StateMachineBuilder
{
    public A25CalofisteriStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DepthCharge>()
            .ActivateOnEnter<Extension2>()
            .ActivateOnEnter<FeintParticleBeam>()
            .ActivateOnEnter<Penetration>()
            .ActivateOnEnter<Graft>()
            .ActivateOnEnter<AuraBurst>()
            .ActivateOnEnter<DancingMad>()
            .ActivateOnEnter<Garrotte>()
            .ActivateOnEnter<Haircut>()
            .ActivateOnEnter<BloodiedNail>()
            .ActivateOnEnter<LivingLocks>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed || (!module.PrimaryActor.IsTargetable && !module.PrimaryActor.InCombat && module.PrimaryActor.HPMP.CurHP <= 1);
    }
}

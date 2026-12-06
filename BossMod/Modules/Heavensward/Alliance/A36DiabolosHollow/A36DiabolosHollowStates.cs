namespace BossMod.Heavensward.Alliance.A36DiabolosHollow;

class A36DiabolosHollowStates : StateMachineBuilder
{
    public A36DiabolosHollowStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Shadethrust>()
            .ActivateOnEnter<HollowCamisado>()
            .ActivateOnEnter<HollowNightmare>()
            .ActivateOnEnter<HollowOmen1>()
            .ActivateOnEnter<HollowOmen2>()
            .ActivateOnEnter<Nox>()
            .ActivateOnEnter<EarthShaker>()
            .ActivateOnEnter<PavorInanis>()
            .ActivateOnEnter<HollowTerror>()
            .ActivateOnEnter<HollowNight>()
            .ActivateOnEnter<HollowNightGaze>()
            .ActivateOnEnter<ParticleBeamTowers>()
            .ActivateOnEnter<ShadowsphereOrbs>()
            .ActivateOnEnter<Blindside>()
            .ActivateOnEnter<DoubleEdge>()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<DeepFlow>()
            .ActivateOnEnter<Adds>();
    }
}

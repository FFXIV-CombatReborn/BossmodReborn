namespace BossMod.Stormblood.Alliance.A22Belias;

class A22BeliasStates : StateMachineBuilder
{
    public A22BeliasStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Fire>()
            .ActivateOnEnter<CrimsonCyclone>()
            .ActivateOnEnter<CrimsonCycloneBounce>()
            .ActivateOnEnter<TimeEruption>()
            .ActivateOnEnter<TimeBomb>()
            .ActivateOnEnter<Eruption>()
            .ActivateOnEnter<EruptionBait>()
            .ActivateOnEnter<TheHandOfTime>()
            .ActivateOnEnter<Hellfire>()
            .ActivateOnEnter<GigasTether>()
            .ActivateOnEnter<FireIV>()
            .ActivateOnEnter<Adds>();
    }
}

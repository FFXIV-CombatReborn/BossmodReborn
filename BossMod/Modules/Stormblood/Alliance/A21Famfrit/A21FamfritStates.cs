namespace BossMod.Stormblood.Alliance.A21Famfrit;

class A21FamfritStates : StateMachineBuilder
{
    public A21FamfritStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Tsunami9>()
            .ActivateOnEnter<TsunamiCone>()
            .ActivateOnEnter<Materialize>()
            .ActivateOnEnter<DarkEwer>()
            .ActivateOnEnter<DarkRain2>()
            .ActivateOnEnter<Explosion>()
            .ActivateOnEnter<DarkeningDeluge>()
            .ActivateOnEnter<BrinyCannonade>()
            .ActivateOnEnter<DarkCannonade>()
            .ActivateOnEnter<WaterIV>()
            .ActivateOnEnter<TidePod>()
            .ActivateOnEnter<Adds>();
    }
}

namespace BossMod.Heavensward.Alliance.A13Cuchulainn;

class A13CuchulainnStates : StateMachineBuilder
{
    public A13CuchulainnStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CorrosiveBile>()
            .ActivateOnEnter<FlailingTentacles2>()
            .ActivateOnEnter<Beckon>()
            .ActivateOnEnter<Devour>()
            .ActivateOnEnter<BileBombardment>()
            .ActivateOnEnter<BileBelow>()
            .ActivateOnEnter<Pestilence>()
            .ActivateOnEnter<BlackLung>()
            .ActivateOnEnter<BlackPhlegm>()
            .ActivateOnEnter<Adds>();
    }
}

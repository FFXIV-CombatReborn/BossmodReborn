namespace BossMod.Heavensward.Alliance.A32FerdiadHollow;

class A32FerdiadHollowStates : StateMachineBuilder
{
    public A32FerdiadHollowStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Blackbolt>()
            .ActivateOnEnter<BlackWind>()
            .ActivateOnEnter<Blackfire2>()
            .ActivateOnEnter<JestersJig1>()
            .ActivateOnEnter<JestersReap>()
            .ActivateOnEnter<JestersReward>()
            .ActivateOnEnter<JongleursX>()
            .ActivateOnEnter<JugglingSphere>()
            .ActivateOnEnter<JugglingSphere2>()
            .ActivateOnEnter<LuckyPierrot2>()
            .ActivateOnEnter<WormholeExplosion>()
            .ActivateOnEnter<DebilitatorPuddles>()
            .ActivateOnEnter<Icefall>()
            .ActivateOnEnter<AbyssalScythe>()
            .ActivateOnEnter<PetrifyingEye>()
            .ActivateOnEnter<Flameflow1>()
            .ActivateOnEnter<LuckyPierrot1>()
            .ActivateOnEnter<Adds>();
    }
}

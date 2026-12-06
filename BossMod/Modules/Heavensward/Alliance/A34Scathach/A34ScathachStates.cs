namespace BossMod.Heavensward.Alliance.A34Scathach;

class A34ScathachStates : StateMachineBuilder
{
    public A34ScathachStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThirtyThorns>()
            .ActivateOnEnter<ThirtySouls>()
            .ActivateOnEnter<ThirtyArrows2>()
            .ActivateOnEnter<ThirtyArrows1>()
            .ActivateOnEnter<TheDragonsVoice>()
            .ActivateOnEnter<TheRamsVoice>()
            .ActivateOnEnter<Shadethrust>()
            .ActivateOnEnter<BlindingShadow1>()
            .ActivateOnEnter<Shadespin>()
            .ActivateOnEnter<ThirtySickles>()
            .ActivateOnEnter<Shadesmite>()
            .ActivateOnEnter<Shadesmite2>()
            .ActivateOnEnter<Shadesmite3>()
            .ActivateOnEnter<Nox>()
            .ActivateOnEnter<ThirtyCries>()
            .ActivateOnEnter<ShadowLinks>()
            .ActivateOnEnter<ShadowLimbGaze>()
            .ActivateOnEnter<ParticleBeamTowers>()
            .ActivateOnEnter<ConnlaSeparation>()
            .ActivateOnEnter<MarrowDrain1>()
            .ActivateOnEnter<MarrowDrain2>()
            .ActivateOnEnter<MarrowDrain3>()
            .ActivateOnEnter<Pitfall>()
            .ActivateOnEnter<FullSwing>()
            .ActivateOnEnter<BigHug>()
            .ActivateOnEnter<Adds>();
    }
}

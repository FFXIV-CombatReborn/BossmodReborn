namespace BossMod.Heavensward.Alliance.A31DeathgazeHollow;

class A31DeathgazeHollowStates : StateMachineBuilder
{
    public A31DeathgazeHollowStates(A31DeathgazeHollow module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DarkII>()
            .ActivateOnEnter<BoltOfDarkness3>()
            .ActivateOnEnter<Benediction>()
            .ActivateOnEnter<VoidDeath>()
            .ActivateOnEnter<VoidDeathPull>()
            .ActivateOnEnter<VoidDeathIV>()
            .ActivateOnEnter<VoidAeroII>()
            .ActivateOnEnter<FierceWind>()
            .ActivateOnEnter<VoidAeroIIIAOE>()
            .ActivateOnEnter<VoidBlizzardIIIAOE>()
            .ActivateOnEnter<VoidBlizzardIVAOE>()
            .ActivateOnEnter<VoidAeroIV>()
            .ActivateOnEnter<Unknown3>()
            .ActivateOnEnter<Doomsay>()
            .ActivateOnEnter<Adds>();
    }
}

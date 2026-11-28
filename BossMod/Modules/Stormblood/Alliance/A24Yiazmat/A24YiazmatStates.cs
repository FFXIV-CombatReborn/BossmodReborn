namespace BossMod.Stormblood.Alliance.A24Yiazmat;

class A24YiazmatStates : StateMachineBuilder
{
    public A24YiazmatStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RakeTB>()
            .ActivateOnEnter<RakeSpread>()
            .ActivateOnEnter<RakeLine>()
            .ActivateOnEnter<StoneBreath>()
            .ActivateOnEnter<DustStorm2>()
            .ActivateOnEnter<WhiteBreath>()
            .ActivateOnEnter<GustFront>()
            .ActivateOnEnter<MagneticLysis>()
            .ActivateOnEnter<MagneticLysisPolarity>()
            .ActivateOnEnter<Cyclone1>()
            .ActivateOnEnter<CycloneTornadoes>()
            .ActivateOnEnter<DeathStrike>()
            .ActivateOnEnter<AncientAero>()
            .ActivateOnEnter<WindAzerTether>()
            .ActivateOnEnter<Karma>()
            .ActivateOnEnter<UnholyDarkness>()
            .ActivateOnEnter<ArchaeodemonTether>()
            .ActivateOnEnter<SolarStorm1>()
            .ActivateOnEnter<Adds>();
    }
}

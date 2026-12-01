namespace BossMod.Heavensward.Alliance.A33ProtoUltima;

class A33ProtoUltimaStates : StateMachineBuilder
{
    public A33ProtoUltimaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AetherialPool>()
            .ActivateOnEnter<AetherBend>()
            .ActivateOnEnter<Supernova1>()
            .ActivateOnEnter<WreckingBall>()
            .ActivateOnEnter<AetherochemicalFlare>()
            .ActivateOnEnter<AetherochemicalLaser1>()
            .ActivateOnEnter<AetherochemicalLaser2>()
            .ActivateOnEnter<AetherochemicalLaser3>()
            .ActivateOnEnter<CitadelBuster2>()
            .ActivateOnEnter<Touchdown>()
            .ActivateOnEnter<FlareStar>()
            .ActivateOnEnter<Rotoswipe>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<DiffractiveLaser2>()
            .ActivateOnEnter<IntegratedAetheromodulator>()
            .ActivateOnEnter<LightPillar2>()
            .ActivateOnEnter<SupernovaEnrage>()
            .ActivateOnEnter<AetherCollectorTether>()
            .ActivateOnEnter<CenterStack>()
            .ActivateOnEnter<Adds>();
    }
}

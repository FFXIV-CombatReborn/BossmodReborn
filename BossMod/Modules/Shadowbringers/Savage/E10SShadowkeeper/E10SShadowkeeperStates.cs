namespace BossMod.Shadowbringers.Savage.E10SShadowkeeper;

sealed class E10SShadowkeeperStates : StateMachineBuilder
{
    public E10SShadowkeeperStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DeepshadowNova>()
            .ActivateOnEnter<UmbraSmash>()
            .ActivateOnEnter<ThroneOfShadow>()
            .ActivateOnEnter<ShadowyEruption>()
            .ActivateOnEnter<SwathOfSilenceTeleport>()
            .ActivateOnEnter<DoomArc>()
            .ActivateOnEnter<Cones>()
            .ActivateOnEnter<BarbsOfAgony>()
            .ActivateOnEnter<CloakOfShadowsFirst>()
            .ActivateOnEnter<CloakOfShadowsSecond>()
            .ActivateOnEnter<DistantScream>()
            .ActivateOnEnter<ShadowsEdge>()
            .ActivateOnEnter<DarknessUnleashed>()
            .ActivateOnEnter<ShadowCleave>()
            .ActivateOnEnter<ShadowOfAHero>()
            .ActivateOnEnter<BlightingBurst>()
            .ActivateOnEnter<Shadefire>()
            .ActivateOnEnter<Flameshadow>();
    }
}

namespace BossMod.Heavensward.Alliance.A21ArachneEve;

sealed class A21ArachneEveStates : StateMachineBuilder
{
    public A21ArachneEveStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SpiderWeb>()
            .ActivateOnEnter<DarkSpike>()
            .ActivateOnEnter<SilkenSpray>()
            .ActivateOnEnter<ShadowBurst>()
            .ActivateOnEnter<SpiderThread>()
            .ActivateOnEnter<FrondAffeared>()
            .ActivateOnEnter<Pitfall>()
            .ActivateOnEnter<Tremblor>()
            .ActivateOnEnter<Silkscreen>()
            .ActivateOnEnter<Implosion>()
            .ActivateOnEnter<EmergeRaidwide>()
            .ActivateOnEnter<StickyWicket>()
            .ActivateOnEnter<StickyWicketChains>()
            .ActivateOnEnter<SpiderThreadTether>()
            .ActivateOnEnter<EarthAetherOrbs>()
            .ActivateOnEnter<ArachneWeb>()
            .ActivateOnEnter<BilePuddle>()
            .ActivateOnEnter<WebPuddle>()
            .ActivateOnEnter<Adds>();
    }
}

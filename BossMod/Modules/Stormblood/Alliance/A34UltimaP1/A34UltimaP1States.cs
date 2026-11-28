namespace BossMod.Stormblood.Alliance.A34UltimaP1;

class A34UltimaP1States : StateMachineBuilder
{
    public A34UltimaP1States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HolyIVBait>()
            .ActivateOnEnter<HolyIVSpread>()
            .ActivateOnEnter<AuralightAOE>()
            .ActivateOnEnter<AuralightRect>()
            .ActivateOnEnter<GrandCross>()
            .ActivateOnEnter<Plummet>()
            .ActivateOnEnter<TimeEruption>()
            .ActivateOnEnter<Eruption2>()
            .ActivateOnEnter<Materialize>()
            .ActivateOnEnter<PrevailingCurrent>()
            .ActivateOnEnter<DarkCannonade>()
            .ActivateOnEnter<ControlTower1>()
            .ActivateOnEnter<ControlTower2>()
            .ActivateOnEnter<Towerfall>()
            .ActivateOnEnter<Hammerfall>()
            .ActivateOnEnter<ExtremeEdge1>()
            .ActivateOnEnter<ExtremeEdge2>()
            .ActivateOnEnter<UltimateIllusion>()
            .ActivateOnEnter<ArenaObstacles>()
            .ActivateOnEnter<Adds>();
    }
}

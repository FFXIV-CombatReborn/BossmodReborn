namespace BossMod.Stormblood.Alliance.A12Hashmal;

class A12HashmalStates : StateMachineBuilder
{
    public A12HashmalStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<QuakeIV>()
            .ActivateOnEnter<Landwaster2>()
            .ActivateOnEnter<Demolish>()
            .ActivateOnEnter<ControlTower1>()
            .ActivateOnEnter<CommandTower3>()
            .ActivateOnEnter<SubmissionTower>()
            .ActivateOnEnter<ToDust>()
            .ActivateOnEnter<Sanction>()
            .ActivateOnEnter<Towerfall>()
            .ActivateOnEnter<Towerfall2>()
            .ActivateOnEnter<TowerObstacles>()
            .ActivateOnEnter<RockCutter>()
            .ActivateOnEnter<JaggedEdge>()
            .ActivateOnEnter<ControlTower2>()
            .ActivateOnEnter<CommandTower4>()
            .ActivateOnEnter<ExtremeEdge>()
            .ActivateOnEnter<Hammerfall>()
            .ActivateOnEnter<EarthShaker>()
            .ActivateOnEnter<FallingRock>()
            .ActivateOnEnter<FallingBoulder>()
            .ActivateOnEnter<Adds>();
    }
}

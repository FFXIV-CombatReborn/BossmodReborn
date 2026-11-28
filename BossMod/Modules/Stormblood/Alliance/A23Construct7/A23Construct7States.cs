namespace BossMod.Stormblood.Alliance.A23Construct7;

class A23Construct7States : StateMachineBuilder
{
    public A23Construct7States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ComputationMode>()
            .ActivateOnEnter<Destroy1>()
            .ActivateOnEnter<Destroy2>()
            .ActivateOnEnter<Accelerate>()
            .ActivateOnEnter<Compress1>()
            .ActivateOnEnter<Compress2>()
            .ActivateOnEnter<Pulverize1>()
            .ActivateOnEnter<Pulverize2>()
            .ActivateOnEnter<Ignite1>()
            .ActivateOnEnter<Ignite2>()
            .ActivateOnEnter<Lithobrake>()
            .ActivateOnEnter<LithobrakeRaidwide>()
            .ActivateOnEnter<Incinerate>()
            .ActivateOnEnter<Subtract>()
            .ActivateOnEnter<Ventilate>()
            .ActivateOnEnter<Triboelectricity>()
            .ActivateOnEnter<Missiles>()
            .ActivateOnEnter<AccelerationBomb>()
            .ActivateOnEnter<PolarityTether>()
            .ActivateOnEnter<Dispose>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () => module.PrimaryActor.IsDead || module.PrimaryActor.HPMP.CurHP == default;
    }
}

namespace BossMod.Heavensward.Alliance.A12IrminsulSawtooth;

class A12IrminsulSawtoothStates : StateMachineBuilder
{
    public A12IrminsulSawtoothStates(A12IrminsulSawtooth module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WhiteBreath>()
            .ActivateOnEnter<MeanThrash>()
            .ActivateOnEnter<MeanThrashKnockback>()
            .ActivateOnEnter<SawtoothCleave>()
            .ActivateOnEnter<Rootstorm>()
            .ActivateOnEnter<Ambush>()
            .ActivateOnEnter<ShockwaveStomp>()
            .ActivateOnEnter<MucusBomb>()
            .ActivateOnEnter<MucusBombTether>()
            .ActivateOnEnter<MucusSpray>()
            .ActivateOnEnter<ResistanceHint>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && (module.Sawtooth()?.IsDeadOrDestroyed ?? true);
    }
}
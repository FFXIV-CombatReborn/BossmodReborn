namespace BossMod.Shadowbringers.Foray.TheDalriada.DAL1Gauntlet;

sealed class DAL1GauntletStates : StateMachineBuilder
{
    public DAL1GauntletStates(DAL1Gauntlet module) : base(module)
    {

        // Blackburn despawns during the infantry wave, ~18s before the Augur
        // becomes targetable. The Augur also despawns before the last pair arrives.
        // Advance on the incoming wave, never on a missing actor.
        TrivialPhase(default)
            .ActivateOnEnter<ArenaChange>()
            .ActivateOnEnter<BallisticImpact>()
            .ActivateOnEnter<SurfaceMissile>()
            .ActivateOnEnter<TerminusEst>()
            .ActivateOnEnter<TerminusEstUnseen>()
            .ActivateOnEnter<CeruleumExplosion>()
            .Raw.Update = () => module.BossAugur is { IsTargetable: true } || module.LastWaveStarted;
        TrivialPhase(1u)
            .ActivateOnEnter<Pyroclysm>()
            .ActivateOnEnter<SeventyFourDegrees>()
            .ActivateOnEnter<FlamingCyclone>()
            .ActivateOnEnter<Turbine>()
            .ActivateOnEnter<SanctifiedQuakeIII>()
            .Raw.Update = () => module.LastWaveStarted;
        TrivialPhase(2u)
            .ActivateOnEnter<Stormcall>()
            .ActivateOnEnter<NorthSouthwind>()
            .ActivateOnEnter<NihilitysSong>()
            .ActivateOnEnter<PainStormFrigidPulsePainfulGust>()
            .ActivateOnEnter<BroadsideBarrage>()
            .Raw.Update = () => module.BossAlkonost is { IsDeadOrDestroyed: true } && module.BossCrow is { IsDeadOrDestroyed: true };
    }
}

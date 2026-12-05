namespace BossMod.Stormblood.Raid.O1NAlteRoite;

sealed class O1NAlteRoiteStates : StateMachineBuilder
{
    public O1NAlteRoiteStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FireOrbs>()
            .ActivateOnEnter<Roar>()
            .ActivateOnEnter<ThinIce>()
            .ActivateOnEnter<Charybdis>()
            .ActivateOnEnter<TwinBoltTetheredBuster>()
            .ActivateOnEnter<BreathWingKB>()
            .ActivateOnEnter<ClampAOE>()
            .ActivateOnEnter<ClampKB>()
            .ActivateOnEnter<DownburstKB>()
            .ActivateOnEnter<DownburstTornado>()
            .ActivateOnEnter<TwinBoltAOE>()
            .ActivateOnEnter<BlazeLevinStackSpread>();
    }
}

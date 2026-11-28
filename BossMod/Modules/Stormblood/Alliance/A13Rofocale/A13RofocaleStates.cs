namespace BossMod.Stormblood.Alliance.A13Rofocale;

class A13RofocaleStates : StateMachineBuilder
{
    public A13RofocaleStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrushHelm>()
            .ActivateOnEnter<Chariot>()
            .ActivateOnEnter<ChariotBait>()
            .ActivateOnEnter<TrampleHint>()
            .ActivateOnEnter<ChariotRush>()
            .ActivateOnEnter<CryOfVictory>()
            .ActivateOnEnter<HeavenlySubjugation>()
            .ActivateOnEnter<HeavenlySubjugationAOE>()
            .ActivateOnEnter<PompAndCircumstance>()
            .ActivateOnEnter<PompAndCircumstanceAOE>()
            .ActivateOnEnter<DarkGeas>()
            .ActivateOnEnter<CrushWeapon2>()
            .ActivateOnEnter<Maverick>()
            .ActivateOnEnter<Karma>()
            .ActivateOnEnter<UnholyDarkness>()
            .ActivateOnEnter<Embrace2>()
            .ActivateOnEnter<EmbraceTraps>()
            .ActivateOnEnter<Adds>();
    }
}

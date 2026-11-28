namespace BossMod.Stormblood.Alliance.A14Argath;

class A14ArgathStates : StateMachineBuilder
{
    public A14ArgathStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CripplingBlow>()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<ColdbloodDonut>()
            .ActivateOnEnter<ColdbloodProximity>()
            .ActivateOnEnter<GnawingDread>()
            .ActivateOnEnter<CrushWeapon2>()
            .ActivateOnEnter<JudgmentBlade>()
            .ActivateOnEnter<Trepidation>()
            .ActivateOnEnter<ShadeTether>()
            .ActivateOnEnter<Soulfix>()
            .ActivateOnEnter<Heartless>()
            .ActivateOnEnter<Unrelenting2>()
            .ActivateOnEnter<SelfDetonate>()
            .ActivateOnEnter<DivineCommandmentFlee>()
            .ActivateOnEnter<DivineCommandmentTurn>()
            .ActivateOnEnter<Adds>();
    }
}

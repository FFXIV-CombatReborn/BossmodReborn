namespace BossMod.RealmReborn.Alliance.A14Phlegethon;

class A14PhlegethonStates : StateMachineBuilder
{
    public A14PhlegethonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MegiddoFlame2>()
            .ActivateOnEnter<MegiddoFlame3>()
            .ActivateOnEnter<MegiddoFlame4>()
            .ActivateOnEnter<MegiddoFlame5>()
            .ActivateOnEnter<MoonfallSlash>()
            .ActivateOnEnter<VacuumSlash2>()
            .ActivateOnEnter<AbyssalSlash2>()
            .ActivateOnEnter<AbyssalSlash3>()
            .ActivateOnEnter<AbyssalSlash4>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<GreatDivide>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<Pads>()
            .ActivateOnEnter<AncientFlareVoidzone>()
            .ActivateOnEnter<DynamicArenaBorder>();

    }
}

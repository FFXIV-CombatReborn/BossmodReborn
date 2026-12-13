namespace BossMod.RealmReborn.Alliance.A12Thanatos;

class A12ThanatosStates : StateMachineBuilder
{
    public A12ThanatosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Cloudscourge>()
            .ActivateOnEnter<VoidFireII>()
            .ActivateOnEnter<AstralLight>()
            .ActivateOnEnter<CrepusculeBlade>()
            .ActivateOnEnter<DarkMist>()
            .ActivateOnEnter<SweetSteel>()
            .ActivateOnEnter<CrepusculeInterrupt>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<AstralRealignment>();
    }
}

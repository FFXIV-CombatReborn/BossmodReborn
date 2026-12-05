namespace BossMod.Heavensward.Alliance.A22Forgall;

class A22ForgallStates : StateMachineBuilder
{
    public A22ForgallStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BrandOfTheFallen>()
            .ActivateOnEnter<MegiddoFlame2>()
            .ActivateOnEnter<DarkEruption2>()
            .ActivateOnEnter<DarkEruptionBait>()
            .ActivateOnEnter<MortalRay>()
            .ActivateOnEnter<Mow>()
            .ActivateOnEnter<TailDrive>()
            .ActivateOnEnter<RottenBreath>()
            .ActivateOnEnter<Necropurge>()
            .ActivateOnEnter<ShriveledTalonTether>()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<Voidblood>()
            .ActivateOnEnter<SweetSteel>()
            .ActivateOnEnter<BeguilingMist>()
            .ActivateOnEnter<VoidFireIV>()
            .ActivateOnEnter<EvilMist>()
            .ActivateOnEnter<HellWind>()
            .ActivateOnEnter<ManaExplosion>()
            .ActivateOnEnter<MegaDeath>()
            .ActivateOnEnter<MegaDeathPuddles>()
            .ActivateOnEnter<PunishingRay>()
            .ActivateOnEnter<Adds>();
    }
}

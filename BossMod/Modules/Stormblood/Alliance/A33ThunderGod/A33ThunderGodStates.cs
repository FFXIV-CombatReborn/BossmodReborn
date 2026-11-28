namespace BossMod.Stormblood.Alliance.A33ThunderGod;

class A33ThunderGodStates : StateMachineBuilder
{
    public A33ThunderGodStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ColosseumArena>()
            .ActivateOnEnter<BalanceAsunder>()
            .ActivateOnEnter<HallowedBolt>()
            .ActivateOnEnter<HallowedBoltStack>()
            .ActivateOnEnter<EphemeralDivineRuination>()
            .ActivateOnEnter<TGHolySword>()
            .ActivateOnEnter<CleansingStrike>()
            .ActivateOnEnter<Shadowblade>()
            .ActivateOnEnter<ShadowbladePuddles>()
            .ActivateOnEnter<CrushHelm>()
            .ActivateOnEnter<CrushWeapon>()
            .ActivateOnEnter<CrushAccessory>()
            .ActivateOnEnter<CrushArmor>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<Duskblade>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed || module.PrimaryActor.HPMP.CurHP == 0u || module.PrimaryActor.HPMP.CurHP == 1u && !module.PrimaryActor.IsTargetable;
    }
}

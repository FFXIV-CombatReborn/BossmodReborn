namespace BossMod.Stormblood.Trial.T07Byakko;

class T07ByakkoStates : StateMachineBuilder
{
    public T07ByakkoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<StormPulse>()
            .ActivateOnEnter<HeavenlyStrike>()
            .ActivateOnEnter<HeavenlyStrikeSpread>()
            .ActivateOnEnter<SweepTheLeg1>()
            .ActivateOnEnter<SweepTheLeg3>()
            .ActivateOnEnter<TheRoarOfThunder>()
            .ActivateOnEnter<ImperialGuard>()
            .ActivateOnEnter<HighestStakes>()
            .ActivateOnEnter<Bombogenesis>()
            .ActivateOnEnter<WhiteHerald>()
            .ActivateOnEnter<SteelClaw>()
            .ActivateOnEnter<AratamaPuddle>()
            .ActivateOnEnter<IntermissionAratama>()
            .ActivateOnEnter<IntermissionArena>()
            .ActivateOnEnter<FireAndLightning>()
            .ActivateOnEnter<DistantClap>()
            .ActivateOnEnter<HundredfoldHavoc>()
            .ActivateOnEnter<AratamaForce>();
    }
}

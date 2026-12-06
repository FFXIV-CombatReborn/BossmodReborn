namespace BossMod.Stormblood.Alliance.A32Agrias;

class A32AgriasStates : StateMachineBuilder
{
    public A32AgriasStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DivineLight>()
            .ActivateOnEnter<CleansingStrike>()
            .ActivateOnEnter<HeavenlyJudgment>()
            .ActivateOnEnter<JudgmentBlade>()
            .ActivateOnEnter<ThunderSlash>()
            .ActivateOnEnter<NorthswainsStrikeEphemeralKnight>()
            .ActivateOnEnter<CleansingFlameSpread>()
            .ActivateOnEnter<HallowedBolt>()
            .ActivateOnEnter<MortalBlow>()
            .ActivateOnEnter<DivineRuination>()
            .ActivateOnEnter<HeavenlyShield>()
            .ActivateOnEnter<HeavenlySword>()
            .ActivateOnEnter<Adds>();
    }
}

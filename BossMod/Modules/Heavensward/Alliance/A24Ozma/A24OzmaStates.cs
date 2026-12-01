namespace BossMod.Heavensward.Alliance.A24Ozma;

sealed class A24OzmaStates : StateMachineBuilder
{
    public A24OzmaStates(BossModule module) : base(module)
    {
        bool IsWipedOrLeftRaid() => module.Raid.Player() is Actor player && player.Position is var p && !(p.InSquare(new(300f, 265f), 80f) || p.InSquare(new(280f, -404.5f), 40f))
        || module.WorldState.CurrentCFCID != 168u;
        TrivialPhase()
            .ActivateOnEnter<ArenaChanges>()
            .ActivateOnEnter<MeteorImpact>()
            .ActivateOnEnter<HolyKB>()
            .ActivateOnEnter<Holy>()
            .ActivateOnEnter<AccelerationBomb>()
            .ActivateOnEnter<BlackHole>()
            .ActivateOnEnter<Assimilation>()
            .ActivateOnEnter<Meteor>()
            .ActivateOnEnter<MeteorStack>()
            .ActivateOnEnter<Tornado>()
            .ActivateOnEnter<FlareStar>()
            .ActivateOnEnter<Execration>()
            .ActivateOnEnter<OzmasphereOrbs>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () => module.PrimaryActor.IsDead || (module.PrimaryActor.IsDestroyed && IsWipedOrLeftRaid());
    }
}

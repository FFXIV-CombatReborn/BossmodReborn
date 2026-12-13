namespace BossMod.Heavensward.Alliance.A24Ozma;

sealed class A24OzmaStates : StateMachineBuilder
{
    public A24OzmaStates(BossModule module) : base(module)
    {
        bool IsWipedOrLeftRaid()
        {
            if (module.WorldState.CurrentCFCID != 168u)
            {
                return true;
            }

            if (module.Raid.Player() is Actor player && !(player.Position.InSquare(new(300f, 265f), 80f) || player.Position.InSquare(new(280f, -404.5f), 40f)))
            {
                return true;
            }

            foreach (var p in module.Raid.WithoutSlot(false, true, true))
            {
                if (p.InCombat)
                {
                    return false;
                }
            }

            foreach (var b in module.Enemies((uint)OID.Boss))
            {
                if (b.InCombat)
                {
                    return false;
                }
            }

            foreach (var s in module.Enemies((uint)OID.Ozmashade))
            {
                if (!s.IsDeadOrDestroyed)
                {
                    return false;
                }
            }

            return true;
        }
        bool AnyBossDead()
        {
            foreach (var b in module.Enemies((uint)OID.Boss))
            {
                if (b.IsDead)
                {
                    return true;
                }
            }

            return false;
        }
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
            .Raw.Update = () => module.PrimaryActor.IsDead || AnyBossDead() || module.PrimaryActor.IsDestroyed && IsWipedOrLeftRaid();
    }
}

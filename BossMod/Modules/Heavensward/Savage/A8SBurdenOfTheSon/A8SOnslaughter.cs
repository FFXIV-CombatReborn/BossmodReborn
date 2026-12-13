namespace BossMod.Heavensward.Savage.A8SBurdenOfTheSon;

sealed class A8SOnslaughterStates : StateMachineBuilder
{
    private DateTime _robotsGone;

    public A8SOnslaughterStates(BossModule module) : base(module)
    {
        SimplePhase(default, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<PerpetualRay>()
            .ActivateOnEnter<SeedOfTheSky>()
            .ActivateOnEnter<MegaBeamOnslaughter>()
            .ActivateOnEnter<SteamGasket>()
            .ActivateOnEnter<ExecutionTethers>()
            .ActivateOnEnter<MindBlast>()
            .ActivateOnEnter<MindBlastRaidwide>()
            .ActivateOnEnter<Mirage>()
            .ActivateOnEnter<MirageGaze>()
            .ActivateOnEnter<Supercharge>()
            .ActivateOnEnter<BrawlerAttachment>()
            .ActivateOnEnter<Height>()
            .ActivateOnEnter<BioArithmeticks>()
            .ActivateOnEnter<Enumeration>()
            .ActivateOnEnter<ElementalJammer>()
            .ActivateOnEnter<CompressedLightning>()
            .ActivateOnEnter<SuperCyclone>()
            .ActivateOnEnter<SuperCycloneKnockback>()
            .ActivateOnEnter<UltraFlash>()
            .ActivateOnEnter<EarthMissile>()
            .ActivateOnEnter<IceMissile>()
            .ActivateOnEnter<PowerPlasmaGamma>()
            .ActivateOnEnter<SludgePuddle>()
            .ActivateOnEnter<IcePuddle>()
            .ActivateOnEnter<IcePuddleGrown>()
            .ActivateOnEnter<SelfDetonateVortexer>()
            .ActivateOnEnter<SelfDetonateBrawler>(), "Onslaughter + robots")
            .Raw.Update = () =>
            {
                if (!module.PrimaryActor.IsDeadOrDestroyed)
                {
                    return false;
                }
                if (module.Enemies((uint)OID.BruteJustice).Count != 0)
                {
                    return true;
                }
                var robots = module.Enemies(A8SOnslaughter.Robots);
                var count = robots.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (!robots[i].IsDeadOrDestroyed)
                    {
                        _robotsGone = default;
                        return false;
                    }
                }
                if (_robotsGone == default)
                {
                    _robotsGone = module.WorldState.CurrentTime;
                }
                return (module.WorldState.CurrentTime - _robotsGone).TotalSeconds > 5d;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", PrimaryActorOID = (uint)OID.Onslaughter, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 150u, NameID = 4707u, SortOrder = 1)]
public sealed class A8SOnslaughter(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(24f), onlyLoadIfTargetable: true)
{
    public static readonly uint[] Robots = [(uint)OID.Blaster, (uint)OID.BlasterMirage, (uint)OID.Brawler, (uint)OID.Swindler, (uint)OID.Vortexer];
    private static readonly uint[] _others = [(uint)OID.SteamRegulatorA, (uint)OID.SteamRegulatorB, (uint)OID.SteamGasket, (uint)OID.PowerPlasmaBeta, (uint)OID.PowerPlasmaGamma];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        A8SPriorities.Apply(actor, hints);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(Robots));
        Arena.Actors(Enemies(_others));
    }
}

static class A8SPriorities
{
    public static void Apply(Actor actor, AIHints hints)
    {
        var nisiA = actor.FindStatus((uint)SID.FinalDecreeNisiA) != null;
        var nisiB = actor.FindStatus((uint)SID.FinalDecreeNisiB) != null;
        var count = hints.PotentialTargets.Count;
        var tethered = false;
        for (var i = 0; i < count; ++i)
        {
            var a = hints.PotentialTargets[i].Actor;
            if (a.OID is (uint)OID.SteamRegulatorA or (uint)OID.SteamRegulatorB && a.Tether.Target == actor.InstanceID)
            {
                tethered = true;
                break;
            }
        }
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.SteamRegulatorA or (uint)OID.SteamRegulatorB when tethered => e.Actor.Tether.Target == actor.InstanceID ? 3 : AIHints.Enemy.PriorityInvincible,
                (uint)OID.SteamRegulatorA => nisiA ? 3 : AIHints.Enemy.PriorityInvincible,
                (uint)OID.SteamRegulatorB => nisiB ? 3 : AIHints.Enemy.PriorityInvincible,
                (uint)OID.SteamGasket or (uint)OID.JStorm or (uint)OID.Waterspout or (uint)OID.SteamBomb => AIHints.Enemy.PriorityInvincible,
                (uint)OID.Blaster or (uint)OID.PowerPlasmaBeta => 2,
                _ => e.Priority
            };
        }
    }
}

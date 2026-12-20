namespace BossMod.Dawntrail.Quantum.Q1FinalVerse;

sealed class Q1FinalVerseStates : StateMachineBuilder
{
    private readonly Q1FinalVerse _module;

    public Q1FinalVerseStates(Q1FinalVerse module) : base(module)
    {
        _module = module;
        DeathPhase(default, SinglePhase)
            .ActivateOnEnter<Quantumlevel>()
            .ActivateOnEnter<TerrorEyeVoidTrapBallOfFire>()
            .ActivateOnEnter<BladeOfFirstLight>()
            .ActivateOnEnter<ChainsOfCondemnation>()
            .ActivateOnEnter<ChainsOfCondemnationDamage>()
            .ActivateOnEnter<BoundsOfSinPull>()
            .ActivateOnEnter<BoundsOfSinSmallAOE>()
            .ActivateOnEnter<BoundsOfSinEnd>()
            .ActivateOnEnter<BallOfFireBait>()
            .ActivateOnEnter<Eruption>()
            .ActivateOnEnter<UnholyDarkness>()
            .ActivateOnEnter<SelfDestruct>()
            .ActivateOnEnter<SearingChain>()
            .ActivateOnEnter<SearingChainCross>()
            .ActivateOnEnter<Spinelash>()
            .ActivateOnEnter<Vodoriga>()
            .ActivateOnEnter<ShackleSpreadHint>()
            .ActivateOnEnter<ShackleHint>()
            .ActivateOnEnter<ArcaneFont>()
            .ActivateOnEnter<HellishEarthPull>()
            .ActivateOnEnter<ManifoldLashingsTower>()
            .ActivateOnEnter<ManifoldLashingsTail>()
            .ActivateOnEnter<Flameborn>()
            .ActivateOnEnter<FlamebornAura>()
            .ActivateOnEnter<CrimeAndPunishmentHint>()
            .ActivateOnEnter<SinBearer>()
            .ActivateOnEnter<Doom>();
    }

    enum QuantumLevel
    {
        Level15,
        Level20,
        Level25,
        Level30,
        Level35,
        Level40
    }

    private void SinglePhase(uint id)
    {
        var dispatch = new Dictionary<QuantumLevel, (uint, Action<uint>)>
        {
            [QuantumLevel.Level15] = (1u, SinglePhaseRest),
            [QuantumLevel.Level20] = (2u, SinglePhaseRest),
            [QuantumLevel.Level25] = (3u, SinglePhaseRest),
            [QuantumLevel.Level30] = (4u, SinglePhaseRest),
            [QuantumLevel.Level35] = (5u, SinglePhaseRest),
            [QuantumLevel.Level40] = (6u, SinglePhaseQ40),
        };

        ConditionFork(id, default, () => _module.FindComponent<Quantumlevel>()!.QuantumLevel >= 15u, SelectCase, dispatch, "Select quantum level")
            .DeactivateOnExit<Quantumlevel>();
    }

    private QuantumLevel SelectCase()
    {
        return _module.FindComponent<Quantumlevel>()!.QuantumLevel switch
        {
            >= 35u and < 40u => QuantumLevel.Level35,
            >= 30u and < 35u => QuantumLevel.Level30,
            >= 25u and < 30u => QuantumLevel.Level25,
            >= 20u and < 25u => QuantumLevel.Level20,
            < 20u => QuantumLevel.Level15,
            _ => QuantumLevel.Level40
        };
    }

    private Actor? Eater() => _module.BossEater;

    private void SinglePhaseQ40(uint id)
    {
        ScourgingBlazeDirections(id, 12.1f)
            .ActivateOnExit<BoundsOfSinTowers>();
        BoundsOfSin(id + 0x010000u, 13.1f, 1.6f, true);
        Neutralize(id + 0x020000u, 1.2f);
        Towers(id + 0x030000u, 4.1f);
        ExaflaresStart(id + 0x040000u, 6.9f);
        BladeOfFirstLight(id + 0x050000u, 4f, 4.9f, true);
        SearingChains(id + 0x060000u, 14.4f);
        Spinelash(id + 0x070000u, 0.7f);
        ActorCast(id + 0x080000u, Eater, AID.ShacklesOfGreaterSanctity, 6.9f, 3f, false, "Shackles");
        HellishEarth(id + 0x090000u, 5f);
        ManifoldLashings(id + 0x0A0000u, 3f);
        UnholyDarkness(id + 0x0B0000u, 5.4f);
        ManifoldLashings(id + 0x0C0000u, 2.4f);

        ScourgingBlazeDirections(id + 0x100000u, 11.4f);
        BoundsOfSin(id + 0x110000u, 16.1f, 2.3f);
        ExaflaresStart(id + 0x120000u, 3.2f)
            .ActivateOnExit<LightDarkNeutralize>();
        ExaflaresEnd(id + 0x130000u, 7.8f);
        Neutralize(id + 0x140000u, 1.2f);
        ActorCast(id + 0x150000u, Eater, AID.CrimeAndPunishmentVisual, 11.9f, 6f, false, "Apply rot");
        BladeOfFirstLight(id + 0x160000u, 5f, 4.9f);
        Spinelash(id + 0x170000u, 11.2f)
            .ActivateOnExit<ScourgingBlaze>();

        BoundsOfSin(id + 0x200000u, 11f, 1.6f);
        ComponentCondition<ScourgingBlaze>(id + 0x210000u, 1.1f, static comp => comp.Direction != 0, "Exaflare direction 1");
        SearingChains(id + 0x220000u, 0.5f);
        ComponentCondition<ScourgingBlaze>(id + 0x230000u, 7.5f, static comp => comp.Direction == 2, "Exaflare direction 2", 2f)
            .ActivateOnExit<LightDarkNeutralize>();
        Neutralize(id + 0x240000u, 8f);
        DrainAether(id + 0x250000u, 3.1f);
        ExaflaresStart(id + 0x260000u, 7.1f);
        ExaflaresEnd(id + 0x270000u, 7.8f);
        ComponentCondition<UnholyDarkness>(id + 0x280000u, 1f, static comp => comp.NumCasts != 0, "Raidwide")
            .ExecOnExit<UnholyDarkness>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);

        Cast(id + 0x300000u, AID.FeveredFlame, 15.3f, 4f);
        ComponentCondition<Flameborn>(id + 0x300010u, 3.3f, static comp => comp.ActiveActorsCount != 0, "Flameborns appear");
        ScourgingBlazeDirections(id + 0x310000u, 8.8f)
            .ActivateOnExit<BoundsOfSinTowers>();
        BladeOfFirstLight(id + 0x320000u, 16f, 4.9f);
        Towers(id + 0x330000u, 7f);
        BoundsOfSin(id + 0x340000u, 2f, 2.3f)
            .ActivateOnExit<LightDarkNeutralize>();
        ComponentCondition<Spinelash>(id + 0x350000u, 10.4f, static comp => comp.NumCasts != 0, "Line stack")
            .ExecOnExit<Spinelash>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
        Neutralize(id + 0x360000u, 1f);
        ComponentCondition<Vodoriga>(id + 0x370000u, 5.2f, static comp => comp.ActiveActorsCount != 0, "Adds appear");
        ExaflaresStart(id + 0x380000u, 1.8f);
        ExaflaresEnd(id + 0x390000u, 7.8f);
        SearingChains(id + 0x3A0000u, 8f, true);
        ManifoldLashings(id + 0x3B0000u, 3.5f);
        DrainAether(id + 0x3C0000u, 8.5f);

        BoundsOfSin(id + 0x400000u, 19.2f, 2.3f);
        BladeOfFirstLight(id + 0x410000u, 0.1f, 4.2f);
        ActorCast(id + 0x420000u, Eater, AID.UnholyDarknessVisual2, 9f, 9f);
        ComponentCondition<UnholyDarkness>(id + 0x420010u, 0.8f, static comp => comp.NumCasts != 0, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
        CastEnd(id + 0x430000u, 17.2f, "Enrage");
        SimpleState(id + 0xFF0000u, 10000f, "???");
    }

    private void SinglePhaseRest(uint id)
    {
        SimpleState(id + 0xFF0000u, 10000f, "Unsupported quantum level (upload replays!)");
    }

    private State ScourgingBlazeDirections(uint id, float delay)
    {
        ComponentCondition<ScourgingBlaze>(id, delay, static comp => comp.Direction != 0, "Exaflare direction 1")
            .ActivateOnEnter<ScourgingBlaze>();
        return ComponentCondition<ScourgingBlaze>(id + 0x10u, 8f, static comp => comp.Direction == 2, "Exaflare direction 2");
    }

    private State ExaflaresStart(uint id, float delay)
        => ComponentCondition<ScourgingBlaze>(id, delay, static comp => comp.NumCasts != 0, "Exaflares start");

    private State ExaflaresEnd(uint id, float delay)
        => ComponentCondition<ScourgingBlaze>(id, delay, static comp => comp.Lines.Count == 0, "Exaflares end", 2f)
            .DeactivateOnExit<ScourgingBlaze>();

    private State BoundsOfSin(uint id, float delay, float smallAOEsDuration, bool stacks = false)
    {
        ComponentCondition<BoundsOfSinPull>(id, delay, static comp => comp.NumCasts != 0, "Pull into mid", 2f)
            .ExecOnExit<BoundsOfSinPull>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<BoundsOfSinSmallAOE>(id + 0x10u, 4f, static comp => comp.NumCasts != 0, "Small AOEs start")
            .ActivateOnEnter<LightDarkNeutralize>(stacks);
        ComponentCondition<BoundsOfSinSmallAOE>(id + 0x20u, smallAOEsDuration, static comp => comp.NumCasts >= 12, "Small AOEs end");
        return ComponentCondition<BoundsOfSinEnd>(id + 0x30u, 1.3f, static comp => comp.NumCasts != 0 && comp.Pillars.Count == 0, "In/Out AOE + arena restored")
            .ExecOnExit<BoundsOfSinSmallAOE>(static comp => comp.NumCasts = 0)
            .ExecOnExit<BoundsOfSinEnd>(static comp => comp.NumCasts = 0);
    }

    private void Neutralize(uint id, float delay)
    {
        ComponentCondition<LightDarkNeutralize>(id, delay, static comp => comp.NumCasts != 0, "Stacks resolve")
            .DeactivateOnExit<LightDarkNeutralize>();
    }

    private void Towers(uint id, float delay)
    {
        ComponentCondition<BoundsOfSinTowers>(id, delay, static comp => comp.NumCasts != 0, "Towers resolve + raidwide", 2f)
            .SetHint(StateMachine.StateHint.Raidwide)
            .DeactivateOnExit<BoundsOfSinTowers>();
    }

    private void BladeOfFirstLight(uint id, float delay, float firstResolve, bool exaflaresEnd = false)
    {
        Condition(id, delay, () => Module.PrimaryActor.CastInfo != null && Module.FindComponent<BladeOfFirstLight>()!.Casters.Count != 0, "", 100f)
            .SetHint(StateMachine.StateHint.BossCastStart);
        if (exaflaresEnd)
        {
            ExaflaresEnd(id + 0x10u, 3.8f);
            firstResolve -= 3.8f;
        }
        Condition(id + 0x20u, firstResolve, () => Module.PrimaryActor.CastInfo == null || Module.FindComponent<BladeOfFirstLight>()!.Casters.Count == 0, "Half-arena cleave -or- fireballs/chains");
        Condition(id + 0x30u, 3.1f, () => Module.PrimaryActor.CastInfo == null && Module.FindComponent<BladeOfFirstLight>()!.Casters.Count == 0, "Fireballs/chains -or- half-arena cleave")
            .SetHint(StateMachine.StateHint.BossCastEnd);
    }

    private void SearingChains(uint id, float delay, bool reset = false)
    {
        ComponentCondition<SearingChainCross>(id, delay, static comp => comp.NumCasts != 0, "Chain crosses", 3f)
            .ExecOnEnter<SearingChainCross>(static comp => comp.NumCasts = 0, reset)
            .ExecOnExit<SearingChainCross>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private State Spinelash(uint id, float delay)
    {
        Cast(id, AID.SpinelashVisual1, delay, 2f);
        ComponentCondition<Spinelash>(id + 0x10u, 11.1f, static comp => comp.NumCasts != 0, "Line stack")
            .ExecOnExit<Spinelash>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
        return ComponentCondition<Vodoriga>(id + 0x20u, 6.2f, static comp => comp.ActiveActorsCount != 0, "Adds appear");
    }

    private void HellishEarth(uint id, float delay)
    {
        Cast(id, AID.HellishEarthVisual, delay, 5f);
        ComponentCondition<HellishEarthPull>(id + 0x10u, 1.1f, static comp => comp.NumCasts != 0, "Pull + raidwide")
            .ExecOnExit<HellishEarthPull>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void ManifoldLashings(uint id, float delay)
    {
        CastMulti(id, [AID.ManifoldLashingsVisual1, AID.ManifoldLashingsVisual2], delay, 5f);
        ComponentCondition<ManifoldLashingsTower>(id + 0x10u, 1.3f, static comp => comp.NumCasts != 0, "Tankbuster tower")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<ManifoldLashingsTail>(id + 0x20u, 4.3f, static comp => comp.NumCasts != 0, "Tail line")
            .ExecOnExit<ManifoldLashingsTower>(static comp => comp.NumCasts = 0)
            .ExecOnExit<ManifoldLashingsTail>(static comp => comp.NumCasts = 0);
    }

    private void UnholyDarkness(uint id, float delay)
    {
        ActorCast(id, Eater, AID.UnholyDarknessVisual1, delay, 6f);
        ComponentCondition<UnholyDarkness>(id + 0x10u, 0.7f, static comp => comp.NumCasts != 0, "Raidwide")
            .ExecOnExit<UnholyDarkness>(static comp => comp.NumCasts = 0)
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void DrainAether(uint id, float delay)
    {
        CastStartMulti(id, [AID.DrainAether1, AID.DrainAether4], delay);
        ComponentCondition<LightAndDark>(id + 0x10u, 7f, static comp => (comp.NumCasts & 1) != 0, "Drain Aether 1");
        ComponentCondition<LightAndDark>(id + 0x20u, 5f, static comp => (comp.NumCasts & 1) == 0, "Drain Aether 2");
    }
}

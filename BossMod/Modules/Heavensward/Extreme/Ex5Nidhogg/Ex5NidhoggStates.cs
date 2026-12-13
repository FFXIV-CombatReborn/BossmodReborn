namespace BossMod.Heavensward.Extreme.Ex5Nidhogg;

sealed class Ex5NidhoggStates : StateMachineBuilder
{
    private int _numWhispers;
    private int _numBellows;
    private int _numLances;

    public Ex5NidhoggStates(BossModule module) : base(module)
    {
        SimplePhase(default, Phase1, "P1: Dragon")
            .ActivateOnEnter<Bloodrage>()
            .ActivateOnEnter<TheScarletWhisper>()
            .ActivateOnEnter<DeafeningBellow>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<HorridRoarFloor>()
            .ActivateOnEnter<HorridRoarSky>()
            .ActivateOnEnter<HotWing>()
            .ActivateOnEnter<HotTail>()
            .Raw.Update = () => Module.PrimaryActor.IsDestroyed || Module.Enemies((uint)OID.ShadowDragon).Count != 0;
        SimplePhase(1u, Phase2, "P2: Shadow dragons")
            .ActivateOnEnter<TheSerpentsApple>()
            .ActivateOnEnter<ElectricPredation>()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<MortalChorus>()
            .ActivateOnEnter<FinalChorus>()
            .Raw.Update = () => Module.PrimaryActor.IsDestroyed || Module.PrimaryActor.IsTargetable;
        SimplePhase(2u, Phase3, "P3: Human form")
            .ActivateOnEnter<Drachenlance>()
            .ActivateOnEnter<HighJump>()
            .ActivateOnEnter<HighJumpVoidzone>()
            .ActivateOnEnter<Geirskogul>()
            .ActivateOnEnter<AlaMorn>()
            .ActivateOnEnter<Fangbound>()
            .ActivateOnEnter<FlareStar>()
            .ActivateOnEnter<EyeOfTheTyrant>()
            .ActivateOnEnter<SelfDetonate>()
            .ActivateOnEnter<DarkdragonDiveVoidzone>()
            .Raw.Update = () => Module.PrimaryActor.IsDestroyed || (Module.FindComponent<Bloodrage>()?.NumCasts ?? 0) != 0;
        DeathPhase(3u, Phase4)
            .ActivateOnEnter<TheScarletWhisper>()
            .ActivateOnEnter<DeafeningBellow>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<HorridRoarFloor>()
            .ActivateOnEnter<HorridRoarSky>()
            .ActivateOnEnter<HotWing>()
            .ActivateOnEnter<HotTail>()
            .ActivateOnEnter<BitterHate>();
    }

    private void Phase1(uint id)
    {
        ScarletWhisper(id, 6.2f);
        DeafeningBellow(id + 0x10000u, 7.1f);
        ScarletWhisper(id + 0x20000u, 6.3f);
        for (var i = 1u; i <= 3u; ++i)
        {
            Phase1Cycle(id + i * 0x100000u, i == 1u ? 9.2f : 11.2f);
        }

        SimpleState(id + 0x400000u, 100f, "Adds");
    }

    private void Phase1Cycle(uint id, float delay)
    {
        CauterizeDouble(id, delay);
        ScarletWhisper(id + 0x10000u, 3.1f);
        DeafeningBellow(id + 0x20000u, 5.2f);
        ScarletWhisper(id + 0x30000u, 4.1f);
        HotWingTail(id + 0x40000u, 7.4f);
        DeafeningBellow(id + 0x50000u, 10.2f);
        ScarletWhisper(id + 0x60000u, 4.2f);
        DeafeningBellow(id + 0x70000u, 5.1f);
        ScarletWhisper(id + 0x80000u, 4.2f);
    }

    private void Phase2(uint id)
    {
        ComponentCondition<MortalChorus>(id, 73.3f, static comp => comp.NumCasts != 0, "Knockback", 20f)
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<FinalChorus>(id + 0x10u, 20.3f, static comp => comp.NumCasts != 0, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
        Targetable(id + 0x20u, true, 6.9f, "Boss reappears");
    }

    private void Phase3(uint id)
    {
        Drachenlance(id, 6.2f);
        ComponentCondition<HighJump>(id + 0x10000u, 4.0f, static comp => comp.Spreads.Count != 0, "Jump markers");
        Drachenlance(id + 0x20000u, 2.1f);
        ComponentCondition<HighJump>(id + 0x30000u, 3.0f, static comp => comp.Spreads.Count == 0, "High jumps")
            .ActivateOnExit<SoulTether>();
        ComponentCondition<Geirskogul>(id + 0x40000u, 3.1f, static comp => comp.Casters.Count != 0);
        ComponentCondition<Geirskogul>(id + 0x40001u, 3.0f, static comp => comp.Casters.Count == 0, "Lines");
        ComponentCondition<SoulTether>(id + 0x50000u, 3.2f, static comp => comp.NumCasts != 0, "Soul tether")
            .DeactivateOnExit<SoulTether>()
            .SetHint(StateMachine.StateHint.Tankbuster);
        AlaMorn(id + 0x60000u, 5.0f);
        Drachenlance(id + 0x70000u, 6.2f);

        ComponentCondition<SelfDetonate>(id + 0x80000u, 8.3f, static comp => comp.Casters.Count != 0, "Fang & Claw");
        AlaMorn(id + 0x90000u, 4.0f);
        EyeOfTheTyrant(id + 0xA0000u, 3.2f);
        EyeOfTheTyrant(id + 0xB0000u, 17.3f);
        AlaMorn(id + 0xC0000u, 3.5f);
        ComponentCondition<SelfDetonate>(id + 0xD0000u, 6.1f, static comp => comp.Casters.Count == 0, "Fang & Claw enrage", 50f);
        AlaMorn(id + 0xE0000u, 6.1f);
        Drachenlance(id + 0xF0000u, 4.2f);

        Targetable(id + 0x100000u, false, 2.0f, "Boss disappears")
            .ActivateOnEnter<DarkdragonDive>();
        ComponentCondition<DarkdragonDive>(id + 0x110000u, 2.3f, static comp => comp.Towers.Count != 0);
        ComponentCondition<DarkdragonDive>(id + 0x110001u, 5.0f, static comp => comp.Towers.Count == 0, "Towers")
            .DeactivateOnExit<DarkdragonDive>()
            .ActivateOnExit<SoulTether>()
            .ActivateOnExit<SuperJump>();
        ComponentCondition<HighJump>(id + 0x120000u, 3.0f, static comp => comp.Spreads.Count != 0, "Jump markers");
        ComponentCondition<Geirskogul>(id + 0x120010u, 0.3f, static comp => comp.Casters.Count != 0);
        ComponentCondition<Geirskogul>(id + 0x120011u, 3.0f, static comp => comp.Casters.Count == 0, "Lines");
        ComponentCondition<HighJump>(id + 0x120020u, 1.9f, static comp => comp.Spreads.Count == 0, "High jumps");
        ComponentCondition<SuperJump>(id + 0x120030u, 0.1f, static comp => comp.Casters.Count != 0);
        ComponentCondition<SoulTether>(id + 0x120040u, 1.0f, static comp => comp.NumCasts != 0, "Soul tether")
            .DeactivateOnExit<SoulTether>()
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<Geirskogul>(id + 0x120050u, 2.0f, static comp => comp.Casters.Count != 0);
        ComponentCondition<Geirskogul>(id + 0x120051u, 3.0f, static comp => comp.Casters.Count == 0, "Lines");
        ComponentCondition<SuperJump>(id + 0x120060u, 2.9f, static comp => comp.NumCasts != 0, "Super jump")
            .DeactivateOnExit<SuperJump>();
        Targetable(id + 0x130000u, true, 3.1f, "Boss reappears");

        Drachenlance(id + 0x140000u, 6.2f);
        AlaMorn(id + 0x150000u, 4.1f);
        Drachenlance(id + 0x160000u, 5.2f);
        Targetable(id + 0x170000u, false, 7.1f, "Boss disappears");
        SimpleState(id + 0x180000u, 100f, "Phase 4");
    }

    private void Phase4(uint id)
    {
        _numWhispers = 0;
        _numBellows = 0;
        Cast(id, AID.Cauterize, 4.6f, 4.5f, "Cauterize")
            .ActivateOnEnter<Touchdown>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<Touchdown>(id + 0x10u, 5.2f, static comp => comp.NumCasts != 0, "Touchdown")
            .DeactivateOnExit<Touchdown>()
            .SetHint(StateMachine.StateHint.Raidwide);
        Targetable(id + 0x20u, true, 2.0f, "Boss reappears");

        AkhMorn(id + 0x10000u, 3.1f, 3);
        FlameBlastWing(id + 0x20000u, 11.2f);
        AkhMorn(id + 0x30000u, 2.6f, 4);
        ScarletWhisper(id + 0x40000u, 6.2f);
        DeafeningBellow(id + 0x50000u, 5.1f);
        ScarletWhisper(id + 0x60000u, 4.2f);
        DeafeningBellow(id + 0x70000u, 5.2f);
        FlameBlastTail(id + 0x80000u, 8.3f);
        DeafeningBellow(id + 0x90000u, 5.3f);
        AkhMorn(id + 0xA0000u, 4.1f, 5);
        ScarletWhisper(id + 0xB0000u, 6.1f);
        DeafeningBellow(id + 0xC0000u, 5.2f);
        ScarletWhisper(id + 0xD0000u, 4.2f);
        DeafeningBellow(id + 0xE0000u, 5.2f);
        FlameBlastWing(id + 0xF0000u, 8.3f);
        AkhMorn(id + 0x100000u, 2.6f, 6);
        Cast(id + 0x110000u, AID.DeafeningBellowEnrage, 1.1f, 10f, "Enrage");
    }

    private void ScarletWhisper(uint id, float delay)
    {
        var n = ++_numWhispers;
        ComponentCondition<TheScarletWhisper>(id, delay, comp => comp.NumCasts >= n, "Cleave");
    }

    private void DeafeningBellow(uint id, float delay)
    {
        var n = ++_numBellows;
        ComponentCondition<DeafeningBellow>(id, delay, comp => comp.NumCasts >= n, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void Drachenlance(uint id, float delay)
    {
        var n = ++_numLances;
        ComponentCondition<Drachenlance>(id, delay, comp => comp.NumCasts >= n, "Cleave");
    }

    private void AlaMorn(uint id, float delay)
    {
        Cast(id, AID.AlaMorn, delay, 4.0f, "Tankbuster")
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void EyeOfTheTyrant(uint id, float delay)
    {
        Cast(id, AID.EyeOfTheTyrant, delay, 5.0f, "Stack");
    }

    private void CauterizeDouble(uint id, float delay)
    {
        Targetable(id, false, delay, "Boss disappears")
            .ActivateOnEnter<Touchdown>();
        Cast(id + 0x10u, AID.Cauterize, 3.8f, 4.5f, "Cauterize 1");
        Cast(id + 0x20u, AID.Cauterize, 4.8f, 4.5f, "Cauterize 2");
        ComponentCondition<Touchdown>(id + 0x30u, 5.2f, static comp => comp.NumCasts != 0, "Touchdown")
            .DeactivateOnExit<Touchdown>()
            .SetHint(StateMachine.StateHint.Raidwide);
        Targetable(id + 0x40u, true, 2.0f, "Boss reappears");
    }

    private void HotWingTail(uint id, float delay)
    {
        CastMulti(id, [AID.HotWingVisual, AID.HotTailVisual], delay, 4.0f, "Hot wing/tail 1");
        CastMulti(id + 0x10u, [AID.HotWingVisual, AID.HotTailVisual], 3.2f, 4.0f, "Hot wing/tail 2");
    }

    private void AkhMorn(uint id, float delay, int restHits)
    {
        Cast(id, AID.AkhMornFirst, delay, 5.0f, "Akh Morn 1")
            .ActivateOnEnter<AkhMorn>();
        ComponentCondition<AkhMorn>(id + 0x10u, 2.1f + 1.1f * (restHits - 1), comp => comp.NumRestHits >= restHits, $"Akh Morn {restHits + 1}")
            .DeactivateOnExit<AkhMorn>();
    }

    private void FlameBlastWing(uint id, float delay)
    {
        ComponentCondition<FlameBlast>(id, delay, static comp => comp.ActiveCount != 0, "Flame blast bait")
            .ActivateOnEnter<FlameBlast>();
        Cast(id + 0x10u, AID.HotWingVisual, 2.4f, 4.0f, "Hot wing");
        ComponentCondition<FlameBlast>(id + 0x20u, 4.0f, static comp => comp.NumCasts >= 4, "Flame blast 1");
        ComponentCondition<FlameBlast>(id + 0x30u, 5.5f, static comp => comp.NumCasts >= 6, "Flame blast 2")
            .DeactivateOnExit<FlameBlast>();
    }

    private void FlameBlastTail(uint id, float delay)
    {
        ComponentCondition<FlameBlast>(id, delay, static comp => comp.ActiveCount != 0, "Flame blast bait")
            .ActivateOnEnter<FlameBlast>();
        ComponentCondition<FlameBlast>(id + 0x10u, 10.5f, static comp => comp.NumCasts >= 2, "Flame blast 1");
        CastStart(id + 0x20u, AID.HotTailVisual, 1.7f);
        ComponentCondition<FlameBlast>(id + 0x30u, 0.3f, static comp => comp.NumCasts >= 4, "Flame blast 2");
        ComponentCondition<FlameBlast>(id + 0x40u, 3.5f, static comp => comp.NumCasts >= 6, "Flame blast 3")
            .DeactivateOnExit<FlameBlast>();
        CastEnd(id + 0x50u, 0.3f, "Hot tail");
    }
}

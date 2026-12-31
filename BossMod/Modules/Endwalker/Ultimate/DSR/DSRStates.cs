namespace BossMod.Endwalker.Ultimate.DSR;

sealed class DSRStates : StateMachineBuilder
{
    private readonly DSR _module;

    private bool IsDead(Actor? actor) => actor != null && actor.IsDeadOrDestroyed;

    public DSRStates(DSR module) : base(module)
    {
        _module = module;
        SimplePhase(0u, Phase1Knights, "P1: Adelphel + Grinnaux")
            .ActivateOnEnter<P1HoliestOfHoly>()
            .Raw.Update = () => _module.BossP2() != null || ActorKilled(_module.SerAdelphel()) && ActorKilled(_module.SerGrinnaux());
        SimplePhase(1u, Phase1PureHeart, "P1: Charibert")
            .Raw.Update = () => _module.BossP2() != null || ActorKilled(_module.SerCharibertP1());
        SimplePhase(2u, Phase2Thordan, "P2: Thordan") // TODO: auto-attack cleave component
            .OnEnter(() => Module.Arena.Bounds = DSR.BoundsCircle)
            .ActivateOnEnter<AncientQuaga>()
            .ActivateOnEnter<HeavenlyHeel>()
            .Raw.Update = () => _module.BossP2()?.IsDead ?? false;
        SimplePhase(3u, Phase3Nidhogg, "P3: Nidhogg") // TODO: auto-attack cleave component
            .OnEnter(() => Module.Arena.Bounds = new ArenaBoundsSquare(22f))
            .ActivateOnEnter<P3EyeOfTheTyrant>()
            .Raw.Update = () => IsDead(_module.BossP3());
        SimplePhase(4u, Phase4Eyes, "P4: Eyes")
            .Raw.Update = () => IsDead(_module.LeftEyeP4()) && IsDead(_module.RightEyeP4()) && IsDead(_module.NidhoggP4());
        SimplePhase(5u, Phase4Intermission, "P4: Intermission")
            .OnEnter(() => Module.Arena.Bounds = DSR.BoundsCircle)
            .Raw.Update = () => IsDead(_module.Spear());
        SimplePhase(6u, Phase5KingThordan, "P5: King Thordan") // TODO: auto-attack cleave component
            .ActivateOnEnter<P5Surrender>()
            .ActivateOnEnter<AncientQuaga>()
            .ActivateOnEnter<HeavenlyHeel>()
            .Raw.Update = () => _module.FindComponent<P5Surrender>()?.NumCasts > 0;
        SimplePhase(7u, Phase6Dragons, "P6: Nidhogg + Hraesvelgr")
            .OnEnter(() => Module.Arena.Bounds = new ArenaBoundsSquare(22f))
            .Raw.Update = () => _module.FindComponent<P7PhaseChange>()?.PhaseChanged ?? false;
        SimplePhase(8u, Phase7DragonKingThordan, "P7: DKT")
            .Raw.Update = () => IsDead(_module.BossP7());

        static bool ActorKilled(Actor? actor) => actor == null || actor.IsDestroyed || actor.HPMP.CurHP < actor.HPMP.MaxHP && !actor.IsTargetable;
    }

    private void Phase1Knights(uint id)
    {
        P1HoliestOfHoly(id, 5.2f);
        P1Heavensblaze(id + 0x10000u, 8.2f);
        P1HyperdimensionalSlash(id + 0x20000u, 10.4f);
        P1ShiningBlade(id + 0x30000u, 3.9f);
        P1HoliestHallowing(id + 0x40000u, 2.7f, true);
        P1Heavensflame(id + 0x50000u, 4.9f);
        P1HoliestHallowing(id + 0x60000u, 1.6f, true);
        P1EmptyFullDimension(id + 0x70000u, 4.1f);
        P1HoliestHallowing(id + 0x80000u, 5.1f, false);
        P1HoliestOfHoly(id + 0x90000u, 5f);
        P1AdelphelGrinnauxEnrage(id + 0xA0000u, 2.2f);
    }

    private void Phase1PureHeart(uint id)
    {
        // TODO: do we care about shockwaves?..
        ActorTargetable(id, _module.SerCharibertP1, false, default);
        ActorTargetable(id + 1u, _module.SerCharibertP1, true, 4f, "Appear")
            .ActivateOnEnter<P1PlanarPrison>()
            .DeactivateOnExit<P1PlanarPrison>();
        ActorCastStart(id + 2u, _module.SerCharibertP1, AID.PureOfHeart, 0.1f, true)
            .ActivateOnEnter<P1PureOfHeart>()
            .ActivateOnEnter<P1PureOfHeartBrightwing>()
            .ActivateOnEnter<P1PureOfHeartSkyblindBait>()
            .ActivateOnEnter<P1PureOfHeartSkyblind>();
        ComponentCondition<P1PureOfHeartBrightwing>(id + 0x10u, 15.4f, static comp => comp.NumCasts > 0, "Cone 1");
        ComponentCondition<P1PureOfHeartBrightwing>(id + 0x20u, 5f, static comp => comp.NumCasts > 2, "Cone 2");
        ComponentCondition<P1PureOfHeartBrightwing>(id + 0x30u, 5f, static comp => comp.NumCasts > 4, "Cone 3");
        ComponentCondition<P1PureOfHeartBrightwing>(id + 0x40u, 5f, static comp => comp.NumCasts > 6, "Cone 4")
            .DeactivateOnExit<P1PureOfHeartBrightwing>();
        ActorCastEnd(id + 0x50u, _module.SerCharibertP1, 5f, true, "Raidwide")
            .DeactivateOnExit<P1PureOfHeart>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ActorTargetable(id + 0x60u, _module.SerCharibertP1, false, 2.1f, "Disappear");
    }

    private void Phase2Thordan(uint id)
    {
        P2Start(id);
        P2AscalonsMercyConcealedMight(id + 0x10000u, 8.4f);
        P2StrengthOfTheWard(id + 0x20000u, 8f);
        P2AncientQuaga(id + 0x30000u, 0.1f);
        P2HeavenlyHeelAscalonMight(id + 0x40000u, 6.2f);
        P2SanctityOfTheWard(id + 0x50000u, 7.7f);
        P2UltimateEnd(id + 0x60000u, 13.5f);
        P2BroadSwing(id + 0x70000u, 6.0f);
        P2BroadSwing(id + 0x80000u, 2.8f);
        ActorCast(id + 0x90000u, _module.BossP2, AID.AethericBurstP2, 2.4f, 6f, true, "Enrage");
    }

    private void Phase3Nidhogg(uint id)
    {
        P3FinalChorus(id);
        P3Dives(id + 0x10000u, 13.2f);
        P3Drachenlance(id + 0x20000u, 2.1f);
        P3SoulTether(id + 0x30000u, 1.5f);
        P3Drachenlance(id + 0x40000u, 21.1f);
        ActorCast(id + 0x50000u, _module.BossP3, AID.RevengeOfTheHordeP3, 1.5f, 11f, true, "Enrage");
    }

    private void Phase4Eyes(uint id)
    {
        P4SoulOfFriendshipDevotion(id);
        P4Hatebound(id + 0x10000u, 5.4f);
        P4SteepInRage(id + 0x20000u, 3.8f);
    }

    private void Phase4Intermission(uint id)
    {
        P4IntermissionCharibert(id);
        ActorCast(id + 0x10000u, _module.Spear, AID.Pierce, 2.7f, 11f, true, "Enrage");
    }

    private void Phase5KingThordan(uint id)
    {
        P5Start(id);
        P5WrathOfHeavens(id + 0x10000u, 0.1f);
        P5HeavenlyHeelAscalonMight(id + 0x20000u, 6.4f);
        P5DeathOfTheHeavens(id + 0x30000u, 7.1f);
        P5AncientQuaga(id + 0x40000u, 2.1f);
        P5HeavenlyHeelAscalonMight(id + 0x50000u, 6.2f);
        ActorCast(id + 0x60000u, _module.BossP5, AID.AethericBurstP5, 4.8f, 6f, true, "Enrage");
    }

    private void Phase6Dragons(uint id)
    {
        P6Start(id);
        P6Wyrmsbreath1(id + 0x10000u, 11.4f);
        P6MortalVow(id + 0x20000u, 7.2f);
        P6AkhAfah(id + 0x30000u, 3.1f);
        P6HallowedWingsPlume1(id + 0x40000u, 3.8f);
        P6WrothFlames(id + 0x50000u, 3.0f);
        P6AkhAfah(id + 0x60000u, 4.2f);
        P6HallowedWingsPlume2(id + 0x70000u, 4.5f);
        P6Wyrmsbreath2(id + 0x80000u, 3.9f);
        P6Touchdown(id + 0x90000u, 5.0f);
    }

    private void Phase7DragonKingThordan(uint id)
    {
        P7Start(id);
        P7ExaflareEdge(id + 0x10000u, 4.2f);
        P7AkhMornsEdge(id + 0x20000u, 2.0f, 5);
        P7GigaflaresEdge(id + 0x30000u, 1.9f);
        P7ExaflareEdge(id + 0x40000u, 2.0f);
        P7AkhMornsEdge(id + 0x50000u, 2.0f, 6);
        P7GigaflaresEdge(id + 0x60000u, 1.9f);
        P7ExaflareEdge(id + 0x70000u, 2.0f);
        P7AkhMornsEdge(id + 0x80000u, 2.0f, 7);
        P7MornAfahsEdge(id + 0x90000u, 1.9f);
    }

    private State P1HoliestOfHoly(uint id, float delay)
    {
        return ActorCast(id, _module.SerAdelphel, AID.HoliestOfHoly, delay, 4f, false, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P1Heavensblaze(uint id, float delay)
    {
        ActorCast(id, _module.SerGrinnaux, AID.EmptyDimension, delay, 5f, false, "Donut + Tankbuster")
            .ActivateOnEnter<P1EmptyDimension>()
            .ActivateOnEnter<P1HolyShieldBash>()
            .ActivateOnEnter<P1HolyBladedance>()
            .ActivateOnEnter<P1Heavensblaze>()
            .DeactivateOnExit<P1EmptyDimension>()
            .DeactivateOnExit<P1HolyShieldBash>()
            .SetHint(StateMachine.StateHint.Tankbuster);
        ActorCast(id + 0x10u, _module.SerCharibertP1, AID.Heavensblaze, 0.1f, 5f, false, "Stack")
            .DeactivateOnExit<P1HolyBladedance>()
            .DeactivateOnExit<P1Heavensblaze>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P1HyperdimensionalSlash(uint id, float delay)
    {
        ActorCastStart(id, _module.SerGrinnaux, AID.HyperdimensionalSlash, delay, false, "Adelphel disappear")
            .ActivateOnEnter<P1HyperdimensionalSlash>() // icons appear just before cast start
            .SetHint(StateMachine.StateHint.PositioningStart);
        ActorCastEnd(id + 1u, _module.SerGrinnaux, 5f);
        ComponentCondition<P1HyperdimensionalSlash>(id + 0x10u, 1.1f, static comp => comp.NumCasts >= 1, "Slash 1");
        ComponentCondition<P1HyperdimensionalSlash>(id + 0x11u, 7.1f, static comp => comp.NumCasts >= 2, "Slash 2")
            .DeactivateOnExit<P1HyperdimensionalSlash>()
            .SetHint(StateMachine.StateHint.PositioningEnd);
    }

    // leaves positioning hint at the end, since tanks need to move bosses after this stage
    private void P1ShiningBlade(uint id, float delay)
    {
        ActorCastStart(id, _module.SerGrinnaux, AID.FaithUnmoving, delay)
            .ActivateOnEnter<P1ShiningBladeKnockback>()
            .ActivateOnEnter<P1ShiningBladeFlares>()
            .SetHint(StateMachine.StateHint.PositioningStart);
        ActorCastEnd(id + 1u, _module.SerGrinnaux, 4f, false, "Knockback");
        ActorCastEnd(id + 2u, _module.SerAdelphel, 1.1f, false, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide); // holiest-of-holy overlap
        ComponentCondition<P1ShiningBladeExecution>(id + 8u, 7.9f, static comp => comp.NumCasts > 0, "Execution")
            .ActivateOnEnter<P1ShiningBladeExecution>()
            .DeactivateOnExit<P1ShiningBladeExecution>()
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<P1ShiningBladeFlares>(id + 0x10u, 0.6f, static comp => comp.Done, "Charges")
            .DeactivateOnExit<P1ShiningBladeKnockback>() // note: we keep this component alive, because it shows tears
            .DeactivateOnExit<P1ShiningBladeFlares>();
    }

    // this often happens when pos flag is set
    private void P1HoliestHallowing(uint id, float delay, bool clearPosFlag)
    {
        ActorCastStart(id, _module.SerAdelphel, AID.HoliestHallowing, delay);

        var castEnd = SimpleState(id + 1u, 4f, "Heal") // note: we use custom state instead of cast-end, since cast-end happens whenever anyone presses interrupt - and if not interrupted, spell finish can be slightly delayed
            .ActivateOnEnter<P1HoliestHallowing>()
            .DeactivateOnExit<P1HoliestHallowing>()
            .SetHint(StateMachine.StateHint.PositioningEnd, clearPosFlag);
        castEnd.Raw.Comment = "Interruptible cast end";
        castEnd.Raw.Update = timeSinceTransition => _module.SerAdelphel()?.CastInfo == null && timeSinceTransition >= castEnd.Raw.Duration ? 0 : -1;
    }

    // leaves positioning hint at the end, since tanks need to move bosses after this stage
    private void P1Heavensflame(uint id, float delay)
    {
        ActorCastStart(id, _module.SerCharibertP1, AID.Heavensflame, delay)
            .ActivateOnEnter<P1HeavensflameKnockback>() // icons appear just before cast start
            .ActivateOnEnter<P1HeavensflameAOE>()
            .SetHint(StateMachine.StateHint.PositioningStart);
        ActorCast(id + 0x10u, _module.SerGrinnaux, AID.FaithUnmoving, 1.1f, 4, false, "Knockback");
        ActorCastEnd(id + 0x20u, _module.SerCharibertP1, 1.9f);
        ComponentCondition<P1HeavensflameAOE>(id + 0x30u, 0.6f, static comp => comp.NumCasts > 0, "Heavensflame")
            .DeactivateOnExit<P1HeavensflameAOE>()
            .DeactivateOnExit<P1HeavensflameKnockback>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P1EmptyFullDimension(uint id, float delay)
    {
        P1HoliestOfHoly(id, delay)
            .ActivateOnEnter<P1EmptyDimension>()
            .ActivateOnEnter<P1FullDimension>()
            .SetHint(StateMachine.StateHint.PositioningStart);
        ActorCastEnd(id + 0x10u, _module.SerGrinnaux, 2f, false, "Donut/circle") // holiest-of-holy overlap
            .DeactivateOnExit<P1EmptyDimension>()
            .DeactivateOnExit<P1FullDimension>()
            .SetHint(StateMachine.StateHint.PositioningEnd);
    }

    private void P1AdelphelGrinnauxEnrage(uint id, float delay)
    {
        // if timeout is reached, both start their cast, otherwise as soon as any dies, remaining starts the cast
        var castStart = SimpleState(id, delay, "");
        castStart.Raw.Comment = $"Adelphel/Grinnaux enrage start";
        castStart.Raw.Update = _ =>
        {
            var adelphelCast = (_module.SerAdelphel()?.CastInfo?.Action.ID ?? 0u) == (uint)AID.BrightbladesSteel;
            var grinnauxCast = (_module.SerGrinnaux()?.CastInfo?.Action.ID ?? 0u) == (uint)AID.TheBullsSteel;
            return adelphelCast || grinnauxCast ? 0 : -1;
        };

        var castEnd = SimpleState(id + 1, 3, "Adelphel/Grinnaux Enrage");
        castEnd.Raw.Comment = "Adelphel/Grinnaux enrage end";
        castEnd.Raw.Update = _ =>
        {
            var adelphelDone = _module.SerAdelphel()?.CastInfo == null;
            var grinnauxDone = _module.SerGrinnaux()?.CastInfo == null;
            return adelphelDone && grinnauxDone ? 0 : -1;
        };
    }

    private void P2Start(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.BossP2, true, 3.8f, "Boss appears")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private void P2AscalonsMercyConcealedMight(uint id, float delay)
    {
        ActorCast(id, _module.BossP2, AID.AscalonsMercyConcealed, delay, 3f, true)
            .SetHint(StateMachine.StateHint.PositioningStart);
        ComponentCondition<P2AscalonsMercyConcealed>(id + 2u, 1.6f, static comp => comp.NumCasts > 0, "Baited cones")
            .ActivateOnEnter<P2AscalonsMercyConcealed>()
            .DeactivateOnExit<P2AscalonsMercyConcealed>()
            .SetHint(StateMachine.StateHint.PositioningEnd);
        ComponentCondition<AscalonMight>(id + 0x1000u, 4.9f, static comp => comp.NumCasts > 2, "3x tankbuster cones")
            .ActivateOnEnter<AscalonMight>()
            .DeactivateOnExit<AscalonMight>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void P2StrengthOfTheWard(uint id, float delay)
    {
        ActorCast(id, _module.BossP2, AID.StrengthOfTheWard, delay, 4f, true);
        ActorTargetable(id + 0x10u, _module.BossP2, false, 3.1f, "Trio 1")
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorCastStart(id + 0x20u, _module.BossP2, AID.LightningStorm, 3.6f, true)
            .ActivateOnEnter<P2StrengthOfTheWard1LightningStorm>()
            .ActivateOnEnter<P2StrengthOfTheWard1SpiralThrust>()
            .ActivateOnEnter<P2StrengthOfTheWard1Spots>()
            .ActivateOnEnter<P2StrengthOfTheWard1HeavyImpact>();
        ActorCastEnd(id + 0x21u, _module.BossP2, 5.7f, true);
        ComponentCondition<P2StrengthOfTheWard1HeavyImpact>(id + 0x30u, 0.3f, static comp => comp.NumCasts > 0, "Charges + Ring 1")
            .DeactivateOnExit<P2StrengthOfTheWard1SpiralThrust>()
            .DeactivateOnExit<P2StrengthOfTheWard1Spots>();
        ComponentCondition<P2StrengthOfTheWard1HeavyImpact>(id + 0x40u, 1.9f, static comp => comp.NumCasts > 1, "Ring 2")
            .DeactivateOnExit<P2StrengthOfTheWard1LightningStorm>(); // event happens ~0.2s after previous state
        ComponentCondition<P2StrengthOfTheWard1HeavyImpact>(id + 0x60u, 1.9f, static comp => comp.NumCasts > 2, "Ring 3");
        ComponentCondition<P2StrengthOfTheWard1HeavyImpact>(id + 0x80u, 1.9f, static comp => comp.NumCasts > 3, "Ring 4")
            .ActivateOnEnter<P2AscalonsMercyConcealed>();
        ComponentCondition<P2AscalonsMercyConcealed>(id + 0x90u, 1, static comp => comp.NumCasts > 0, "Baited cones")
            .DeactivateOnExit<P2AscalonsMercyConcealed>();
        ComponentCondition<P2StrengthOfTheWard1HeavyImpact>(id + 0xA0u, 0.9f, static comp => comp.NumCasts > 4, "Ring 5")
            .ActivateOnEnter<P2StrengthOfTheWard2SpreadStack>() // note: PATE 1E43 happens right after ring-2, could start showing something (boss/charging mobs/?) much earlier
            .ActivateOnEnter<P2StrengthOfTheWard2Voidzones>()
            .ActivateOnEnter<P2StrengthOfTheWard2Charges>()
            .DeactivateOnExit<P2StrengthOfTheWard1HeavyImpact>();
        ComponentCondition<P2StrengthOfTheWard2SpreadStack>(id + 0x100u, 9f, static comp => comp.LeapsDone && comp.RageDone, "Void zones + Leaps + Charges + Stacks")
            .DeactivateOnExit<P2StrengthOfTheWard2SpreadStack>()
            .DeactivateOnExit<P2StrengthOfTheWard2Voidzones>()
            .DeactivateOnExit<P2StrengthOfTheWard2Charges>()
            .SetHint(StateMachine.StateHint.Raidwide | StateMachine.StateHint.Tankbuster);
        ComponentCondition<P2StrengthOfTheWard2Towers>(id + 0x110u, 3.3f, static comp => comp.NumCasts > 0, "Towers")
            .ActivateOnEnter<P2StrengthOfTheWard2Towers>()
            .DeactivateOnExit<P2StrengthOfTheWard2Towers>();
        ActorTargetable(id + 0x120u, _module.BossP2, true, 1.7f, "Reappear")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private void P2AncientQuaga(uint id, float delay)
    {
        ActorCast(id, _module.BossP2, AID.AncientQuaga, delay, 6f, true, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P2HeavenlyHeelAscalonMight(uint id, float delay)
    {
        ActorCast(id, _module.BossP2, AID.HeavenlyHeel, delay, 4f, true, "Tankbuster")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<AscalonMight>(id + 0x1000u, 6.5f, static comp => comp.NumCasts > 2, "3x tankbuster cones")
            .ActivateOnEnter<AscalonMight>()
            .ExecOnEnter<AscalonMight>(static comp => comp.Start(3.2d))
            .DeactivateOnExit<AscalonMight>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void P2SanctityOfTheWard(uint id, float delay)
    {
        ActorCast(id, _module.BossP2, AID.SanctityofTheWard, delay, 4, true);
        ActorTargetable(id + 0x10u, _module.BossP2, false, 3.1f, "Trio 2")
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorCastStart(id + 0x20u, _module.BossP2, AID.DragonsGaze, 5.6f, true)
            .ActivateOnEnter<P2SanctityOfTheWard1Gaze>()
            .ActivateOnEnter<P2SanctityOfTheWard1Sever>()
            .ActivateOnEnter<P2SanctityOfTheWard1Flares>()
            .ActivateOnEnter<P2SanctityOfTheWard1Hints>();
        ActorCastEnd(id + 0x21u, _module.BossP2, 4f, true);
        ComponentCondition<P2SanctityOfTheWard1Gaze>(id + 0x30u, 1.2f, static comp => comp.NumCasts > 0, "Gazes")
            .DeactivateOnExit<P2SanctityOfTheWard1Gaze>();
        ComponentCondition<P2SanctityOfTheWard1Flares>(id + 0x40u, 6.1f, static comp => comp.NumCasts >= 18, "Charges")
            .DeactivateOnExit<P2SanctityOfTheWard1Hints>()
            .DeactivateOnExit<P2SanctityOfTheWard1Flares>()
            .DeactivateOnExit<P2SanctityOfTheWard1Sever>();

        ComponentCondition<P2SanctityOfTheWard2HiemalStorm>(id + 0x100u, 11.9f, static comp => comp.NumCasts > 0, "Storms")
            .ActivateOnEnter<P2SanctityOfTheWard2HeavensStakeCircles>()
            .ActivateOnEnter<P2SanctityOfTheWard2HeavensStakeDonut>()
            .ActivateOnEnter<P2SanctityOfTheWard2HiemalStorm>()
            .ActivateOnEnter<P2SanctityOfTheWard2Towers1>()
            .DeactivateOnExit<P2SanctityOfTheWard2HeavensStakeCircles>()
            .DeactivateOnExit<P2SanctityOfTheWard2HeavensStakeDonut>()
            .DeactivateOnExit<P2SanctityOfTheWard2HiemalStorm>();
        ComponentCondition<P2SanctityOfTheWard2Towers1>(id + 0x110u, 4.2f, static comp => comp.NumCasts > 0, "Towers 1")
            .ActivateOnEnter<P2SanctityOfTheWard2VoidzoneFire>()
            .ActivateOnEnter<P2SanctityOfTheWard2VoidzoneIce>()
            .ActivateOnEnter<P2SanctityOfTheWard2Towers2>();
        ComponentCondition<P2SanctityOfTheWard2Knockback>(id + 0x120u, 10.4f, static comp => comp.NumCasts > 0, "Knockback")
            .ActivateOnEnter<P2SanctityOfTheWard2Knockback>()
            .DeactivateOnExit<P2SanctityOfTheWard2Knockback>()
            .DeactivateOnExit<P2SanctityOfTheWard2VoidzoneFire>()
            .DeactivateOnExit<P2SanctityOfTheWard2VoidzoneIce>();
        ComponentCondition<P2SanctityOfTheWard2Towers2>(id + 0x130u, 3f, static comp => comp.NumCasts > 0, "Towers 2")
            .DeactivateOnExit<P2SanctityOfTheWard2Towers1>() // TODO: reconsider...
            .DeactivateOnExit<P2SanctityOfTheWard2Towers2>();

        ActorTargetable(id + 0x200u, _module.BossP2, true, 4.5f, "Reappear")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private void P2UltimateEnd(uint id, float delay)
    {
        ComponentCondition<P2UltimateEnd>(id, delay, static comp => comp.NumCasts > 0, "Raidwide")
            .ActivateOnEnter<P2UltimateEnd>()
            .DeactivateOnExit<P2UltimateEnd>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<P2Discomposed>(id + 1u, 3.5f, static comp => comp.Applied, "Vulnerable")
            .ActivateOnEnter<P2Discomposed>()
            .DeactivateOnExit<P2Discomposed>()
            .SetHint(StateMachine.StateHint.VulnerableStart);
    }

    private void P2BroadSwing(uint id, float delay)
    {
        ActorCastMulti(id, _module.BossP2, [AID.BroadSwingLR, AID.BroadSwingRL], delay, 3f, true)
            .ActivateOnEnter<P2BroadSwing>();
        ComponentCondition<P2BroadSwing>(id + 2u, 2.8f, static comp => comp.NumCasts >= 3, "Swings")
            .DeactivateOnExit<P2BroadSwing>();
    }

    private void P3FinalChorus(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.BossP3, true, 9.2f, "Raidwide + Reappear")
            .ActivateOnEnter<P3FinalChorus>()
            .SetHint(StateMachine.StateHint.DowntimeEnd | StateMachine.StateHint.Raidwide); // final chorus raidwide happens together with boss becoming targetable
    }

    private void P3Dives(uint id, float delay)
    {
        ActorCast(id, _module.BossP3, AID.DiveFromGrace, delay, 5f, true, "Dive start")
            .DeactivateOnEnter<P3FinalChorus>()
            .ActivateOnEnter<P3DiveFromGrace>()
            .ActivateOnEnter<P3Geirskogul>();

        ActorCastMulti(id + 0x10u, _module.BossP3, [AID.GnashAndLash, AID.LashAndGnash], 2.1f, 7.6f, true, "Stack + Jump 1")
            .ActivateOnEnter<P3GnashAndLash>()
            .SetHint(StateMachine.StateHint.Raidwide);
        // TODO: consider adding a state 0.3s later when stack happens; first jumps happen +/- 0.1s around it

        ComponentCondition<P3GnashAndLash>(id + 0x20u, 3.7f, static comp => comp.NumCasts >= 1, "In/out 1");
        ComponentCondition<P3GnashAndLash>(id + 0x30u, 3.1f, static comp => comp.NumCasts >= 2, "Towers 1 + In/out 2"); // note: towers happen ~0.1s earlier
        ComponentCondition<P3Geirskogul>(id + 0x40u, 2.5f, static comp => comp.Casters.Count > 0);
        ComponentCondition<P3DiveFromGrace>(id + 0x50u, 0.8f, static comp => comp.NumJumps > 3, "Jump 2");
        ActorCastStartMulti(id + 0x58u, _module.BossP3, [AID.GnashAndLash, AID.LashAndGnash], 3.8f, true);
        ComponentCondition<P3DiveFromGrace>(id + 0x60u, 2.8f, static comp => comp.NumCasts > 3, "Towers 2");
        ComponentCondition<P3Geirskogul>(id + 0x70u, 2.6f, static comp => comp.Casters.Count > 0);
        ComponentCondition<P3DiveFromGrace>(id + 0x80u, 1.8f, static comp => comp.NumJumps > 5, "Stack + Jump 3");
        ActorCastEnd(id + 0x88u, _module.BossP3, 0.4f, true)
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<P3GnashAndLash>(id + 0x90u, 3.7f, static comp => comp.NumCasts >= 3, "In/out 3");
        ComponentCondition<P3GnashAndLash>(id + 0xA0u, 3.1f, static comp => comp.NumCasts >= 4, "Towers 3 + In/out 4") // note: towers happen ~0.6s earlier
            .DeactivateOnExit<P3GnashAndLash>();
        ComponentCondition<P3Geirskogul>(id + 0xB0u, 2.0f, static comp => comp.Casters.Count > 0);
        ComponentCondition<P3Geirskogul>(id + 0xC0u, 4.5f, static comp => comp.Casters.Count == 0, "Dive resolve")
            .DeactivateOnExit<P3DiveFromGrace>()
            .DeactivateOnExit<P3Geirskogul>();
    }

    private void P3Drachenlance(uint id, float delay)
    {
        ActorCast(id, _module.BossP3, AID.Drachenlance, delay, 2.9f, true)
            .ActivateOnEnter<P3Drachenlance>();
        ComponentCondition<P3Drachenlance>(id + 2u, 0.7f, static comp => comp.NumCasts > 0, "Cleave")
            .DeactivateOnExit<P3Drachenlance>();
    }

    private void P3SoulTether(uint id, float delay)
    {
        ComponentCondition<P3DarkdragonDiveCounter>(id, delay, static comp => comp.Towers.Count > 0)
            .ActivateOnEnter<P3DarkdragonDiveCounter>();
        ComponentCondition<P3DarkdragonDiveCounter>(id + 1u, 5f, static comp => comp.Towers.Count == 0, "Towers")
            .DeactivateOnExit<P3DarkdragonDiveCounter>();
        ComponentCondition<P3SoulTether>(id + 0x10u, 7.1f, static comp => comp.NumCasts > 0, "Tethers")
            .ActivateOnEnter<P3SoulTether>()
            .ActivateOnEnter<P3Geirskogul>()
            .DeactivateOnExit<P3SoulTether>()
            .DeactivateOnExit<P3Geirskogul>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void P4SoulOfFriendshipDevotion(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.LeftEyeP4, true, 17.3f, "Buffs + eyes appear") // note: soul of x casts happen ~0.2s later
            .SetHint(StateMachine.StateHint.DowntimeEnd);

        ComponentCondition<P4Resentment>(id + 0x10u, 7.3f, static comp => comp.NumCasts > 0, "Raidwide")
            .ActivateOnEnter<P4Resentment>()
            .DeactivateOnExit<P4Resentment>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P4Hatebound(uint id, float delay)
    {
        ActorCast(id, _module.LeftEyeP4, AID.Hatebound, delay, 3f); // both eyes cast it at the same time
        ComponentCondition<P4Hatebound>(id + 2u, 0.8f, static comp => comp.ColorsAssigned, "Colors")
            .ActivateOnEnter<P4Hatebound>();
        ComponentCondition<P4Hatebound>(id + 0x10u, 6.1f, static comp => comp.YellowReady, "Pop yellow orbs");
        ComponentCondition<P4Hatebound>(id + 0x20u, 6.0f, static comp => comp.BlueReady, "Pop blue orbs");

        ActorCast(id + 0x1000u, _module.LeftEyeP4, AID.MirageDive, 10.3f, 3) // both eyes cast it at the same time
            .ActivateOnEnter<P4MirageDive>();
        ComponentCondition<P4MirageDive>(id + 0x1010u, 0.8f, static comp => comp.NumCasts >= 2, "Dive 1");
        ComponentCondition<P4MirageDive>(id + 0x1020u, 5.1f, static comp => comp.NumCasts >= 4, "Dive 2");
        ComponentCondition<P4MirageDive>(id + 0x1030u, 5.1f, static comp => comp.NumCasts >= 6, "Dive 3");
        ComponentCondition<P4MirageDive>(id + 0x1040u, 5.1f, static comp => comp.NumCasts >= 8, "Dive 4")
            .DeactivateOnExit<P4MirageDive>()
            .DeactivateOnExit<P4Hatebound>();
    }

    private void P4SteepInRage(uint id, float delay)
    {
        Condition(id, delay, () => (_module.LeftEyeP4()?.CastInfo?.Action.ID ?? 0u) == (uint)AID.SteepInRage || (_module.RightEyeP4()?.CastInfo?.Action.ID ?? 0u) == (uint)AID.SteepInRage);
        Condition(id + 1u, 6f, () => _module.LeftEyeP4()?.CastInfo == null && _module.RightEyeP4()?.CastInfo == null, "Raidwide")
            .ActivateOnEnter<P4SteepInRage>()
            .DeactivateOnExit<P4SteepInRage>()
            .SetHint(StateMachine.StateHint.Raidwide);
        Condition(id + 0x1000u, 7.2f, () => !(_module.LeftEyeP4()?.IsTargetable ?? false) && !(_module.RightEyeP4()?.IsTargetable ?? false), "Enrage");
    }

    private void P4IntermissionCharibert(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.SerCharibertP4, true, 19.9f, "Boss appears")
            .ActivateOnEnter<P4PlanarPrison>()
            .DeactivateOnExit<P4PlanarPrison>()
            .SetHint(StateMachine.StateHint.DowntimeEnd);
        ActorCastStart(id + 2u, _module.SerCharibertP4, AID.PureOfHeart, 0.1f, true)
            .ActivateOnEnter<P4PureOfHeart>()
            .ActivateOnEnter<P4IntermissionBrightwing>()
            .ActivateOnEnter<P4IntermissionSkyblindBait>()
            .ActivateOnEnter<P4IntermissionSkyblind>();
        ComponentCondition<P4Haurchefant>(id + 3u, 6.6f, static comp => comp.Appear, "Tank LB3")
            .ActivateOnEnter<P4Haurchefant>()
            .DeactivateOnExit<P4Haurchefant>();
        ComponentCondition<P4IntermissionBrightwing>(id + 0x10u, 8.7f, static comp => comp.NumCasts > 0, "Cone 1");
        ComponentCondition<P4IntermissionBrightwing>(id + 0x20u, 5f, static comp => comp.NumCasts > 2, "Cone 2");
        ComponentCondition<P4IntermissionBrightwing>(id + 0x30u, 5f, static comp => comp.NumCasts > 4, "Cone 3");
        ComponentCondition<P4IntermissionBrightwing>(id + 0x40u, 5f, static comp => comp.NumCasts > 6, "Cone 4")
            .DeactivateOnExit<P4IntermissionBrightwing>();
        ActorCastEnd(id + 0x50u, _module.SerCharibertP4, 5f, true, "Raidwide")
            .DeactivateOnExit<P4PureOfHeart>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ActorTargetable(id + 0x60u, _module.Spear, true, 2.0f, "Spear appears");
    }

    private void P5Start(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.BossP5, true, 15.2f, "Boss appears")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private State P5AncientQuaga(uint id, float delay)
    {
        return ActorCast(id, _module.BossP5, AID.AncientQuaga, delay, 6f, true, "Raidwide")
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void P5HeavenlyHeelAscalonMight(uint id, float delay)
    {
        ActorCast(id, _module.BossP5, AID.HeavenlyHeel, delay, 4f, true, "Tankbuster")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<AscalonMight>(id + 0x1000u, 6.5f, static comp => comp.NumCasts > 2, "3x tankbuster cones")
            .ActivateOnEnter<AscalonMight>()
            .ExecOnEnter<AscalonMight>(static comp => comp.Start(3.2d))
            .DeactivateOnExit<AscalonMight>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void P5WrathOfHeavens(uint id, float delay)
    {
        ActorCast(id, _module.BossP5, AID.Incarnation, delay, 4f, true);
        ActorCast(id + 0x10u, _module.BossP5, AID.DragonsEye, 3.2f, 3f, true);
        ActorCast(id + 0x20u, _module.BossP5, AID.WrathOfTheHeavens, 14.7f, 4f, true);
        ActorTargetable(id + 0x30u, _module.BossP5, false, 3.1f, "Trio 1")
            .SetHint(StateMachine.StateHint.DowntimeStart);

        ComponentCondition<P5WrathOfTheHeavensSkywardLeap>(id + 0x100u, 2.7f, static comp => comp.Active) // icons + tethers
            .ActivateOnEnter<P5WrathOfTheHeavensSkywardLeap>();
        ComponentCondition<P5WrathOfTheHeavensChainLightning>(id + 0x110u, 3.7f, static comp => comp.Targets.Any()) // lighting debuffs
            .ActivateOnEnter<P5WrathOfTheHeavensSpiralPierce>() // tethers appear together with skyward leap icon
            .ActivateOnEnter<P5TwistingDive>() // cast starts right after skyward leap icon / tethers
            .ActivateOnEnter<P5WrathOfTheHeavensChainLightning>();
        ComponentCondition<P5WrathOfTheHeavensEmptyDimension>(id + 0x120u, 1.5f, static comp => comp.KnowPosition)
            .ActivateOnEnter<P5WrathOfTheHeavensEmptyDimension>()
            .ActivateOnEnter<P5WrathOfTheHeavensCauterizeBait>(); // icon appears right as spiral pierces complete
        ComponentCondition<P5WrathOfTheHeavensSpiralPierce>(id + 0x130u, 1.0f, static comp => comp.NumCasts > 0, "Charges + blue marker")
            .DeactivateOnExit<P5TwistingDive>() // note: this happens ~0.1s before
            .DeactivateOnExit<P5WrathOfTheHeavensSkywardLeap>() // note: this happens within ~0.1s, either slightly before or slightly later
            .DeactivateOnExit<P5WrathOfTheHeavensSpiralPierce>();
        ComponentCondition<P5WrathOfTheHeavensTwister>(id + 0x140u, 1.2f, static comp => comp.Active, "Twisters")
            .ActivateOnEnter<P5WrathOfTheHeavensTwister>(); // note: positions are determined slightly later, but regardless this is a good activation point

        ActorCast(id + 0x200u, _module.BossP5, AID.AscalonsMercyRevealed, 1.0f, 3.3f, true)
            .ActivateOnEnter<P5WrathOfTheHeavensAscalonsMercyRevealed>();
        ComponentCondition<P5WrathOfTheHeavensAscalonsMercyRevealed>(id + 0x202u, 0.8f, static comp => comp.NumCasts > 0, "Proteans")
            .DeactivateOnExit<P5WrathOfTheHeavensAscalonsMercyRevealed>()
            .DeactivateOnExit<P5WrathOfTheHeavensTwister>(); // twisters disappear together with protean hits
        ComponentCondition<P5Cauterize>(id + 0x210u, 0.9f, static comp => comp.Casters.Count > 0, "Green marker bait")
            .ExecOnEnter<P5WrathOfTheHeavensChainLightning>(static comp => comp.ShowSpreads(7.3d))
            .ActivateOnEnter<P5Cauterize>()
            .ActivateOnEnter<P5WrathOfTheHeavensAltarFlare>() // first cast starts right as proteans resolve
            .ActivateOnEnter<P5WrathOfTheHeavensLiquidHeaven>() // first cast happens right after proteans, then every 1.1s
            .DeactivateOnExit<P5WrathOfTheHeavensCauterizeBait>();
        ComponentCondition<P5WrathOfTheHeavensEmptyDimension>(id + 0x220u, 1.2f, static comp => comp.Casters.Count > 0);
        ComponentCondition<P5WrathOfTheHeavensEmptyDimension>(id + 0x230u, 5.0f, static comp => comp.NumCasts > 0, "Trio 1 resolve")
            .DeactivateOnExit<P5Cauterize>() // these casts resolve ~0.2s before donut
            .DeactivateOnExit<P5WrathOfTheHeavensEmptyDimension>();

        ActorTargetable(id + 0x300u, _module.BossP5, true, 1.0f, "Boss reappears")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
        P5AncientQuaga(id + 0x1000u, 0.1f)
            .DeactivateOnExit<P5WrathOfTheHeavensChainLightning>() // lightings resolve right after donuts
            .DeactivateOnExit<P5WrathOfTheHeavensAltarFlare>(); // last cast finishes ~0.3s into cast
        // note: liquid heaven voidzoned disappear after cast; keep component alive
    }

    private void P5DeathOfTheHeavens(uint id, float delay)
    {
        ActorCast(id, _module.BossP5, AID.DeathOfTheHeavens, delay, 4f, true);
        ActorTargetable(id + 0x10u, _module.BossP5, false, 3.1f, "Trio 2")
            .SetHint(StateMachine.StateHint.DowntimeStart);

        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x100u, 1.6f, static comp => comp.Active)
            .ActivateOnEnter<P5DeathOfTheHeavensHeavyImpact>();
        ComponentCondition<P5DeathOfTheHeavensGaze>(id + 0x110u, 2.2f, static comp => comp.Active)
            .ActivateOnEnter<P5DeathOfTheHeavensGaze>()
            .ActivateOnEnter<P5DeathOfTheHeavensDooms>();
        ComponentCondition<P5DeathOfTheHeavensDooms>(id + 0x111u, 0.1f, static comp => comp.Dooms.Any());
        ActorCastStart(id + 0x120u, _module.BossP5, AID.LightningStorm, 4.1f, true);
        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x130u, 4.1f, static comp => comp.NumCasts >= 1)
            .ActivateOnEnter<P5TwistingDive>() // TODO: consider activating earlier, when PATE's happen
            .ActivateOnEnter<P5Cauterize>()
            .ActivateOnEnter<P5SpearOfTheFury>()
            .ActivateOnEnter<P5DeathOfTheHeavensLightningStorm>();
        ActorCastEnd(id + 0x140u, _module.BossP5, 1.6f, true);
        ComponentCondition<P5TwistingDive>(id + 0x150u, 0.3f, static comp => comp.NumCasts > 0, "Charges")
            .DeactivateOnExit<P5TwistingDive>()
            .DeactivateOnExit<P5Cauterize>() // these all three happen at the same time
            .DeactivateOnExit<P5SpearOfTheFury>();
        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x151u, 0.1f, static comp => comp.NumCasts >= 2, "Ring 2");
        ComponentCondition<P5DeathOfTheHeavensLightningStorm>(id + 0x152u, 0.1f, static comp => !comp.Active, "Spreads")
            .DeactivateOnExit<P5DeathOfTheHeavensLightningStorm>();
        ComponentCondition<P5WrathOfTheHeavensTwister>(id + 0x160u, 1.1f, static comp => comp.Active, "Twisters")
            .ActivateOnEnter<P5WrathOfTheHeavensTwister>();
        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x170u, 0.6f, static comp => comp.NumCasts >= 3, "Ring 3");
        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x180u, 1.9f, static comp => comp.NumCasts >= 4, "Ring 4");
        ComponentCondition<P5DeathOfTheHeavensHeavyImpact>(id + 0x190u, 1.9f, static comp => comp.NumCasts >= 5)
            .DeactivateOnExit<P5DeathOfTheHeavensHeavyImpact>();
        ComponentCondition<P5WrathOfTheHeavensTwister>(id + 0x1A0u, 0.6f, static comp => !comp.Active)
            .DeactivateOnExit<P5WrathOfTheHeavensTwister>();

        ActorCastStart(id + 0x200u, _module.BossP5, AID.DragonsGaze, 1.9f, true)
            .ActivateOnEnter<P5DeathOfTheHeavensHeavensflame>(); // heavensflame cast starts at the same time, icons appear ~0.1s before cast start
        // +1.1s: faith unmoving and holy meteor casts start
        // +1.9s: wings of salvation aoes end
        // +2.6s: wings of salvation voidzones appear
        ActorCastEnd(id + 0x201u, _module.BossP5, 4f, true) // chains appear just as cast ends
            .ExecOnEnter<P5DeathOfTheHeavensGaze>(static comp => comp.EnableHints = true);
        ComponentCondition<P5DeathOfTheHeavensHeavensflame>(id + 0x210u, 1.1f, static comp => comp.KnockbackDone, "Knockback");
        ComponentCondition<P5DeathOfTheHeavensGaze>(id + 0x220u, 0.1f, static comp => comp.NumCasts > 0, "Gaze")
            .DeactivateOnExit<P5DeathOfTheHeavensGaze>();
        ComponentCondition<P5DeathOfTheHeavensHeavensflame>(id + 0x230u, 2.5f, static comp => comp.NumCasts > 0, "Playstation resolve")
            .DeactivateOnExit<P5DeathOfTheHeavensHeavensflame>()
            .DeactivateOnExit<P5DeathOfTheHeavensDooms>();

        ComponentCondition<P5DeathOfTheHeavensMeteorCircle>(id + 0x300u, 2.4f, static comp => comp.ActiveActorsCount != 0, "Meteors spawn")
            .ActivateOnEnter<P5DeathOfTheHeavensMeteorCircle>()
            .SetHint(StateMachine.StateHint.DowntimeEnd);
        ActorTargetable(id + 0x310u, _module.BossP5, true, 14.8f, "Meteors enrage") // boss will reappear as soon as final meteor dies
            .DeactivateOnExit<P5DeathOfTheHeavensMeteorCircle>();
    }

    private void P6Start(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ActorTargetable(id + 1u, _module.BossP5, false, 6.6f, "Boss disappears");
        ActorTargetable(id + 2u, _module.NidhoggP6, true, 10.4f, "Dragons appear")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private void P6MortalVow(uint id, float delay)
    {
        ComponentCondition<P6MortalVow>(id, delay, static comp => comp.Progress > 0, "Mortal vow apply")
            .ActivateOnEnter<P6MortalVow>();
    }

    private void P6AkhAfah(uint id, float delay)
    {
        ActorCast(id, _module.NidhoggP6, AID.AkhAfahN, delay, 8f, true)
            .ActivateOnEnter<P6AkhAfah>();
        ComponentCondition<P6AkhAfah>(id + 0x10u, 0.2f, static comp => comp.Done, "Party stacks + HP check")
            .DeactivateOnExit<P6AkhAfah>();
    }

    private void P6Wyrmsbreath1(uint id, float delay)
    {
        ActorCastMulti(id, _module.NidhoggP6, [AID.DreadWyrmsbreathNormal, AID.DreadWyrmsbreathGlow], delay, 6.3f, true)
            .ActivateOnEnter<P6HPCheck>()
            .ActivateOnEnter<P6Wyrmsbreath1>()
            .ActivateOnEnter<P6WyrmsbreathTankbusterShared>()
            .ActivateOnEnter<P6WyrmsbreathTankbusterSolo>()
            .ActivateOnEnter<P6WyrmsbreathCone>()
            .ActivateOnEnter<P6SwirlingBlizzard>();
        ComponentCondition<P6SwirlingBlizzard>(id + 0x10u, 0.7f, static comp => comp.NumCasts > 0)
            .DeactivateOnExit<P6SwirlingBlizzard>();
        ComponentCondition<P6Wyrmsbreath>(id + 0x20u, 0.1f, static comp => comp.NumCasts > 0, "Wyrmsbreath 1")
            .DeactivateOnExit<P6WyrmsbreathTankbusterShared>()
            .DeactivateOnExit<P6WyrmsbreathTankbusterSolo>()
            .DeactivateOnExit<P6WyrmsbreathCone>()
            .DeactivateOnExit<P6Wyrmsbreath1>();
    }

    private void P6Wyrmsbreath2(uint id, float delay)
    {
        ActorCastMulti(id, _module.NidhoggP6, [AID.DreadWyrmsbreathNormal, AID.DreadWyrmsbreathGlow], delay, 6.3f, true)
            .ActivateOnEnter<P6Wyrmsbreath2>()
            .ActivateOnEnter<P6WyrmsbreathTankbusterShared>()
            .ActivateOnEnter<P6WyrmsbreathTankbusterSolo>()
            .ActivateOnEnter<P6WyrmsbreathCone>()
            .ActivateOnEnter<P6SwirlingBlizzard>();
        ComponentCondition<P6SwirlingBlizzard>(id + 0x10u, 0.7f, static comp => comp.NumCasts > 0)
            .DeactivateOnExit<P6SwirlingBlizzard>();
        ComponentCondition<P6Wyrmsbreath>(id + 0x20u, 0.1f, static comp => comp.NumCasts > 0, "Wyrmsbreath 2")
            .DeactivateOnExit<P6WyrmsbreathTankbusterShared>()
            .DeactivateOnExit<P6WyrmsbreathTankbusterSolo>()
            .DeactivateOnExit<P6WyrmsbreathCone>()
            .DeactivateOnExit<P6Wyrmsbreath2>();
    }

    private void P6HallowedWingsPlume1(uint id, float delay)
    {
        ActorTargetable(id, _module.NidhoggP6, false, delay, "Nidhogg disappears");
        ActorCastMulti(id + 0x10u, _module.HraesvelgrP6, [AID.HallowedWingsLN, AID.HallowedWingsLF, AID.HallowedWingsRN, AID.HallowedWingsRF], 1.8f, 7.5f, true)
            .ActivateOnEnter<P6HallowedWings>()
            .ActivateOnEnter<P6CauterizeN>() // cauterize cast starts later, but nidhogg is already in position, so we start showing hints immediately
            .ActivateOnEnter<P6HallowedPlume1>();
        ComponentCondition<P6HallowedWings>(id + 0x20u, 1.0f, static comp => comp.NumCasts > 0, "Safe quarter + near/far tankbusters")
            .DeactivateOnExit<P6HallowedWings>()
            .DeactivateOnExit<P6CauterizeN>() // cauterize happens +-0.3s
            .DeactivateOnExit<P6HallowedPlume1>() // tankbusters happen at the same time as wings
            .SetHint(StateMachine.StateHint.Tankbuster);

        ComponentCondition<P6MortalVow>(id + 0x100u, 8.7f, static comp => comp.Progress > 1, "Mortal vow pass 1")
            .ExecOnEnter<P6MortalVow>(static comp => comp.ShowNextPass());
    }

    private void P6HallowedWingsPlume2(uint id, float delay)
    {
        ActorCastMulti(id, _module.HraesvelgrP6, [AID.HallowedWingsLN, AID.HallowedWingsLF, AID.HallowedWingsRN, AID.HallowedWingsRF], delay, 7.5f, true)
            .ActivateOnEnter<P6HallowedWings>()
            .ActivateOnEnter<P6HotWingTail>() // this cast starts ~2s later
            .ActivateOnEnter<P6HallowedPlume2>();
        ComponentCondition<P6HotWingTail>(id + 0x10u, 1.0f, static comp => comp.NumCasts > 0, "Safe line + near/far tankbusters")
            .DeactivateOnExit<P6HallowedWings>() // this typically happens slightly earlier than wing/tail
            .DeactivateOnExit<P6HotWingTail>()
            .DeactivateOnExit<P6HallowedPlume2>(); // tankbusters happen at the same time as wings

        ComponentCondition<P6MortalVow>(id + 0x100u, 8.7f, static comp => comp.Progress > 3, "Mortal vow pass 3")
            .ExecOnEnter<P6MortalVow>(static comp => comp.ShowNextPass());
    }

    private void P6WrothFlames(uint id, float delay)
    {
        ActorCast(id, _module.NidhoggP6, AID.WrothFlames, delay, 2.5f, true)
            .ActivateOnEnter<P6WrothAssignments>();
        ActorTargetable(id + 0x10u, _module.HraesvelgrP6, false, 0.5f, "Hraesvelgr disappears");
        // +1.0s: 4x spreading flames, 2x entangling flames
        ActorTargetable(id + 0x20u, _module.HraesvelgrP6, true, 1.3f);
        ActorCastStart(id + 0x30u, _module.NidhoggP6, AID.AkhMornFirst, 1.0f, true)
            .ActivateOnEnter<P7PhaseChange>()
            .ActivateOnEnter<P6WrothFlames>(); // first set spawns soon after hraesvelgr reappears, then next set spawns in 2s, then in 3s
        // +3.1s: hraesvelgr starts cauterize
        ActorCastEnd(id + 0x31u, _module.NidhoggP6, 8f, true, "Stack start") // stacks repeat every 1.6s
            .ActivateOnEnter<P6AkhMorn>();
        ComponentCondition<P6WrothFlames>(id + 0x32u, 0.1f, static comp => comp.NumCasts > 0, "Line")
            .ActivateOnEnter<P6AkhMornVoidzone>();
        ComponentCondition<P6AkhMorn>(id + 0x33u, 1.6f, static comp => comp.NumFinishedStacks >= 2);
        ComponentCondition<P6AkhMorn>(id + 0x34u, 1.5f, static comp => comp.NumFinishedStacks >= 3);
        ComponentCondition<P6WrothFlames>(id + 0x40u, 0.1f, static comp => comp.NumCasts > 1, "Cross 1");
        ComponentCondition<P6AkhMorn>(id + 0x41u, 1.5f, static comp => comp.NumFinishedStacks >= 4)
            .DeactivateOnExit<P6AkhMorn>();
        ComponentCondition<P6WrothFlames>(id + 0x50u, 0.5f, static comp => comp.NumCasts > 4, "Cross 2")
            .ActivateOnEnter<P6HotWingTail>() // note: activating early, so that spreading/entangled flames can use it
            .ActivateOnEnter<P6SpreadingEntangledFlames>();
        ActorCastStartMulti(id + 0x60u, _module.NidhoggP6, [AID.HotWing, AID.HotTail], 1.1f);
        ComponentCondition<P6WrothFlames>(id + 0x70u, 1.9f, static comp => comp.NumCasts > 7, "Cross 3")
            .DeactivateOnExit<P6WrothFlames>();
        ActorCastEnd(id + 0x80u, _module.NidhoggP6, 3.6f);
        ComponentCondition<P6HotWingTail>(id + 0x90u, 1.0f, static comp => comp.NumCasts > 0, "Sides/center");
        ComponentCondition<P6SpreadingEntangledFlames>(id + 0xA0u, 0.9f, static comp => !comp.Active, "Stack/spread")
            .DeactivateOnExit<P6SpreadingEntangledFlames>()
            .DeactivateOnExit<P6WrothAssignments>()
            .DeactivateOnExit<P6HotWingTail>();

        ComponentCondition<P6MortalVow>(id + 0x100u, 4.0f, static comp => comp.Progress > 2, "Mortal vow pass 2")
            .ExecOnEnter<P6MortalVow>(static comp => comp.ShowNextPass());
        // note: voidzones disappear slightly later...
    }

    private void P6Touchdown(uint id, float delay)
    {
        ActorTargetable(id, _module.NidhoggP6, false, delay, "Bosses disappear"); // both
        ActorTargetable(id + 1u, _module.NidhoggP6, true, 1.3f); // both
        ActorCast(id + 0x10u, _module.NidhoggP6, AID.CauterizeN, 1.2f, 5f, true, "Wild charges")
            .ActivateOnEnter<P6TouchdownCauterize>()
            .ActivateOnEnter<P6TouchdownPyretic>()
            .DeactivateOnExit<P6TouchdownCauterize>();
        ComponentCondition<P6Touchdown>(id + 0x20u, 7.0f, static comp => comp.NumCasts > 1, "Proximity")
            .ActivateOnEnter<P6Touchdown>()
            .DeactivateOnExit<P6TouchdownPyretic>()
            .DeactivateOnExit<P6Touchdown>();

        ComponentCondition<P6Enrage>(id + 0x100u, 1.3f, static comp => comp.Enrage)
            .ActivateOnEnter<P6Enrage>()
            .ExecOnEnter<P6MortalVow>(static comp => comp.ShowNextPass());
        ComponentCondition<P6MortalVow>(id + 0x101u, 2.3f, static comp => comp.Progress > 4 || !comp.HasVow, "Mortal vow pass 4")
            .DeactivateOnExit<P6MortalVow>();
        ComponentCondition<P6Enrage>(id + 0x102u, 22.7f, static comp => !comp.Enrage, "Enrage");
    }

    private void P7Start(uint id)
    {
        Timeout(id, 0f)
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ComponentCondition<P7Resentment>(id + 0x10u, 10.3f, static comp => comp.NumCasts > 0, "Raidwide")
            .ActivateOnEnter<P7Resentment>()
            .DeactivateOnExit<P7Resentment>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<P7Shockwave>(id + 0x20u, 17.0f, static comp => comp.NumCasts > 0, "Raidwide")
            .ActivateOnEnter<P7Shockwave>()
            .DeactivateOnExit<P7Shockwave>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<P7AlternativeEnd>(id + 0x30u, 15.7f, static comp => comp.NumCasts > 0, "Raidwide")
            .ActivateOnEnter<P7AlternativeEnd>()
            .DeactivateOnExit<P7AlternativeEnd>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ActorTargetable(id + 0x40u, _module.BossP7, true, 9.1f, "Boss appears")
            .SetHint(StateMachine.StateHint.DowntimeEnd);
    }

    private State P7Trinity(uint id, float delay)
    {
        ComponentCondition<P7Trinity>(id, delay, static comp => comp.NumCasts > 0, "Trinity 1")
            .ActivateOnEnter<P7Trinity>()
            .ExecOnEnter<P7Trinity>(comp => comp.Start(delay))
            .SetHint(StateMachine.StateHint.Tankbuster);
        return ComponentCondition<P7Trinity>(id + 0x10u, 4.0f, static comp => comp.NumCasts > 3, "Trinity 2")
            .DeactivateOnExit<P7Trinity>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void P7ExaflareEdge(uint id, float delay)
    {
        ActorCast(id, _module.BossP7, AID.ExaflaresEdge, delay, 6f, true)
            .ActivateOnEnter<P7ExaflaresEdge>()
            .ActivateOnEnter<P7FlamesIceOfAscalon>();
        ComponentCondition<P7ExaflaresEdge>(id + 0x10u, 0.9f, static comp => comp.NumCasts > 0, "Exaflares 1");
        ComponentCondition<P7FlamesIceOfAscalon>(id + 0x11u, 0.3f, static comp => comp.NumCasts > 0, "In/out")
            .DeactivateOnExit<P7FlamesIceOfAscalon>();
        ComponentCondition<P7ExaflaresEdge>(id + 0x20u, 1.6f, static comp => comp.NumCasts > 3, "Exaflares 2");
        ComponentCondition<P7ExaflaresEdge>(id + 0x30u, 1.9f, static comp => comp.NumCasts > 12, "Exaflares 3");
        // don't really care about remaining exaflares...
        P7Trinity(id + 0x100u, 4.5f)
            .DeactivateOnExit<P7ExaflaresEdge>();
    }

    private void P7AkhMornsEdge(uint id, float delay, int count)
    {
        ActorCast(id, _module.BossP7, AID.AkhMornsEdge, delay, 6f, true)
            .ActivateOnEnter<P7AkhMornsEdge>()
            .ActivateOnEnter<P7FlamesIceOfAscalon>();
        ComponentCondition<P7AkhMornsEdge>(id + 0x10u, 0.7f, static comp => comp.NumCasts >= 1, "Towers 1");
        ComponentCondition<P7FlamesIceOfAscalon>(id + 0x11u, 0.1f, static comp => comp.NumCasts > 0, "In/out")
            .DeactivateOnExit<P7FlamesIceOfAscalon>();
        ComponentCondition<P7AkhMornsEdge>(id + 0x20u, 2.1f, static comp => comp.NumCasts >= 2);
        ComponentCondition<P7AkhMornsEdge>(id + 0x30u, 1.1f * (count - 2) - 0.1f, comp => comp.NumCasts >= count, $"Towers {count}")
            .DeactivateOnExit<P7AkhMornsEdge>();
        P7Trinity(id + 0x100u, 6.4f);
    }

    private void P7GigaflaresEdge(uint id, float delay)
    {
        ActorCast(id, _module.BossP7, AID.GigaflaresEdge, delay, 8f, true)
            .ActivateOnEnter<P7GigaflaresEdge>()
            .ActivateOnEnter<P7FlamesIceOfAscalon>();
        ComponentCondition<P7GigaflaresEdge>(id + 0x10u, 1.0f, static comp => comp.NumCasts >= 1, "Gigaflare 1");
        ComponentCondition<P7FlamesIceOfAscalon>(id + 0x11u, 0.2f, static comp => comp.NumCasts > 0, "In/out")
            .DeactivateOnExit<P7FlamesIceOfAscalon>();
        ComponentCondition<P7GigaflaresEdge>(id + 0x20u, 3.8f, static comp => comp.NumCasts >= 2, "Gigaflare 2");
        ComponentCondition<P7GigaflaresEdge>(id + 0x30u, 4.0f, static comp => comp.NumCasts >= 3, "Gigaflare 3")
            .DeactivateOnExit<P7GigaflaresEdge>();
        P7Trinity(id + 0x100u, 10.2f);
    }

    private void P7MornAfahsEdge(uint id, float delay)
    {
        ActorCast(id, _module.BossP7, AID.MornAfahsEdge, delay, 10f, true)
            .ActivateOnEnter<P7MornAfahsEdge>();
        ComponentCondition<P7MornAfahsEdge>(id + 0x10u, 0.7f, static comp => comp.NumCasts > 0, "Enrage 1");
        ComponentCondition<P7MornAfahsEdge>(id + 0x20u, 3.2f, static comp => comp.NumCasts > 3, "Enrage 2");
        ComponentCondition<P7MornAfahsEdge>(id + 0x30u, 3.2f, static comp => comp.NumCasts > 6, "Enrage 3");
    }
}

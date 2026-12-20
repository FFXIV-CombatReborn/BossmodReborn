namespace BossMod.Dawntrail.Trial.T07Doomtrain;

sealed class T07DoomtrainStates : StateMachineBuilder
{
    public T07DoomtrainStates(T07Doomtrain module) : base(module)
    {
        var aether = module.Enemies((uint)OID.AetherIntermission);
        SimplePhase(0u, P1, "P1")
            .ActivateOnEnter<CarGeometry>()
            .Raw.Update = () =>
            {
                var count = aether.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (aether[i].IsDead)
                    {
                        return true;
                    }
                }
                return false;
            };
        DeathPhase(1u, P2);
    }

    private void P1(uint id)
    {
        Car1(id);
        Car2(id + 0x10000u);
        Car3(id + 0x20000u);
        Car4p1(id + 0x30000u);
        Intermission(id + 0x40000u, 101.5f);
    }

    private void P2(uint id)
    {
        ComponentCondition<RunawayTrainRaidwide>(id, 4.3f, static comp => comp.Activation != default)
            .ActivateOnEnter<RunawayTrainRaidwide>()
            .SetHint(StateMachine.StateHint.DowntimeStart);
        ComponentCondition<RunawayTrainRaidwide>(id + 0x1u, 15.2f, static comp => comp.NumCasts != 0, "Raidwide")
            .DeactivateOnExit<RunawayTrainRaidwide>()
            .ExecOnExit<CarGeometry>(static comp => comp.Car = 4)
            .SetHint(StateMachine.StateHint.Raidwide);

        Car4p2(id + 0x10000u, 1.4f);
        Car5(id + 0x20000u, 5.2f);
    }

    private void Car1(uint id)
    {
        Tankbusters(id, 13.8f);
        Knockback(id + 0x10u, 8.6f)
            .ActivateOnEnter<LevinSignal>();
        PlasmaBeams(id + 0x20u)
            .DeactivateOnExit<LevinSignal>();
        Windpipe(id + 0x30u, 10f);
        Raidwide(id + 0x40u, 9.8f);
        NextCar(id + 0x50u);
    }

    private void Car2(uint id)
    {
        ComponentCondition<ElectrayLong>(id, 18.4f, static comp => comp.NumCasts != 0, "Line AOEs 1")
            .ActivateOnEnter<ElectrayShort>()
            .ActivateOnEnter<ElectrayMedium>()
            .ActivateOnEnter<ElectrayLong>()
            .ExecOnExit<ElectrayLong>(static comp => comp.NumCasts = 0);
        Knockback(id + 0x10u, 8.9f)
            .ActivateOnEnter<LevinSignal>();
        PlasmaBeams(id + 0x20u)
            .DeactivateOnExit<LevinSignal>();
        ComponentCondition<ElectrayLong>(id + 0x30u, 3.1f, static comp => comp.NumCasts != 0, "Line AOEs 2")
            .ExecOnExit<ElectrayLong>(static comp => comp.NumCasts = 0);
        Windpipe(id + 0x40u, 9.9f);
        ComponentCondition<ElectrayLong>(id + 0x50u, 2.1f, static comp => comp.NumCasts != 0, "Line AOEs 3")
            .DeactivateOnExit<ElectrayShort>()
            .DeactivateOnExit<ElectrayMedium>()
            .DeactivateOnExit<ElectrayLong>();
        Tankbusters(id + 0x60u, 7.4f);
        Raidwide(id + 0x70u, 9.5f);
        NextCar(id + 0x80u);
    }

    private void Car3(uint id)
    {
        Headlights(id, 13.1f, 10f);
        Knockback(id + 0x10u, 9.1f)
            .ActivateOnEnter<LevinSignal>();
        PlasmaBeams(id + 0x20u)
            .DeactivateOnExit<LevinSignal>();
        Tankbusters(id + 0x30u, 8.6f);
        Raidwide(id + 0x40u, 9.5f);
        NextCar(id + 0x50u);
    }

    private void Car4p1(uint id)
    {
        Cast(id, AID.RunawayTrain, 4.2f, 5f, "Runaway Train phase transition");
        Targetable(id + 0x10u, false, 3.7f, "Boss untargetable");
    }

    private void Intermission(uint id, float delay)
    {
        Timeout(id, delay, "Orb enrage")
            .OnEnter(() =>
            {
                var center = new WPos(-400f, -400f);
                Module.Arena.Center = center;
                Module.Arena.Bounds = new ArenaBoundsCustom([new Circle(center, 14.5f), new Donut(center, 22.4f, 27.5f)]);
            })
            .ActivateOnEnter<AetherSurge>()
            .ActivateOnEnter<AetherialRay>();
    }

    private void Car4p2(uint id, float delay)
    {
        Targetable(id, true, delay, "Boss reappears")
            .ActivateOnEnter<Shockwave>();
        ComponentCondition<Shockwave>(id + 0x10u, 17.9f, static comp => comp.NumCasts != 0, "Raidwide")
            .DeactivateOnExit<Shockwave>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ArcaneRevelation(id + 0x20u, 5.4f);
        ComponentCondition<DerailmentSiege>(id + 0x30u, 10.2f, static comp => comp.NumCasts != 0, "Tower hit 1")
            .ActivateOnEnter<DerailmentSiege>();
        ComponentCondition<DerailmentSiege>(id + 0x31u, 2.9f, static comp => comp.Towers.Count == 0, "Tower resolves")
            .DeactivateOnExit<DerailmentSiege>();
        ComponentCondition<Derail>(id + 0x40u, 10.1f, static comp => comp.NumCasts != 0, "Derail + next car")
            .ActivateOnEnter<Derail>()
            .DeactivateOnExit<Derail>()
            .ExecOnExit<CarGeometry>(static comp => comp.Car = 5);
    }

    private void Car5(uint id, float delay)
    {
        ComponentCondition<ZoomCounter>(id, delay, static comp => comp.NumCasts != 0)
            .ActivateOnEnter<ZoomCounter>()
            .DeactivateOnExit<ZoomCounter>();
        ArcaneRevelation(id + 0x10u, 6.1f);
        Headlights(id + 0x20u, 16.1f, 13f)
            .ActivateOnEnter<LightningBurstTankBuster>()
            .ActivateOnEnter<LightningExpress>()
            .ActivateOnEnter<LevinSignal>()
            .ActivateOnEnter<Blastpipe>()
            .ActivateOnEnter<WindpipeDrawIn>()
            .ActivateOnEnter<UnlimitedExpress>()
            .ActivateOnEnter<DerailmentSiege>()
            .ActivateOnEnter<ElectrayShort>()
            .ActivateOnEnter<ElectrayMedium>()
            .ActivateOnEnter<ElectrayLong>()
            .ActivateOnEnter<Electray3>()
            .ActivateOnEnter<ElectrayUpper>();
        SimpleState(id + 0xFF00u, 10000f, "???")
            .ActivateOnEnter<HeadOnEmission>()
            .ActivateOnEnter<HailOfThunder>();
    }

    private State Tankbusters(uint id, float delay)
    {
        return ComponentCondition<LightningBurstTankBuster>(id, delay, static comp => comp.NumCasts != 0, "Tankbusters")
            .ActivateOnEnter<LightningBurstTankBuster>()
            .DeactivateOnExit<LightningBurstTankBuster>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private State Knockback(uint id, float delay)
    {
        return ComponentCondition<LightningExpress>(id, delay, static comp => comp.NumCasts != 0, "Knockback")
            .ActivateOnEnter<LightningExpress>()
            .DeactivateOnExit<LightningExpress>()
            .SetHint(StateMachine.StateHint.Knockback);
    }

    private State PlasmaBeams(uint id) => ComponentCondition<LevinSignal>(id, 2.1f, static comp => comp.NumCasts != 0, "Line AOEs");

    private void Windpipe(uint id, float delay)
    {
        ComponentCondition<WindpipeDrawIn>(id, delay, static comp => comp.NumCasts != 0, "Pull")
            .ActivateOnEnter<Blastpipe>()
            .ActivateOnEnter<WindpipeDrawIn>()
            .DeactivateOnExit<WindpipeDrawIn>()
            .SetHint(StateMachine.StateHint.Knockback);
        ComponentCondition<Blastpipe>(id + 0x1u, 2.1f, static comp => comp.NumCasts != 0, "Rect AOE")
            .DeactivateOnExit<Blastpipe>();
    }

    private State Raidwide(uint id, float delay)
    {
        return ComponentCondition<UnlimitedExpress>(id, delay, static comp => comp.NumCasts != 0, "Raidwide")
            .ActivateOnEnter<UnlimitedExpress>()
            .DeactivateOnExit<UnlimitedExpress>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void NextCar(uint id)
    {
        Targetable(id, false, 0.2f, "Boss untargetable")
            .ExecOnExit<CarGeometry>(static comp => ++comp.Car);
        Targetable(id + 0x1u, true, 5.8f, "Boss targetable");
    }

    private State Headlights(uint id, float delay1, float delay2)
    {
        var state = ComponentCondition<HeadOnEmission>(id, delay1, static comp => comp.NumCasts != 0, "Headlight/breath 1")
            .ActivateOnEnter<HeadOnEmission>();
        ComponentCondition<HeadOnEmission>(id + 0x1u, delay2, static comp => comp.NumCasts > 1, "Headlight/breath 2")
            .DeactivateOnExit<HeadOnEmission>();
        return state;
    }

    private void ArcaneRevelation(uint id, float delay)
    {
        Cast(id, AID.ArcaneRevelationVisual, delay, 2f, "Arcane Revelation")
            .ActivateOnEnter<HailOfThunder>();
        ComponentCondition<HailOfThunder>(id + 0x2u, 14.1f, static comp => comp.NumCasts != 0, "Circle AOE 1", 4f);
        ComponentCondition<HailOfThunder>(id + 0x3u, 14f, static comp => comp.NumCasts > 1, "Circle AOE 2")
            .DeactivateOnExit<HailOfThunder>();
    }
}

namespace BossMod.Shadowbringers.Ultimate.TEA;

sealed class P1FluidSwing(BossModule module) : Components.Cleave(module, (uint)AID.FluidSwing, new AOEShapeCone(11.5f, 45f.Degrees()));
sealed class P1FluidStrike(BossModule module) : Components.Cleave(module, (uint)AID.FluidStrike, new AOEShapeCone(11.6f, 45f.Degrees()), [(uint)OID.LiquidHand]);
sealed class P1Sluice(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Sluice, 5f);
sealed class P1CascadeRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.Cascade);

sealed class P1Splash(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Splash)
{
    private int _numHits;

    public void Start(double delay, int numHits)
    {
        Activation = WorldState.FutureTime(delay);
        _numHits = numHits;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction && NumCasts < _numHits)
        {
            Activation = WorldState.FutureTime(1.1d);
        }
    }
}

sealed class P1Drainage(BossModule module) : Components.TankbusterTether(module, (uint)AID.DrainageP1, (uint)TetherID.Drainage, 6f, 7.2d);

sealed class P2JKick(BossModule module) : Components.RaidwideTimed(module, (uint)AID.JKick, 4.6d);
sealed class P2Whirlwind(BossModule module) : Components.RaidwideCast(module, (uint)AID.Whirlwind);
sealed class P2HawkBlasterOpticalSight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HawkBlasterP2, 10f);
sealed class P2Photon(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.Photon, (uint)AID.PhotonAOE, 0.3d);
sealed class P2SpinCrusher(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpinCrusher, new AOEShapeCone(10f, 45f.Degrees()));
sealed class P2Drainage(BossModule module) : Components.Voidzone(module, 8f, GetVoidzones) // TODO: verify distance
{
    private static List<Actor> GetVoidzones(BossModule module) => module.Enemies((uint)OID.LiquidRage);
}

sealed class P2PropellerWind(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.PropellerWind, 50f)
{
    public override ReadOnlySpan<Actor> BlockerActors() => CollectionsMarshal.AsSpan(Module.Enemies((uint)OID.GelidGaol));
}

sealed class P2DoubleRocketPunch(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.DoubleRocketPunch, 3f);
sealed class P3ChasteningHeat(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ChasteningHeat, 5f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class P3DivineSpear(BossModule module) : Components.Cleave(module, (uint)AID.DivineSpear, new AOEShapeCone(24.2f, 45f.Degrees()), [(uint)OID.AlexanderPrime])
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            NextExpected = WorldState.FutureTime(2.1d);
        }
    }
}

sealed class P3MegaHoly(BossModule module) : Components.RaidwideCast(module, (uint)AID.MegaHoly);
sealed class P3JStorm(BossModule module) : Components.RaidwideTimed(module, (uint)AID.JStorm, 6.4d);

sealed class P3JWave(BossModule module) : Components.RaidwideTimed(module, (uint)AID.JWave, 4d)
{
    public override void Update()
    {
        if (Activation != default && Activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            Activation = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            Activation = WorldState.FutureTime(3.1d);
        }
    }
}

sealed class P3DivineJudgmentRaidwide(BossModule module) : Components.RaidwideTimed(module, (uint)AID.DivineJudgmentRaidwide, 13.5d);

sealed class P4IrresistibleGrace(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.IrresistibleGrace, 6f, 8, 8);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus, LTS)", PrimaryActorOID = (uint)OID.BossP1, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 694u, NameID = 9042u, PlanLevel = 80)]
public sealed class TEA : BossModule
{
    public TEA(WorldState ws, Actor primary) : this(ws, primary, BuildArena())
    {
        _trueHeart = Enemies((uint)OID.TrueHeart);
    }

    private TEA(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(100f, 100f), 20f, 48)]);
        return (arena.Center, arena);
    }

    public Actor? LiquidHand2;
    public Actor? BossP1() => PrimaryActor;
    public Actor? LiquidHand() => LiquidHand2;

    private Actor? _bruteJustice;
    private Actor? _cruiseChaser;
    public Actor? BruteJustice() => _bruteJustice;
    public Actor? CruiseChaser() => _cruiseChaser;

    private Actor? _alexPrime;
    private readonly List<Actor> _trueHeart;
    public Actor? AlexPrime() => _alexPrime;
    public Actor? TrueHeart() => _trueHeart.Count != 0 ? _trueHeart[0] : null;

    private Actor? _perfectAlex;
    public Actor? PerfectAlex() => _perfectAlex;

    public override bool ShouldPrioritizeAllEnemies => true;

    protected override void UpdateModule()
    {
        LiquidHand2 ??= GetActor((uint)OID.LiquidHand);
        _bruteJustice ??= GetActor((uint)OID.BruteJustice);
        _cruiseChaser ??= GetActor((uint)OID.CruiseChaser);
        _alexPrime ??= GetActor((uint)OID.AlexanderPrime);
        _perfectAlex ??= GetActor((uint)OID.PerfectAlexander);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        switch (StateMachine.ActivePhaseIndex)
        {
            case -1:
            case 0:
                Arena.Actor(PrimaryActor);
                Arena.Actor(LiquidHand2);
                break;
            case 1:
                Arena.Actor(_bruteJustice, allowDeadAndUntargetable: true);
                Arena.Actor(_cruiseChaser, allowDeadAndUntargetable: true);
                break;
            case 2:
                Arena.Actor(_alexPrime);
                Arena.Actor(TrueHeart());
                Arena.Actor(_bruteJustice);
                Arena.Actor(_cruiseChaser);
                break;
            case 3:
                Arena.Actor(_perfectAlex);
                break;
        }
    }
}

namespace BossMod.Endwalker.Ultimate.DSR;

sealed class P1EmptyDimension(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EmptyDimension, new AOEShapeDonut(6f, 70f));
sealed class P1FullDimension(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FullDimension, 6f);
sealed class P1HoliestHallowing(BossModule module) : Components.CastHint(module, (uint)AID.HoliestHallowing, "Interrupt!");
sealed class P1HoliestOfHoly(BossModule module) : Components.RaidwideCast(module, (uint)AID.HoliestOfHoly);
sealed class P1PlanarPrison(BossModule module) : Components.RaidwideTimed(module, (uint)AID.PlanarPrison, 3.7d);
sealed class P1PureOfHeart(BossModule module) : Components.RaidwideCast(module, (uint)AID.PureOfHeart);

sealed class P2AscalonsMercyConcealed(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AscalonsMercyConcealedAOE, new AOEShapeCone(50f, 15f.Degrees()));

sealed class AscalonMight : Components.Cleave
{
    public AscalonMight(BossModule module) : base(module, (uint)AID.AscalonsMight, new AOEShapeCone(50f, 30f.Degrees()), [(uint)OID.BossP2, (uint)OID.BossP5])
    {
        Start(1.6d);
    }

    public void Start(double delay) => NextExpected = WorldState.FutureTime(delay);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            Start(1.6d);
        }
    }
}

sealed class AncientQuaga(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientQuaga);
sealed class HeavenlyHeel(BossModule module) : Components.SingleTargetCast(module, (uint)AID.HeavenlyHeel);

sealed class P2UltimateEnd(BossModule module) : Components.RaidwideTimed(module, (uint)AID.UltimateEndAOE, 13.4d);
sealed class P3FinalChorus(BossModule module) : Components.RaidwideTimed(module, (uint)AID.FinalChorusAOE, 9.2d);
sealed class P3EyeOfTheTyrant(BossModule module) : Components.RaidwideCastsDelay(module, [(uint)AID.GnashAndLash, (uint)AID.LashAndGnash], [(uint)AID.EyeOfTheTyrant], 0.3d);
sealed class P3Drachenlance(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DrachenlanceAOE, new AOEShapeCone(13f, 45f.Degrees()));
sealed class P3SoulTether(BossModule module) : Components.TankbusterTether(module, (uint)AID.SoulTether, (uint)TetherID.HolyShieldBash, 5f, 7.1d);

sealed class P4Resentment(BossModule module) : Components.RaidwideTimed(module, (uint)AID.Resentment, 7.3d);
sealed class P4SteepInRage(BossModule module) : Components.RaidwideCast(module, (uint)AID.SteepInRage);
sealed class P4PlanarPrison(BossModule module) : Components.RaidwideTimed(module, (uint)AID.PlanarPrison, 19.5d);
sealed class P4PureOfHeart(BossModule module) : Components.RaidwideCast(module, (uint)AID.PureOfHeart);
sealed class P5TwistingDive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TwistingDive, new AOEShapeRect(60f, 5f));

sealed class P5Cauterize(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Cauterize1, (uint)AID.Cauterize2], new AOEShapeRect(48f, 10f));

sealed class P5SpearOfTheFury(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpearOfTheFuryP5, new AOEShapeRect(50f, 5f));
sealed class P5Surrender(BossModule module) : Components.CastCounter(module, (uint)AID.Surrender);
sealed class P6SwirlingBlizzard(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SwirlingBlizzard, new AOEShapeDonut(20f, 35f));
sealed class P7Resentment(BossModule module) : Components.RaidwideTimed(module, (uint)AID.Resentment, 10.3d);
sealed class P7Shockwave(BossModule module) : Components.RaidwideTimed(module, (uint)AID.ShockwaveP7, 17d);
sealed class P7AlternativeEnd(BossModule module) : Components.RaidwideTimed(module, (uint)AID.AlternativeEnd, 15.8d);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", PrimaryActorOID = (uint)OID.SerAdelphel, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 788u, NameID = 11319u, PlanLevel = 90)]
public sealed class DSR(WorldState ws, Actor primary) : BossModule(ws, primary, BoundsCircle.Center, new ArenaBoundsSquare(22f))
{
    public static readonly ArenaBoundsCustom BoundsCircle = new([new Polygon(new(100f, 100f), 21f, 48)]);

    private Actor? _grinnaux;
    private Actor? _charibertP1;
    private Actor? _bossP2;
    private Actor? _bossP3;
    private Actor? _leftEyeP4;
    private Actor? _rightEyeP4;
    private Actor? _nidhoggP4;
    private Actor? _charibertP4;
    private Actor? _spear;
    private Actor? _bossP5;
    public Actor? _NidhoggP6;
    public Actor? _HraesvelgrP6;
    private Actor? _bossP7;
    public Actor? SerAdelphel() => PrimaryActor;
    public Actor? SerGrinnaux() => _grinnaux;
    public Actor? SerCharibertP1() => _charibertP1;
    public Actor? BossP2() => _bossP2;
    public Actor? BossP3() => _bossP3;
    public Actor? LeftEyeP4() => _leftEyeP4;
    public Actor? RightEyeP4() => _rightEyeP4;
    public Actor? NidhoggP4() => _nidhoggP4;
    public Actor? SerCharibertP4() => _charibertP4;
    public Actor? Spear() => _spear;
    public Actor? BossP5() => _bossP5;
    public Actor? NidhoggP6() => _NidhoggP6;
    public Actor? HraesvelgrP6() => _HraesvelgrP6;
    public Actor? BossP7() => _bossP7;

    public override bool ShouldPrioritizeAllEnemies => true;

    public override Actor? GetDefaultTarget(int slot) => _bossP2 is { IsDeadOrDestroyed: false, IsTargetable: true } ? _bossP2 : base.GetDefaultTarget(slot);

    protected override bool CheckPull() => base.CheckPull() || _bossP2 is { IsTargetable: true, InCombat: true };

    protected override void UpdatePreModuleActivation()
    {
        _bossP2 = GetActor((uint)OID.BossP2);
        if (_bossP2 != null)
        {
            Arena.Bounds = BoundsCircle;
        }
    }

    protected override void UpdateModule()
    {
        switch (StateMachine.ActivePhaseIndex)
        {
            case 0:
            case 1:
                _grinnaux ??= GetActor((uint)OID.SerGrinnaux);
                _charibertP1 ??= GetActor((uint)OID.SerCharibert);
                break;
            case 2:
                _bossP2 ??= GetActor((uint)OID.BossP2);
                break;
            case 3:
                _bossP3 ??= GetActor((uint)OID.BossP3);
                break;
            case 4:
                _leftEyeP4 ??= GetActor((uint)OID.LeftEye);
                _rightEyeP4 ??= GetActor((uint)OID.RightEye);
                _nidhoggP4 ??= GetActor((uint)OID.NidhoggP4);
                break;
            case 5:
                _charibertP4 ??= GetActor((uint)OID.SerCharibert);
                _spear ??= GetActor((uint)OID.SpearOfTheFury);
                break;
            case 6:
                _bossP5 ??= GetActor((uint)OID.BossP5);
                break;
            case 7:
                _NidhoggP6 ??= GetActor((uint)OID.NidhoggP6);
                _HraesvelgrP6 ??= GetActor((uint)OID.HraesvelgrP6);
                break;
            case 8:
                _bossP7 ??= GetActor((uint)OID.DragonKingThordan);
                break;
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actor(_grinnaux);
        Arena.Actor(_charibertP1);
        Arena.Actor(_bossP2, allowDeadAndUntargetable: true);
        Arena.Actor(_bossP3);
        Arena.Actor(_leftEyeP4);
        Arena.Actor(_rightEyeP4);
        Arena.Actor(_nidhoggP4);
        Arena.Actor(_charibertP4);
        Arena.Actor(_spear);
        Arena.Actor(_bossP5);
        Arena.Actor(_NidhoggP6);
        Arena.Actor(_HraesvelgrP6);
        Arena.Actor(_bossP7);
    }
}

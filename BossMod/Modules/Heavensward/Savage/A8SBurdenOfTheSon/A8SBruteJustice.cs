namespace BossMod.Heavensward.Savage.A8SBurdenOfTheSon;

sealed class Flarethrower(BossModule module) : Components.Cleave(module, (uint)AID.Flarethrower, new AOEShapeCone(36.4f, 45f.Degrees()));
sealed class DoubleRocketPunch(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.DoubleRocketPunch, new AOEShapeCircle(3f));
sealed class SuperJump(BossModule module) : Components.BaitAwayCast(module, (uint)AID.SuperJump, new AOEShapeCircle(10f), true);
sealed class LongNeedle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LongNeedle, 6f);
sealed class LongNeedlePrey(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Prey, (uint)AID.LongNeedlePrey, 6f, 5.2d);
sealed class LongNeedleStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.LongNeedleStack, (uint)AID.LongNeedleStack, 6f, 5.2d);
sealed class Gavel(BossModule module) : Components.CastHint(module, (uint)AID.Gavel, "Resolve your Final Judgment!", true);
sealed class FinalPunch(BossModule module) : Components.SingleTargetCast(module, (uint)AID.FinalPunch, "Tankbuster + knockback + bind");
sealed class CompressedWater(BossModule module) : Components.StatusStackSpread(module, (uint)SID.CompressedWater, default, 8f, default);

abstract class ApocalypseCone(BossModule module, uint aidHit) : Components.GenericAOEs(module, aidHit)
{
    private static readonly AOEShapeCone _shape = new(25.5f, 45f.Degrees());
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    protected void Start(WPos origin, Angle rotation, DateTime activation)
    {
        NumCasts = 0;
        _aoes.Clear();
        _aoes.Add(new(_shape, origin, rotation, activation));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && ++NumCasts == 5)
        {
            _aoes.Clear();
        }
    }
}

sealed class ApocalypticRay(BossModule module) : ApocalypseCone(module, (uint)AID.ApocalypticRay)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ApocalypticRayVisual)
        {
            Start(caster.Position, spell.Rotation, Module.CastFinishAt(spell, 0.6d));
        }
    }
}

sealed class FinalApocalypse(BossModule module) : ApocalypseCone(module, (uint)AID.FinalApocalypseAOE)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FinalApocalypse)
        {
            Start(caster.Position, spell.Rotation, WorldState.FutureTime(0.6d));
        }
        else
        {
            base.OnEventCast(caster, spell);
        }
    }
}

sealed class FinalBeam(BossModule module) : Components.GenericBaitStack(module, (uint)AID.FinalBeam)
{
    private static readonly AOEShapeRect _shape = new(75.4f, 3f);

    public override void Update()
    {
        if (CurrentBaits.Count != 0 && WorldState.Actors.Find(CurrentBaits.Ref(0).Source.TargetID) is Actor target)
        {
            CurrentBaits.Ref(0).Target = target;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FinalApocalypse:
                if (WorldState.Actors.Find(caster.TargetID) is Actor target)
                {
                    CurrentBaits.Add(new(caster, target, _shape, WorldState.FutureTime(6.1d)));
                }
                break;
            case (uint)AID.FinalBeam:
                CurrentBaits.Clear();
                ++NumCasts;
                break;
        }
    }
}

sealed class JStormAvoid(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _circle = new(3f);
    private readonly List<AOEInstance> _buffer = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _buffer.Clear();
        if (actor.FindStatus((uint)SID.FinalFlight) == null)
        {
            return [];
        }
        var storms = Module.Enemies((uint)OID.JStorm);
        var count = storms.Count;
        for (var i = 0; i < count; ++i)
        {
            var s = storms[i];
            if (!s.IsDeadOrDestroyed)
            {
                _buffer.Add(new(_circle, s.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_buffer);
    }
}

sealed class A8SBruteJusticeStates : StateMachineBuilder
{
    public A8SBruteJusticeStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Flarethrower>()
            .ActivateOnEnter<DoubleRocketPunch>()
            .ActivateOnEnter<MegaBeam>()
            .ActivateOnEnter<MegaBeamOnslaughter>()
            .ActivateOnEnter<SuperJump>()
            .ActivateOnEnter<SeedOfTheSky>()
            .ActivateOnEnter<LongNeedle>()
            .ActivateOnEnter<LongNeedlePrey>()
            .ActivateOnEnter<LongNeedleStack>()
            .ActivateOnEnter<ApocalypticRay>()
            .ActivateOnEnter<HundredMegatonzeShock>()
            .ActivateOnEnter<Mirage>()
            .ActivateOnEnter<MirageGaze>()
            .ActivateOnEnter<Supercharge>()
            .ActivateOnEnter<EyeOfTheChakram>()
            .ActivateOnEnter<EarthMissile>()
            .ActivateOnEnter<IceMissile>()
            .ActivateOnEnter<SludgePuddle>()
            .ActivateOnEnter<IcePuddle>()
            .ActivateOnEnter<IcePuddleGrown>()
            .ActivateOnEnter<BrawlerAttachment>()
            .ActivateOnEnter<Height>()
            .ActivateOnEnter<Minefield>()
            .ActivateOnEnter<HiddenMines>()
            .ActivateOnEnter<SteamBomb>()
            .ActivateOnEnter<Enumeration>()
            .ActivateOnEnter<UltraFlash>()
            .ActivateOnEnter<SteamGasket>()
            .ActivateOnEnter<ExecutionTethers>()
            .ActivateOnEnter<Gavel>()
            .ActivateOnEnter<JStormAvoid>()
            .ActivateOnEnter<CompressedWater>()
            .ActivateOnEnter<FinalPunch>()
            .ActivateOnEnter<FinalApocalypse>()
            .ActivateOnEnter<FinalBeam>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", PrimaryActorOID = (uint)OID.BruteJustice, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 150u, NameID = 4708u, SortOrder = 2)]
public sealed class A8SBruteJustice(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(24f))
{
    private static readonly uint[] _others = [(uint)OID.Onslaughter, (uint)OID.Blaster, (uint)OID.BlasterMirage, (uint)OID.Brawler, (uint)OID.Swindler, (uint)OID.Vortexer,
        (uint)OID.SteamChakram, (uint)OID.SteamBomb, (uint)OID.SteamRegulatorA, (uint)OID.SteamRegulatorB, (uint)OID.SteamGasket, (uint)OID.JStorm, (uint)OID.Waterspout];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        A8SPriorities.Apply(actor, hints);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_others));
    }
}

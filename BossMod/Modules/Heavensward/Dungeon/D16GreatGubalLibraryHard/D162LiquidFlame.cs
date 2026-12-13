namespace BossMod.Heavensward.Dungeon.D16GreatGubalLibraryHard.D162LiquidFlame;

public enum OID : uint
{
    Boss = 0x176B, // R=2.200
    Helper = 0x1B2, // R=0.500
    FireRing = 0x1EA1D5, // R=2.000
    Floor = 0x1EA1D6, // R=2.000
    FireCenter = 0x1EA1FA // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    SearingWind1 = 6468, // Boss->self, no cast, range 8+R ?-degree cone
    Bibliocide = 6469, // Boss->self, 3.0s cast, range 100 circle
    SeaOfFlamesVisual = 6470, // Boss->location, 3.0s cast, range 6 circle
    Slosh = 6471, // Boss->player, 5.0s cast, width 4 rect charge
    SearingWind2 = 6472, // Boss->self, no cast, range 10+R ?-degree cone
    SealOfNightAndDay = 6473, // Seal of Night and Day, 6.0s base cast
    SealOfNightAndDayFail = 6474, // Helper->player, no cast, single-target
    Ferrofluid = 6475, // Ferrofluid, 6.0s base cast
    Magnetism = 6476, // Magnetism, single-target
    Repel = 6477, // Helper->player, no cast, single-target
    SealOfNightAndDaySuccess = 6483, // Helper->player, no cast, single-target
    SeaOfFlames = 6504 // Helper->location, 3.0s cast, range 6 circle
}

public enum SID : uint
{
    PositiveCharge = 698, // none->player/Boss, extra=0x0
    NegativeCharge = 699, // none->player/Boss, extra=0x0
    Anthropomorph = 766, // none->Boss, extra=0x32
    Chiromorph = 767, // none->Boss, extra=0x33
    Anemomorph = 768, // none->Boss, extra=0x34
    Sunseal = 1135, // none->player, extra=0x0
    Moonseal = 1136 // none->player, extra=0x0
}

public enum TetherID : uint
{
    Ferrofluid = 28, // player->Boss
    Slosh = 57 // Boss->player
}

sealed class SearingWind1(BossModule module) : Components.Cleave(module, (uint)AID.SearingWind1, new AOEShapeCone(11f, 30f.Degrees()));
sealed class SearingWind2(BossModule module) : Components.Cleave(module, (uint)AID.SearingWind2, new AOEShapeCone(13f, 30f.Degrees()));
sealed class Bibliocide(BossModule module) : Components.RaidwideCast(module, (uint)AID.Bibliocide);
sealed class SeaOfFlames(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SeaOfFlames, 6f);

sealed class Slosh(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.Slosh, 2f)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        var count = CurrentBaits.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = CurrentBaits[i];
            if (b.Target == actor && actor.Position.InCircle(b.Source.Position, 18f))
            {
                hints.Add("Move far away from boss!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var count = CurrentBaits.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = CurrentBaits[i];
            if (b.Target == actor)
            {
                hints.AddForbiddenZone(new SDCircle(b.Source.Position, 18f), b.Activation);
            }
        }
    }
}

sealed class VortexFire(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle centerShape = new(4f);
    private static readonly AOEShapeDonut ringShape = new(18f, 25f);
    private readonly List<Actor> _center = module.Enemies((uint)OID.FireCenter);
    private readonly List<Actor> _ring = module.Enemies((uint)OID.FireRing);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        AddActive(_center, centerShape);
        AddActive(_ring, ringShape);
        return CollectionsMarshal.AsSpan(_aoes);
    }

    private void AddActive(List<Actor> actors, AOEShape shape)
    {
        var count = actors.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = actors[i];
            if (a.EventState != 7)
            {
                _aoes.Add(new(shape, a.Position));
            }
        }
    }
}

sealed class Ferrofluid(BossModule module) : Components.GenericKnockback(module, stopAtWall: true)
{
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ferrofluid)
        {
            _activation = Module.CastFinishAt(spell, 0.8d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Magnetism or (uint)AID.Repel)
        {
            _activation = default;
        }
    }

    public override void Update()
    {
        if (_activation != default && WorldState.CurrentTime > _activation.AddSeconds(1.5d))
        {
            _activation = default;
        }
    }

    private static int Charge(Actor actor)
    {
        if (actor.FindStatus((uint)SID.PositiveCharge) != null)
        {
            return 1;
        }
        if (actor.FindStatus((uint)SID.NegativeCharge) != null)
        {
            return -1;
        }
        return 0;
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }
        var bc = Charge(Module.PrimaryActor);
        var pc = Charge(actor);
        if (bc == 0 || pc == 0)
        {
            return [];
        }
        return new Knockback[1] { new(Module.PrimaryActor.Position, 10f, _activation, kind: bc == pc ? Kind.AwayFromOrigin : Kind.TowardsOrigin) };
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => pos.InCircle(Arena.Center, 4f) || !pos.InCircle(Arena.Center, 18f);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation == default || IsImmune(slot, _activation))
        {
            return;
        }
        var bc = Charge(Module.PrimaryActor);
        var pc = Charge(actor);
        if (bc == 0 || pc == 0)
        {
            return;
        }
        ShapeDistance forbidden = bc == pc
            ? new SDInvertedCircle(Module.PrimaryActor.Position, 7.5f)
            : new SDCircle(Module.PrimaryActor.Position, 14.5f);
        hints.AddForbiddenZone(forbidden, _activation);
    }
}

sealed class SealOfNightAndDay(BossModule module) : Components.CastCounter(module, (uint)AID.SealOfNightAndDay)
{
    private static readonly WPos _nw = new(167.18f, 16.51f);
    private static readonly WPos _se = new(188.40f, 37.73f);
    private static readonly WPos _ne = new(188.40f, 16.51f);
    private static readonly WPos _sw = new(167.18f, 37.73f);
    private static readonly WPos[] _allSuns = [_se, _nw];
    private static readonly WPos[] _allMoons = [_ne, _sw];
    private static readonly WPos[] _northSuns = [_nw];
    private static readonly WPos[] _northMoons = [_ne];
    private static readonly WPos[] _southSuns = [_se];
    private static readonly WPos[] _southMoons = [_sw];
    private const float SpotRadius = 2.5f;

    private WPos[] _suns = [];
    private WPos[] _moons = [];
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SealOfNightAndDay)
        {
            _activation = Module.CastFinishAt(spell, 1.1d);
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.Floor)
        {
            return;
        }

        switch (state)
        {
            case 0x00040008u:
                _suns = _allSuns;
                _moons = _allMoons;
                break;
            case 0x00200040u:
                _suns = _northSuns;
                _moons = _northMoons;
                break;
            case 0x01000200u:
                _suns = _southSuns;
                _moons = _southMoons;
                break;
            default:
                _suns = [];
                _moons = [];
                _activation = default;
                break;
        }
    }

    private WPos[] GoodSpots(Actor actor)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
        {
            return _suns;
        }
        if (actor.FindStatus((uint)SID.Moonseal) != null)
        {
            return _moons;
        }
        return [];
    }

    private WPos[] BadSpots(Actor actor)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
        {
            return _moons;
        }
        if (actor.FindStatus((uint)SID.Moonseal) != null)
        {
            return _suns;
        }
        return [];
    }

    private static bool InAnySpot(Actor actor, WPos[] spots)
    {
        for (var i = 0; i < spots.Length; ++i)
        {
            if (actor.Position.InCircle(spots[i], SpotRadius))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
        {
            hints.Add("Go to the glowing sun symbol!", _suns.Length > 0 && !InAnySpot(actor, _suns));
        }
        else if (actor.FindStatus((uint)SID.Moonseal) != null)
        {
            hints.Add("Go to the glowing moon symbol!", _moons.Length > 0 && !InAnySpot(actor, _moons));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spots = GoodSpots(actor);
        if (spots.Length == 0)
        {
            return;
        }
        var best = spots[0];
        var bestDistSq = (best - actor.Position).LengthSq();
        for (var i = 1; i < spots.Length; ++i)
        {
            var dSq = (spots[i] - actor.Position).LengthSq();
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = spots[i];
            }
        }
        hints.AddForbiddenZone(new SDInvertedCircle(best, SpotRadius - 0.5f), _activation != default ? _activation : WorldState.FutureTime(5d));
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var spots = GoodSpots(pc);
        for (var i = 0; i < spots.Length; ++i)
        {
            Arena.ZoneCircle(spots[i], SpotRadius, Colors.SafeFromAOE);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var good = GoodSpots(pc);
        var bad = BadSpots(pc);
        if (good.Length > 0)
        {
            for (var i = 0; i < good.Length; ++i)
            {
                Arena.AddCircleUnfilled(good[i], SpotRadius, Colors.Safe, 2f);
            }
            for (var i = 0; i < bad.Length; ++i)
            {
                Arena.AddCircleUnfilled(bad[i], SpotRadius, Colors.Danger, 2f);
            }
        }
        else
        {
            for (var i = 0; i < _suns.Length; ++i)
            {
                Arena.AddCircleUnfilled(_suns[i], SpotRadius, Colors.Object, 2f);
            }
            for (var i = 0; i < _moons.Length; ++i)
            {
                Arena.AddCircleUnfilled(_moons[i], SpotRadius, Colors.Object, 2f);
            }
        }
    }
}

sealed class D162LiquidFlameStates : StateMachineBuilder
{
    public D162LiquidFlameStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SearingWind1>()
            .ActivateOnEnter<SearingWind2>()
            .ActivateOnEnter<Bibliocide>()
            .ActivateOnEnter<SeaOfFlames>()
            .ActivateOnEnter<Slosh>()
            .ActivateOnEnter<VortexFire>()
            .ActivateOnEnter<Ferrofluid>()
            .ActivateOnEnter<SealOfNightAndDay>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 196, NameID = 5218)]
public sealed class D162LiquidFlame(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos center = new(177.79f, 27.12f);
    private static readonly ArenaBoundsCustom arena = new([new Circle(center, 24.35f)], [new Rectangle(new(177.79f, 2.34f), 8f, 1f), new Rectangle(new(177.79f, 51.88f), 8f, 1f)]);
}

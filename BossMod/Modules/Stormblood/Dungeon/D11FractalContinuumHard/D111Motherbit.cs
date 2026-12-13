namespace BossMod.Stormblood.Dungeon.D11FractalContinuumHard.D111Motherbit;

public enum OID : uint
{
    Boss = 0x20C6, // R=2.700
    PrototypeBit = 0x20C7, // R=1.200
    Helper = 0x18D6, // R=0.500
    GravityVoidzone = 0x1E91C1 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 10147, // Boss->player, no cast, single-target
    ElectrochemicalTransfer = 10148, // Boss->self, 3.0s cast, range 30 circle
    CitadelBuster = 10149, // Boss->self, 8.0s cast, range 20+R width 8 rect
    AllaganGravity = 10150, // Boss->location, 3.0s cast, range 6 circle
    FalseGravity = 10151, // Helper->location, no cast, range 5 circle
    DiffractiveLaser1 = 10152, // PrototypeBit->self, 2.5s cast, range 45+R width 4 rect
    DiffractiveLaser2 = 10153, // PrototypeBit->self, 8.0s cast, range 45+R width 4 rect
    AetherochemicalLaser = 10154, // PrototypeBit->player, no cast, single-target
    Reposition = 10155,
    Hypercurrent = 10156 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    Heavy = 14, // Helper->player, extra=0x32
    DamageDown = 696 // PrototypeBit->player, extra=0x0
}

public enum TetherID : uint
{
    CitadelBuster = 73, // PrototypeBit->Boss
    BitLink = 60 // PrototypeBit->PrototypeBit
}

sealed class AllaganGravity(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AllaganGravity, 6f);
sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser1, new AOEShapeRect(46.2f, 2f));

sealed class CitadelBusterCombo(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _halfArenaPreWall = new(20f, 20f, 2f);
    private static readonly AOEShapeRect _halfArenaPostWall = new(20f, 20f);
    private static readonly AOEShapeRect _wallRect = new(20f, 2f, 20f);
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<(Actor Actor, Angle InitRot)> _watched = [];
    private Actor? _wallActor;
    private bool _wallHoriz;
    private bool _castStarted;
    private bool _wallActive;
    private Angle? _dir;
    private DateTime _wallActivation;
    private DateTime _castFinish;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.BitLink)
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not Actor target)
        {
            return;
        }

        _wallActor = source;
        _wallHoriz = Math.Abs(source.Position.Z - target.Position.Z) < 1f;
        _castStarted = false;
        _wallActive = false;
        _dir = null;
        _wallActivation = WorldState.FutureTime(4.05d);
        _watched.Clear();
        _watched.Add((Module.PrimaryActor, Module.PrimaryActor.Rotation));
        var bits = Module.Enemies((uint)OID.PrototypeBit);
        var count = bits.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = bits[i];
            if (b != source && b != target)
            {
                _watched.Add((b, b.Rotation));
            }
        }
        RebuildAOEs();
    }

    public override void Update()
    {
        if (_wallActor == null || _castStarted || _dir != null)
        {
            return;
        }

        var candA = _wallHoriz ? 0f.Degrees() : 90f.Degrees();
        var candB = _wallHoriz ? 180f.Degrees() : -90f.Degrees();
        var votesA = 0;
        var votesB = 0;
        var count = _watched.Count;
        for (var i = 0; i < count; ++i)
        {
            var (actor, initRot) = _watched[i];
            if (MathF.Abs((actor.Rotation - initRot).Normalized().Rad) < 0.005f)
            {
                continue;
            }

            var distBefore = MathF.Abs((candA - initRot).Normalized().Rad);
            var distAfter = MathF.Abs((candA - actor.Rotation).Normalized().Rad);
            if (distAfter < distBefore - 0.003f)
            {
                ++votesA;
            }
            else if (distAfter > distBefore + 0.003f)
            {
                ++votesB;
            }
        }
        if (Math.Max(votesA, votesB) >= 3 && votesA != votesB)
        {
            _dir = votesA > votesB ? candA : candB;
            RebuildAOEs();
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CitadelBuster)
        {
            _castStarted = true;
            _dir = spell.Rotation;
            _castFinish = Module.CastFinishAt(spell);
            _wallActivation = WorldState.FutureTime(3.3d);
            RebuildAOEs();
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor != _wallActor)
        {
            return;
        }

        if (animState1 == 1)
        {
            _wallActive = true;
            RebuildAOEs();
        }
        else if (animState1 == 0)
        {
            _wallActive = false;
            RebuildAOEs();
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CitadelBuster)
        {
            _castStarted = false;
            if (!_wallActive)
            {
                _dir = null;
            }

            RebuildAOEs();
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (source == _wallActor)
        {
            _wallActive = false;
            _wallActor = null;
            _watched.Clear();
            if (!_castStarted)
            {
                _dir = null;
            }

            RebuildAOEs();
        }
    }

    private void RebuildAOEs()
    {
        _aoes.Clear();
        if (_dir is Angle d)
        {
            if (_wallActive)
            {
                if (_castStarted)
                {
                    _aoes.Add(new(_halfArenaPostWall, Arena.Center, d, _castFinish));
                }

                _aoes.Add(new(_wallRect, Arena.Center, d + 90f.Degrees(), default));
            }
            else
            {
                _aoes.Add(new(_halfArenaPreWall, Arena.Center, d, _wallActivation));
            }
        }
    }
}

sealed class GravityVoidzone(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.GravityVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class D111MotherbitStates : StateMachineBuilder
{
    public D111MotherbitStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CitadelBusterCombo>()
            .ActivateOnEnter<AllaganGravity>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<GravityVoidzone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 285, NameID = 7056)]
public sealed class D111Motherbit(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, -350f), new ArenaBoundsSquare(19.5f));

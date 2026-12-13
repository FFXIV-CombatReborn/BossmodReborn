namespace BossMod.Heavensward.Alliance.A25Calofisteri;

class DepthCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.DepthCharge, 5);
class Extension2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Extension2, 6);
class FeintParticleBeam(BossModule module) : Components.StandardChasingAOEs(module, 3f, (uint)AID.FeintParticleBeam1, (uint)AID.FeintParticleBeam2, 3f, 0.7d, 17, true, (uint)IconID.Nox)
{
    public override void Update()
    {
        base.Update();
        var now = WorldState.CurrentTime;
        for (var i = Chasers.Count - 1; i >= 0; --i)
        {
            if (now > Chasers[i].NextActivation.AddSeconds(2.5d))
            {
                Chasers.RemoveAt(i);
            }
        }
        if (Chasers.Count == 0 && Targets.Count > 0 && Activation != default && now > Activation.AddSeconds(5d))
        {
            Targets.Clear();
            TargetsMask = default;
            Activation = default;
            NumCasts = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID is (uint)AID.ManaDrain or (uint)AID.DancingMad1)
        {
            Chasers.Clear();
            Targets.Clear();
            TargetsMask = default;
            Activation = default;
            NumCasts = 0;
        }
    }
}
class Penetration(BossModule module) : Components.CastGaze(module, (uint)AID.Penetration);
class Graft(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Graft, 5);
class AuraBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.AuraBurst);
class Garrotte(BossModule module) : Components.CastHint(module, (uint)AID.Garrotte2, "Kill Entanglement!", showCastTimeLeft: true);

class DancingMad(BossModule module) : Components.RaidwideInstant(module, (uint)AID.DancingMad1, 4.1d)
{
    private int _hits;

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(6d))
        {
            Activation = default;
            _hits = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ManaDrain:
                Activation = WorldState.FutureTime(Delay);
                _hits = 0;
                break;
            case (uint)AID.DancingMad1:
                ++NumCasts;
                Activation = WorldState.FutureTime(2.5d);
                break;
            case (uint)AID.DancingMad2:
                ++NumCasts;
                if (++_hits >= 4)
                {
                    Activation = default;
                    _hits = 0;
                }
                break;
        }
    }
}

class Haircut(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(65.5f, 90f.Degrees());
    private readonly List<AOEInstance> _aoes = [];
    private Angle? _pendingOffset;
    private DateTime _pendingActivation;
    private AOEInstance? _locked;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (_locked is AOEInstance locked)
        {
            _aoes.Add(locked);
        }
        else if (_pendingOffset is Angle offset && Module.PrimaryActor.CastInfo?.Action.ID != (uint)AID.DepthCharge)
        {
            _aoes.Add(new(_shape, Module.PrimaryActor.Position.Quantized(), Module.PrimaryActor.Rotation + offset, _pendingActivation));
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.CoifChange1:
                _pendingOffset = 90f.Degrees();
                _pendingActivation = WorldState.FutureTime(9d);
                break;
            case (uint)AID.CoifChange2:
                _pendingOffset = -90f.Degrees();
                _pendingActivation = WorldState.FutureTime(9d);
                break;
            case (uint)AID.Unknown1:
            case (uint)AID.Unknown3:
                _pendingOffset = null;
                break;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Haircut1 or (uint)AID.Haircut2)
        {
            _pendingOffset = null;
            _locked = new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Haircut1 or (uint)AID.Haircut2)
        {
            _locked = null;
            _pendingOffset = null;
            ++NumCasts;
        }
    }
}

class BloodiedNail(BossModule module) : Components.Cleave(module, (uint)AID.BloodiedNail, new AOEShapeCone(15.5f, 45f.Degrees()), activeWhileCasting: false)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID is (uint)AID.SplitEnd1 or (uint)AID.SplitEnd2)
        {
            ++NumCasts;
        }
    }
}

class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Entanglement, (uint)OID.GrandBijou, (uint)OID.Bijou1, (uint)OID.Bijou2, (uint)OID.LurkingLock]);

class LivingLocks(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<(ulong actorID, AOEShape shape, WPos pos, Angle rot, DateTime activation)> _entries = [];
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _penetrationEnd;
    private static readonly AOEShapeDonut _shapeCurl = new(5f, 15f);
    private static readonly AOEShapeCircle _shapeTress = new(12f);
    private static readonly AOEShapeRect _shapeSwitch = new(63.6f, 9f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _entries.Count;
        var span = CollectionsMarshal.AsSpan(_entries);
        for (var i = 0; i < count; ++i)
        {
            ref readonly var e = ref span[i];
            _aoes.Add(new(e.shape, e.pos, e.rot, e.activation));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        AOEShape? shape = actor.OID switch
        {
            (uint)OID.LivingLock1 => _shapeCurl,
            (uint)OID.LivingLock2 => _shapeTress,
            (uint)OID.LivingLock3 => _shapeSwitch,
            _ => null
        };
        if (shape != null)
        {
            var delay = actor.OID == (uint)OID.LivingLock2 && _penetrationEnd != default && Math.Abs((WorldState.CurrentTime - _penetrationEnd).TotalSeconds) < 3d ? 3.7d : 9.5d;
            _entries.Add((actor.InstanceID, shape, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(delay)));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Penetration)
        {
            _penetrationEnd = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Penetration)
        {
            _penetrationEnd = WorldState.CurrentTime;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.EvilCurl or (uint)AID.EvilTress or (uint)AID.EvilSwitch)
        {
            for (var i = _entries.Count - 1; i >= 0; --i)
            {
                if (_entries[i].actorID == caster.InstanceID)
                {
                    _entries.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        for (var i = _entries.Count - 1; i >= 0; --i)
        {
            var a = WorldState.Actors.Find(_entries[i].actorID);
            if (a == null || a.IsDead || a.IsDestroyed)
            {
                _entries.RemoveAt(i);
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 168, NameID = 4897, SortOrder = 5)]
public sealed class A25Calofisteri : BossModule
{
    public A25Calofisteri(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private A25Calofisteri(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(-300f, -34f), 29.5f, 96)], [new Rectangle(new(-300f, -4.26167f), 16.5f, 1.25f)]);
        return (arena.Center, arena);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Entanglement => 3,
                (uint)OID.Bijou1 or (uint)OID.Bijou2 => 2,
                (uint)OID.GrandBijou or (uint)OID.LurkingLock => 1,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Bijou1));
        Arena.Actors(Enemies((uint)OID.Bijou2));
        Arena.Actors(Enemies((uint)OID.GrandBijou));
        Arena.Actors(Enemies((uint)OID.LivingLock1));
        Arena.Actors(Enemies((uint)OID.LivingLock2));
        Arena.Actors(Enemies((uint)OID.LivingLock3));
        Arena.Actors(Enemies((uint)OID.LurkingLock));
        Arena.Actors(Enemies((uint)OID.Entanglement));
    }
}

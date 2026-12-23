// TODO: revise and refactor voidzone components;
namespace BossMod.Components;

// voidzone (circle aoe that stays active for some time) centered at each existing object with specified OID, assumed to be persistent voidzone center
// for moving 'voidzones', the hints can mark the area in front of each source as dangerous
// TODO: typically sources are either eventobj's with eventstate != 7 or normal actors that are non dead; other conditions are much rarer

public class Voidzone(BossModule module, float radius, Func<BossModule, IEnumerable<Actor>> sources, float moveHintLength = default,
    int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : GenericAOEs(module, default, "GTFO from voidzone!")
{
    public readonly float MovementHintLength = moveHintLength;
    public readonly AOEShape Shape = moveHintLength == default ? new AOEShapeCircle(radius) : new AOEShapeCapsule(radius, moveHintLength);
    public readonly Func<BossModule, IEnumerable<Actor>> Sources = sources;
    public int? ArenaProjectionLayer = arenaProjectionLayer;
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    private readonly List<AOEInstance> _aoes = [];

    public bool HasSources()
    {
        foreach (var _ in Sources(Module))
        {
            return true;
        }

        return false;
    }

    public static List<Actor> AliveActors(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
        var count = enemies.Count;
        var result = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (!z.IsDead)
            {
                result.Add(z);
            }
        }
        return result;
    }

    public static List<Actor> ActiveEventObjects(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
        var count = enemies.Count;
        var result = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                result.Add(z);
            }
        }
        return result;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        foreach (var source in Sources(Module))
        {
            if (ArenaProjectionLayerParticipantApplies(source, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
            {
                _aoes.Add(new(Shape, source.Position, source.Rotation, arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!ArenaProjectionLayerApplies(actor, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
        {
            return;
        }

        if (MovementHintLength == 0)
        {
            foreach (var s in Sources(Module))
            {
                if (ArenaProjectionLayerParticipantApplies(s, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
                {
                    hints.TemporaryObstacles.Add(hints.ClipToArenaProjectionLayer(new SDCircle(s.Position, radius), ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer)));
                }
            }
        }
        else
        {
            var forbiddenNearFuture = WorldState.FutureTime(1.1d);
            var forbiddenSoon = WorldState.FutureTime(3d);
            var forbiddenFarFuture = WorldState.FutureTime(10d);
            var forbiddenFarFarFuture = DateTime.MaxValue;
            foreach (var s in Sources(Module))
            {
                if (ArenaProjectionLayerParticipantApplies(s, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
                {
                    var pos = s.Position;
                    var rot = s.Rotation;
                    hints.AddForbiddenZone(new SDCapsule(pos, rot, MovementHintLength * 0.5f, radius), forbiddenNearFuture, arenaProjectionLayer: ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer));
                    hints.AddForbiddenZone(new SDCapsule(pos, rot, MovementHintLength, radius), forbiddenSoon, arenaProjectionLayer: ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer));
                    hints.AddForbiddenZone(new SDCapsule(pos, rot, 2f * MovementHintLength, radius), forbiddenFarFuture, arenaProjectionLayer: ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer));
                    hints.AddForbiddenZone(new SDCapsule(pos, rot, 3f * MovementHintLength, radius), forbiddenFarFarFuture, arenaProjectionLayer: ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer));
                    hints.TemporaryObstacles.Add(hints.ClipToArenaProjectionLayer(new SDCircle(pos, radius), ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer)));
                }
            }
        }
    }
}

// voidzone that appears with some delay at cast target
// note that if voidzone is predicted by cast start rather than cast event, we have to account for possibility of cast finishing without event (e.g. if actor dies before cast finish)
// TODO: this has problems when target moves - castevent and spawn position could be quite different
// TODO: this has problems if voidzone never actually spawns after castevent, eg because of phase changes
public class VoidzoneAtCastTarget(BossModule module, float radius, uint aid, Func<BossModule, IEnumerable<Actor>> sources, double castEventToSpawn = default,
    int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : GenericAOEs(module, aid, "GTFO from voidzone!")
{
    public readonly AOEShapeCircle Shape = new(radius);
    public readonly Func<BossModule, IEnumerable<Actor>> Sources = sources;
    public readonly double CastEventToSpawn = castEventToSpawn;
    protected readonly List<(WPos pos, DateTime time)> _predictedByEvent = [];

    public bool HasSources()
    {
        foreach (var _ in Sources(Module))
        {
            return true;
        }

        return false;
    }
    protected readonly List<(Actor caster, DateTime time)> _predictedByCast = [];
    private readonly List<AOEInstance> _aoes = [];
    public int? ArenaProjectionLayer = arenaProjectionLayer;
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    public bool HaveCasters => _predictedByCast.Count > 0;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var countpredictedByCast = _predictedByCast.Count;
        _aoes.Clear();
        for (var i = 0; i < countpredictedByCast; ++i)
        {
            var p = _predictedByCast[i];
            _aoes.Add(new(Shape, WorldState.Actors.Find(p.caster.CastInfo!.TargetID)?.Position ?? p.caster.CastInfo.LocXZ, default, p.time,
                arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
        }
        var countpredictedByEvent = _predictedByEvent.Count;
        for (var i = 0; i < countpredictedByEvent; ++i)
        {
            var p = _predictedByEvent[i];
            _aoes.Add(new(Shape, p.pos, default, p.time, arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
        }
        foreach (var z in Sources(Module))
        {
            if (ArenaProjectionLayerParticipantApplies(z, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
            {
                _aoes.Add(new(Shape, z.Position.Quantized(), arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
            }
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void Update()
    {
        if (_predictedByEvent.Count != 0)
        {
            for (var i = _predictedByEvent.Count - 1; i >= 0; --i)
            {
                if (_predictedByEvent[i].time.AddSeconds(5d) < WorldState.CurrentTime)
                {
                    _predictedByEvent.RemoveAt(i);
                }
            }

            foreach (var s in Sources(Module))
            {
                if (!ArenaProjectionLayerParticipantApplies(s, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
                {
                    continue;
                }

                var count = _predictedByEvent.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_predictedByEvent[i].pos.InCircle(s.Position, 2f))
                    {
                        _predictedByEvent.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _predictedByCast.Add(new(caster, Module.CastFinishAt(spell)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var count = _predictedByCast.Count;
            var id = caster.InstanceID;
            for (var i = 0; i < count; ++i)
            {
                if (_predictedByCast[i].caster.InstanceID == id)
                {
                    _predictedByCast.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _predictedByEvent.Add((WorldState.Actors.Find(spell.MainTargetID)?.Position ?? spell.TargetXZ, WorldState.FutureTime(CastEventToSpawn)));
        }
    }
}

public class VoidzoneAtCastTargetGroup(BossModule module, float radius, uint[] aids, Func<BossModule, IEnumerable<Actor>> sources, double castEventToSpawn,
    int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : VoidzoneAtCastTarget(module, radius, default, sources, castEventToSpawn, arenaProjectionLayer, restrictToArenaProjectionLayer)
{
    private readonly uint[] AIDs = aids;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var len = AIDs.Length;
        for (var i = 0; i < len; ++i)
        {
            if (spell.Action.ID == AIDs[i])
            {
                _predictedByCast.Add(new(caster, Module.CastFinishAt(spell)));
                return;
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        // we probably dont need to check for AIDs here since actorID should already be unique to any active spell
        var count = _predictedByCast.Count;
        var id = caster.InstanceID;
        for (var i = 0; i < count; ++i)
        {
            if (_predictedByCast[i].caster.InstanceID == id)
            {
                _predictedByCast.RemoveAt(i);
                break;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var len = AIDs.Length;
        for (var i = 0; i < len; ++i)
        {
            if (spell.Action.ID == AIDs[i])
            {
                ++NumCasts;
                _predictedByEvent.Add((WorldState.Actors.Find(spell.MainTargetID)?.Position ?? spell.TargetXZ, WorldState.FutureTime(CastEventToSpawn)));
                return;
            }
        }
    }
}

// these are normal voidzones that could be 'inverted' (e.g. when you need to enter a voidzone at specific time to avoid some mechanic)
// TODO: i'm not sure whether these should be considered actual voidzones (if so, should i merge them with base component? what about cast prediction?) or some completely other type of mechanic (maybe drawing differently)
// TODO: might want to have per-player invertability
public class PersistentInvertibleVoidzone(BossModule module, float radius, Func<BossModule, IEnumerable<Actor>> sources, uint aid = default,
    int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : CastCounter(module, aid)
{
    public readonly AOEShapeCircle Shape = new(radius);
    public readonly Func<BossModule, IEnumerable<Actor>> Sources = sources;
    public DateTime InvertResolveAt;
    public int? ArenaProjectionLayer = arenaProjectionLayer;
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;

    public bool HasSources()
    {
        foreach (var _ in Sources(Module))
        {
            return true;
        }

        return false;
    }

    public bool Inverted => InvertResolveAt != default;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!ArenaProjectionLayerParticipantApplies(actor, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
        {
            return;
        }

        var inVoidzone = false;
        foreach (var s in Sources(Module))
        {
            if (ArenaProjectionLayerParticipantApplies(s, ArenaProjectionLayer, RestrictToArenaProjectionLayer) && Shape.Check(actor.Position, s))
            {
                inVoidzone = true;
                break;
            }
        }

        if (Inverted)
        {
            hints.Add(inVoidzone ? "Stay in voidzone" : "Go to voidzone!", !inVoidzone);
        }
        else if (inVoidzone)
        {
            hints.Add("GTFO from voidzone!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!ArenaProjectionLayerApplies(actor, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
        {
            return;
        }

        var shapes = new List<ShapeDistance>();

        foreach (var source in Sources(Module))
        {
            if (ArenaProjectionLayerParticipantApplies(source, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
            {
                var shape = Shape.Distance(source.Position.Quantized(), source.Rotation);
                shapes.Add(shape);
            }
        }
        if (shapes.Count == 0)
        {
            return;
        }

        hints.AddForbiddenZone(Inverted ? new SDInvertedUnion([.. shapes]) : new SDUnion([.. shapes]), InvertResolveAt, arenaProjectionLayer: ArenaProjectionLayerForAI(ArenaProjectionLayer, RestrictToArenaProjectionLayer));
    }

    // TODO: reconsider - draw foreground circles instead?
    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var color = Inverted ? Colors.SafeFromAOE : default;
        using (Arena.WorldProjectionLayer(ArenaProjectionLayer, RestrictToArenaProjectionLayer))
        {
            foreach (var s in Sources(Module))
            {
                if (ArenaProjectionLayerParticipantApplies(s, ArenaProjectionLayer, RestrictToArenaProjectionLayer))
                {
                    Shape.Draw(Arena, s.Position, s.Rotation, color);
                }
            }
        }
    }
}

// invertible voidzone that is inverted when specific spell is being cast; resolved when cast ends
public class PersistentInvertibleVoidzoneByCast(BossModule module, float radius, Func<BossModule, IEnumerable<Actor>> sources, uint aid,
    int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : PersistentInvertibleVoidzone(module, radius, sources, aid, arenaProjectionLayer, restrictToArenaProjectionLayer)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            InvertResolveAt = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            InvertResolveAt = default;
        }
    }
}

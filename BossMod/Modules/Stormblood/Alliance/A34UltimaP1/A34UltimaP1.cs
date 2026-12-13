namespace BossMod.Stormblood.Alliance.A34UltimaP1;

class HolyIVBait(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HolyIVBait, 6f);
class HolyIVSpread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HolyIVSpread, 6f);
class AuralightAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuralightAOE, 20f);
class AuralightRect(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuralightRect, new AOEShapeRect(70f, 5f));

class GrandCross(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCross _shape = new(60f, 7.5f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Plummet)
        {
            _aoes.Add(new(_shape, caster.Position.Quantized(), spell.Rotation, _aoes.Count != 0 ? _aoes[0].Activation : WorldState.FutureTime(17.3d), actorID: caster.InstanceID));
        }
        else if (spell.Action.ID == (uint)AID.GrandCrossAOE)
        {
            var aoe = new AOEInstance(_shape, caster.Position.Quantized(), spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID);
            for (var i = 0; i < _aoes.Count; ++i)
            {
                if (_aoes[i].ActorID == caster.InstanceID)
                {
                    _aoes[i] = aoe;
                    return;
                }
            }
            _aoes.Add(aoe);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GrandCrossAOE)
        {
            RemoveByActor(caster.InstanceID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.GrandCrossAOE)
        {
            RemoveByActor(caster.InstanceID);
        }
    }

    private void RemoveByActor(ulong actorID)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == actorID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

class Plummet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Plummet, new AOEShapeRect(15f, 7.5f));
class TimeEruption(BossModule module) : Components.SimpleAOEGroupsByTimewindow(module, [(uint)AID.TimeEruptionAOEFirst, (uint)AID.TimeEruptionAOESecond], new AOEShapeRect(20f, 10f), expectedNumCasters: 9);

class Eruption2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Eruption2, 8f);
class Materialize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Materialize, 6f);

class PrevailingCurrent(BossModule module) : Components.Voidzone(module, 6f, GetEwers, 6f)
{
    private static List<Actor> GetEwers(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Aspersory);
        var count = enemies.Count;
        var active = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDead)
            {
                active.Add(e);
            }
        }
        return active;
    }
}

class DarkCannonade(BossModule module) : Components.StackTogether(module, (uint)IconID.DoritoStack, 5.1f, 3f);

class ControlTower1(BossModule module) : Components.RaidwideCast(module, (uint)AID.ControlTower1);
class ControlTower2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ControlTower2, 6f);

class Towerfall(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(40f, 5f);
    private readonly List<AOEInstance> _aoes = [];
    private readonly HashSet<ulong> _seen = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var objs = Module.Enemies((uint)OID.TowerfallObj);
        var count = objs.Count;
        for (var i = 0; i < count; ++i)
        {
            var obj = objs[i];
            if (obj.EventState != 7 && _seen.Add(obj.InstanceID))
            {
                _aoes.Add(new(_shape, obj.Position.Quantized(), obj.Rotation, WorldState.FutureTime(9.5d), actorID: obj.InstanceID));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Towerfall)
        {
            _aoes.Clear();
        }
    }
}

class Hammerfall(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(30f);
    private readonly List<AOEInstance> _aoes = [];
    private readonly HashSet<ulong> _seen = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var objs = Module.Enemies((uint)OID.HammerfallObj);
        var count = objs.Count;
        for (var i = 0; i < count; ++i)
        {
            var obj = objs[i];
            if (obj.EventState != 7 && _seen.Add(obj.InstanceID))
            {
                _aoes.Add(new(_shape, obj.Position.Quantized(), default, WorldState.FutureTime(16.1d), actorID: obj.InstanceID));
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Hammerfall)
        {
            _aoes.Clear();
            _aoes.Add(new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Hammerfall)
        {
            _aoes.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Hammerfall)
        {
            _aoes.Clear();
        }
    }
}

abstract class ExtremeEdge(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(60f, 18f));
class ExtremeEdge1(BossModule module) : ExtremeEdge(module, (uint)AID.ExtremeEdge1);
class ExtremeEdge2(BossModule module) : ExtremeEdge(module, (uint)AID.ExtremeEdge2);

class UltimateIllusion(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _safeZone = new(6f, true);
    private static readonly WPos _safeCenter = new(600f, -620f);
    private static readonly ArenaBoundsCircle _barrierArena = new(7f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _restoreAt;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_restoreAt != default && WorldState.CurrentTime >= _restoreAt)
        {
            _restoreAt = default;
            Arena.Center = A34UltimaP1.ArenaCenter;
            Arena.Bounds = A34UltimaP1.DefaultBounds;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_aoes[i].Check(actor.Position))
            {
                hints.Add("Move into safe zone!");
                return;
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.UltimateIllusion1)
        {
            _aoes.Add(new(_safeZone, _safeCenter, default, Module.CastFinishAt(spell), Colors.SafeFromAOE));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.UltimateIllusion1)
        {
            TransitionArena();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.UltimateIllusion1)
        {
            TransitionArena();
        }
        else if (spell.Action.ID == (uint)AID.UltimateIllusion3)
        {
            _restoreAt = WorldState.FutureTime(5d);
        }
    }

    private void TransitionArena()
    {
        _aoes.Clear();
        Arena.Center = _safeCenter;
        Arena.Bounds = _barrierArena;
    }
}

class ArenaObstacles(BossModule module) : BossComponent(module)
{
    private static readonly Shape[] _baseArena = [new Square(A34UltimaP1.ArenaCenter, 30.5f)];
    private readonly List<Shape> _walls = [];
    private readonly List<WPos> _towers = [];
    private DateTime _wallsExpire;
    private bool _ultimateIllusion;

    public override void Update()
    {
        if (_wallsExpire != default && WorldState.CurrentTime >= _wallsExpire)
        {
            _wallsExpire = default;
            if (_walls.Count > 0)
            {
                _walls.Clear();
                RebuildBounds();
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AuralightRect)
        {
            _walls.Add(new RectangleSE(caster.Position, caster.Position + 70f * spell.Rotation.ToDirection(), 4f));
            _wallsExpire = WorldState.FutureTime(6.5d);
            RebuildBounds();
        }
        else if (spell.Action.ID == (uint)AID.ControlTower2)
        {
            AddTower(caster.Position);
        }
        else if (spell.Action.ID == (uint)AID.UltimateIllusion1)
        {
            _ultimateIllusion = true;
            _walls.Clear();
            _towers.Clear();
            _wallsExpire = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Towerfall)
        {
            RemoveTower(caster.Position);
        }
        else if (spell.Action.ID == (uint)AID.UltimateIllusion1)
        {
            _ultimateIllusion = true;
            _walls.Clear();
            _towers.Clear();
            _wallsExpire = default;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.ArenaCollision && actor.Position.AlmostEqual(A34UltimaP1.ArenaCenter, 1f) && (state >> 16) == 0x0004u && _walls.Count > 0)
        {
            _walls.Clear();
            _wallsExpire = default;
            RebuildBounds();
        }
        else if (actor.OID == (uint)OID.ControlTowerObj && state == 0x00040008u)
        {
            AddTower(actor.Position);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.ControlTowerObj)
        {
            RemoveTower(actor.Position);
        }
    }

    private void AddTower(WPos pos)
    {
        var count = _towers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_towers[i].AlmostEqual(pos, 1f))
            {
                return;
            }
        }
        _towers.Add(pos);
        RebuildBounds();
    }

    private void RemoveTower(WPos pos)
    {
        var removed = false;
        for (var i = _towers.Count - 1; i >= 0; --i)
        {
            if (_towers[i].AlmostEqual(pos, 2f))
            {
                _towers.RemoveAt(i);
                removed = true;
            }
        }
        if (removed)
        {
            RebuildBounds();
        }
    }

    private void RebuildBounds()
    {
        if (_ultimateIllusion)
        {
            return;
        }

        if (_walls.Count == 0 && _towers.Count == 0)
        {
            Arena.Bounds = A34UltimaP1.DefaultBounds;
            Arena.Center = A34UltimaP1.ArenaCenter;
            return;
        }

        var wallCount = _walls.Count;
        var towerCount = _towers.Count;
        var differences = new Shape[wallCount + towerCount];
        for (var i = 0; i < wallCount; ++i)
        {
            differences[i] = _walls[i];
        }

        for (var i = 0; i < towerCount; ++i)
        {
            differences[wallCount + i] = new Polygon(_towers[i], 5f, 24);
        }

        var bounds = new ArenaBoundsCustom(_baseArena, differences, AdjustForHitboxInwards: true);
        Arena.Bounds = bounds;
        Arena.Center = bounds.Center;
    }
}

class Adds(BossModule module) : Components.Adds(module, (uint)OID.Ruination, 1);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 636, NameID = 7909, SortOrder = 4)]
public class A34UltimaP1(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaCenter, DefaultBounds)
{
    public static readonly WPos ArenaCenter = new(600f, -600f);
    public static readonly ArenaBoundsSquare DefaultBounds = new(30f);
}

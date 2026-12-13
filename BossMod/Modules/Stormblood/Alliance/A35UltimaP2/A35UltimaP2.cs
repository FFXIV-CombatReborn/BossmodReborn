namespace BossMod.Stormblood.Alliance.A35UltimaP2;

class Redemption(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Redemption);
class Auralight1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Auralight1, new AOEShapeRect(50f, 5f));
class Auralight2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Auralight2, new AOEShapeRect(25f, 5f));
class Bombardment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Bombardment, 6f);
class Embrace2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Embrace2, 3f);
class FlareIV(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FlareIV, 15f);
class Holy(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Holy, 2f);
class HolyIVBait(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HolyIVBait, 6f);
class HolyIVSpread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HolyIVSpread, 6f);
class Plummet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Plummet, new AOEShapeRect(15f, 7.5f));

class Shockwave(BossModule module) : Components.GenericKnockback(module, (uint)AID.Shockwave, stopAtWall: true)
{
    private readonly List<Knockback> _knockbacks = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => CollectionsMarshal.AsSpan(_knockbacks);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Cataclysm)
        {
            _knockbacks.Add(new(Module.Center, 60f, WorldState.FutureTime(2d), direction: 0f.Degrees(), kind: Kind.DirForward));
        }
        else if (spell.Action.ID == (uint)AID.Shockwave)
        {
            _knockbacks.Clear();
        }
    }
}

sealed class CataclysmMaze(BossModule module) : BossComponent(module)
{
    private static readonly Shape[] baseArena = [new Square(A35UltimaP2.ArenaCenter, 30.5f)];
    private readonly List<Shape> _walls = [with(4)];
    private bool _dirty;

    public override void Update()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        var bounds = new ArenaBoundsCustom(baseArena, [.. _walls], AdjustForHitboxInwards: true);
        Arena.Bounds = bounds;
        Arena.Center = bounds.Center;
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        var length = spell.Action.ID switch
        {
            (uint)AID.Auralight1 => 50f,
            (uint)AID.Auralight2 => 25f,
            _ => default
        };
        if (length != default)
        {
            var pos = spell.LocXZ;
            _walls.Add(new RectangleSE(pos, pos + length * spell.Rotation.ToDirection(), 4f));
            _dirty = true;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (_walls.Count != 0 && actor.OID == (uint)OID.ArenaCollision && (state >> 16) == 0x0004u && actor.Position.AlmostEqual(A35UltimaP2.ArenaCenter, 1f))
        {
            _walls.Clear();
            _dirty = false;
            Arena.Bounds = A35UltimaP2.DefaultBounds;
            Arena.Center = A35UltimaP2.ArenaCenter;
        }
    }
}

sealed class DamageFloor(BossModule module) : Components.GenericAOEs(module, default, "GTFO from damage floor!")
{
    private static readonly AOEShapeRect[] stages = [new(15f, 30f), new(30f, 30f), new(45f, 30f)];
    private static readonly WPos origin = new(600f, -570f);
    private static readonly Angle rotation = 180f.Degrees();
    private readonly List<AOEInstance> _aoes = [with(2)];
    private int _stage = -1;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.DamageFloor)
        {
            _stage = 0;
            SetAOEs(WorldState.FutureTime(2.5d));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.DamageFloor)
        {
            return;
        }

        switch (state)
        {
            case 0x00100020u:
                _stage = 1;
                SetAOEs(WorldState.FutureTime(13.2d));
                break;
            case 0x04000800u:
            case 0x10002000u:
                SetAOEs(WorldState.FutureTime(3.1d));
                break;
            case 0x00400080u:
                _stage = 2;
                SetAOEs(WorldState.FutureTime(13.1d));
                break;
            case 0x00010002u:
                _stage = 3;
                SetAOEs(default);
                break;
            case 0x00040008u:
                _stage = -1;
                _aoes.Clear();
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.DamageFloor)
        {
            _stage = -1;
            _aoes.Clear();
        }
    }

    private void SetAOEs(DateTime next)
    {
        _aoes.Clear();
        if (_stage < 3)
        {
            _aoes.Add(new(stages[_stage], origin, rotation, next));
        }

        if (_stage > 0)
        {
            _aoes.Add(new(stages[_stage - 1], origin, rotation));
        }
    }
}

sealed class BossHitbox(BossModule module) : BossComponent(module)
{
    private bool _active;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Cataclysm)
        {
            _active = true;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.DamageFloor && state == 0x00040008u)
        {
            _active = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_active && actor.FindStatus((uint)SID.OutOfTheAction) != null)
        {
            hints.Add("Stand inside boss hitbox to use actions!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_active)
        {
            var boss = Module.PrimaryActor;
            hints.GoalZones.Add(AIHints.GoalSingleTarget(boss.Position, boss.HitboxRadius - 0.5f, 5f));
        }
    }
}

sealed class BombardmentDominions(BossModule module) : Components.Voidzone(module, 6f, GetDominions, 6f)
{
    private static List<Actor> GetDominions(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Dominion1);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (e.ModelState.ModelState == 20)
            {
                active.Add(e);
            }
        }
        return active;
    }
}

class GrandCross(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCross _shape = new(60f, 7.5f);
    private readonly List<(ulong ActorID, WPos Pos, Angle Rot, DateTime Activation)> _shards = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _shards.Count;
        if (count == 0)
        {
            return [];
        }

        var res = new AOEInstance[count];
        for (var i = 0; i < count; ++i)
        {
            var s = _shards[i];
            res[i] = new(_shape, s.Pos.Quantized(), s.Rot, s.Activation);
        }
        return res;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Plummet:
                _shards.Add((caster.InstanceID, caster.Position, spell.Rotation, _shards.Count != 0 ? _shards[0].Activation : WorldState.FutureTime(17.3d)));
                break;
            case (uint)AID.EastwardMarchVisual1:
                ShiftShards(15f);
                break;
            case (uint)AID.WestwardMarchVisual1:
                ShiftShards(-15f);
                break;
            case (uint)AID.GrandCrossAOE:
                for (var i = 0; i < _shards.Count; ++i)
                {
                    if (_shards[i].ActorID == caster.InstanceID)
                    {
                        _shards[i] = (caster.InstanceID, caster.Position, spell.Rotation, Module.CastFinishAt(spell));
                        return;
                    }
                }
                _shards.Add((caster.InstanceID, caster.Position, spell.Rotation, Module.CastFinishAt(spell)));
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GrandCrossAOE)
        {
            RemoveShard(caster.InstanceID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.GrandCrossAOE)
        {
            RemoveShard(caster.InstanceID);
        }
    }

    private void ShiftShards(float dx)
    {
        var delta = new WDir(dx, 0f);
        for (var i = 0; i < _shards.Count; ++i)
        {
            var s = _shards[i];
            _shards[i] = (s.ActorID, s.Pos + delta, s.Rot, s.Activation);
        }
    }

    private void RemoveShard(ulong actorID)
    {
        for (var i = _shards.Count - 1; i >= 0; --i)
        {
            if (_shards[i].ActorID == actorID)
            {
                _shards.RemoveAt(i);
            }
        }
    }
}

class RayOfLight(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(70f, 5f);
    private readonly List<(ulong ActorID, WPos Pos, Angle Rot, DateTime Activation)> _casters = [];
    private readonly HashSet<ulong> _seen = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _casters.Count;
        if (count == 0)
        {
            return [];
        }

        var res = new AOEInstance[count];
        for (var i = 0; i < count; ++i)
        {
            var c = _casters[i];
            res[i] = new(_shape, c.Pos.Quantized(), c.Rot, c.Activation);
        }
        return res;
    }

    public override void Update()
    {
        var enemies = Module.Enemies((uint)OID.Dominion1);
        var count = enemies.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = enemies[i];
            if (!a.IsDead && MathF.Abs(a.Position.Z - Module.Center.Z) > 25f && _seen.Add(a.InstanceID))
            {
                _casters.Add((a.InstanceID, a.Position, a.Rotation, WorldState.FutureTime(11d)));
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EastwardMarchVisual1)
        {
            ShiftCasters(10f);
        }
        else if (spell.Action.ID == (uint)AID.WestwardMarchVisual1)
        {
            ShiftCasters(-10f);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.RayOfLight1 or (uint)AID.RayOfLight2)
        {
            for (var i = _casters.Count - 1; i >= 0; --i)
            {
                var c = _casters[i];
                if (c.ActorID == caster.InstanceID || caster.Position.InCircle(c.Pos, 2f))
                {
                    _casters.RemoveAt(i);
                }
            }
        }
    }

    private void ShiftCasters(float dx)
    {
        var delta = new WDir(dx, 0f);
        for (var i = 0; i < _casters.Count; ++i)
        {
            var c = _casters[i];
            _casters[i] = (c.ActorID, c.Pos + delta, c.Rot, c.Activation);
        }
    }
}

class DemiVirgoTowers(BossModule module) : Components.GenericTowers(module)
{
    private readonly HashSet<ulong> _seen = [];

    public override void Update()
    {
        var enemies = Module.Enemies((uint)OID.Dominion2);
        var count = enemies.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = enemies[i];
            if (!a.IsDead && _seen.Add(a.InstanceID))
            {
                Towers.Add(new(a.Position, 1f, 1, 1, activation: WorldState.FutureTime(10.9d), actorID: a.InstanceID));
            }
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.VirgoTower && state == 0x00040010u)
        {
            var pos = actor.Position + 14f * actor.Rotation.ToDirection();
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.InCircle(pos, 2f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Dominion2)
        {
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].ActorID == actor.InstanceID)
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Penultima or (uint)AID.UltimateFlare)
        {
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                var t = Towers[i];
                if (t.ActorID == caster.InstanceID || t.Position.InCircle(caster.Position, 2f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }
}

class DemiVirgoTether(BossModule module) : Components.InterceptTether(module, (uint)AID.LifeDrain, (uint)TetherID.Tether84);

class EmbraceTraps(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(7f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Embrace2)
        {
            _aoes.Add(new(_shape, spell.LocXZ, default, WorldState.FutureTime(16.3d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Embrace3)
        {
            var pos = caster.Position;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (pos.InCircle(_aoes[i].Origin, 1f))
                {
                    _aoes.RemoveAt(i);
                    break;
                }
            }
        }
    }
}

class Cataclysm(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if ((SID)status.ID == SID.AccelerationBomb && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Stay, status.ExpireAt);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if ((SID)status.ID == SID.AccelerationBomb && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 636, NameID = 7909, SortOrder = 5)]
public class A35UltimaP2(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaCenter, DefaultBounds)
{
    public static readonly WPos ArenaCenter = new(600f, -600f);
    public static readonly ArenaBoundsSquare DefaultBounds = new(30f);
}

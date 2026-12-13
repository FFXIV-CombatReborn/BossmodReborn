namespace BossMod.Stormblood.Alliance.A12Hashmal;

class QuakeIV(BossModule module) : Components.RaidwideCast(module, (uint)AID.QuakeIV);
class Landwaster2(BossModule module) : Components.RaidwideCast(module, (uint)AID.Landwaster2);
class Demolish(BossModule module) : Components.RaidwideCast(module, (uint)AID.Demolish);
class ControlTower1(BossModule module) : Components.RaidwideCast(module, (uint)AID.ControlTower1);
class CommandTower3(BossModule module) : Components.RaidwideCast(module, (uint)AID.CommandTower3);
class SubmissionTower(BossModule module) : Components.RaidwideCast(module, (uint)AID.SubmissionTower);
class ToDust(BossModule module) : Components.RaidwideCast(module, (uint)AID.ToDust);

class Sanction(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Sanction1, 3.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.ControlTower1)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

class RockCutter(BossModule module) : Components.BaitAwayCast(module, (uint)AID.RockCutter, new AOEShapeCone(10f, 45f.Degrees()), tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
class JaggedEdge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.JaggedEdge, 8f);
class ControlTower2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ControlTower2, 6f);
class CommandTower4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CommandTower4, 10f);
class ExtremeEdge(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ExtremeEdge1, (uint)AID.ExtremeEdge2], new AOEShapeRect(66f, 18f));
class EarthShaker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthShaker, new AOEShapeCone(60.5f, 30f.Degrees()));
class FallingRock(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FallingRock, 8f);
class FallingBoulder(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FallingBoulder, 6f, 8);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.SandSphere, (uint)OID.PennantstoneGolem, (uint)OID.CommandTower2]);

class Towerfall(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(40.5f, 5f);
    private readonly List<(ulong id, AOEInstance aoe)> _aoes = [];
    private readonly List<AOEInstance> _active = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _active.Clear();
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            _active.Add(_aoes[i].aoe);
        }

        return CollectionsMarshal.AsSpan(_active);
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (now > _aoes[i].aoe.Activation.AddSeconds(2d))
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.ControlTowerObject)
        {
            return;
        }

        if (state == 0x00100020u)
        {
            _aoes.Add((actor.InstanceID, new(_shape, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(6.7d))));
        }
        else if (state == 0x00400080u)
        {
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].id == actor.InstanceID)
                {
                    _aoes[i] = (actor.InstanceID, new(_shape, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(2.7d), Colors.Danger));
                    return;
                }
            }
            _aoes.Add((actor.InstanceID, new(_shape, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(2.7d), Colors.Danger)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.Towerfall1)
        {
            return;
        }

        ++NumCasts;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].aoe.Origin.AlmostEqual(caster.Position, 2f))
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

class Towerfall2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Towerfall2, new AOEShapeRect(40.5f, 8f));

class Hammerfall(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(20f);
    private readonly List<(ulong id, AOEInstance aoe)> _aoes = [];
    private readonly List<AOEInstance> _active = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _active.Clear();
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            _active.Add(_aoes[i].aoe);
        }

        return CollectionsMarshal.AsSpan(_active);
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (now > _aoes[i].aoe.Activation.AddSeconds(2d))
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.EarthHammerObject)
        {
            return;
        }

        if (state == 0x00100020u)
        {
            _aoes.Add((actor.InstanceID, new(_shape, actor.Position.Quantized(), default, WorldState.FutureTime(7.2d))));
        }
        else if (state == 0x00400080u)
        {
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].id == actor.InstanceID)
                {
                    _aoes[i] = (actor.InstanceID, new(_shape, _aoes[i].aoe.Origin, default, WorldState.FutureTime(4.2d)));
                    return;
                }
            }
            _aoes.Add((actor.InstanceID, new(_shape, actor.Position.Quantized(), default, WorldState.FutureTime(4.2d))));
        }
        else if (state == 0x01000200u)
        {
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].id == actor.InstanceID)
                {
                    _aoes[i] = (actor.InstanceID, new(_shape, _aoes[i].aoe.Origin, default, WorldState.FutureTime(1.3d), Colors.Danger));
                    return;
                }
            }
            _aoes.Add((actor.InstanceID, new(_shape, actor.Position.Quantized(), default, WorldState.FutureTime(1.3d), Colors.Danger)));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Hammerfall)
        {
            return;
        }

        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_aoes[i].aoe.Origin.AlmostEqual(spell.LocXZ, 2f))
            {
                _aoes[i] = (caster.InstanceID, new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell), Colors.Danger));
                return;
            }
        }
        _aoes.Add((caster.InstanceID, new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell), Colors.Danger)));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Hammerfall)
        {
            return;
        }

        ++NumCasts;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            var (id, aoe) = _aoes[i];
            if (id == caster.InstanceID || aoe.Origin.AlmostEqual(spell.LocXZ, 2f))
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.Hammerfall)
        {
            return;
        }

        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].aoe.Origin.AlmostEqual(caster.Position, 2f))
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

class TowerObstacles(BossModule module) : BossComponent(module)
{
    private bool _commandTower;
    private readonly List<(ulong id, WPos pos)> _controlTowers = [];
    private static readonly Shape[] _baseArena = [new Polygon(A12Hashmal.ArenaCenter, 30f, 64)];

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.TowerCollision)
        {
            return;
        }

        var distSq = (actor.Position - A12Hashmal.ArenaCenter).LengthSq();
        if (distSq < 1f)
        {
            if (state == 0x00040008u && !_commandTower)
            {
                _commandTower = true;
                RebuildBounds();
            }
            else if (state is 0x04000800u or 0x00010002u && _commandTower)
            {
                _commandTower = false;
                RebuildBounds();
            }
        }
        else if (distSq is > 25f and < 225f)
        {
            if (state == 0x00040008u)
            {
                var count = _controlTowers.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_controlTowers[i].id == actor.InstanceID)
                    {
                        return;
                    }
                }
                _controlTowers.Add((actor.InstanceID, actor.Position));
                RebuildBounds();
            }
            else if (state == 0x00010002u)
            {
                for (var i = _controlTowers.Count - 1; i >= 0; --i)
                {
                    if (_controlTowers[i].id == actor.InstanceID)
                    {
                        _controlTowers.RemoveAt(i);
                        RebuildBounds();
                        return;
                    }
                }
            }
        }
    }

    private void RebuildBounds()
    {
        if (!_commandTower && _controlTowers.Count == 0)
        {
            Arena.Bounds = A12Hashmal.DefaultBounds;
            Arena.Center = A12Hashmal.ArenaCenter;
            return;
        }

        var count = _controlTowers.Count;
        var differences = new Shape[(_commandTower ? 1 : 0) + count];
        var idx = 0;
        if (_commandTower)
        {
            differences[idx++] = new Polygon(A12Hashmal.ArenaCenter, 6f, 32);
        }

        for (var i = 0; i < count; ++i)
        {
            differences[idx++] = new Polygon(_controlTowers[i].pos, 5f, 24);
        }

        Arena.Bounds = new ArenaBoundsCustom(_baseArena, differences, AdjustForHitboxInwards: true);
        Arena.Center = A12Hashmal.ArenaCenter;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 281, NameID = 6922, SortOrder = 2)]
public class A12Hashmal(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaCenter, DefaultBounds)
{
    public static readonly WPos ArenaCenter = new(-320f, -46f);
    public static readonly ArenaBoundsCircle DefaultBounds = new(29.5f);
    private static readonly uint[] trash = [(uint)OID.SandSphere, (uint)OID.PennantstoneGolem, (uint)OID.CommandTower2];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, trash);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 0,
                _ => 1
            };
        }
    }
}

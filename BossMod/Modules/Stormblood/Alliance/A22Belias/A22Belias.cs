namespace BossMod.Stormblood.Alliance.A22Belias;

class Fire(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Fire);
class FireIV(BossModule module) : Components.RaidwideCast(module, (uint)AID.FireIV);
class CrimsonCyclone(BossModule module) : Components.ChargeAOEs(module, (uint)AID.CrimsonCyclone1, 10f, extraLengthFront: 10f);
class Eruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Eruption, 8f);
class TimeEruption(BossModule module) : Components.SimpleAOEGroupsByTimewindow(module, [(uint)AID.TimeEruptionAOEFirst, (uint)AID.TimeEruptionAOESecond], new AOEShapeRect(20f, 10f), expectedNumCasters: 9);
class Adds(BossModule module) : Components.Adds(module, (uint)OID.Gigas, 1);

class CrimsonCycloneBounce(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(75.1f, 10f);
    private readonly List<(ulong id, AOEInstance aoe)> _aoes = [];
    private readonly HashSet<ulong> _seen = [];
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
        var arrows = Module.Enemies((uint)OID.Actor1ea9a4);
        var count = arrows.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = arrows[i];
            if (a.EventState != 7 && _seen.Add(a.InstanceID))
            {
                _aoes.Add((a.InstanceID, new(_shape, a.Position.Quantized(), a.Rotation, WorldState.FutureTime(9.5d), risky: false)));
            }
        }

        var now = WorldState.CurrentTime;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            var (id, aoe) = _aoes[i];
            var actor = WorldState.Actors.Find(id);
            if (actor == null || actor.IsDestroyed || actor.EventState == 7 && now > aoe.Activation.AddSeconds(2d))
            {
                _aoes.RemoveAt(i);
                _seen.Remove(id);
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.CrimsonCyclone1)
        {
            return;
        }

        var activation = WorldState.FutureTime(3.1d);
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            var (id, aoe) = _aoes[i];
            _aoes[i] = (id, new(_shape, aoe.Origin, aoe.Rotation, activation, Colors.Danger, true));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.Actor1ea9a4 || state != 0x00040008u)
        {
            return;
        }

        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].id == actor.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
        _seen.Remove(actor.InstanceID);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.CrimsonCyclone4)
        {
            return;
        }

        ++NumCasts;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].aoe.Origin.AlmostEqual(caster.Position, 3f))
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
    }
}

class TimeBomb(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(60f, 45f.Degrees());
    private readonly List<(ulong id, WPos origin, Angle rotation, DateTime activation, bool locked)> _clocks = [];
    private readonly List<AOEInstance> _active = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _active.Clear();
        var count = _clocks.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _clocks[i];
            _active.Add(new(_shape, c.origin, c.rotation, c.activation, c.locked ? Colors.Danger : Colors.AOE));
        }
        return CollectionsMarshal.AsSpan(_active);
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _clocks.Count - 1; i >= 0; --i)
        {
            if (now > _clocks[i].activation.AddSeconds(3d))
            {
                _clocks.RemoveAt(i);
            }
        }
    }

    public override void OnActorEState(Actor actor, ushort state)
    {
        if (actor.OID != (uint)OID.Actor1ea9a5)
        {
            return;
        }

        var count = _clocks.Count;
        if (state == 0x0008)
        {
            for (var i = 0; i < count; ++i)
            {
                var c = _clocks[i];
                if (c.id == actor.InstanceID)
                {
                    _clocks[i] = (c.id, c.origin, c.rotation, c.activation, true);
                    return;
                }
            }
            return;
        }

        Angle? offset = state switch
        {
            0x0810 => 90f.Degrees(),
            0x0820 => default(Angle),
            0x0840 => -90f.Degrees(),
            0x0880 => -180f.Degrees(),
            _ => null
        };
        if (offset == null)
        {
            return;
        }

        var rot = actor.Rotation + offset.Value;
        for (var i = 0; i < count; ++i)
        {
            var c = _clocks[i];
            if (c.id == actor.InstanceID)
            {
                _clocks[i] = (c.id, c.origin, rot, c.activation, c.locked);
                return;
            }
        }
        _clocks.Add((actor.InstanceID, actor.Position.Quantized(), rot, WorldState.FutureTime(13d), false));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.TimeBomb2)
        {
            return;
        }

        var count = _clocks.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_clocks[i].origin.AlmostEqual(spell.LocXZ, 2f))
            {
                _clocks[i] = (caster.InstanceID, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), true);
                return;
            }
        }
        _clocks.Add((caster.InstanceID, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), true));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.TimeBomb2)
        {
            return;
        }

        ++NumCasts;
        for (var i = _clocks.Count - 1; i >= 0; --i)
        {
            var c = _clocks[i];
            if (c.id == caster.InstanceID || c.origin.AlmostEqual(spell.LocXZ, 2f))
            {
                _clocks.RemoveAt(i);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.TimeBomb2)
        {
            return;
        }

        for (var i = _clocks.Count - 1; i >= 0; --i)
        {
            if (_clocks[i].origin.AlmostEqual(caster.Position, 2f))
            {
                _clocks.RemoveAt(i);
            }
        }
    }
}

class EruptionBait(BossModule module) : Components.BaitAwayIcon(module, 8f, (uint)IconID.Icon102, activationDelay: 3.1d)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == IID && BaitSource(actor) is var src && src != null)
        {
            CurrentBaits.Add(new(src, WorldState.Actors.Find(targetID) ?? actor, Shape, WorldState.FutureTime(ActivationDelay), maxCasts: 3));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Eruption || CurrentBaits.Count == 0)
        {
            return;
        }

        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        var len = baits.Length;
        var bestIdx = -1;
        var bestDistSq = 64f;
        for (var i = 0; i < len; ++i)
        {
            var distSq = (baits[i].Target.Position - spell.LocXZ).LengthSq();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestIdx = i;
            }
        }
        if (bestIdx >= 0)
        {
            ref var b = ref baits[bestIdx];
            if (--b.MaxCasts <= 0)
            {
                CurrentBaits.RemoveAt(bestIdx);
            }
            else
            {
                b.Activation = WorldState.FutureTime(2.5d);
            }
        }
    }

    public override void Update()
    {
        base.Update();
        var now = WorldState.CurrentTime;
        for (var i = CurrentBaits.Count - 1; i >= 0; --i)
        {
            if (now > CurrentBaits[i].Activation.AddSeconds(7d))
            {
                CurrentBaits.RemoveAt(i);
            }
        }
    }
}

class TheHandOfTime(BossModule module) : BossComponent(module)
{
    private const float StretchDistance = 16f, TetherHalfWidth = 2f;
    private readonly List<(Actor source, Actor target, bool active, DateTime activation)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (source.OID != (uint)OID.Actor22a6 || tether.ID is not ((uint)TetherID.Tether5 or (uint)TetherID.Tether78))
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var active = tether.ID == (uint)TetherID.Tether78;
        var activation = active ? WorldState.CurrentTime : WorldState.FutureTime(5.9d);
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_tethers[i].source == source)
            {
                _tethers[i] = (source, target, active, activation);
                return;
            }
        }
        _tethers.Add((source, target, active, activation));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is not ((uint)TetherID.Tether5 or (uint)TetherID.Tether78))
        {
            return;
        }

        var active = tether.ID == (uint)TetherID.Tether78;
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var t = _tethers[i];
            if (t.source == source && t.active == active)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var t = _tethers[i];
            if (t.source.IsDeadOrDestroyed || t.target.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        var touching = false;
        for (var i = 0; i < count; ++i)
        {
            var (source, target, active, _) = _tethers[i];
            if (target == actor)
            {
                hints.Add("Stretch tether away from nail!", actor.Position.InCircle(source.Position, StretchDistance));
            }
            else if (active && actor.Position.InRect(source.Position, target.Position, TetherHalfWidth))
            {
                touching = true;
            }
        }
        if (touching)
        {
            hints.Add("Avoid nail tethers!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, target, active, activation) = _tethers[i];
            if (target == actor)
            {
                hints.AddForbiddenZone(new SDCircle(source.Position, StretchDistance), activation);
            }
            else if (active)
            {
                hints.AddForbiddenZone(new SDRect(source.Position, target.Position, TetherHalfWidth));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, target, active, _) = _tethers[i];
            Arena.AddLine(source.Position, target.Position, active ? Colors.Danger : Colors.Safe);
            Arena.AddCircleUnfilled(source.Position, 1.5f, Colors.Danger);
            if (target == pc)
            {
                Arena.AddCircleUnfilled(source.Position, StretchDistance, Colors.Danger);
            }
        }
    }
}

class Hellfire(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Hellfire, 5.1d)
{
    private bool _gigasSpawned;

    public override void Update()
    {
        if (!_gigasSpawned && Module.Enemies((uint)OID.Gigas).Count > 0)
        {
            _gigasSpawned = true;
        }
    }

    public override void OnActorTargetable(Actor actor)
    {
        if (_gigasSpawned && actor == Module.PrimaryActor && actor.IsTargetable && Activation == default)
        {
            Activation = WorldState.FutureTime(Delay);
            _gigasSpawned = false;
        }
    }
}

class GigasTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor a, Actor b)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether14 && source.OID == (uint)OID.Gigas && WorldState.Actors.Find(tether.Target) is { } target && target.OID == (uint)OID.Gigas)
        {
            var count = _tethers.Count;
            for (var i = 0; i < count; ++i)
            {
                var (a, b) = _tethers[i];
                if (a == source && b == target || a == target && b == source)
                {
                    return;
                }
            }
            _tethers.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether14)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a == source || b == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a.IsDeadOrDestroyed || b.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            Arena.AddLine(a.Position, b.Position, Colors.Danger);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a.TargetID == actor.InstanceID || b.TargetID == actor.InstanceID)
            {
                hints.Add("Separate tethered adds!");
                return;
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 550, NameID = 7223, SortOrder = 2)]
public class A22Belias(WorldState ws, Actor primary) : BossModule(ws, primary, new(-200f, -541f), new ArenaBoundsSquare(30), onlyLoadIfTargetable: true)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Gigas));
    }
}

namespace BossMod.Heavensward.Extreme.Ex2Ravana;

sealed class Avatars(BossModule module) : BossComponent(module)
{
    public int NumScorpion;
    public int NumDragonfly;
    public int NumBeetle;
    public bool Dragonfly = true;

    public override bool KeepOnPhaseChange => true;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ScorpionAvatar:
                ++NumScorpion;
                Dragonfly = false;
                break;
            case (uint)AID.DragonflyAvatar:
                ++NumDragonfly;
                Dragonfly = true;
                break;
            case (uint)AID.BeetleAvatar:
                ++NumBeetle;
                Dragonfly = false;
                break;
        }
    }
}

sealed class IronGates(BossModule module) : BossComponent(module)
{
    private const float GateDistance = 24f;
    private const float GateHitbox = 7f;
    private const float EdgeRadius = 20f;
    private const uint BarrierBreakState = 0x00400080u;
    private static readonly Angle _halfArc = 22.5f.Degrees();
    private static readonly string[] _slotNames = ["S", "SE", "E", "NE", "N", "NW", "W", "SW"];
    private readonly bool[] _seen = new bool[8];
    private readonly bool[] _broken = new bool[8];
    private readonly bool[] _open = new bool[8];
    private readonly bool[] _alive = new bool[8];
    private readonly bool[] _dead = new bool[8];
    private readonly bool[] _damaged = new bool[8];
    private bool _anySeen;

    public override bool KeepOnPhaseChange => true;

    private static Angle SlotAngle(int index) => (index * 45f).Degrees();
    private WPos SlotPosition(int index) => Arena.Center + GateDistance * SlotAngle(index).ToDirection();

    private int SlotIndex(WPos pos)
    {
        var deg = Angle.FromDirection(pos - Arena.Center).Deg;
        return ((int)MathF.Round(deg / 45f) % 8 + 8) % 8;
    }

    private static int BarrierSlot(uint oid) => oid is >= (uint)OID.BarrierS and <= (uint)OID.BarrierSE ? (8 - (int)(oid - (uint)OID.BarrierS)) % 8 : -1;

    public override void Update()
    {
        var alive = _alive;
        var dead = _dead;
        Array.Clear(alive);
        Array.Clear(dead);
        Array.Clear(_damaged);
        var gates = Module.Enemies((uint)OID.IronGate);
        var count = gates.Count;
        for (var i = 0; i < count; ++i)
        {
            var g = gates[i];
            var slot = SlotIndex(g.Position);
            if (g.IsDead)
            {
                dead[slot] = true;
            }
            else
            {
                alive[slot] = true;
                if (g.HPMP.CurHP < g.HPMP.MaxHP)
                {
                    _damaged[slot] = true;
                }
            }
        }
        for (var i = 0; i < 8; ++i)
        {
            if (alive[i])
            {
                _seen[i] = _anySeen = true;
            }
        }
        for (var i = 0; i < 8; ++i)
        {
            _open[i] = _broken[i] || dead[i] || _anySeen && !alive[i];
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == BarrierBreakState && BarrierSlot(actor.OID) is var slot && slot >= 0)
        {
            _broken[slot] = true;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.IronGate && !actor.IsDead)
        {
            _broken[SlotIndex(actor.Position)] = false;
        }
    }

    public bool AnyOpen
    {
        get
        {
            for (var i = 0; i < 8; ++i)
            {
                if (_open[i])
                {
                    return true;
                }
            }
            return false;
        }
    }

    public string OpenSlots()
    {
        List<string> names = [];
        for (var i = 0; i < 8; ++i)
        {
            if (_open[i])
            {
                names.Add(_slotNames[i]);
            }
        }
        return string.Join(", ", names);
    }

    public bool IsOpen(Angle dir)
    {
        for (var i = 0; i < 8; ++i)
        {
            if (_open[i] && dir.AlmostEqual(SlotAngle(i), _halfArc.Rad))
            {
                return true;
            }
        }
        return false;
    }

    public bool IsDestinationUnsafe(WPos pos)
    {
        var offset = pos - Arena.Center;
        return offset.LengthSq() >= 19f * 19f && IsOpen(Angle.FromDirection(offset));
    }

    public void AddKnockbackHints(AIHints hints, WPos origin, DateTime activation)
    {
        var center = Arena.Center;
        var margin = 3f.Degrees();
        for (var i = 0; i < 8; ++i)
        {
            if (!_open[i])
            {
                continue;
            }

            var a = SlotAngle(i);
            var d1 = Angle.FromDirection(center + EdgeRadius * (a - _halfArc).ToDirection() - origin);
            var d2 = Angle.FromDirection(center + EdgeRadius * (a + _halfArc).ToDirection() - origin);
            var half = (d2 - d1).Normalized() * 0.5f;
            hints.AddForbiddenZone(new SDCone(origin, 60f, d1 + half, half.Abs() + margin), activation);
        }
    }

    public void AddProtectHints(AIHints hints, float aoeRadius, DateTime activation)
    {
        for (var i = 0; i < 8; ++i)
        {
            if (_seen[i] && !_open[i])
            {
                hints.AddForbiddenZone(new SDCircle(SlotPosition(i), aoeRadius + GateHitbox), activation);
            }
        }
    }

    public bool AnyIntact
    {
        get
        {
            for (var i = 0; i < 8; ++i)
            {
                if (_seen[i] && !_open[i])
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void AddFacingProtectHints(AIHints hints, WPos origin, float reach, Angle halfAngle)
    {
        for (var i = 0; i < 8; ++i)
        {
            if (!_seen[i] || _open[i])
            {
                continue;
            }

            var pos = SlotPosition(i);
            if ((pos - origin).LengthSq() <= (reach + GateHitbox) * (reach + GateHitbox))
            {
                hints.AddForbiddenZone(new SDCone(origin, 60f, Angle.FromDirection(pos - origin), halfAngle));
            }
        }
    }

    public void AddLineProtectHints(AIHints hints, WPos origin, float halfWidth, DateTime activation)
    {
        if (!AnyOpen)
        {
            return;
        }

        var half = MathF.Asin(MathF.Min(1f, (halfWidth + GateHitbox) / GateDistance)).Radians() + 2f.Degrees();
        for (var i = 0; i < 8; ++i)
        {
            if (_seen[i] && !_open[i])
            {
                hints.AddForbiddenZone(new SDCone(origin, 60f, Angle.FromDirection(SlotPosition(i) - origin), half), activation);
            }
        }
    }

    public bool AllOpen
    {
        get
        {
            for (var i = 0; i < 8; ++i)
            {
                if (!_open[i])
                {
                    return false;
                }
            }
            return true;
        }
    }

    public bool WouldFall(WPos origin, WPos pos)
    {
        var center = Arena.Center;
        var dir = pos - origin;
        if (dir.LengthSq() < 0.01f)
        {
            return false;
        }

        dir = dir.Normalized();
        var rel = pos - center;
        var b = rel.Dot(dir);
        var c = rel.LengthSq() - EdgeRadius * EdgeRadius;
        var t = -b + MathF.Sqrt(MathF.Max(0f, b * b - c));
        return IsOpen(Angle.FromDirection(rel + t * dir));
    }

    public void AddKnockbackSafetyHints(Actor actor, AIHints hints, WPos origin, DateTime activation, bool immune)
    {
        if (immune || !AnyOpen)
        {
            return;
        }

        var allOpen = AllOpen;
        if (!allOpen)
        {
            AddKnockbackHints(hints, origin, activation);
        }

        var left = (activation - WorldState.CurrentTime).TotalSeconds;
        if (left < 4d && (allOpen || left < 1.5d && WouldFall(origin, actor.Position)))
        {
            hints.ActionsToExecute.Push(ActionDefinitions.Armslength, actor, ActionQueue.Priority.High);
            hints.ActionsToExecute.Push(ActionDefinitions.Surecast, actor, ActionQueue.Priority.High);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < 8; ++i)
        {
            if (!_open[i] && !_damaged[i])
            {
                continue;
            }

            var a = SlotAngle(i);
            Arena.PathArcTo(Arena.Center, EdgeRadius - 0.75f, (a - _halfArc).Rad, (a + _halfArc).Rad);
            Arena.PathStroke(false, _open[i] ? Colors.Danger : Colors.Vulnerable, _open[i] ? 4f : 2f);
        }
    }
}

sealed class BlindingBlade(BossModule module) : Components.Cleave(module, (uint)AID.BlindingBlade, new AOEShapeCone(10.5f, 45f.Degrees()))
{
    private bool Active => Module.FindComponent<Avatars>()?.Dragonfly ?? true;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Active)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Active)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}
sealed class AtmaLinga(BossModule module) : Components.CastCounter(module, (uint)AID.AtmaLinga);
sealed class BloodyFuller(BossModule module) : Components.RaidwideCast(module, (uint)AID.BloodyFuller);
sealed class Chandrahas(BossModule module) : Components.CastCounter(module, (uint)AID.Chandrahas);

sealed class TheSeeing(BossModule module) : Components.DirectionalParry(module, [(uint)OID.Boss])
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var sides = spell.Action.ID switch
        {
            (uint)AID.TheSeeingLeft => Side.Front | Side.Back | Side.Left,
            (uint)AID.TheSeeingRight => Side.Front | Side.Back | Side.Right,
            (uint)AID.TheSeeingWings => Side.Back | Side.Left | Side.Right,
            _ => Side.None
        };
        if (sides != Side.None)
        {
            PredictParrySide(caster.InstanceID, sides);
        }
    }
}

sealed class Tapasya(BossModule module) : Components.GenericAOEs(module, (uint)AID.TapasyaFollowUp)
{
    private static readonly AOEShapeCone _shape = new(12.5f, 60f.Degrees());
    private AOEInstance[] _aoe = [];
    public int NumTapasya;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var boss = Module.PrimaryActor;
        if (_aoe.Length == 0 && boss.TargetID == actor.InstanceID && (Module.FindComponent<Avatars>()?.Dragonfly ?? false) && Module.FindComponent<IronGates>() is IronGates gates && gates.AnyIntact)
        {
            gates.AddFacingProtectHints(hints, boss.Position, 12.5f, 65f.Degrees());
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 8f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (Module.PrimaryActor.TargetID == actor.InstanceID && (Module.FindComponent<Avatars>()?.Dragonfly ?? false) && Module.FindComponent<IronGates>() is IronGates gates && gates.AnyIntact
            && (Module.PrimaryActor.Position - Arena.Center).LengthSq() > 49f)
        {
            hints.Add("Pull the boss back to the center - Tapasya breaks barriers!");
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Tapasya)
        {
            ++NumTapasya;
            _aoe = [new(_shape, caster.Position.Quantized(), caster.Rotation, WorldState.FutureTime(2.7d))];
        }
        else if (spell.Action.ID == WatchedAction && ++NumCasts % 2 == 0)
        {
            _aoe = [];
        }
    }
}

sealed class WarlordFlame(BossModule module) : Components.GenericKnockback(module, (uint)AID.WarlordFlame, stopAtWall: true)
{
    private readonly Knockback[] _kb = new Knockback[1];
    private DateTime _activation;
    private DateTime _earthLost;
    private bool _shellUp;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        _kb[0] = new(Module.PrimaryActor.Position, 40f, _activation);
        return _kb;
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => Module.FindComponent<IronGates>()?.IsDestinationUnsafe(pos) ?? false;

    public override void Update()
    {
        if (_earthLost != default && WorldState.CurrentTime > _earthLost.AddSeconds(0.5d))
        {
            if (Module.PrimaryActor.FindStatus((uint)SID.BlessingOfFire) == null)
            {
                _activation = default;
            }

            _earthLost = default;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (actor != Module.PrimaryActor)
        {
            return;
        }

        if (status.ID == (uint)SID.BlessingOfEarth)
        {
            _shellUp = true;
            _activation = WorldState.FutureTime(20.6d);
        }
        else if (status.ID == (uint)SID.BlessingOfFire)
        {
            _activation = WorldState.FutureTime(1.6d);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (actor == Module.PrimaryActor && status.ID == (uint)SID.BlessingOfEarth)
        {
            _shellUp = false;
            _earthLost = WorldState.CurrentTime;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _activation = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            Module.FindComponent<IronGates>()?.AddKnockbackSafetyHints(actor, hints, Module.PrimaryActor.Position, _activation, IsImmune(slot, _activation));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_shellUp)
        {
            hints.Add("Break the shell before Warlord Flame!");
        }

        if (_activation != default && Module.FindComponent<IronGates>() is IronGates gates && gates.AnyOpen)
        {
            hints.Add(gates.AllOpen ? "No barriers left - use knockback immunity!" : $"Barrier gaps: {gates.OpenSlots()} - get knocked into an intact barrier!");
        }
    }
}

sealed class PreludeToLiberation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PreludeToLiberation, 15f);
sealed class PreludeToLiberationLine(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PreludeToLiberationLine, new AOEShapeRect(40f, 4f));
sealed class Liberation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Liberation, new AOEShapeCone(43.5f, 135f.Degrees()));
sealed class LiberationDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LiberationDonut, new AOEShapeDonut(6f, 20f));
sealed class LiberationCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LiberationCircle, 15f);

abstract class AOEBarrierKnockback(BossModule module, uint aid, float distance, AOEShape shape) : Components.SimpleKnockbacks(module, aid, distance, shape: shape, stopAtWall: true)
{
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => Module.FindComponent<IronGates>()?.IsDestinationUnsafe(pos) ?? false;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }

        ref readonly var kb = ref CollectionsMarshal.AsSpan(Casters)[0];
        if ((kb.Activation - WorldState.CurrentTime).TotalSeconds >= 1.5d)
        {
            return;
        }

        var movements = CalculateMovements(slot, actor);
        if (movements.Count != 0 && DestinationUnsafe(slot, actor, movements[0].to))
        {
            hints.ActionsToExecute.Push(ActionDefinitions.Armslength, actor, ActionQueue.Priority.High);
            hints.ActionsToExecute.Push(ActionDefinitions.Surecast, actor, ActionQueue.Priority.High);
        }
    }
}

sealed class LiberationKnockback(BossModule module) : AOEBarrierKnockback(module, (uint)AID.Liberation, 10f, new AOEShapeCone(43.5f, 135f.Degrees()));
sealed class LiberationCircleKnockback(BossModule module) : AOEBarrierKnockback(module, (uint)AID.LiberationCircle, 30f, new AOEShapeCircle(15f));
sealed class SwiftLiberation(BossModule module) : Components.CastHint(module, (uint)AID.SwiftLiberation, "Numbered targets: go to your edge, then back to the center", true);
sealed class FinalLiberation(BossModule module) : Components.CastHint(module, (uint)AID.FinalLiberation, "Prey targets: go to opposite edges, others stay off the charge lines", true);

sealed class LiberationPuddles(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<AOEInstance> _predicted = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes.Count != 0 ? _aoes : _predicted);

    public override void Update()
    {
        _aoes.Clear();
        var puddles = Module.Enemies((uint)OID.LiberationPuddle);
        var count = puddles.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = puddles[i];
            if (p.EventState != 7)
            {
                _aoes.Add(new(_shape, p.Position));
            }
        }
        if (_aoes.Count != 0)
        {
            _predicted.Clear();
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.PreludeToLiberationLine)
        {
            _predicted.Add(new(_shape, (spell.LocXZ + 20f * spell.Rotation.ToDirection()).Quantized(), default, Module.CastFinishAt(spell, 1.2d)));
        }
    }
}

abstract class LocationSpread(BossModule module, uint icon, uint[] aids, float radius, double delay) : Components.SpreadFromIcon(module, icon, default, radius, delay)
{
    private readonly uint[] _aids = aids;
    public int NumResolvedSets;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (Array.IndexOf(_aids, spell.Action.ID) < 0)
        {
            return;
        }

        var count = Spreads.Count;
        if (count == 0)
        {
            return;
        }

        var bestIdx = 0;
        var bestDistSq = (Spreads[0].Target.Position - spell.TargetXZ).LengthSq();
        for (var i = 1; i < count; ++i)
        {
            var d = (Spreads[i].Target.Position - spell.TargetXZ).LengthSq();
            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestIdx = i;
            }
        }
        Spreads.RemoveAt(bestIdx);
        ++NumFinishedSpreads;
        if (Spreads.Count == 0)
        {
            ++NumResolvedSets;
        }
    }

    public override void Update()
    {
        base.Update();
        var cutoff = WorldState.CurrentTime.AddSeconds(-2d);
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            if (Spreads[i].Activation < cutoff)
            {
                Spreads.RemoveAt(i);
            }
        }
    }
}

sealed class LiberationSpread(BossModule module) : LocationSpread(module, (uint)IconID.LiberationSpread, [(uint)AID.PreludeToLiberationSpread, (uint)AID.LiberationSpread, (uint)AID.FinalLiberationSpread], 12f, 7.3d);

sealed class LiberationClones(BossModule module) : Components.GenericAOEs(module, (uint)AID.LiberationClone)
{
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Liberation)
        {
            _activation = WorldState.FutureTime(4.2d);
        }
        else if (spell.Action.ID == WatchedAction && ++NumCasts >= 4)
        {
            _activation = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 5f), _activation);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_activation != default)
        {
            hints.Add("Stay in the center for the clone landings!", (actor.Position - Arena.Center).LengthSq() > 25f);
        }
    }
}

sealed class LiberationCharges(BossModule module) : Components.GenericAOEs(module, (uint)AID.LiberationCharge)
{
    private static readonly AOEShapeRect _shape = new(44f, 8f, 4f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _first;
    private int _numLanded;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        for (var i = 0; i < count; ++i)
        {
            aoes[i].Color = i == 0 ? Colors.Danger : default;
        }

        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            ref var aoe = ref _aoes.Ref(i);
            if (aoe.ActorID == caster.InstanceID)
            {
                aoe.Origin = spell.LocXZ;
                aoe.Rotation = spell.Rotation;
                aoe.Activation = Module.CastFinishAt(spell, 0.3d);
                return;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.LiberationClone:
                if (_numLanded++ == 0)
                {
                    _first = WorldState.CurrentTime;
                }

                _aoes.Add(new(_shape, caster.Position.Quantized(), caster.Rotation, _first.AddSeconds(7.1d + 1.5d * (_numLanded - 1)), actorID: caster.InstanceID));
                break;
            case (uint)AID.LiberationCharge:
                ++NumCasts;
                var count = _aoes.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_aoes[i].ActorID == caster.InstanceID)
                    {
                        _aoes.RemoveAt(i);
                        return;
                    }
                }
                if (count != 0)
                {
                    _aoes.RemoveAt(0);
                }

                break;
        }
    }
}

sealed class SwiftLiberationRect(BossModule module) : Components.GenericAOEs(module, (uint)AID.SwiftLiberationRect)
{
    private static readonly AOEShapeRect _shape = new(44f, 4f);
    private static readonly AOEShapeRect _burning = new(44f, 5f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _burnEnd;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_burnEnd != default && WorldState.CurrentTime > _burnEnd)
        {
            _aoes.Clear();
            _burnEnd = default;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.Add(new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        ++NumCasts;
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        for (var i = 0; i < aoes.Length; ++i)
        {
            aoes[i].Shape = _burning;
            aoes[i].ShapeDistance = null;
            aoes[i].Activation = default;
        }
        _burnEnd = WorldState.FutureTime(10d);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.FireFloorCross && state == 0x00010002u)
        {
            _aoes.Clear();
            _burnEnd = default;
        }
    }
}

sealed class SwiftLiberationCharges(BossModule module) : Components.GenericAOEs(module, (uint)AID.SwiftLiberationDash)
{
    private const float HalfWidth = 4f;
    private const float EdgeDistance = 19.2f;
    private readonly Actor?[] _targets = new Actor?[4];
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _first;
    private WPos _start;

    private int OrderOf(Actor actor)
    {
        for (var i = 0; i < 4; ++i)
        {
            if (_targets[i] == actor)
            {
                return i;
            }
        }
        return -1;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (_first == default)
        {
            return [];
        }

        var center = Arena.Center;
        var from = _start;
        for (var i = NumCasts; i < 4; ++i)
        {
            if (_targets[i] is not Actor t)
            {
                break;
            }

            var to = center + EdgeDistance * (t.Position - center).Normalized();
            var dir = to - from;
            var len = dir.Length();
            if (t != actor && len > 0.5f)
            {
                _aoes.Add(new(new AOEShapeRect(len, HalfWidth, 3.5f), from, Angle.FromDirection(dir), _first.AddSeconds(3d * i), i == NumCasts ? Colors.Danger : default));
            }

            from = to;
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        var order = OrderOf(actor);
        if (order >= NumCasts && _first != default)
        {
            hints.Add($"Charge #{order + 1}: go to the edge, away from the raid!", false);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID is >= (uint)IconID.SwiftLiberation1 and <= (uint)IconID.SwiftLiberation4)
        {
            if (_first == default || NumCasts >= 4)
            {
                Array.Clear(_targets);
                NumCasts = 0;
                _first = WorldState.FutureTime(7.3d);
                _start = Module.PrimaryActor.Position;
            }
            _targets[iconID - (uint)IconID.SwiftLiberation1] = actor;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && _first != default)
        {
            ++NumCasts;
            _start = spell.TargetXZ;
            if (NumCasts >= 4)
            {
                _first = default;
            }
        }
    }
}

sealed class FinalLiberationCharges(BossModule module) : Components.GenericAOEs(module, (uint)AID.FinalLiberationDash)
{
    private const float HalfWidth = 4f;
    private const float EdgeDistance = 19.1f;
    private readonly List<WPos> _starts = [];
    private readonly List<WPos> _ends = [];
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (_activation == default)
        {
            return [];
        }

        var center = Arena.Center;
        var party = Raid.WithoutSlot();
        for (var p = 0; p < party.Length; ++p)
        {
            var target = party[p];
            if (target == actor || target.FindStatus((uint)SID.Prey) == null)
            {
                continue;
            }

            for (var s = 0; s < _starts.Count; ++s)
            {
                var from = _starts[s];
                var dir = target.Position - from;
                if (dir.LengthSq() < 0.25f)
                {
                    continue;
                }

                dir = dir.Normalized();
                var rel = from - center;
                var b = rel.Dot(dir);
                var c = rel.LengthSq() - EdgeDistance * EdgeDistance;
                var len = -b + MathF.Sqrt(MathF.Max(0f, b * b - c));
                if (len > 0.5f)
                {
                    _aoes.Add(new(new AOEShapeRect(len, HalfWidth, 3.5f), from, Angle.FromDirection(dir), _activation));
                }
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FinalLiberation)
        {
            NumCasts = 0;
            _starts.Clear();
            _starts.Add(caster.Position);
            _activation = Module.CastFinishAt(spell, 0.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction || _activation == default)
        {
            return;
        }

        ++NumCasts;
        _ends.Add(spell.TargetXZ);
        if (NumCasts % 2 != 0)
        {
            return;
        }

        _starts.Clear();
        for (var i = 0; i < _ends.Count; ++i)
        {
            var e = _ends[i];
            var dup = false;
            for (var j = 0; j < _starts.Count; ++j)
            {
                if (_starts[j].AlmostEqual(e, 1f))
                {
                    dup = true;
                    break;
                }
            }
            if (!dup)
            {
                _starts.Add(e);
            }
        }
        _ends.Clear();
        _activation = NumCasts >= 4 ? default : WorldState.FutureTime(8.1d);
    }
}

sealed class PillarsOfHeaven(BossModule module) : Components.ProximityAOEs(module, (uint)AID.PillarsOfHeaven, 12f);

sealed class PillarsOfHeavenKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.PillarsOfHeaven, 40f, stopAtWall: true)
{
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => Module.FindComponent<IronGates>()?.IsDestinationUnsafe(pos) ?? false;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count != 0)
        {
            var kb = Casters[0];
            Module.FindComponent<IronGates>()?.AddKnockbackSafetyHints(actor, hints, kb.Origin, kb.Activation, IsImmune(slot, kb.Activation));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Casters.Count != 0 && Module.FindComponent<IronGates>() is IronGates gates && gates.AnyOpen)
        {
            hints.Add(gates.AllOpen ? "No barriers left - use knockback immunity!" : $"Barrier gaps: {gates.OpenSlots()} - get knocked into an intact barrier!");
        }
    }
}

sealed class LaughingRose(BossModule module) : Components.StackWithIcon(module, (uint)IconID.LaughingRose, (uint)AID.LaughingRose, 6f, 5.1d, maxStackSize: 8)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Stacks.Count != 0 && IsStackTarget(actor))
        {
            Module.FindComponent<IronGates>()?.AddProtectHints(hints, 6f, Stacks[0].Activation);
        }
    }
}

sealed class TheRoseOfHate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheRoseOfHate, new AOEShapeRect(43.5f, 4f))
{
    private DateTime _expected;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.TheRoseOfConviction)
        {
            _expected = WorldState.FutureTime(4.1d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _expected = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_expected != default && Module.PrimaryActor.TargetID == actor.InstanceID)
        {
            Module.FindComponent<IronGates>()?.AddLineProtectHints(hints, Module.PrimaryActor.Position, 4f, _expected);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (_expected != default && Module.PrimaryActor.TargetID == actor.InstanceID && Module.FindComponent<IronGates>() is IronGates gates && gates.AnyOpen)
        {
            hints.Add($"Rose of Hate: aim it through a gap ({gates.OpenSlots()})", false);
        }
    }
}

sealed class Surpanakha(BossModule module) : Components.GenericBaitAway(module, (uint)AID.Surpanakha, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeCone _shape = new(43.5f, 65f.Degrees());
    private DateTime _next;

    private void SetTarget(Actor target)
    {
        CurrentBaits.Clear();
        CurrentBaits.Add(new(Module.PrimaryActor, target, _shape, _next));
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Prey)
        {
            _next = WorldState.FutureTime(8.2d);
            SetTarget(actor);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && _next != default)
        {
            SetTarget(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        ++NumCasts;
        var inSet = NumCasts % 12;
        if (inSet == 0)
        {
            _next = default;
            CurrentBaits.Clear();
            return;
        }
        _next = WorldState.FutureTime(inSet == 4 ? 13.7d : 2.2d);
        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        for (var i = 0; i < baits.Length; ++i)
        {
            baits[i].Activation = _next;
        }
    }
}

sealed class TheRoseOfConquest(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCircle(6f), (uint)TetherID.RavanasWill, (uint)AID.TheRoseOfConquest, centerAtTarget: true)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            for (var i = CurrentBaits.Count - 1; i >= 0; --i)
            {
                if (CurrentBaits[i].Source == caster)
                {
                    CurrentBaits.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        for (var i = CurrentBaits.Count - 1; i >= 0; --i)
        {
            if (CurrentBaits[i].Source.IsDead)
            {
                CurrentBaits.RemoveAt(i);
            }
        }
        base.Update();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (IsBaitTarget(actor))
        {
            Module.FindComponent<IronGates>()?.AddProtectHints(hints, 6f, default);
        }
    }
}

sealed class TheRoseOfConquestOrbs(BossModule module) : Components.GenericAOEs(module, (uint)AID.TheRoseOfConquest)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private readonly Dictionary<Actor, ulong> _orbs = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        foreach (var o in _orbs.Keys)
        {
            if (!o.IsDead)
            {
                _aoes.Add(new(_shape, o.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var (o, targetID) in _orbs)
        {
            if (o.IsDead)
            {
                continue;
            }

            var dir = WorldState.Actors.Find(targetID) is Actor t && t.Position != o.Position ? (t.Position - o.Position).Normalized() : default;
            hints.AddForbiddenZone(new SDCapsule(o.Position, dir, 6f, 7f));
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.RavanasWill)
        {
            _orbs[source] = tether.Target;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _orbs.Remove(caster);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 87u, NameID = 3660u)]
public sealed class Ex2Ravana(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _adds = [(uint)OID.MoonGana, (uint)OID.SpiritGana];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_adds));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            var casting = e.Actor.CastInfo != null ? 1 : 0;
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.MoonGana => 3 + casting,
                (uint)OID.SpiritGana => 2 + casting,
                (uint)OID.IronGate => AIHints.Enemy.PriorityForbidden,
                _ => e.Priority
            };
        }
    }
}

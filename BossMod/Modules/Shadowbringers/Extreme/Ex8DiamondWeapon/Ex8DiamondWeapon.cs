namespace BossMod.Shadowbringers.Extreme.Ex8DiamondWeapon;

sealed class DiamondRain(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiamondRainVisual, "Raidwide: light parties on separate platforms!");
sealed class DiamondFlash(BossModule module) : Components.LineStack(module, default, (uint)AID.DiamondFlash, 5.1d, 40f, 3f, markerIsFinalTarget: false, iconID: (uint)IconID.DiamondFlash)
{
    private DateTime _purgeActivation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID is (uint)AID.AdamantPurgeRightDiamondFlash or (uint)AID.AdamantPurgeLeftDiamondFlash)
        {
            _purgeActivation = Module.CastFinishAt(spell, 11d);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == IconId && (WorldState.Actors.Find(targetID) ?? actor) is Actor target)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, target, new AOEShapeRect(Range, HalfWidth), WorldState.FutureTime(ActionDelay)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.DiamondFlash)
        {
            _purgeActivation = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_purgeActivation != default && CurrentBaits.Count == 0)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), _purgeActivation);
        }
    }
}
sealed class Outrage(BossModule module) : Components.RaidwideCast(module, (uint)AID.Outrage);
sealed class AuriDoomstead(BossModule module) : Components.BaitAwayCast(module, (uint)AID.AuriDoomstead, new AOEShapeCircle(5f), true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class PhotonBurst(BossModule module) : Components.BaitAwayCast(module, (uint)AID.PhotonBurst, new AOEShapeCircle(20f), true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class AetherialBullet(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _rect = new(40f, 2.5f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _armedUntil;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    private static Angle Facing(WPos pos)
    {
        var local = pos - new WPos(pos.X < 100f ? 80f : 120f, 100f);
        if (Math.Abs(local.Z) >= 19f)
        {
            return (local.Z < 0f ? 0f : 180f).Degrees();
        }

        return (local.X < 0f ? 90f : -90f).Degrees();
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ArticulatedBits:
            case (uint)AID.ArticulatedBits2:
                _armedUntil = Module.CastFinishAt(spell, 25d);
                break;
            case (uint)AID.AetherialBullet:
                var pos = spell.LocXZ;
                for (var i = _aoes.Count - 1; i >= 0; --i)
                {
                    if (_aoes[i].Origin.AlmostEqual(pos, 1f))
                    {
                        _aoes.RemoveAt(i);
                    }
                }
                _aoes.Add(new(_rect, pos, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FistVisual:
                if (WorldState.CurrentTime < _armedUntil)
                {
                    var pos = spell.TargetXZ;
                    _aoes.Add(new(_rect, pos, Facing(pos), WorldState.FutureTime(5d), actorID: caster.InstanceID));
                }
                break;
            case (uint)AID.AetherialBullet:
                ++NumCasts;
                for (var i = _aoes.Count - 1; i >= 0; --i)
                {
                    if (_aoes[i].ActorID == caster.InstanceID && _aoes[i].Origin.AlmostEqual(caster.Position, 1f))
                    {
                        _aoes.RemoveAt(i);
                        break;
                    }
                }
                break;
            case (uint)AID.CodeChiXiStigma:
                _armedUntil = default;
                break;
        }
    }
}
sealed class AirshipsBane(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AirshipsBane, new AOEShapeRect(42f, 11f))
{
    private readonly List<AOEInstance> _escape = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = base.ActiveAOEs(slot, actor);
        if (aoes.Length == 0 || Module.FindComponent<Teleporters>() is not Teleporters t || !t.CanEscape(slot, actor))
        {
            return aoes;
        }

        _escape.Clear();
        for (var i = 0; i < aoes.Length; ++i)
        {
            var aoe = aoes[i];
            aoe.Risky = false;
            _escape.Add(aoe);
        }
        return CollectionsMarshal.AsSpan(_escape);
    }
}
sealed class AuriArtsCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuriArtsCircle, 16f);
sealed class AuriArtsLine(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuriArtsLine, new AOEShapeRect(50f, 5f));
sealed class VerticalCleave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.VerticalCleave, 18f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }

        var kb = Casters[0];
        if (IsImmune(slot, kb.Activation))
        {
            return;
        }

        var center = new WPos(actor.Position.X < 100f ? 80f : 120f, 100f);
        hints.AddForbiddenZone(new SDKnockbackInAABBRectAwayFromOrigin(center, kb.Origin, Distance, 9.5f, 19.5f), kb.Activation);
    }
}
sealed class AuriCyclone(BossModule module) : Components.GenericKnockback(module)
{
    private const float Distance = 25f;
    private readonly List<Knockback> _kbs = [];
    private readonly Knockback[] _active = new Knockback[1];

    private static int Side(WPos pos) => pos.X < 100f ? -1 : 1;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        var side = Side(actor.Position);
        for (var i = 0; i < _kbs.Count; ++i)
        {
            if (Side(_kbs[i].Origin) == side)
            {
                _active[0] = _kbs[i];
                return _active;
            }
        }
        return [];
    }

    private readonly Dictionary<ulong, Actor> _fists = [];

    public bool MustCross(Actor actor) => _fists.TryGetValue(actor.InstanceID, out var fist) && Side(fist.Position) == Side(actor.Position);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (MustCross(actor))
        {
            hints.Add(_kbs.Count != 0 ? "Fist on your platform: use the uppercut to launch to the other platform!" : "Fist on your platform: move to the other platform!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var kbs = ActiveKnockbacks(slot, actor);
        if (kbs.Length == 0 || IsImmune(slot, kbs[0].Activation))
        {
            return;
        }

        var side = Side(actor.Position);
        var target = MustCross(actor) ? -side : side;
        hints.AddForbiddenZone(new SDKnockbackInAABBRectAwayFromOrigin(new(100f + 20f * target, 100f), kbs[0].Origin, Distance, 9f, 19f), kbs[0].Activation);
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is (uint)TetherID.FistSamePlatform or (uint)TetherID.FistOtherPlatform && source.OID is (uint)OID.ArticulatedBitFist or (uint)OID.ArticulatedBit)
        {
            _fists[tether.Target] = source;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is (uint)TetherID.FistSamePlatform or (uint)TetherID.FistOtherPlatform && _fists.TryGetValue(tether.Target, out var fist) && fist == source)
        {
            _fists.Remove(tether.Target);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.AuriCyclone1 or (uint)AID.AuriCyclone2)
        {
            _kbs.Add(new(spell.LocXZ, Distance, Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AuriCyclone1 or (uint)AID.AuriCyclone2)
        {
            ++NumCasts;
            var pos = caster.Position;
            for (var i = 0; i < _kbs.Count; ++i)
            {
                if (_kbs[i].Origin.AlmostEqual(pos, 1f))
                {
                    _kbs.RemoveAt(i);
                    break;
                }
            }
        }
    }
}
sealed class DiamondShrapnel(BossModule module) : Components.StandardChasingAOEs(module, new AOEShapeCircle(8f), (uint)AID.DiamondShrapnelFirst, (uint)AID.DiamondShrapnelRest, 9f, 1d, 5, true, (uint)IconID.DiamondShrapnel, 11.2d);
sealed class CodeChiXiStigma(BossModule module) : Components.CastHint(module, (uint)AID.CodeChiXiStigma, "Fist tethers: same-platform tether uses the uppercut circle, other-platform tether stands by the circle edge");
sealed class FloodRay(BossModule module) : Components.CastHint(module, (uint)AID.FloodRayVisual, "Flood Ray: cones on number order, swap after being hit");
sealed class AdamantSphere(BossModule module) : Components.CastHint(module, (uint)AID.AdamantSphere, "Soak the towers!");

sealed class AdamantPurge(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _rect = new(22f, 21f);
    private AOEInstance[] _aoe = [];
    private string _followUp = "";

    private readonly AOEInstance[] _escape = new AOEInstance[1];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_aoe.Length == 0 || Module.FindComponent<Teleporters>() is not Teleporters t || !t.CanEscape(slot, actor))
        {
            return _aoe;
        }

        _escape[0] = _aoe[0];
        _escape[0].Risky = false;
        return _escape;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_followUp.Length != 0)
        {
            hints.Add(_followUp);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id is < (uint)AID.AdamantPurgeRight or > (uint)AID.AdamantPurgeLeftDiamondFlash or > (uint)AID.AdamantPurgeLeftBits and < (uint)AID.AdamantPurgeRightHomingLaser)
        {
            return;
        }

        var right = (id & 1u) == 0u;
        _aoe = [new(_rect, new WPos(right ? 109f : 91f, 100f), (right ? 90f : -90f).Degrees(), Module.CastFinishAt(spell, 10.9d))];
        _followUp = id switch
        {
            (uint)AID.AdamantPurgeRightHomingLaser or (uint)AID.AdamantPurgeLeftHomingLaser => "Homing Laser next: spread",
            (uint)AID.AdamantPurgeRightDiamondFlash or (uint)AID.AdamantPurgeLeftDiamondFlash => "Diamond Flash next: line stack",
            _ => ""
        };
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ClawSwipeLeft:
            case (uint)AID.ClawSwipeRight:
                ++NumCasts;
                _aoe = [];
                break;
            case (uint)AID.HomingLaser:
            case (uint)AID.DiamondFlash:
                _followUp = "";
                break;
        }
    }
}

sealed class HomingLaser(BossModule module) : Components.GenericStackSpread(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.AdamantPurgeRightHomingLaser or (uint)AID.AdamantPurgeLeftHomingLaser)
        {
            var activation = Module.CastFinishAt(spell, 14.3d);
            var party = Raid.WithoutSlot();
            for (var i = 0; i < party.Length; ++i)
            {
                Spreads.Add(new(party[i], 5f, activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HomingLaser)
        {
            Spreads.Clear();
        }
    }
}

sealed class AuriArtsZigZag(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly WDir _step = new(0f, 10f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var max = count > 2 ? 2 : count;
        for (var i = 0; i < max; ++i)
        {
            aoes[i].Color = i == 0 ? Colors.Danger : default;
        }

        return aoes[..max];
    }

    private void AddDash(WPos from, WPos to, DateTime activation)
    {
        var dir = to - from;
        _aoes.Add(new(new AOEShapeRect(dir.Length(), 5f), from, Angle.FromDirection(dir), activation));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is not ((uint)AID.AuriArtsZigZag or (uint)AID.AuriArtsZigZag2))
        {
            return;
        }

        _aoes.Clear();
        var center = Arena.Center;
        var start = spell.LocXZ;
        var activation = Module.CastFinishAt(spell, 0.85d);
        AddDash(caster.Position, start, activation);
        var stepZ = start.Z < center.Z ? _step : -_step;
        var prev = start;
        for (var i = 1; i <= 4; ++i)
        {
            var x = (i & 1) == 1 ? 2f * center.X - start.X : start.X;
            var next = new WPos(x, start.Z + stepZ.Z * i);
            AddDash(prev, next, activation.AddSeconds(0.76d * i));
            prev = next;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AuriArtsDashFirst or (uint)AID.AuriArtsDash)
        {
            ++NumCasts;
            if (_aoes.Count != 0)
            {
                _aoes.RemoveAt(0);
            }
        }
    }
}

sealed class AuriArtsHang(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _rect = new(50f, 5f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AuriArtsHang)
        {
            _aoe = [new(_rect, spell.LocXZ, Angle.FromDirection(new WDir(0f, Arena.Center.Z - spell.LocXZ.Z)), Module.CastFinishAt(spell, 1.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AuriArtsLine)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class AuriArtsSlam(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _circle = new(16f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _orbTime;
    private int _orbCount;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        aoes[0].Color = Colors.Danger;
        return aoes;
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (state != 0x00020001u || index is < 0x07 or > 0x1C)
        {
            return;
        }

        var now = WorldState.CurrentTime;
        if (now > _orbTime.AddSeconds(1d))
        {
            _orbCount = 0;
        }

        _orbTime = now;
        ++_orbCount;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.AuriArtsSlam)
        {
            return;
        }

        _aoes.Clear();
        var start = spell.LocXZ;
        var dir = (Arena.Center - start).Normalized();
        var finish = Module.CastFinishAt(spell);
        if (_orbCount >= 3)
        {
            _aoes.Add(new(new AOEShapeRect(56f, 5f), start, Angle.FromDirection(dir), finish.AddSeconds(1d)));
            _aoes.Add(new(_circle, start + 16f * dir, default, finish.AddSeconds(2.1d)));
        }
        else
        {
            _aoes.Add(new(_circle, start + 40f * dir, default, finish.AddSeconds(2.1d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.AuriArtsDash:
                if (_aoes.Count > 1 && _aoes[0].Shape is AOEShapeRect)
                {
                    _aoes.RemoveAt(0);
                }

                break;
            case (uint)AID.AuriArtsCircle:
                ++NumCasts;
                _aoes.Clear();
                break;
        }
    }
}

sealed class ArenaChanges(BossModule module) : BossComponent(module)
{
    private bool _leftRemains;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AirshipsBane)
        {
            _leftRemains = spell.LocXZ.X > 100f;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.AirshipsBane:
                var ship = _leftRemains ? Ex8DiamondWeapon.LeftDeck : Ex8DiamondWeapon.RightDeck;
                Arena.Bounds = ship;
                Arena.Center = ship.Center;
                break;
            case (uint)AID.RestoringArmor:
                Arena.Bounds = Ex8DiamondWeapon.BothShips;
                Arena.Center = Ex8DiamondWeapon.BothShips.Center;
                break;
        }
    }
}

sealed class Ex8DiamondWeaponStates : StateMachineBuilder
{
    public Ex8DiamondWeaponStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ArenaChanges>()
            .ActivateOnEnter<DiamondRain>()
            .ActivateOnEnter<DiamondFlash>()
            .ActivateOnEnter<Outrage>()
            .ActivateOnEnter<AuriDoomstead>()
            .ActivateOnEnter<PhotonBurst>()
            .ActivateOnEnter<AetherialBullet>()
            .ActivateOnEnter<AirshipsBane>()
            .ActivateOnEnter<AuriArtsCircle>()
            .ActivateOnEnter<AuriArtsLine>()
            .ActivateOnEnter<VerticalCleave>()
            .ActivateOnEnter<AuriCyclone>()
            .ActivateOnEnter<DiamondShrapnel>()
            .ActivateOnEnter<CodeChiXiStigma>()
            .ActivateOnEnter<FloodRay>()
            .ActivateOnEnter<AdamantSphere>()
            .ActivateOnEnter<AdamantPurge>()
            .ActivateOnEnter<HomingLaser>()
            .ActivateOnEnter<AuriArtsZigZag>()
            .ActivateOnEnter<AuriArtsHang>()
            .ActivateOnEnter<AuriArtsSlam>()
            .ActivateOnEnter<Teleporters>()
            .ActivateOnEnter<ShrapnelEscape>()
            .ActivateOnEnter<AdamantSphereTowers>()
            .ActivateOnEnter<FloodRayBaits>();
    }
}

sealed class ShrapnelEscape(BossModule module) : BossComponent(module)
{
    private const float Reach = 44f;
    private readonly Dictionary<ulong, (WPos pos, DateTime hit)> _snapshots = [];
    private readonly List<Actor> _targets = [];

    public (WPos, DateTime)? Snapshot(Actor actor) => _snapshots.TryGetValue(actor.InstanceID, out var s) ? s : null;

    public override void Update()
    {
        if (_snapshots.Count == 0)
        {
            return;
        }

        var expire = WorldState.CurrentTime.AddSeconds(-4.5d);
        List<ulong>? remove = null;
        foreach (var (id, s) in _snapshots)
        {
            if (s.hit < expire)
            {
                (remove ??= []).Add(id);
            }
        }
        if (remove != null)
        {
            for (var i = 0; i < remove.Count; ++i)
            {
                _snapshots.Remove(remove[i]);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_snapshots.ContainsKey(actor.InstanceID))
        {
            hints.Add("Shrapnel: get as far from the first circle as possible!");
        }
        else if (_targets.Contains(actor))
        {
            hints.Add("Shrapnel marker: stand near a safe teleporter, cross after the first circle appears");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_snapshots.TryGetValue(actor.InstanceID, out var s))
        {
            return;
        }

        var onOtherSide = (actor.Position.X < 100f) != (s.pos.X < 100f);
        if (!onOtherSide && actor.FindStatus((uint)SID.SystemLock) == null && Module.FindComponent<Teleporters>() is Teleporters t && t.CanEscape(slot, actor))
        {
            return;
        }

        var deck = new WPos(actor.Position.X < 100f ? 80f : 120f, 100f);
        var far = 0f;
        for (var i = 0; i < 4; ++i)
        {
            var corner = deck + new WDir((i & 1) == 0 ? -8.5f : 8.5f, (i & 2) == 0 ? -18.5f : 18.5f);
            far = Math.Max(far, (corner - s.pos).Length());
        }
        hints.AddForbiddenZone(new SDCircle(s.pos, Math.Min(Reach, far - 1f)), s.hit);
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.DiamondShrapnel && WorldState.Actors.Find(targetID) is Actor t && !_targets.Contains(t))
        {
            _targets.Add(t);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.DiamondShrapnelFirst || _targets.Count == 0)
        {
            return;
        }

        var pos = spell.LocXZ;
        var best = 0;
        var bestDist = float.MaxValue;
        for (var i = 0; i < _targets.Count; ++i)
        {
            var d = (_targets[i].Position - pos).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        _snapshots[_targets[best].InstanceID] = (pos, Module.CastFinishAt(spell));
        _targets.RemoveAt(best);
    }
}

sealed class AdamantSphereTowers(BossModule module) : Components.GenericTowers(module)
{
    private static readonly WDir[] _offsets = [new(-4f, -6f), new(4f, -6f), new(4f, 6f), new(-4f, 6f)];

    private static WPos Position(int k)
    {
        var off = _offsets[k & 3];
        return k < 4 ? new WPos(80f, 100f) + off : new WPos(120f, 100f) + new WDir(-off.X, off.Z);
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is < 0x1E or > 0x25)
        {
            return;
        }

        var pos = Position(index - 0x1E);
        if (state == 0x00020001u)
        {
            Towers.Add(new(pos, 3f, 1, 1, default, WorldState.FutureTime(10.1d)));
        }
        else if (state == 0x00080004u)
        {
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.AlmostEqual(pos, 1f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Burst or (uint)AID.BigBurst)
        {
            ++NumCasts;
            var pos = caster.Position;
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.AlmostEqual(pos, 1f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }
}

sealed class FloodRayBaits(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private static readonly AOEShapeCone _cone = new(40f, 45f.Degrees());
    private readonly SortedList<int, Actor> _order = [];

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID is >= (uint)IconID.FloodRay1 and <= (uint)IconID.FloodRay8 && WorldState.Actors.Find(targetID) is Actor t)
        {
            _order[(int)(iconID - (uint)IconID.FloodRay1)] = t;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is not ((uint)AID.FloodRayVisual or (uint)AID.FloodRayEnrageVisual))
        {
            return;
        }

        CurrentBaits.Clear();
        var first = Module.CastFinishAt(spell, 0.1d);
        var n = 0;
        foreach (var t in _order.Values)
        {
            CurrentBaits.Add(new(Arena.Center, t, _cone, first.AddSeconds(1.2d * n++)));
        }

        _order.Clear();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FloodRay or (uint)AID.FloodRayEnrage)
        {
            ++NumCasts;
            if (CurrentBaits.Count != 0)
            {
                CurrentBaits.RemoveAt(0);
            }
        }
    }
}

sealed class Teleporters(BossModule module) : BossComponent(module)
{
    private const float Radius = 1f;
    private static readonly WPos[] _positions = [new(111.5f, 110f), new(111.5f, 90f), new(88.5f, 110f), new(88.5f, 90f)];
    private readonly bool[] _enabled = new bool[4];
    private int _clawSide;
    private DateTime _clawAt;
    private int _baneSide;
    private DateTime _baneAt;
    private DateTime _rainAt;

    private static int Side(WPos pos) => pos.X < 100f ? -1 : 1;
    private static int Group(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1 ? 0 : 1;

    private bool Locked(Actor actor) => actor.FindStatus((uint)SID.SystemLock) != null;

    private int RainTargetSide(int slot)
    {
        var assignments = Service.Config.Get<PartyRolesConfig>().AssignmentsPerSlot(WorldState.Party);
        if (assignments.Length == 0)
        {
            return 0;
        }

        Span<int> majority = stackalloc int[2];
        majority.Clear();
        var party = Raid.WithSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var (s, p) = party[i];
            majority[Group(assignments[s])] += Side(p.Position);
        }
        var side0 = majority[0] < 0 ? -1 : 1;
        var side1 = majority[1] < 0 ? -1 : 1;
        if (side0 == side1)
        {
            side1 = -side0;
        }

        return Group(assignments[slot]) == 0 ? side0 : side1;
    }

    private DateTime NeedsCross(int slot, Actor actor)
    {
        if (Locked(actor) || actor.IsDead)
        {
            return default;
        }

        var side = Side(actor.Position);
        if (_clawAt != default && _clawSide == side)
        {
            return _clawAt;
        }

        if (_baneAt != default && _baneSide == side)
        {
            return _baneAt;
        }

        if (_rainAt != default && RainTargetSide(slot) is var target && target != 0 && target != side)
        {
            return _rainAt;
        }

        if (Module.FindComponent<ShrapnelEscape>() is ShrapnelEscape s && s.Snapshot(actor) is var (snap, hit) && Side(snap) == side)
        {
            return hit;
        }

        return default;
    }

    public bool CanEscape(int slot, Actor actor)
    {
        if (NeedsCross(slot, actor) == default)
        {
            return false;
        }

        var side = Side(actor.Position);
        for (var i = 0; i < 4; ++i)
        {
            if (_enabled[i] && Side(_positions[i]) == side)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (NeedsCross(slot, actor) != default)
        {
            hints.Add("Teleport to the other platform!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var cross = NeedsCross(slot, actor);
        var side = Side(actor.Position);
        if (cross != default)
        {
            var best = -1;
            var bestDist = float.MaxValue;
            for (var i = 0; i < 4; ++i)
            {
                if (!_enabled[i] || Side(_positions[i]) != side)
                {
                    continue;
                }

                var d = (_positions[i] - actor.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            if (best >= 0)
            {
                hints.AddForbiddenZone(new SDInvertedCircle(_positions[best], 0.8f), WorldState.FutureTime(1d));
                return;
            }
        }
        if (Locked(actor))
        {
            return;
        }

        for (var i = 0; i < 4; ++i)
        {
            if (_enabled[i])
            {
                hints.AddForbiddenZone(new SDCircle(_positions[i], Radius + 0.5f));
            }
        }
    }

    private bool DestinationUnsafe(int slot, int pad)
    {
        var dest = -Side(_positions[pad]);
        if (_clawAt != default && _clawSide == dest)
        {
            return true;
        }

        if (_baneAt != default && _baneSide == dest)
        {
            return true;
        }

        return _rainAt != default && RainTargetSide(slot) is var target && target != 0 && target != dest;
    }

    private uint PadColor(int slot, Actor actor, int pad, bool fill)
    {
        if (Side(_positions[pad]) == Side(actor.Position) && NeedsCross(slot, actor) != default)
        {
            return fill ? Colors.SafeFromAOE : Colors.Safe;
        }

        if (!Locked(actor) && DestinationUnsafe(slot, pad))
        {
            return fill ? Colors.AOE : Colors.Danger;
        }

        return fill ? default : Colors.Object;
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < 4; ++i)
        {
            if (_enabled[i] && PadColor(pcSlot, pc, i, true) is var color && color != default)
            {
                Arena.ZoneCircle(_positions[i], Radius, color);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < 4; ++i)
        {
            if (_enabled[i])
            {
                Arena.ZoneCircleOutline(_positions[i], Radius, PadColor(pcSlot, pc, i, false), 2f);
            }
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is < 0x03 or > 0x06)
        {
            return;
        }

        if (state == 0x00020001u)
        {
            _enabled[index - 3] = true;
        }
        else if (state == 0x00080004u)
        {
            _enabled[index - 3] = false;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id is >= (uint)AID.AdamantPurgeRight and <= (uint)AID.AdamantPurgeLeftBits or >= (uint)AID.AdamantPurgeRightHomingLaser and <= (uint)AID.AdamantPurgeLeftDiamondFlash)
        {
            _clawSide = (id & 1u) == 0u ? 1 : -1;
            _clawAt = Module.CastFinishAt(spell, 10.9d);
        }
        else if (id == (uint)AID.AirshipsBane)
        {
            _baneSide = Side(spell.LocXZ);
            _baneAt = Module.CastFinishAt(spell);
        }
        else if (id == (uint)AID.DiamondRainVisual)
        {
            _rainAt = Module.CastFinishAt(spell, 0.9d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ClawSwipeLeft:
            case (uint)AID.ClawSwipeRight:
                _clawAt = default;
                break;
            case (uint)AID.AirshipsBane:
                _baneAt = default;
                break;
            case (uint)AID.DiamondRain:
                _rainAt = default;
                break;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 782u, NameID = 9953u)]
public sealed class Ex8DiamondWeapon(WorldState ws, Actor primary) : BossModule(ws, primary, BothShips.Center, BothShips)
{
    public static readonly ArenaBoundsCustom LeftDeck = new([new Rectangle(new(80f, 100f), 10f, 20f)]);
    public static readonly ArenaBoundsCustom RightDeck = new([new Rectangle(new(120f, 100f), 10f, 20f)]);
    public static readonly ArenaBoundsCustom BothShips = new([new Rectangle(new(80f, 100f), 10f, 20f), new Rectangle(new(120f, 100f), 10f, 20f)]);

    private static readonly uint[] _bits = [(uint)OID.ArticulatedBitFist, (uint)OID.ArticulatedBit];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _bits);
    }
}

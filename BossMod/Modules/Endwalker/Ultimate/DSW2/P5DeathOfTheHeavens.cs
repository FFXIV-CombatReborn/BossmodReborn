namespace BossMod.Endwalker.Ultimate.DSW2;

sealed class P5DeathOfTheHeavensHeavyImpact(BossModule module) : HeavyImpact(module, 10.5d);

sealed class P5DeathOfTheHeavensGaze : DragonsGaze
{
    public P5DeathOfTheHeavensGaze(BossModule module) : base(module, (uint)OID.BossP5, 23.4d)
    {
        EnableHints = false;
    }
}

// TODO: make more meaningful somehow
sealed class P5DeathOfTheHeavensDooms(BossModule module) : BossComponent(module)
{
    public BitMask Dooms;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Dooms[slot])
        {
            hints.Add("Doom", false);
        }
    }

    // note: we could also use status, but it appears slightly later
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Deathstorm)
        {
            foreach (var t in spell.Targets)
            {
                Dooms[Raid.FindSlot(t.ID)] = true;
            }
        }
    }
}

sealed class P5DeathOfTheHeavensLightningStorm : Components.UniformStackSpread
{
    public P5DeathOfTheHeavensLightningStorm(BossModule module) : base(module, default, 5f)
    {
        AddSpreads(Raid.WithoutSlot(true, true, true), WorldState.FutureTime(6.1d));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.LightningStormAOE)
        {
            Spreads.Clear();
        }
    }
}

sealed class P5DeathOfTheHeavensHeavensflame(BossModule module) : Components.GenericKnockback(module, (uint)AID.HeavensflameAOE)
{
    public bool KnockbackDone;
    private DateTime _activation;
    private readonly DSW2Config _config = Service.Config.Get<DSW2Config>();
    private readonly WPos[] _playerAdjustedPositions = new WPos[PartyState.MaxPartySize];
    private readonly int[] _playerIcons = new int[PartyState.MaxPartySize]; // 0 = unassigned, 1 = circle/red, 2 = triangle/green, 3 = cross/blue, 4 = square/purple
    private BitMask _brokenTethers;
    private BitMask _dooms;
    private BitMask _activeDooms;
    private readonly List<WPos> _cleanses = [];
    private WDir _relSouth; // TODO: this is quite hacky, works for LPDU...
    private readonly WDir[] _naurDirections = new WDir[PartyState.MaxPartySize];
    private Dictionary<ulong, NaurHeavensflameRecovery.Destination> _naurAssignments = [];
    private Vector2 _naurNorth;

    private const float _knockbackDistance = 16f;
    private const float _aoeRadius = 10f;
    private const float _tetherBreakDistance = 32f; // TODO: verify...

    private readonly Knockback[] _oneKnockback = new Knockback[1];
    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (KnockbackDone)
        {
            return [];
        }

        _oneKnockback[0] = new(Arena.Center, _knockbackDistance, _activation != default ? _activation.AddSeconds(-2.6d) : default);
        return _oneKnockback;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), _activation);
        }
    }

    public override void Update()
    {
        foreach (var (slot, player) in Raid.WithSlot(false, true, true))
        {
            _playerAdjustedPositions[slot] = !KnockbackDone ? AwayFromSource(player.Position, Arena.Center, _knockbackDistance) : player.Position;
        }

        if (_config.P5HeavensflamePositions != DSW2Config.P5HeavensflameStrategy.NAUR)
        {
            _naurAssignments.Clear();
            return;
        }
        var live = Raid.WithSlot(false, true, true);
        // Use one assignment plan even with eight players alive. Mixing fixed
        // shape positions with recovery can send partners to different axes.
        var players = new NaurHeavensflameRecovery.Player[live.Length];
        for (var i = 0; i < live.Length; ++i)
        {
            var (slot, actor) = live[i];
            var direction = _naurDirections[slot];
            var partner = FindTetheredPartner(slot);
            var shape = _playerIcons[slot] switch { 3 => 4, 4 => 3, var icon => icon };
            players[i] = new NaurHeavensflameRecovery.Player(actor.InstanceID, new(actor.Position.X, actor.Position.Z),
                new(direction.X, direction.Z), _activeDooms[slot], shape, partner >= 0 && Raid[partner] is { } partnerActor ? partnerActor.InstanceID : 0);
        }
        if (_naurNorth == default)
        {
            Actor? warrior = null;
            foreach (var a in Module.Enemies((uint)OID.SerGuerrique))
            {
                if (!a.IsDeadOrDestroyed && (a.Position - Arena.Center).LengthSq() is >= 25 and <= 144)
                {
                    warrior = a;
                    break;
                }
            }
            var direction = warrior != null ? warrior.Position - Arena.Center : -_relSouth;
            if (direction.LengthSq() > 1f)
            {
                _naurNorth = MathF.Abs(direction.X) > MathF.Abs(direction.Z) ? new(MathF.Sign(direction.X), 0) : new(0, MathF.Sign(direction.Z));
            }
        }
        var puddles = new Vector2[_cleanses.Count];
        for (var i = 0; i < puddles.Length; ++i)
        {
            puddles[i] = new(_cleanses[i].X, _cleanses[i].Z);
        }

        _naurAssignments = NaurHeavensflameRecovery.Solve(players, puddles, _naurNorth, _naurAssignments, KnockbackDone);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_playerIcons[slot] == 0 && !_naurAssignments.ContainsKey(actor.InstanceID))
        {
            return;
        }

        if (_naurAssignments.TryGetValue(actor.InstanceID, out var assignment) && assignment.Warning.Length > 0)
        {
            hints.Add("NAUR: " + assignment.Warning);
        }

        if (!KnockbackDone && IsImmune(slot, WorldState.CurrentTime))
        {
            hints.Add("Cancel knockback immunity!");
        }

        var actorAdjPos = _playerAdjustedPositions[slot];
        if (!Arena.InBounds(actorAdjPos))
        {
            hints.Add("About to be knocked into wall!");
        }

        foreach (var (s, p) in Raid.WithSlot(false, true, true))
        {
            if (p != actor && _playerAdjustedPositions[s].InCircle(actorAdjPos, _aoeRadius))
            {
                hints.Add("Spread!");
                break;
            }
        }

        var partner = FindTetheredPartner(slot);
        if (partner >= 0 && _playerAdjustedPositions[partner].InCircle(actorAdjPos, _tetherBreakDistance))
        {
            hints.Add("Aim to break tether!");
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        return _playerIcons[pcSlot] == 0 ? PlayerPriority.Irrelevant :
            !_brokenTethers[pcSlot] && _playerIcons[pcSlot] == _playerIcons[playerSlot] ? PlayerPriority.Interesting
            : PlayerPriority.Normal;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_playerIcons[pcSlot] == 0 && !_naurAssignments.ContainsKey(pc.InstanceID))
        {
            return;
        }

        foreach (var hint in PositionHints(pcSlot))
        {
            Arena.ZoneCircleOutline(hint, 1, Colors.Safe);
        }

        var partner = FindTetheredPartner(pcSlot);
        if (partner >= 0)
        {
            Arena.AddLine(pc.Position, Raid[partner]!.Position, Colors.Safe);
        }

        DrawKnockback(pc, _playerAdjustedPositions[pcSlot], Arena);

        foreach (var (slot, _) in Raid.WithSlot(false, true, true).Exclude(pc))
        {
            Arena.ZoneCircleOutline(_playerAdjustedPositions[slot], _aoeRadius, Colors.Danger);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WingsOfSalvationAOE)
        {
            _cleanses.Add(spell.LocXZ);
            _relSouth += spell.LocXZ - Arena.Center;
        }
        else if (spell.Action.ID == (uint)AID.Heavensflame)
        {
            _activation = Module.CastFinishAt(spell, 0.7d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.FaithUnmoving)
        {
            KnockbackDone = true;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Doom)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot is >= 0 and < PartyState.MaxPartySize)
            {
                _dooms[slot] = true;
                _activeDooms[slot] = true;
                if (Array.Exists(_playerIcons, i => i != 0))
                {
                    CaptureNaurAnchors();
                }
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (status.ID == (uint)SID.Doom && slot is >= 0 and < PartyState.MaxPartySize)
        {
            _activeDooms[slot] = false;
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (_config.P5HeavensflamePositions != DSW2Config.P5HeavensflameStrategy.NAUR)
        {
            return;
        }

        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot is >= 0 and < PartyState.MaxPartySize)
        {
            _dooms[slot] = _activeDooms[slot] = false;
            _playerIcons[slot] = 0;
            _naurDirections[slot] = default;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        _brokenTethers[Raid.FindSlot(source.InstanceID)] = true;
        _brokenTethers[Raid.FindSlot(tether.Target)] = true;
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        var icon = iconID switch
        {
            (uint)IconID.HeavensflameCircle => 1,
            (uint)IconID.HeavensflameTriangle => 2,
            (uint)IconID.HeavensflameCross => 3,
            (uint)IconID.HeavensflameSquare => 4,
            _ => 0
        };
        if (icon != 0)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot is >= 0 and < PartyState.MaxPartySize)
            {
                _playerIcons[slot] = icon;
                CaptureNaurAnchors();
            }
        }
    }

    private void CaptureNaurAnchors()
    {
        if (_config.P5HeavensflamePositions != DSW2Config.P5HeavensflameStrategy.NAUR)
        {
            return;
        }
        // Capture planted sides before players adjust; clean pairs also need stable recovery directions.
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (_naurDirections[i] == default && Raid[i] is { IsDeadOrDestroyed: false } player)
            {
                var offset = player.Position - Arena.Center;
                if (offset.LengthSq() > 1f)
                {
                    _naurDirections[i] = offset.Normalized();
                }
            }
        }
    }

    private int FindTetheredPartner(int slot)
    {
        if (_brokenTethers[slot])
        {
            return -1;
        }

        if (_playerIcons[slot] == 0)
        {
            return -1;
        }

        for (var i = 0; i < _playerIcons.Length; ++i)
        {
            if (i != slot && _playerIcons[i] == _playerIcons[slot] &&
                (_config.P5HeavensflamePositions != DSW2Config.P5HeavensflameStrategy.NAUR || Raid[i] is { IsDeadOrDestroyed: false }))
            {
                return i;
            }
        }

        return -1;
    }

    private List<WPos> PositionHints(int slot)
    {
        if (Raid[slot] is { } actor && _naurAssignments.TryGetValue(actor.InstanceID, out var assignment))
        {
            return [new(assignment.Position.X, assignment.Position.Y)];
        }

        var icon = _playerIcons[slot];
        if (icon == 0)
        {
            return [];
        }

        if (_config.P5HeavensflamePositions == DSW2Config.P5HeavensflameStrategy.NAUR)
        {
            return [];
        }
        // LPDU: circles on E/W cleanses, triangles on SE/NW, crosses on N/S, squares on SW/NE.
        var center = Arena.Center;
        var angle = Angle.FromDirection(_relSouth) + 135f.Degrees() - icon * 45f.Degrees();
        var offset = _tetherBreakDistance * 0.5f * angle.ToDirection();
        var hints = new List<WPos>(2);
        switch (icon)
        {
            case 1: // circle - show two cleanses closest to E and W
                hints.Add(ClosestCleanse(center + offset));
                hints.Add(ClosestCleanse(center - offset));
                break;
            case 2: // triangle/square - doom to closest cleanse to SE/SW, otherwise opposite
            case 4:
                var cleanseSpot = ClosestCleanse(center + offset);
                hints.Add(_dooms[slot] ? cleanseSpot : center - (cleanseSpot - center));
                break;
            case 3: // cross - show two spots to N and S
                hints.Add(center + offset);
                hints.Add(center - offset);
                break;
        }
        return hints;
    }

    private WPos ClosestCleanse(WPos p)
    {
        var best = p;
        var bestDistSq = float.MaxValue;
        for (var i = 0; i < _cleanses.Count; ++i)
        {
            var distSq = (_cleanses[i] - p).LengthSq();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = _cleanses[i];
            }
        }
        return best;
    }
}

sealed class P5DeathOfTheHeavensMeteorCircle(BossModule module) : Components.Adds(module, (uint)OID.MeteorCircle);

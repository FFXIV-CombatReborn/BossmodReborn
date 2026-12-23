namespace BossMod.Dawntrail.Ultimate.FRU;

// TODO: more positioning options?..
sealed class P1FallOfFaith(BossModule module) : Components.CastCounter(module, default)
{
    private readonly FRUConfig _config = Service.Config.Get<FRUConfig>();
    private readonly int[] _playerOrder = new int[PartyState.MaxPartySize]; // 0 if not assigned, 1-4 if tethered, 5-8 for conga help order (5/6 help group 1, 7/8 help group 2)
    private readonly List<Actor> _tetherTargets = [];
    private readonly List<Actor> _currentBaiters = [];
    private readonly List<(AOEShapeCone shape, WPos origin, Angle dir)> _baitsBuffer = [];
    private BitMask _fireTethers; // bit i is set if i'th tether is fire
    private int _numFetters;
    private DateTime _minHelpMove; // we want conga members to start moving with a slight delay
    private readonly List<DateTime> _baitActivations = [];

    private static readonly AOEShapeCone _shapeFire = new(60f, 45f.Degrees());
    private static readonly AOEShapeCone _shapeLightning = new(60f, 60f.Degrees());

    public override void Update()
    {
        _currentBaiters.Clear();
        if (_tetherTargets.Count == 4 && NumCasts < _tetherTargets.Count)
        {
            var nextSource = _tetherTargets[NumCasts];
            var numBaiters = _fireTethers[NumCasts] ? 1 : 3;
            var party = Raid.WithoutSlot(false, true, true);
            for (var i = 0; i < party.Length; ++i)
            {
                var p = party[i];
                if (p != nextSource)
                {
                    _currentBaiters.Add(p);
                }
            }
            var origin = nextSource.Position;
            _currentBaiters.Sort((a, b) => (a.Position - origin).LengthSq().CompareTo((b.Position - origin).LengthSq()));
            if (_currentBaiters.Count > numBaiters)
            {
                _currentBaiters.RemoveRange(numBaiters, _currentBaiters.Count - numBaiters);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var order = _playerOrder[slot];
        if (order > 4)
        {
            hints.Add($"Help group {(order < 7 ? 1 : 2)}", false);
        }
        else if (order > 0)
        {
            hints.Add($"Order: {order}", false);
        }

        if (_config.UseNAUR && order > 0)
        {
            var side = IsGroupEven(order) ? "E" : "W";
            hints.Add(order <= 4
                ? $"NAUR: tether {order}, {side}; middle bait for the other tether on your side"
                : $"NAUR: fill {side}; lightning: {(order is 5 or 8 ? "N" : "S")} bait, fire: stack behind tether", false);
        }

        foreach (var bait in ActiveBaits(slot, actor, true))
        {
            if (bait.shape.Check(actor.Position, bait.origin, bait.dir))
            {
                hints.Add("GTFO from baited aoe!");
                break;
            }
        }
        // TODO: hint if actor is baiter while it's not his turn?
        // TODO: hint if actor is clipping others?
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_tetherTargets.Count > NumCasts)
        {
            var sb = new StringBuilder();
            for (var i = NumCasts; i < _tetherTargets.Count; ++i)
            {
                if (i > NumCasts)
                {
                    sb.Append(" -> ");
                }

                sb.Append(_fireTethers[i] ? "Fire" : "Lightning");
            }
            hints.Add(sb.ToString());
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (NumCasts < _tetherTargets.Count && NumCasts < _baitActivations.Count)
        {
            hints.AddPredictedDamage(NextBaitedPlayers(), _baitActivations[NumCasts]);
        }

        var baitOrder = NextAssignedBaitOrder(slot);
        if (baitOrder == 0 || _playerOrder[slot] >= 5 && WorldState.CurrentTime < _minHelpMove)
        {
            return;
        }

        var dest = TetherSpot(baitOrder);
        if (_playerOrder[slot] != baitOrder)
        {
            dest += BaitOffset(_playerOrder[slot], _fireTethers[baitOrder - 1]);
        }

        hints.AddForbiddenZone(new SDPrecisePosition(dest, new(0, 1), Arena.Bounds.MapResolution, actor.Position, 0.1f));
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        // if player should bait, highlight source and other assistants
        var source = AssignedBaitSource(pcSlot);
        return source == player ? PlayerPriority.Danger : source != null && source == AssignedBaitSource(playerSlot) ? PlayerPriority.Interesting : PlayerPriority.Normal;
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        foreach (var bait in ActiveBaits(pcSlot, pc, true))
        {
            bait.shape.Draw(Arena, bait.origin, bait.dir, Colors.AOE);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var bait in ActiveBaits(pcSlot, pc, false))
        {
            bait.shape.Outline(Arena, bait.origin, bait.dir, _fireTethers[NumCasts] ? Colors.Safe : Colors.Danger);
        }

        var baitOrder = NextAssignedBaitOrder(pcSlot);
        if (baitOrder > 0)
        {
            var tetherSpot = TetherSpot(baitOrder);
            var isBaiter = _playerOrder[pcSlot] == baitOrder;
            Arena.ZoneCircleOutline(tetherSpot, 1, isBaiter ? Colors.Safe : Colors.Danger);
            if (!isBaiter)
            {
                var offset = BaitOffset(_playerOrder[pcSlot], _fireTethers[baitOrder - 1]);
                if (offset != default)
                {
                    Arena.ZoneCircleOutline(tetherSpot + offset, 1f, Colors.Safe);
                }
            }
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        var id = tether.ID;
        if (id is (uint)TetherID.Fire or (uint)TetherID.Lightning)
        {
            _fireTethers[_tetherTargets.Count] = id == (uint)TetherID.Fire;

            var target = WorldState.Actors.Find(tether.Target);
            if (target != null)
            {
                _tetherTargets.Add(target);
            }

            var slot = Raid.FindSlot(tether.Target);
            if (slot >= 0)
            {
                _playerOrder[slot] = _tetherTargets.Count;
            }

            if (_tetherTargets.Count == 4)
            {
                InitAssignments();
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FloatingFetters:
                ++_numFetters;
                break;
            case (uint)AID.FallOfFaithSinsmite:
            case (uint)AID.FallOfFaithSinblaze:
                ++NumCasts;
                break;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FallOfFaithFire or (uint)AID.FallOfFaithLightning)
        {
            _baitActivations.Add(Module.CastFinishAt(spell, 4.05d));
        }
    }

    private BitMask NextBaitedPlayers()
    {
        var source = _tetherTargets[NumCasts];
        var fire = _fireTethers[NumCasts];
        BitMask mask = default;
        foreach (var (slot, player) in Raid.WithSlot(false, true, true))
        {
            var hit = player == source || _currentBaiters.Contains(player);
            if (!hit && fire && _currentBaiters.Count != 0)
            {
                hit = _shapeFire.Check(player.Position, source.Position, Angle.FromDirection(_currentBaiters[0].Position - source.Position));
            }

            if (hit)
            {
                mask.Set(slot);
            }
        }
        return mask;
    }

    private void InitAssignments()
    {
        List<(int slot, int prio)> conga = [];
        foreach (var (slot, group) in _config.FallOfFaithAssignment.Resolve(Raid))
        {
            if (_playerOrder[slot] == 0)
            {
                conga.Add((slot, group));
            }
        }

        if (conga.Count != 4)
        {
            return; // no assignments
        }

        conga.Sort(static (a, b) => a.prio.CompareTo(b.prio));
        var count = conga.Count;
        for (var i = 0; i < count; ++i)
        {
            _playerOrder[conga[i].slot] = i + 5;
        }

        _minHelpMove = WorldState.FutureTime(1d);
    }

    private static bool IsGroupEven(int order) => order is 2 or 4 or 7 or 8;

    private int NextAssignedBaitOrder(int slot)
    {
        var order = _playerOrder[slot];
        if (order == 0)
        {
            return 0;
        }

        var nextCast = IsGroupEven(order) ? 1 : 0;
        if (NumCasts > nextCast)
        {
            nextCast += 2; // first bait is done
        }

        return NumCasts <= nextCast && nextCast < _tetherTargets.Count ? nextCast + 1 : 0;
    }

    private Actor? AssignedBaitSource(int slot)
    {
        var order = NextAssignedBaitOrder(slot);
        return order > 0 ? _tetherTargets[order - 1] : null;
    }

    private WDir GroupDirection(int order)
    {
        if (order == 0)
        {
            return default;
        }

        var dir = _config.FallOfFaithEW ? 90f.Degrees() : default;
        if (!IsGroupEven(order))
        {
            dir -= 180f.Degrees();
        }

        return dir.ToDirection();
    }

    // note: if target is fettered, it can no longer move
    private WPos TetherSpot(int order) => order <= _numFetters ? _tetherTargets[order - 1].Position : Arena.Center + 5.5f * GroupDirection(order);

    private WDir CenterBaitOffset(int order) => GroupDirection(order) * 2;

    private WDir ProteanBaitOffset(int order)
    {
        if (order < 5)
        {
            return default;
        }

        WDir dir = _config.FallOfFaithEW ? new(0, -1) : new(1, 0);
        return (order is 5 or 8 ? 2 : -2) * dir;
    }

    private WDir BaitOffset(int order, bool fire) => order == 0 ? default : order < 5 || fire ? CenterBaitOffset(order) : ProteanBaitOffset(order);

    private bool ShouldBeBaiting(int slot)
    {
        var order = _playerOrder[slot];
        if (order == 0)
        {
            return true; // if there are no assignments, we don't actually know whether player should be baiting...
        }

        var nextBaitsEven = (NumCasts & 1) != 0;
        return IsGroupEven(order) == nextBaitsEven;
    }

    private List<(AOEShapeCone shape, WPos origin, Angle dir)> ActiveBaits(int slot, Actor actor, bool wantDangerous)
    {
        _baitsBuffer.Clear();
        if (_tetherTargets.Count < 4 || NumCasts >= _tetherTargets.Count)
        {
            return _baitsBuffer;
        }

        var isFire = _fireTethers[NumCasts];
        var shouldBait = ShouldBeBaiting(slot);
        var source = _tetherTargets[NumCasts];
        foreach (var target in _currentBaiters)
        {
            // if we shouldn't be baiting - all baits are dangerous, otherwise only other proteans are dangerous
            var dangerous = !shouldBait || !isFire && target != actor;
            if (dangerous == wantDangerous)
            {
                _baitsBuffer.Add((isFire ? _shapeFire : _shapeLightning, source.Position, Angle.FromDirection(target.Position - source.Position)));
            }
        }
        return _baitsBuffer;
    }
}

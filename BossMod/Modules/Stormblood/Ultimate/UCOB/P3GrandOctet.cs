namespace BossMod.Stormblood.Ultimate.UCOB;

sealed class P3GrandOctet(BossModule module) : Components.GenericAOEs(module)
{
    public List<Actor> Casters = [];
    private Actor? _nael;
    public Actor? Twintania;
    private Actor? _baha;
    public List<AOEInstance> AOEs = [];
    public int DiveOrder; // 0 if not yet known, +1 if CCW, -1 if CW
    private WPos _initialSafespot;
    public readonly int[] BaitOrder = new int[PartyState.MaxPartySize];
    public int NumBaitsAssigned = 1; // reserve for lunar dive

    private readonly List<WPos> _towers = new(4);
    private BitMask _stackers;

    private readonly AOEShapeRect _shapeNaelTwin = new(63.96f, 4f);
    private readonly AOEShapeRect _shapeBahamut = new(64.2f, 6f);
    private readonly AOEShapeRect _shapeDrake = new(52f, 10f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(AOEs);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (BaitOrder[slot] >= NextBaitOrder)
        {
            hints.Add($"Bait {BaitOrder[slot]}", false);
        }
        base.AddHints(slot, actor, hints);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (DiveOrder != 0)
        {
            hints.Add($"Move {(DiveOrder < 0 ? "CW" : "CCW")}");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        // before nael has picked a target, everyone stand mid
        if (NumCasts == 0 && AOEs.Count == 0)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 1f));
            return;
        }

        if (DiveOrder == 0)
        {
            return;
        }

        WPos? baitSource = null;
        var order = BaitOrder[slot];
        if (order >= NextBaitOrder && order <= Casters.Count)
        {
            // bait impending
            baitSource = Casters[order - 1].Position;
        }
        else if (order == 0 && NumBaitsAssigned == 6)
        {
            // one unassigned player gets bahamut
            baitSource = _baha?.Position;
        }
        else if (order > 0 && order < NextBaitOrder)
        {
            // bait done, go back to mid so we can easily move to stack spot
            hints.GoalZones.Add(AIHints.GoalSingleTarget(Arena.Center, 5f));
            return;
        }

        if (baitSource is not { } source)
        {
            return;
        }

        var ctr = Arena.Center;
        var baitAngle = (source - ctr).ToAngle();

        // twin bait can stand relatively close so that they have the most time to get to the tower or to the stack destination
        if (order == 8)
        {
            if (NumCasts < 7)
            {
                // baha dive might cover our spot
                hints.GoalZones.Add(AIHints.GoalProximity(source, 20f, 5f));
                return;
            }

            baitAngle += (DiveOrder * 15f).Degrees();
            var closeBait = ctr + baitAngle.ToDirection() * 21.5f;

            var countT = _towers.Count;
            if (_stackers.Any() && !_stackers[slot] && countT != 0)
            {
                // if not stacking, the plan is to preposition as close to our desired tower as possible, ensuring that nobody else's tower gets hit by twin
                var myTower = _towers[0];
                var minDistSq = float.MaxValue;
                for (var i = 0; i < countT; ++i)
                {
                    var t = _towers[i];
                    var toTower = t - source;
                    hints.AddForbiddenZone(new SDCone(source, 100f, toTower.ToAngle(), MathF.Atan2(7f, toTower.Length()).Radians()));
                    var distSq = (t - closeBait).LengthSq();
                    if (distSq < minDistSq)
                    {
                        minDistSq = distSq;
                        myTower = t;
                    }
                }
                // additionally make sure we hide on the correct side of the arena, since the stackers are using the other side
                hints.AddForbiddenZone(new SDHalfPlane(source, baitAngle.ToDirection().Rotate((90f * DiveOrder).Degrees())));
                hints.GoalZones.Add(AIHints.GoalProximity(myTower, 20f, 5f));
            }
            else
            {
                // exact position isn't that important, but since we already use this one for tower assignments, just stand there
                hints.PathfindMapBounds = UCOB.PathfindHugBorderBounds;
                hints.AddForbiddenZone(new SDPrecisePosition(closeBait, new(0f, 1f), 0.5f, actor.Position, 0.1f));
            }
            return;
        }

        // drake/bahamut baits: go to the edge slightly ahead (in dive direction) of the source
        baitAngle += (DiveOrder * 34f).Degrees(); // approximation
        var goalEdge = AIHints.GoalProximity(ctr + baitAngle.ToDirection() * 22f, 20f, 5f);
        hints.GoalZones.Add(p => p.InCircle(ctr, 19f) ? 0f : goalEdge(p));
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        // draw safespot
        if (NumCasts == 0 && AOEs.Count <= 1 && _initialSafespot != default)
        {
            Arena.ZoneCircleOutline(_initialSafespot, 1f, Colors.Safe);
        }

        // draw bait
        var order = BaitOrder[pcSlot];
        if (order >= NextBaitOrder && order <= Casters.Count)
        {
            var source = Casters[order - 1];
            Arena.Actor(source, Colors.Object, true, true);
            BaitShape(order).Outline(Arena, source.Position, Angle.FromDirection(pc.Position - source.Position));
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.Firehorn or (uint)OID.Iceclaw or (uint)OID.Thunderwing or (uint)OID.TailOfDarkness or (uint)OID.FangOfLight)
        {
            Casters.Add(actor);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var shape = CastShape(spell.Action);
        if (shape != null)
        {
            AOEs.Add(new(shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
        else if (spell.Action.ID == (uint)AID.MegaflareTower)
        {
            _towers.Add(spell.LocXZ);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        var shape = CastShape(spell.Action);
        if (shape != null)
        {
            var id = caster.InstanceID;
            ++NumCasts;
            var aoes = CollectionsMarshal.AsSpan(AOEs);
            for (var i = 0; i < aoes.Length; ++i)
            {
                ref var aoe = ref aoes[i];
                if (aoe.ActorID == id)
                {
                    AOEs.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0)
        {
            return;
        }

        switch (iconID)
        {
            case (uint)IconID.LunarDive: // this happens at the same time (so arbitrary order) as first cauterize
                BaitOrder[slot] = 1;
                break;
            case (uint)IconID.Cauterize:
                BaitOrder[slot] = ++NumBaitsAssigned;
                break;
            case (uint)IconID.MegaflareDive:
                BaitOrder[slot] = ++NumBaitsAssigned;
                if (NumBaitsAssigned == 7)
                {
                    var len = BaitOrder.Length;
                    for (var i = 0; i < len; ++i)
                    {
                        if (BaitOrder[i] == 0)
                        {
                            BaitOrder[i] = 8; // twintania bait
                        }
                    }
                }
                break;
            case (uint)IconID.MegaflareStack:
                _stackers.Set(slot);
                break;
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        var oid = actor.OID;
        if (oid == (uint)OID.NaelDeusDarnus && id == 0x1E43)
        {
            _nael = actor;
            InitIfReady();
        }
        else if (oid == (uint)OID.Twintania && id == 0x1E44)
        {
            Twintania = actor;
            InitIfReady();
        }
        else if (oid == (uint)OID.BahamutPrime && id == 0x1E43)
        {
            _baha = actor;
            InitIfReady();
        }
    }

    private void InitIfReady()
    {
        if (_nael == null || Twintania == null || _baha == null)
        {
            return;
        }

        // at this point NextCasters should contain 5 drakes, order is not yet known
        var center = Arena.Center;
        var dirToNael = Angle.FromDirection(_nael.Position - center);
        var dirToBaha = Angle.FromDirection(_baha.Position - center);

        // bahamut on cardinal => CCW dive order
        // bahamut on intercardinal => CW dive order
        var bahamutIntercardinal = ((int)MathF.Round(dirToBaha.Deg / 45f) & 1) != 0;
        DiveOrder = bahamutIntercardinal ? -1 : +1;

        var count = Casters.Count;
        var orders = new float[count];
        for (var i = 0; i < count; ++i)
        {
            var c = Casters[i];
            orders[i] = DiveOrder * CCWDirection(Angle.FromDirection(c.Position - center), dirToBaha);
        }

        MemoryExtensions.Sort(orders, Casters.AsSpan());
        Casters.Insert(0, _nael);
        Casters.Add(_baha);
        Casters.Add(Twintania);

        // safespot is opposite of bahamut; if nael is there - adjusted 45 degrees
        var dirToSafespot = dirToBaha + 180f.Degrees();
        if (dirToSafespot.AlmostEqual(dirToNael, 0.1f))
        {
            dirToSafespot += DiveOrder * 45f.Degrees();
        }
        _initialSafespot = center + 20f * dirToSafespot.ToDirection();
    }

    private float CCWDirection(Angle direction, Angle reference)
    {
        var ccwDist = (direction - reference).Normalized().Deg;
        if (ccwDist < -5f)
        {
            ccwDist += 360f;
        }
        return ccwDist;
    }

    private int NextBaitOrder => AOEs.Count + NumCasts + 1;
    private AOEShapeRect BaitShape(int order) => order switch
    {
        1 or 8 => _shapeNaelTwin,
        7 => _shapeBahamut,
        _ => _shapeDrake
    };

    private AOEShapeRect? CastShape(ActionID aid) => aid.ID switch
    {
        (uint)AID.Cauterize1 => _shapeDrake,
        (uint)AID.Cauterize2 => _shapeDrake,
        (uint)AID.Cauterize3 => _shapeDrake,
        (uint)AID.Cauterize4 => _shapeDrake,
        (uint)AID.Cauterize5 => _shapeDrake,
        (uint)AID.LunarDive => _shapeNaelTwin,
        (uint)AID.TwistingDive => _shapeNaelTwin,
        (uint)AID.MegaflareDive => _shapeBahamut,
        _ => null
    };
}

// grand octet towers: the four non-stackers each take the tower assigned by quickmarch order (instance id as fallback); twintania baiter takes the one closest to their bait spot
sealed class P3GrandOctetTower : Components.CastTowers
{
    private readonly P3GrandOctet? _octet;
    private BitMask _stackTargets;
    private bool _assigned;
    private readonly int[] _qmtOrder = Utils.MakeArray(PartyState.MaxPartySize, -1);
    private readonly List<(int slot, ulong key)> _allowed = new(PartyState.MaxPartySize);

    public P3GrandOctetTower(BossModule module) : base(module, (uint)AID.MegaflareTower, 3f)
    {
        EnableHints = false;
        _octet = module.FindComponent<P3GrandOctet>();
        var assignments = Service.Config.Get<UCOBConfig>().P3QuickmarchTrioAssignments.Resolve(Raid);
        var count = assignments.Count;
        for (var i = 0; i < count; ++i)
        {
            var (slot, group) = assignments[i];
            _qmtOrder[slot] = group;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            var towers = CollectionsMarshal.AsSpan(Towers);
            ref var t = ref towers[^1];
            t.ForbiddenSoakers |= _stackTargets;
            AssignTowers();
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MegaflareStack)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot < 0)
            {
                return;
            }
            _stackTargets.Set(slot);
            var towers = CollectionsMarshal.AsSpan(Towers);
            for (var i = 0; i < towers.Length; ++i)
            {
                towers[i].ForbiddenSoakers.Set(slot);
            }
            AssignTowers();
        }
    }

    private void AssignTowers()
    {
        if (_assigned || _stackTargets.NumSetBits() != 4 || _octet?.Twintania is not { } twin || Towers.Count != 4)
        {
            return;
        }

        var twinAngle = (twin.Position - Arena.Center).ToAngle();
        var twinBaiterPos = Arena.Center + (twinAngle + (_octet.DiveOrder * 15f).Degrees()).ToDirection() * 21.5f;
        Towers.Sort((a, b) => (a.Position - twinBaiterPos).LengthSq().CompareTo((b.Position - twinBaiterPos).LengthSq()));

        // non-stackers ordered by quickmarch assignment, twintania baiter first
        _allowed.Clear();
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (_stackTargets[slot])
            {
                continue;
            }
            var key = _octet.BaitOrder[slot] == 8 ? 0ul : _qmtOrder[slot] >= 0 ? 1ul + (ulong)_qmtOrder[slot] : p.InstanceID;
            _allowed.Add((slot, key));
        }
        if (_allowed.Count < 4)
        {
            return;
        }
        _allowed.Sort(static (a, b) => a.key.CompareTo(b.key));

        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < 4; ++i)
        {
            towers[i].ForbiddenSoakers = ~BitMask.Build(_allowed[i].slot);
        }
        _assigned = true;
    }
}

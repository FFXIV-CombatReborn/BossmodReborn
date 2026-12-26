namespace BossMod.Dawntrail.Savage.M12SLindwurm;

using static PartyRolesConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly List<WPos> _bursts = [with(6)];
    private readonly WDir[] _quadrants = new WDir[4];
    private readonly float[] _clearance = new float[4];
    private float _reachSide = 1f;
    private BitMask _curtainSpread;
    private BitMask _leftCoil;

    private static readonly WDir[] _act1Puddles = [new(-13f, -12.2f), new(-7f, -12.2f), new(-0.8f, -12.2f), new(0f, -6.5f)];
    private static readonly WDir[] _act1Spread = [new(4.4f, -14f), new(8f, -6.4f), new(15.7f, 0f), new(8.8f, 8.8f)];
    private static readonly WDir[] _act1Stack = [new(14.1f, -13.6f), new(15.9f, -13.5f), new(17.2f, -12.3f), new(17.3f, -10.6f)];
    private static readonly WDir[] _cardinalBuster = [new(-9.3f, -14.4f), new(9.3f, -14.4f), new(-4.2f, 0f), new(3.9f, 0f), new(-1f, -9.5f), new(1f, -9.5f), new(-11f, 0f), new(11f, 0f)];
    private static readonly WDir[] _cardinalBaits = [new(-0.5f, -6.4f), new(0.5f, -6.4f), new(-9f, -0.2f), new(9.5f, -0.2f), new(-9.2f, -11.2f), new(9.2f, -11.2f), new(-18.9f, 0f), new(18.8f, 0f)];
    private static readonly WDir[] _intercardBuster = [new(-9f, -5f), new(9f, -5f), new(-1.9f, 1.8f), new(1.9f, 1.8f), new(-14.2f, -12.4f), new(14.2f, -12.4f), new(-14.2f, 12.4f), new(14.2f, 12.4f)];
    private static readonly WDir[] _intercardBaits = [new(-0.4f, 0f), new(0.4f, 0f), new(-8.8f, 0f), new(8.8f, 0f), new(-14.2f, -12.4f), new(14.2f, -12.4f), new(-14.2f, 12.4f), new(14.2f, 12.4f)];
    private static readonly WDir[] _cardinalPuddles = [new(-9.1f, -14.2f), new(-1.3f, -14.2f), new(6.1f, -14.2f), new(8.7f, -7.2f), new(0.4f, -6.2f)];
    private static readonly WDir[] _intercardPuddles = [new(-5.5f, -3.6f), new(-5.5f, -12.3f), new(-13.4f, -13.5f), new(-13.8f, -5.9f), new(-6.5f, -4.1f)];
    private static readonly WDir[] _cardinalSafe = [new(3.6f, -14f), new(8.4f, -6.6f), new(15.4f, 0f), new(8.5f, 6.2f)];
    private static readonly WDir[] _cardinalSoak = [new(-8.5f, -13.9f), new(-5.4f, -5.3f), new(0.2f, 1.6f), new(-4.7f, 9.5f)];
    private static readonly WDir[] _intercardSafe = [new(5.7f, -14.2f), new(14.1f, -9f), new(5.7f, 14.2f), new(14f, 8.8f)];
    private static readonly WDir[] _intercardSoak = [new(0f, -4.3f), new(7f, 0f), new(0f, 4.3f), new(-7.2f, 0f)];
    private static readonly WDir[] _chainRows = [new(19f, -14f), new(19f, -6f), new(19f, 4.1f), new(19f, 14f)];
    private static readonly WDir[] _slaughterSpread = [new(11.1f, -13.9f), new(12f, -6.3f), new(19f, -13.9f), new(18.9f, -6.1f)];
    private static readonly string[] _corners = ["northwest", "northeast", "southwest", "southeast"];

    protected override bool Enabled => _config.UseWTFDIG;

    private static int Row(Assignment assignment) => (int)assignment & 3;

    private static WDir Flip(WDir offset, float side) => new(side * offset.X, offset.Z);

    private static string East(float side) => side < 0f ? "west" : "east";

    public override void Update()
    {
        if (Module.FindComponent<RavenousReach>() is { Active: true } reach)
        {
            _reachSide = reach.SafeSide;
        }
        _curtainSpread = Module.FindComponent<CurtainCallSpread>() is { } curtain ? curtain.Safe : default;
        if (Module.FindComponent<CruelCoil>() == null)
        {
            _leftCoil = default;
        }

        var bursts = Module.FindComponent<Burst>() is { } burst ? burst.ActiveAOEs(0, Module.PrimaryActor) : [];
        if (bursts.Length == _bursts.Count)
        {
            return;
        }
        _bursts.Clear();
        var len = bursts.Length;
        for (var i = 0; i < len; ++i)
        {
            _bursts.Add(bursts[i].Origin);
        }
        for (var i = 0; i < 4 && len != 0; ++i)
        {
            FindSafest(i);
        }
    }

    private void FindSafest(int quadrant)
    {
        var signX = (quadrant & 1) == 0 ? -1f : 1f;
        var signZ = quadrant < 2 ? -1f : 1f;
        var best = float.MinValue;
        for (var x = 1f; x < 19.5f; x += 0.5f)
        {
            for (var z = 0f; z < 14.5f; z += 0.5f)
            {
                var offset = new WDir(signX * x, signZ * z);
                var clearance = BurstClearance(Arena.Center + offset);
                if (clearance > best)
                {
                    best = clearance;
                    _quadrants[quadrant] = offset;
                }
            }
        }
        _clearance[quadrant] = best;
    }

    private float BurstClearance(WPos position)
    {
        var clearance = 3f;
        var count = _bursts.Count;
        for (var i = 0; i < count; ++i)
        {
            clearance = Math.Min(clearance, (position - _bursts[i]).Length() - 12f);
        }
        return clearance;
    }

    protected override string Resolve(int slot, Actor actor, Assignment assignment)
    {
        if (Module.FindComponent<MortalSlayer>() is { } slayer)
        {
            return ResolveSlayer(assignment, slayer);
        }
        if (Module.FindComponent<Act1Assignments>() is { } act1)
        {
            return ResolveAct1(slot, actor, assignment, act1);
        }
        if (Module.FindComponent<VisceralBurst>() != null)
        {
            return ResolveAct1Busters(assignment);
        }
        if (Module.FindComponent<Act2Assignments>() is { } act2)
        {
            return ResolveAct2(slot, actor, act2);
        }
        if (Module.FindComponent<MetamitosisPreview>() is { } towers)
        {
            return ResolvePlatforms(slot, assignment, towers);
        }
        if (Module.FindComponent<SplitScourge>() is { } scourge)
        {
            return ResolveSnakeBusters(assignment, scourge);
        }
        if (Module.FindComponent<VenomousScourge>() != null)
        {
            var baits = Cardinals ? _cardinalBaits : _intercardBaits;
            AddSpot(baits[(int)assignment]);
            return IsTank(assignment) ? "stay in the middle" : $"bait the {(IsGroup1(assignment) ? "west" : "east")} AOE";
        }
        if (Module.FindComponent<RavenousReach>() != null)
        {
            return ResolveCurtainCall(slot, actor, assignment);
        }
        if (Module.FindComponent<CurtainCallChains>() is { } chains)
        {
            return ResolveCurtainChains(slot, assignment, chains);
        }
        if (Module.FindComponent<ArmCounter>() != null)
        {
            return ResolveSlaughtershed(slot, assignment);
        }
        return "";
    }

    private bool Cardinals => Module.FindComponent<BringDownTheHouse>()?.Safe != BringDownTheHouse.Pattern.Intercardinals;

    private string ResolveSlayer(Assignment assignment, MortalSlayer slayer)
    {
        var conga = _config.WTFDIGMortalSlayer == M12SLindwurmConfig.WTFDIGMortal.Toxic;
        var pair = slayer.CurrentPair * 2;
        var count = slayer.Orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (slayer.Soaker(i, conga) != assignment)
            {
                continue;
            }
            var orb = slayer.Orbs[i];
            var side = orb.West ? -1f : 1f;
            if (i < pair)
            {
                AddSpot(new WDir(4f * side, -1.5f));
                return "orb done, stay back";
            }
            if (i >= pair + 2 || (i ^ 1) >= count)
            {
                AddSpot(new WDir(4f * side, -1.5f));
                return $"wait {East(side)}, orbs {i / 2 + 1} are yours";
            }
            var shared = slayer.Orbs[i ^ 1].West == orb.West;
            var far = (i & 1) != 0;
            AddSpot(new WDir(side * (shared ? far ? 9.4f : 2.4f : 5.4f), -10.6f));
            return $"take the {(orb.Tank ? "purple" : "green")} orb {East(side)}{(shared ? far ? ", second closest to the boss" : ", closest to the boss" : "")}";
        }
        AddSpot(new WDir(0f, -1.5f));
        return "wait back for your orb";
    }

    private string ResolveAct1(int slot, Actor actor, Assignment assignment, Act1Assignments act1)
    {
        var puddles = Module.FindComponent<PhagocyteSpotlight>();
        if (puddles != null && puddles.NumBaits < 4)
        {
            AddSpot(_act1Puddles[puddles.NumBaits]);
            return puddles.NumBaits switch
            {
                0 => "stack northwest, bait puddles",
                1 or 2 => "bait puddles, move towards A",
                _ => "bait the last puddle towards the middle"
            };
        }
        if (!act1.Assigned)
        {
            return "";
        }
        var spread = act1.Spreads[slot];
        AddSpot(NearestSafe(Arena.Center + Flip((spread ? _act1Spread : _act1Stack)[Row(assignment)], _reachSide), slot, actor, 0.5f, puddles));
        return $"behind the head {East(_reachSide)}, {(spread ? "spread" : "stack")}, cone out";
    }

    private string ResolveAct1Busters(Assignment assignment)
    {
        var tank = IsTank(assignment);
        var side = tank ? -_reachSide : _reachSide;
        var north = side < 0f ? 0 : 1;
        if (_bursts.Count == 0 && (Module.FindComponent<Burst>() != null || _quadrants[north] == default))
        {
            AddSpot(new WDir(18f * side, -6f));
        }
        else
        {
            var best = _clearance[north] >= Math.Min(_clearance[north + 2], 1.5f) ? north : north + 2;
            AddSpot(_quadrants[best]);
        }
        return tank ? $"take the tankbuster {East(side)}" : $"party stack {East(side)}";
    }

    private string ResolveAct2(int slot, Actor actor, Act2Assignments act2)
    {
        if (!act2.Assigned(slot))
        {
            AddSpot(default(WDir));
            return "";
        }
        var alpha = act2.Alpha[slot];
        var order = act2.Order[slot];
        var towerOrder = Act2Assignments.TowerOrder(order);
        var coil = Module.FindComponent<CruelCoil>();
        var chains = Module.FindComponent<CellChains>();
        var towers = Module.FindComponent<RoilingMass>();
        if (coil == null || chains == null || towers == null)
        {
            return "";
        }

        if (chains.Chained(slot))
        {
            if (coil.Gap is { } gap)
            {
                AddSpot(chains.BreakSpot(gap, alpha));
            }
            return alpha ? "run out to break the chain" : "stay inside opposite of the exit, break the chain";
        }

        if (!alpha && Module.FindComponent<Constrictor>()?.ActiveAOEs(slot, actor).Length > 0)
        {
            return LeaveCoil(slot, actor, coil, chains);
        }

        var towerDone = (alpha ? towers.BlobCasts : towers.ChainCasts) >= towerOrder;
        var broken = chains.Broken(slot);
        if (alpha && broken && !Outside(slot, actor))
        {
            return LeaveCoil(slot, actor, coil, chains);
        }
        var towerName = $"{(alpha ? "blob" : "chain")} tower {towerOrder}";
        if (!towerDone && (broken || chains.NumChains >= towerOrder) && towers.TowerFor(slot) is { } tower)
        {
            AddSpot(tower.Position);
            return $"take {towerName}";
        }
        if (!broken || !alpha && (!towerDone || chains.NumChains < 4 || !chains.AllBroken))
        {
            AddSpot(default(WDir));
            return broken ? towerDone ? "stay middle" : $"stay middle, then {towerName}" : towerDone || chains.NumChains >= order ? $"stay middle for chain {order}" : $"stay middle, chain {order}, {towerName}";
        }
        if (!alpha)
        {
            return LeaveCoil(slot, actor, coil, chains);
        }
        AddSpot(RestSpot(actorBlob: order <= 2 ? towers.BlobPosition(towerOrder) : null, towers.BlobPosition(3), towers.BlobPosition(4)));
        return "stay outside";
    }

    private bool Outside(int slot, Actor actor)
    {
        var distance = (actor.Position - Arena.Center).LengthSq();
        if (distance > 190f)
        {
            _leftCoil.Set(slot);
        }
        else if (distance < 100f)
        {
            _leftCoil.Clear(slot);
        }
        return _leftCoil[slot];
    }

    private string LeaveCoil(int slot, Actor actor, CruelCoil coil, CellChains chains)
    {
        if (Outside(slot, actor))
        {
            return "stay outside of the coil";
        }
        if (coil.Gap is { } gap && chains.BreakSpot(gap, true) is var exit && (exit - actor.Position).Length() < 6d * (coil.NextHit - WorldState.CurrentTime).TotalSeconds)
        {
            AddSpot(exit);
            return "run out of the coil";
        }
        AddSpot(default(WDir));
        return "wait for the opening, then run out of the coil";
    }

    private WPos RestSpot(WPos? actorBlob, WPos? blob3, WPos? blob4)
    {
        if (actorBlob is { } blob)
        {
            return blob;
        }
        var west = blob3 is { } b3 && b3.Z < 100f ? b3.X > 100f : blob4 is { } b4 && b4.Z < 100f ? b4.X > 100f : true;
        return Arena.Center + new WDir(west ? -12.5f : 12.5f, -9f);
    }

    private string ResolvePlatforms(int slot, Assignment assignment, MetamitosisPreview towers)
    {
        var house = Module.FindComponent<BringDownTheHouse>();
        var direction = towers.Directions[slot];
        if (house == null || house.Safe == BringDownTheHouse.Pattern.None || direction == default)
        {
            return "";
        }
        var spot = MetamitosisPreview.PlatformSpot(house.Safe, direction, IsSupport(assignment));
        AddSpot(spot);
        var cardinals = house.Safe == BringDownTheHouse.Pattern.Cardinals;
        var platform = cardinals ? -direction : new WDir(direction.Z - direction.X, -direction.X - direction.Z);
        return $"{Direction(platform)} platform, {(IsSupport(assignment) ? "support" : "DPS")} corner";
    }

    private string ResolveSnakeBusters(Assignment assignment, SplitScourge scourge)
    {
        if (Module.FindComponent<BringDownTheHouse>() is { Platforms: true })
        {
            return "";
        }
        var tank = IsTank(assignment);
        if (Cardinals)
        {
            AddSpot(_cardinalBuster[(int)assignment]);
        }
        else if (tank && scourge.HeadPosition(IsGroup1(assignment)) is { } head)
        {
            var x = IsGroup1(assignment) ? 91f : 109f;
            AddSpot(new WPos(x, head.Z - Math.Abs(x - head.X)));
        }
        else
        {
            AddSpot(_intercardBuster[(int)assignment]);
        }
        return tank ? $"bait the {(IsGroup1(assignment) ? "west" : "east")} snake north" : "stay away from the snakes";
    }

    private string ResolveCurtainCall(int slot, Actor actor, Assignment assignment)
    {
        var cardinals = Cardinals;
        var puddles = Module.FindComponent<PhagocyteSpotlight>();
        if (puddles != null && puddles.NumBaits < 5)
        {
            AddSpot((cardinals ? _cardinalPuddles : _intercardPuddles)[puddles.NumBaits]);
            return cardinals ? "bait puddles along the north edge" : "bait puddles around the northwest platform";
        }
        var safe = _curtainSpread[slot];
        var spot = Arena.Center + Flip((cardinals ? safe ? _cardinalSafe : _cardinalSoak : safe ? _intercardSafe : _intercardSoak)[Row(assignment)], _reachSide);
        AddSpot(NearestSafe(spot, slot, actor, 0.5f, puddles));
        return safe ? $"spread behind the head {East(_reachSide)}" : "spread inside the cone";
    }

    private string ResolveCurtainChains(int slot, Assignment assignment, CurtainCallChains chains)
    {
        if (!chains.TethersAssigned)
        {
            AddSpot(default(WDir));
            return "stack middle for chains";
        }
        var side = IsSupport(assignment) ? -1f : 1f;
        if (chains.Chained(slot) || _bursts.Count == 0)
        {
            AddSpot(Flip(_chainRows[Row(assignment)], side));
            return $"break the chain {East(side)}";
        }
        var northWest = _clearance[0] > _clearance[1];
        var ownNorth = northWest == side < 0f;
        var corner = IsTank(assignment) || IsMelee(assignment) || ownNorth ? northWest ? 0 : 1 : northWest ? 3 : 2;
        AddSpot(_quadrants[corner]);
        return $"dodge {_corners[corner]}";
    }

    private string ResolveSlaughtershed(int slot, Assignment assignment)
    {
        if (Module.FindComponent<SlaughtershedStackSpread>() is { } stackSpread)
        {
            if (_bursts.Count == 0 || !stackSpread.Active)
            {
                AddSpot(new WDir(0f, -3f));
                return "stack middle, wait for the markers";
            }
            var side = BurstClearanceCorner(-1f) > BurstClearanceCorner(1f) ? -1f : 1f;
            if (stackSpread.SpreadTargets[slot])
            {
                AddSpot(Flip(_slaughterSpread[Row(assignment)], side));
                return $"spread in the empty corner, north{East(side)}";
            }
            AddSpot(new WDir(-18.9f * side, -13.8f));
            return $"stack in the blob corner, north{East(-side)}";
        }
        if (Module.FindComponent<Burst>() != null)
        {
            return "";
        }
        if (Module.FindComponent<SerpentineScourge>()?.NextOrigin is { } cleave)
        {
            var side = cleave.X < 100f ? 1f : -1f;
            AddSpot(new WDir(2.5f * side, -3.5f));
            return $"cleave {East(-side)}, stand {East(side)}";
        }
        if (Module.FindComponent<RaptorKnuckles>()?.NextOrigin is { } fist)
        {
            AddSpot(RaptorKnuckles.StandSpot(fist));
            return $"knockback from the {East(fist.X - 100f)}, stand next to the hand";
        }
        return "";
    }

    private float BurstClearanceCorner(float side)
    {
        var corner = Arena.Center + new WDir(19f * side, -14f);
        var closest = float.MaxValue;
        var count = _bursts.Count;
        for (var i = 0; i < count; ++i)
        {
            closest = Math.Min(closest, (corner - _bursts[i]).LengthSq());
        }
        return closest;
    }
}

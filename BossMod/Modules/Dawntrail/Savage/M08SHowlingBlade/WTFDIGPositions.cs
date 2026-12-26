namespace BossMod.Dawntrail.Savage.M08SHowlingBlade;

using static M08SHowlingBladeConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private const int South = 0;
    private const int Southwest = 1;
    private const int Northwest = 2;
    private const int Northeast = 3;
    private const int Southeast = 4;

    private readonly M08SHowlingBladeConfig _config = Service.Config.Get<M08SHowlingBladeConfig>();
    private int _breaths;
    private Angle _breath;
    private int _breathSign = 1;
    private WDir _newNorth;
    private WDir _firstSafe;
    private WDir _firstFlex;
    private WDir _secondSafe;
    private WDir _secondFlex;
    private int _tetherSide;
    private BitMask _northIslands;
    private BitMask _rays;
    private readonly float[] _rayX = new float[PartyState.MaxPartySize];
    private int _howls;
    private bool _howling;
    private int _howlPlatform = -1;

    private static readonly int[] _colors = [0, 2, 3, 1, 3, 2, 0, 1];
    private static readonly string[] _colorNames = ["red", "yellow", "blue", "purple"];
    private static readonly float[] _colorAngles = [180f, 90f, 0f, -90f];
    private static readonly float[] _clockCardinals = [180f, 0f, -90f, 90f, -90f, 0f, 180f, 90f];
    private static readonly float[] _toxicCardinals = [45f, -135f, 135f, -45f, 135f, -135f, 45f, -45f];
    private static readonly int[] _cloneSteps = [1, -2, 2, -1, 2, -2, 1, -1];
    private static readonly int[] _cloneStepsDN = [2, -2, 1, -1, 2, -2, 1, -1];
    private static readonly int[] _cloneStepsRinon = [1, -1, 2, -2, 2, -2, 1, -1];
    private static readonly int[] _conga = [0, 0, 1, 1, 3, 3, 2, 2];
    private static readonly int[] _pairs = [Southwest, Southeast, Northwest, Northeast, Southwest, Southeast, Northwest, Northeast];
    private static readonly int[] _pairsCaster = [Southwest, Southeast, Northwest, Northeast, Southwest, Northeast, Northwest, Southeast];
    private static readonly int[] _tethersWest = [Southwest, Northwest, Northeast, Southeast];
    private static readonly int[] _tethersEast = [Southeast, Northeast, Northwest, Southwest];
    private static readonly int[] _linesWest = [Northeast, Southeast, Southwest, Northwest];
    private static readonly int[] _linesEast = [Northwest, Southwest, Southeast, Northeast];
    private static readonly string[] _platforms = ["south", "southwest", "northwest", "northeast", "southeast"];
    private static readonly WDir[] _quadrants = [new(0.7071f, 0.7071f), new(-0.7071f, 0.7071f), new(0.7071f, -0.7071f), new(-0.7071f, -0.7071f)];

    protected override bool Enabled => _config.UseWTFDIG;

    private static WPos Center => new(100f, 100f);

    public override void Update()
    {
        if (Module.FindComponent<FangedCharge>() is { NumCasts: 0 } fangs)
        {
            var aoes = fangs.ActiveAOEs(0, Module.PrimaryActor);
            var len = aoes.Length;
            for (var i = 0; i < len; ++i)
            {
                var normal = aoes[i].Rotation.ToDirection().OrthoL();
                var offset = normal.Dot(aoes[i].Origin - Center);
                if (Math.Abs(offset) > 6f)
                {
                    _newNorth = offset > 0f ? normal : -normal;
                    break;
                }
            }
        }

        if (_config.UseWTFDIG && Module.FindComponent<HeavensearthSuspendedStone>() is { } stones)
        {
            stones.ExtraAISpreadThreshold = 0f;
        }

        if (Module.FindComponent<MoonbeamsBite>() is { } moonbeams)
        {
            if (moonbeams.NumCasts == 0)
            {
                var aoes = CollectionsMarshal.AsSpan(moonbeams.AOEs);
                if (aoes.Length >= 2)
                {
                    (_firstSafe, _firstFlex) = Quadrants(aoes[0], aoes[1]);
                }
                if (aoes.Length >= 4)
                {
                    (_secondSafe, _) = Quadrants(aoes[2], aoes[3]);
                    (_, _secondFlex) = Quadrants(aoes[3], aoes[2]);
                }
            }
        }
        else if (_firstSafe != default && Module.FindComponent<HeavensearthSuspendedStone>() == null)
        {
            _firstSafe = _firstFlex = _secondSafe = _secondFlex = default;
        }

        if (Module.FindComponent<TwofoldTempestTetherAOE>() is { } tempest)
        {
            if (_tetherSide == 0 && tempest.Tethers.Count != 0)
            {
                _tetherSide = tempest.Tethers[0].Player.Position.X < 100f ? -1 : 1;
            }
        }
        else
        {
            _tetherSide = 0;
        }

        if (Module.FindComponent<ProwlingGaleLast>() is { NumCasts: 0 })
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                _northIslands[i] = Raid[i] is { } player && player.Position.Z < 95f;
            }
        }

        if (Module.FindComponent<UltraviolentRay>() == null)
        {
            _rays = default;
        }

        var howling = Module.FindComponent<HowlingEight>()?.Towers is { Count: > 0 };
        if (howling && !_howling)
        {
            ++_howls;
            var tower = Module.FindComponent<HowlingEight>()!.Towers.Ref(0).Position;
            for (var i = 0; i < 5; ++i)
            {
                if (tower.InCircle(Platform(i), 8f))
                {
                    _howlPlatform = i;
                    break;
                }
            }
        }
        _howling = howling;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BreathOfDecay)
        {
            if (_breaths++ != 0)
            {
                _breathSign = (spell.Rotation - _breath).Normalized().Rad > 0f ? 1 : -1;
            }
            _breath = spell.Rotation;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.UltraviolentRay || Raid.FindSlot(actor.InstanceID) is not (>= 0 and < PartyState.MaxPartySize and var slot))
        {
            return;
        }
        if (_rays == default)
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                _rayX[i] = Raid[i]?.Position.X ?? 100f;
            }
        }
        _rays.Set(slot);
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<StonefangBait>()?.CurrentBaits.Count > 0)
        {
            return Fangs(false, slot, actor, assignment);
        }

        if (Module.FindComponent<WindfangBait>()?.CurrentBaits.Count > 0)
        {
            return Fangs(true, slot, actor, assignment);
        }

        if (Module.FindComponent<WolvesReignConeCircle>() is { } reign && reign.JumpLoc != default)
        {
            return Reign(reign, slot, actor, assignment);
        }

        if (Module.FindComponent<Gust>() is { } gust)
        {
            return Decay(gust, slot, actor, assignment);
        }

        if (Module.FindComponent<ProwlingGale>() is { } gale)
        {
            return DecayTowers(gale, slot, actor, assignment);
        }

        if (Module.FindComponent<HeavensearthSuspendedStone>() is { } stones)
        {
            return _firstSafe != default || Module.FindComponent<MoonbeamsBite>() != null
                ? Moonlight(stones, actor, assignment)
                : Module.FindComponent<Shadowchase>() is { } shadows ? Clones(stones, shadows, slot, actor, assignment) : Lasers(stones, actor, assignment);
        }

        if (Module.FindComponent<QuakeIII>() != null)
        {
            var island = IsGroup1(assignment) ? Southwest : Southeast;
            AddSpot(Platform(island));
            return $"light party stack on the {_platforms[island]} platform";
        }

        if (Module.FindComponent<UltraviolentRay>() != null)
        {
            return Module.FindComponent<LamentOfTheCloseDistant>() != null ? LastRay(slot, actor, assignment) : Ray(slot, actor, assignment);
        }

        if (Module.FindComponent<Twinbite>() != null)
        {
            var island = assignment switch
            {
                PartyRolesConfig.Assignment.MT => Southwest,
                PartyRolesConfig.Assignment.OT => Southeast,
                _ => South
            };
            AddSpot(Platform(island));
            return $"{(IsTank(assignment) ? "tankbuster alone" : "stay")} on the {_platforms[island]} platform";
        }

        if (Module.FindComponent<HerosBlow>() is { } blow)
        {
            AddSpot(NearestSafe(Platform(South), slot, actor, 0.7f, blow));
            return "dodge on the south platform";
        }

        if (Module.FindComponent<HuntersHarvestBait>() != null)
        {
            return ElementalPurge(assignment);
        }

        if (Module.FindComponent<Mooncleaver1>() is { } cleaver)
        {
            if (cleaver.Casters.Count != 0)
            {
                return ElementalPurge(assignment);
            }
            AddSpot(Platform(South));
            return "bait on the south platform";
        }

        if (Module.FindComponent<ProwlingGaleP2>() != null)
        {
            var island = Pair(assignment);
            AddSpot(Platform(island));
            return $"{_platforms[island]} tower";
        }

        if (Module.FindComponent<TwofoldTempestRect>() is { } lines)
        {
            return Twofold(lines, slot, actor, assignment);
        }

        if (Module.FindComponent<ChampionsCircuit>() is { } circuit)
        {
            AddSpot(NearestSafe(Platform(South), slot, actor, 0.7f, circuit, Module.FindComponent<GleamingBarrage>()));
            return "dodge on the south platform";
        }

        if (Module.FindComponent<HowlingEight>() != null)
        {
            return Enrage(assignment);
        }

        return Module.FindComponent<LamentOfTheCloseDistant>() is { } lament ? Lament(lament, slot, assignment) : "";
    }

    private string Fangs(bool pairs, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var aoes = Module.FindComponent<WindfangStonefang>() is { } fangs ? fangs.ActiveAOEs(slot, actor) : default;
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            if (aoe.Shape is AOEShapeCross)
            {
                var intercard = ((int)MathF.Round(aoe.Rotation.Deg / 45f) & 1) == 0;
                var direction = ColorDirection(assignment, intercard);
                AddSpot(pairs ? 5.8f * direction : 10.5f * direction.Rotate((IsSupport(assignment) ? -19f : 19f).Degrees()));
                break;
            }
        }
        var color = _colorNames[_colors[(int)assignment]];
        return pairs ? $"pair stack in at the {color} marker" : $"spread out {(IsSupport(assignment) ? "left" : "right")} of the {color} marker";
    }

    private string Reign(WolvesReignConeCircle reign, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var spots = reign.SafeSpots(slot, actor);
        var count = spots.Count;
        for (var i = 0; i < count; ++i)
        {
            AddSpot(spots[i]);
        }
        var side = IsGroup1(assignment) != (_config.ReignHints == ReignStrategy.Inverse) ? "left" : "right";
        return IsTank(assignment) ? reign.IsCone ? $"{side} behind the boss" : $"far {side}" : $"{side} light party stack";
    }

    private string Decay(Gust gust, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var spreads = CollectionsMarshal.AsSpan(gust.Spreads);
        var len = spreads.Length;
        var second = gust.NumFinishedSpreads != 0;
        var marked = false;
        for (var i = 0; i < len; ++i)
        {
            ref var spread = ref spreads[i];
            marked |= spread.Target == actor && (second || spread.Activation < spreads[0].Activation.AddSeconds(1d));
        }
        var group1 = IsGroup1(assignment);
        var breath = Module.FindComponent<BreathOfDecay>();

        if (_config.Decay == WTFDIGDecay.Fering)
        {
            var close = IsTank(assignment) || IsMelee(assignment);
            var east = IsTank(assignment) || !IsSupport(assignment) && !close;
            var offset = marked ? close ? new WDir(4.5f, 3.8f) : new WDir(6.5f, 6.4f) : close ? new WDir(4.2f, 1f) : new WDir(9.5f, 1.2f);
            var frame = Math.Clamp(breath?.NumCasts ?? 0, 0, 4);
            offset = new WDir(east ? offset.X : -offset.X, group1 ? -offset.Z : offset.Z).Rotate((36f * _breathSign * frame).Degrees());
            AddSpot(BeforeKnockback(offset, slot));
            return $"{(marked ? "spread" : "stay")} {(close ? "close" : "far")}, {(second ? "rotate with the lines" : east ? "east" : "west")}";
        }

        var side = group1 ? -90f : 90f;
        if (len == 0)
        {
            return $"group {(group1 ? "west" : "east")}";
        }
        if (!second)
        {
            var angle = marked ? _colorAngles[_colors[(int)assignment]] + 45f : side;
            var offset = (marked ? 10.7f : 10f) * angle.Degrees().ToDirection();
            AddSpot(BeforeKnockback(offset, slot));
            return marked ? $"knockback to {Direction(offset)}, spread" : $"knockback to {Direction(offset)}";
        }
        var far = IsTank(assignment) || IsMelee(assignment);
        var target = (side + _breathSign * (marked ? far ? 135f : 45f : 90f)).Degrees().ToDirection() * (marked ? 10.7f : 5.5f);
        if ((!marked || far) && breath is { NumCasts: < 2 })
        {
            AddSpot(5.5f * side.Degrees().ToDirection());
            return $"dodge the 2nd line, then {(marked ? "spread" : "go")} {Direction(target)}";
        }
        AddSpot(target);
        return marked ? $"spread {Direction(target)}" : "stay away from the spreads";
    }

    private string DecayTowers(ProwlingGale gale, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var baits = CollectionsMarshal.AsSpan(Module.FindComponent<WindsOfDecayBait>()?.CurrentBaits);
        var len = baits.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var bait = ref baits[i];
            if (bait.Target == actor)
            {
                var offset = 11f * (Arena.Center - bait.Source.Position).Normalized();
                AddSpot(BeforeKnockback(offset, slot));
                return $"stretch the tether {Direction(offset)}";
            }
        }
        if (gale.Towers.Count == 0 || len == 0)
        {
            return "";
        }
        var tower = (int)MathF.Round(Angle.FromDirection(gale.Towers.Ref(0).Position - Arena.Center).Deg / 45f);
        AddSpot(BeforeKnockback(10f * ColorDirection(assignment, (tower & 1) != 0), slot));
        return $"{_colorNames[_colors[(int)assignment]]} tower";
    }

    private string Lasers(HeavensearthSuspendedStone stones, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (_newNorth == default || stones.Spreads.Count == 0 || stones.NumFinishedSpreads != 0)
        {
            return "";
        }
        var strat = _config.Terrestrial;
        var rinon = strat is WTFDIGTerrestrial.FullRinon or WTFDIGTerrestrial.HalfRinon;
        if (!stones.IsSpreadTarget(actor))
        {
            AddSpot((rinon ? -9f : 2f) * _newNorth);
            return rinon ? "stack south of the wall laser" : "stack in the middle";
        }

        var left = _newNorth.OrthoL();
        var side = IsGroup1(assignment) ? 1f : -1f;
        var close = IsTank(assignment) || IsMelee(assignment);
        if (rinon)
        {
            AddSpot(3f * _newNorth + side * (close ? 3.5f : 10.5f) * left);
            return $"spread {(side > 0f ? "left" : "right")} {(close ? "inner" : "outer")}";
        }
        if (strat == WTFDIGTerrestrial.DN)
        {
            AddSpot(close ? 3f * _newNorth + 8f * side * left : -8.6f * _newNorth + 7.5f * side * left);
            return $"spread {(side > 0f ? "left" : "right")} {(close ? "close" : "far")}";
        }
        var angle = strat == WTFDIGTerrestrial.Clock ? _clockCardinals[(int)assignment].Degrees()
            : Angle.FromDirection(_newNorth.Z < 0f ? _newNorth : -_newNorth) + _toxicCardinals[(int)assignment].Degrees();
        var cardinal = angle.ToDirection();
        var lateral = cardinal.Dot(left) > 0f ? 1f : -1f;
        AddSpot(cardinal.Dot(_newNorth) > 0f ? 3f * _newNorth + 7.5f * lateral * left : -8.6f * _newNorth + 4.5f * lateral * left);
        return $"spread {Direction(cardinal)}";
    }

    private string Clones(HeavensearthSuspendedStone stones, Shadowchase shadows, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var clones = shadows.ActiveAOEs(slot, actor);
        var len = clones.Length;
        if (len == 0 || stones.Spreads.Count == 0)
        {
            return "";
        }
        var rinon = _config.Terrestrial == WTFDIGTerrestrial.FullRinon && _newNorth != default;
        var north = Angle.FromDirection(_newNorth);
        Angle stack = default;
        var best = float.MaxValue;
        for (var i = 0; i < len; ++i)
        {
            var clone = Angle.FromDirection(clones[i].Origin - Center);
            var distance = rinon ? (north - clone + 20f.Degrees()).Normalized().Deg : Math.Abs((clone - 162f.Degrees()).Normalized().Deg);
            if (distance < 0f)
            {
                distance += 360f;
            }
            if (distance < best)
            {
                best = distance;
                stack = clone;
            }
        }
        if (!stones.IsSpreadTarget(actor))
        {
            AddSpot(10f * stack.ToDirection());
            return $"stack {Direction(stack.ToDirection())} behind the clone";
        }
        var step = (_config.Terrestrial switch
        {
            WTFDIGTerrestrial.DN => _cloneStepsDN,
            WTFDIGTerrestrial.FullRinon => _cloneStepsRinon,
            _ => _cloneSteps
        })[(int)assignment];
        AddSpot(10f * (stack + (72f * step).Degrees()).ToDirection());
        return $"spread behind the {(Math.Abs(step) == 1 ? "1st" : "2nd")} clone {(step > 0 ? "counterclockwise" : "clockwise")} from the stack";
    }

    private string Moonlight(HeavensearthSuspendedStone stones, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var second = stones.NumFinishedSpreads != 0;
        var safe = second ? _secondSafe : _firstSafe;
        if (safe == default)
        {
            return "";
        }
        if (stones.Spreads.Count == 0)
        {
            AddSpot(5f * safe);
            return $"{Direction(safe)} is safe";
        }

        var quad = _config.Moonlight == WTFDIGMoonlight.Quad;
        if (!stones.IsSpreadTarget(actor))
        {
            AddSpot((quad ? 10.6f : 2.5f) * safe);
            return $"stack {Direction(safe)} {(quad ? "on the marker" : "close to the boss")}";
        }

        var side = (-safe).OrthoL();
        var left = (safe + side).Normalized();
        var right = (safe - side).Normalized();
        if (quad)
        {
            var close = IsTank(assignment) || IsMelee(assignment);
            var (own, other) = IsGroup1(assignment) ? (left, right) : (right, left);
            AddSpot((close ? 5.15f : 11.6f) * own + 0.4f * other);
            return $"spread {(IsGroup1(assignment) ? "left" : "right")} {(close ? "close" : "far")}";
        }

        switch (assignment)
        {
            case PartyRolesConfig.Assignment.H2:
            case PartyRolesConfig.Assignment.M2:
                AddSpot(10.7f * left + 0.7f * right);
                return "spread left";
            case PartyRolesConfig.Assignment.H1:
            case PartyRolesConfig.Assignment.M1:
                AddSpot(10.5f * safe);
                return "spread in the middle";
            case PartyRolesConfig.Assignment.MT:
            case PartyRolesConfig.Assignment.R2:
                AddSpot(10.7f * right + 0.7f * left);
                return "spread right";
            default:
                var flex = second ? _secondFlex : _firstFlex;
                if (second && Module.FindComponent<MoonbeamsBite>() is { NumCasts: < 3 })
                {
                    AddSpot(3f * safe);
                    return $"go {Direction(flex)} after the 3rd cleave";
                }
                AddSpot(10.5f * flex);
                return $"spread {Direction(flex)}";
        }
    }

    private string Ray(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var group1 = IsGroup1(assignment);
        var island = group1 ? Southwest : Southeast;
        var order = _conga[(int)assignment];
        if (_rays == default)
        {
            AddSpot(Platform(island) + new WDir(0f, 3.3f * order - 5f));
            return $"{_platforms[island]} platform, tank-healer-ranged-melee north to south";
        }

        var before = 0;
        var total = 0;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (_rays[i] && AssignmentOf(i) is var other && other < PartyRolesConfig.Assignment.Unassigned && IsGroup1(other) == group1)
            {
                ++total;
                if (_conga[(int)other] < order)
                {
                    ++before;
                }
            }
        }
        if (_rays[slot] && total > 1)
        {
            island = before == 0 ? group1 ? Northwest : Northeast : before == 2 ? South : island;
        }
        return RaySpot(island, slot, actor);
    }

    private string LastRay(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (_config.LastRay == WTFDIGLastRay.Toxic)
        {
            var home = IsGroup1(assignment) ? Southwest : Southeast;
            if (_rays == default)
            {
                AddSpot(Platform(home));
                return $"back to the {_platforms[home]} platform";
            }
            return "one marker per platform, adjust on the spot";
        }

        var north = IsNorth(slot, assignment);
        var island = north ? Northwest : South;
        if (_rays == default)
        {
            var rank = 0;
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                if (AssignmentOf(i) is var other && other is >= PartyRolesConfig.Assignment.M1 and < PartyRolesConfig.Assignment.Unassigned && other < assignment && IsNorth(i, other) == north)
                {
                    ++rank;
                }
            }
            var x = IsSupport(assignment) ? IsGroup1(assignment) ? -5f : 5f : rank == 0 ? -1.7f : 1.7f;
            AddSpot(Platform(island) + new WDir(x, 0f));
            return $"{_platforms[island]} platform, supports on the outside";
        }
        if (_rays[slot])
        {
            var west = 0;
            var east = 0;
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                if (i != slot && _rays[i] && AssignmentOf(i) is var other && other < PartyRolesConfig.Assignment.Unassigned && IsNorth(i, other) == north)
                {
                    if (_rayX[i] < _rayX[slot] || _rayX[i] == _rayX[slot] && i < slot)
                    {
                        ++west;
                    }
                    else
                    {
                        ++east;
                    }
                }
            }
            island = east == 0 ? north ? Northeast : Southeast : west == 0 && east == 2 ? Southwest : island;
        }
        return RaySpot(island, slot, actor);
    }

    private bool IsNorth(int slot, PartyRolesConfig.Assignment assignment) => IsTank(assignment) || !IsSupport(assignment) && _northIslands[slot];

    private string RaySpot(int island, int slot, Actor actor)
    {
        AddSpot(NearestSafe(Platform(island), slot, actor, 0.7f, Module.FindComponent<GleamingBeam>()));
        return $"{(_rays[slot] ? "marker on" : "stay on")} the {_platforms[island]} platform";
    }

    private string ElementalPurge(PartyRolesConfig.Assignment assignment)
    {
        var baits = CollectionsMarshal.AsSpan(Module.FindComponent<AerotemporalBlast>()?.CurrentBaits);
        if (IsTank(assignment))
        {
            var home = assignment == PartyRolesConfig.Assignment.MT ? Southwest : Southeast;
            AddSpot(Platform(home));
            return $"{_platforms[home]} platform, the unmarked tank takes aggro";
        }
        if (baits.Length == 0)
        {
            AddSpot(Platform(Northwest));
            AddSpot(Platform(Northeast));
            return "northwest or northeast platform";
        }
        var island = baits[0].Target.Position.X < 100f ? Northwest : Northeast;
        AddSpot(Platform(island));
        return $"stack on the {_platforms[island]} platform next to the marked tank";
    }

    private string Twofold(TwofoldTempestRect lines, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var home = Pair(assignment);
        var step = lines.NumCasts;
        if (_tetherSide == 0 || step > 3)
        {
            AddSpot(Platform(home));
            return $"{_platforms[home]} platform";
        }

        var tethers = _tetherSide < 0 ? _tethersWest : _tethersEast;
        var direction = ArenaChanges.PlatformAngles[home].ToDirection();
        if (tethers[step] == home)
        {
            if (!IsSupport(assignment) && Module.FindComponent<TwofoldTempestTetherAOE>()?.Tethers is { Count: > 0 } active && active[0].Player is var holder && holder != actor)
            {
                AddSpot(Center + 11f * (holder.Position - Center).Normalized());
                return "take the tether";
            }
            AddSpot(Center + 24.8f * direction);
            return IsSupport(assignment) ? "far edge, stack with the tether" : $"tether to the far edge of the {_platforms[home]} platform";
        }
        if ((_tetherSide < 0 ? _linesWest : _linesEast)[step] == home)
        {
            AddSpot(Center + 10.8f * direction);
            return "close to the boss, bait the line";
        }
        AddSpot(NearestSafe(Center + 18.5f * direction, slot, actor, 0.5f, Module.FindComponent<TwofoldTempestVoidzone>()));
        return step < 3 && tethers[step + 1] == home ? $"{_platforms[home]} platform, your tether is next" : $"{_platforms[home]} platform, stay back";
    }

    private string Lament(LamentOfTheCloseDistant lament, int slot, PartyRolesConfig.Assignment assignment)
    {
        var (partner, close) = lament.Partners[slot];
        var support = IsSupport(assignment);
        if (partner == null)
        {
            if (lament.TethersAssigned)
            {
                return "";
            }
            var start = IsTank(assignment) ? Northwest : support ? South : Southeast;
            AddSpot(Platform(start));
            return $"start {_platforms[start]}";
        }

        var color = close ? "green" : "blue";
        if (support && !IsTank(assignment) || !support && close && partner.Role == Role.Healer)
        {
            AddSpot(Platform(South));
            return $"{color}: 3-person tower south";
        }
        if (IsTank(assignment) && !close)
        {
            AddSpot(Platform(Southwest));
            return $"{color}: solo tower southwest";
        }
        if (!support && !close && partner.Role == Role.Tank)
        {
            AddSpot(Platform(Southeast));
            return $"{color}: solo tower southeast";
        }

        var soakers = close ? 2 : 1;
        var towers = CollectionsMarshal.AsSpan(Module.FindComponent<ProwlingGaleLast>()?.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.Position.Z < 95f && tower.MinSoakers == soakers)
            {
                AddSpot(tower.Position);
                return $"{color}: {(close ? "2-person" : "solo")} tower {(tower.Position.X < 100f ? "northwest" : "northeast")}";
            }
        }
        AddSpot(Platform(Northeast));
        if (_config.Lament == WTFDIGLament.Toxic)
        {
            AddSpot(Platform(Northwest));
        }
        return $"{color}: {(close ? "2-person" : "solo")} tower northwest or northeast";
    }

    private string Enrage(PartyRolesConfig.Assignment assignment)
    {
        var tower = _howling ? _howls - 1 : _howls;
        if (tower is < 0 or > 4)
        {
            return "";
        }
        var island = _howling ? _howlPlatform : (_howlPlatform + 1) % 5;
        if (tower is 0 or 4 || tower == 2 && IsTank(assignment))
        {
            AddSpot(Platform(island));
        }
        return $"{_platforms[island]} tower: {(tower switch
        {
            0 or 4 => "everyone stacks",
            2 => "both tanks",
            _ => "one tank with invulnerability"
        })}";
    }

    private int Pair(PartyRolesConfig.Assignment assignment) => (_config.Twofold == WTFDIGTwofold.CasterSE ? _pairsCaster : _pairs)[(int)assignment];

    private static WPos Platform(int index) => ArenaChanges.EndArenaPlatforms[index].Center;

    private WDir BeforeKnockback(WDir offset, int slot)
    {
        if (Module.FindComponent<AeroIII>() is not { Casters.Count: > 0 } knockback || knockback.IsImmune(slot, knockback.Casters.Ref(0).Activation))
        {
            return offset;
        }
        return Math.Clamp(offset.Length() - 8f, 1.5f, 3.5f) * offset.Normalized();
    }

    private WDir ColorDirection(PartyRolesConfig.Assignment assignment, bool intercard)
    {
        Span<int> octants = stackalloc int[4];
        var complete = true;
        for (var color = 0; color < 4; ++color)
        {
            var found = false;
            for (var i = 0; i < 2 && !found; ++i)
            {
                if (WorldState.Waymarks[(Waymark)(color + 4 * i)] is { } mark)
                {
                    var offset = new WPos(mark.X, mark.Z) - Center;
                    var octant = (int)MathF.Round(Angle.FromDirection(offset).Deg / 45f);
                    if (offset.LengthSq() > 9f && (octant & 1) == (intercard ? 1 : 0))
                    {
                        octants[color] = octant;
                        found = true;
                    }
                }
            }
            complete &= found;
        }
        var own = _colors[(int)assignment];
        return (complete ? 45f * octants[own] : _colorAngles[own] + (intercard ? 45f : 0f)).Degrees().ToDirection();
    }

    private static (WDir safe, WDir flex) Quadrants(in Components.GenericAOEs.AOEInstance first, in Components.GenericAOEs.AOEInstance second)
    {
        WDir safe = default;
        WDir flex = default;
        for (var i = 0; i < 4; ++i)
        {
            var position = Center + 5f * _quadrants[i];
            if (!first.Check(position))
            {
                if (second.Check(position))
                {
                    flex = _quadrants[i];
                }
                else
                {
                    safe = _quadrants[i];
                }
            }
        }
        return (safe, flex);
    }
}

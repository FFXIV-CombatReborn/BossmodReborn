namespace BossMod.Dawntrail.Savage.M05SDancingGreen;

using static M05SDancingGreenConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M05SDancingGreenConfig _config = Service.Config.Get<M05SDancingGreenConfig>();
    private float _safeSide = 1f;
    private BitMask _shortSpotlights;
    private bool? _firstSpotlightsCorner;
    private readonly int[] _congaOrder = new int[PartyState.MaxPartySize];

    private static readonly WPos _center = new(100f, 100f);
    private static readonly float[] _proteansHector = [-157.5f, 157.5f, -112.5f, 112.5f, -22.5f, 22.5f, -67.5f, 67.5f];
    private static readonly float[] _proteansLatte = [157.5f, -157.5f, 112.5f, -112.5f, -22.5f, 22.5f, -67.5f, 67.5f];
    private static readonly float[] _proteansToxic = [-157.5f, -22.5f, -112.5f, -67.5f, 67.5f, 22.5f, 157.5f, 112.5f];
    private static readonly WDir[] _fixedGame8 = [new(-3.5f, -2.5f), new(-3.5f, 2.6f), new(0f, -5.3f), new(0f, 5.1f), new(3.9f, 2.7f), new(3.9f, 2.7f), new(3.9f, -2.4f), new(3.9f, -2.4f)];
    private static readonly WDir[] _fixedMR = [new(0f, -5.2f), new(0f, -5.2f), new(-2.9f, -3.4f), new(2.1f, 2.1f), new(0f, 5f), new(0f, 5f), new(0f, 5f), new(0f, 5f)];
    private static readonly int[] _colorsHector = [0, 3, 1, 2, 1, 2, 0, 3];
    private static readonly int[] _colorsLatte = [0, 2, 1, 3, 1, 2, 0, 3];
    private static readonly Angle[] _colorDirections = [180f.Degrees(), -90f.Degrees(), 0f.Degrees(), 90f.Degrees()];
    private static readonly int[] _lanesHector = [1, 1, 3, 3, 2, 2, 0, 0];
    private static readonly int[] _lanesGame8 = [0, 0, 2, 2, 1, 1, 3, 3];
    private static readonly int[] _lanesMR = [0, 3, 0, 3, 1, 2, 1, 2];
    private static readonly WDir[] _cornersMR = [new(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f), new(-1f, 1f), new(1f, 1f), new(-1f, -1f), new(1f, -1f)];

    private static readonly WDir[] _cornersGame8 = [new(-1f, -1f), new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f), new(-1f, -1f), new(1f, -1f)];

    protected override bool Enabled => _config.UseWTFDIG;

    private WTFDIGStrat Strat => _config.WTFDIGStrategy;

    public override void Update()
    {
        if (Module.FindComponent<Spotlights2>() is { } spotlights)
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                if (spotlights.Order(i) == 1)
                {
                    _shortSpotlights.Set(i);
                }
            }
            if (spotlights.Towers.Count == 8)
            {
                _firstSpotlightsCorner ??= IsCorner(spotlights.Towers.Ref(4).Position);
            }
        }
        if (Module.FindComponent<WavelengthAlphaBeta>() is { } debuffs)
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                var order = debuffs.Order(i);
                if (order != 0)
                {
                    _congaOrder[i] = order;
                }
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;

        if (Module.FindComponent<GetDownBait>()?.CurrentBaits.Count > 0 || Module.FindComponent<GetDownCone>()?.Casters.Count > 0)
        {
            return Protean(slot, actor, index);
        }

        if (Module.FindComponent<WavelengthAlphaBeta>() is { } debuffs && _congaOrder[slot] != 0)
        {
            return Conga(debuffs, slot, actor, _congaOrder[slot]);
        }

        var stacks = Module.FindComponent<QuarterBeats>()?.Stacks.Count > 0;
        var beats = stacks || Module.FindComponent<EighthBeats>()?.Spreads.Count > 0;
        if (Module.FindComponent<RideTheWaves>() is { } waves && waves.AOEs.Count == 8 && (beats || waves.NumCasts < 7))
        {
            return Lane(waves, stacks, beats, assignment);
        }
        if (beats)
        {
            if (Module.FindComponent<Moonburn>() is { } lines && lines.Casters.Count != 0)
            {
                return FrogLines(lines, stacks, assignment);
            }
            if (Module.FindComponent<FunkyFloor>() is { } floor)
            {
                return Floor(floor, stacks, slot, actor, assignment);
            }
        }
        else if (Module.FindComponent<QuarterBeats>() != null && Module.FindComponent<FunkyFloor>() is { NumCasts: < 2 or 5 or 6 } floor && !(Module.FindComponent<InsideOutOutsideIn>()?.AOEs.Count > 0))
        {
            return Floor(floor, true, slot, actor, assignment).Length != 0 ? "wait near your spot for stacks or spreads" : "";
        }

        if (Module.FindComponent<Spotlights2>() is { } spotlights2)
        {
            return SpotlightsAndBaits(spotlights2, slot, index);
        }

        if (Module.FindComponent<BackUpDance>() is { } frogs && Module.FindComponent<Moonburn>() is { } frogLines && frogLines.Casters.Count != 0)
        {
            return Amphibians(frogs, frogLines, assignment);
        }

        if (Module.FindComponent<Spotlights1>() is { } spotlights1 && spotlights1.Order(slot) != 0)
        {
            return Spotlight(spotlights1, slot, actor, assignment);
        }

        return Module.FindComponent<FlipToABSide>() is { Source: { } source } flip ? Flip(flip, source, slot, actor, assignment) : "";
    }

    private string Protean(int slot, Actor actor, int index)
    {
        var aoes = Module.FindComponent<GetDownOutIn>() is { } dance ? dance.ActiveAOEs(slot, actor) : [];
        var outside = aoes.Length == 0 || aoes[0].Shape is AOEShapeCircle;
        var angles = Strat switch
        {
            WTFDIGStrat.Latte => _proteansLatte,
            WTFDIGStrat.Toxic => _proteansToxic,
            _ => _proteansHector
        };
        var angle = angles[index].Degrees();
        var radius = outside ? 8.2f : 4f;
        var where = outside ? "out" : "in";
        var spot = _center + radius * angle.ToDirection();
        if (Module.FindComponent<GetDownBait>()?.IsBaitTarget(actor) ?? false)
        {
            AddSpot(spot);
            return $"spread, {where}";
        }

        var cones = Module.FindComponent<GetDownCone>() is { } repeat ? repeat.ActiveAOEs(slot, actor) : [];
        var len = cones.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var cone = ref cones[i];
            if (cone.Check(spot))
            {
                var turn = CanBeNext(angles, angle, 45f, actor) && !CanBeNext(angles, angle, -45f, actor) ? -30f : 30f;
                AddSpot(_center + radius * (angle + turn.Degrees()).ToDirection());
                return $"dodge out of your cone, {where}";
            }
        }
        AddSpot(spot);
        return $"back to your spot, {where}";
    }

    private bool CanBeNext(float[] angles, Angle own, float offset, Actor actor)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var index = (int)AssignmentOf(i);
            if ((uint)index < 8u && angles[index].Degrees().AlmostEqual(own + offset.Degrees(), 0.02f))
            {
                return Raid[i] is { } other && !ClassRole.IsSameRole(other, actor) && (Module.FindComponent<GetDownBait>()?.IsBaitTarget(other) ?? false);
            }
        }
        return false;
    }

    private string Conga(WavelengthAlphaBeta debuffs, int slot, Actor actor, int order)
    {
        if (Module.FindComponent<LetsDance>() is { } dance)
        {
            if (dance.NumCasts >= 8)
            {
                return "";
            }
            UpdateSafeSide(dance.ActiveAOEs(slot, actor));
        }
        var done = debuffs.Order(slot) == 0;
        if (Strat == WTFDIGStrat.Latte)
        {
            var next = !done && debuffs.Remaining(slot) < 5d;
            AddSpot(_center + new WDir(1.5f * _safeSide, next ? -6f : 6f));
            return next ? "meet your partner north" : "stack south";
        }
        AddSpot(_center + new WDir(1.5f * _safeSide, -12.5f + 5f * order));
        if (done)
        {
            return "keep dodging the cleaves";
        }
        return order switch
        {
            1 => "conga: first pair, furthest north",
            2 => "conga: second pair",
            3 => "conga: third pair",
            _ => "conga: last pair, furthest south"
        };
    }

    private string Lane(RideTheWaves waves, bool stacks, bool beats, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        stacks |= !beats;
        var hold = waves.NumCasts == 5 && !stacks;
        var late = waves.NumCasts > 4;
        var inner = Strat == WTFDIGStrat.MR ? IsTank(assignment) || IsMelee(assignment)
            : waves.AOEs[3].Origin.X < waves.AOEs[6].Origin.X == IsGroup1(assignment);
        var row = (Strat switch
        {
            WTFDIGStrat.Game8 => _lanesGame8,
            WTFDIGStrat.MR => _lanesMR,
            _ => _lanesHector
        })[index];
        var x = waves.AOEs[(inner ? 3 : 6) - (late && !hold && row < 2 ? 1 : 0)].Origin.X;
        if (hold && row < 2)
        {
            AddSpot(new WPos(x, row == 0 ? 87.5f : 93f));
            return "spread in your lane";
        }
        AddSpot(new WPos(x, stacks ? row < 2 ? late ? 88f : 88.5f : late ? 107f : 104f : late ? RowLate(row) : RowEarly(row)));
        return !beats ? $"get into your lane, {(row < 2 ? "north" : "south")} side" : stacks ? $"{(row < 2 ? "north" : "south")} pair, stack with {Partner(assignment, true)}" : "spread in your lane";

        static float RowEarly(int row) => row switch
        {
            0 => 85f,
            1 => 92f,
            2 => 100f,
            _ => 108f
        };
        static float RowLate(int row) => row switch
        {
            0 => 84f,
            1 => 92f,
            2 => 103f,
            _ => 111f
        };
    }

    private string FrogLines(Moonburn lines, bool stacks, PartyRolesConfig.Assignment assignment)
    {
        var vertical = IsSafe(lines, new(0f, -15f));
        var close = IsTank(assignment) || IsMelee(assignment);
        WDir outward;
        WDir side;
        if (Strat == WTFDIGStrat.MR)
        {
            var corner = _cornersMR[(int)assignment];
            outward = vertical ? new(0f, corner.Z) : new(corner.X, 0f);
            side = vertical ? new(corner.X, 0f) : new(0f, corner.Z);
            AddSpot(_center + (stacks ? 15.2f : close ? 12f : 18.5f) * outward + 3.6f * side);
        }
        else
        {
            var sign = IsGroup1(assignment) ? -1f : 1f;
            outward = vertical ? new(0f, sign) : new(sign, 0f);
            var left = Strat == WTFDIGStrat.Latte ? assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R1 : IsSupport(assignment);
            side = (left ? 1f : -1f) * (-outward).OrthoL();
            AddSpot(_center + (close ? 12f : 18.5f) * outward + (stacks ? default : 3.6f * side));
        }
        return stacks ? $"{Direction(outward)}, stack with {Partner(assignment, Strat == WTFDIGStrat.MR)}" : $"{Direction(outward)}, spread {(close ? "close to" : "far from")} the boss";
    }

    private string Floor(FunkyFloor floor, bool stacks, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var aoes = floor.ActiveAOEs(slot, actor);
        if (aoes.Length == 0)
        {
            return "";
        }
        var close = IsTank(assignment) || IsMelee(assignment);
        if (stacks && Strat == WTFDIGStrat.Toxic)
        {
            var x = Side(assignment, close ? 2.5f : 12.5f, 0f).X;
            AddSpot(SafeTile(aoes, new(x, -2.5f), new(x, 2.5f)));
            return $"stack with {Partner(assignment, false)}, {(close ? "close to" : "away from")} the boss";
        }
        if (Strat == WTFDIGStrat.MR || stacks && Strat == WTFDIGStrat.Game8)
        {
            var corner = (Strat == WTFDIGStrat.MR ? _cornersMR : _cornersGame8)[(int)assignment];
            var mirrored = SafeTile(aoes, new(-7.5f, -2.5f), default) == _center;
            var inner = corner.X < 0f != mirrored;
            var x = corner.X * (stacks || close ? inner ? 7.5f : 2.5f : 12.5f);
            var z = stacks || close ? corner.Z < 0f ? -2.5f : 7.5f : corner.Z * (corner.Z < 0f == inner ? 7.5f : 12.5f);
            AddSpot(_center + new WDir(x, z));
            return stacks ? $"stack with {(Strat == WTFDIGStrat.MR ? Partner(assignment, true) : ColorPartner(assignment))}, {Direction(corner)}" : $"spread {Direction(corner)}, {(close ? "close" : "far")}";
        }
        if (!stacks && Strat is WTFDIGStrat.Game8 or WTFDIGStrat.Latte or WTFDIGStrat.Toxic)
        {
            return $"spread {(close ? "close to" : "far from")} the boss";
        }
        var direction = _colorDirections[Color(assignment, true)].ToDirection();
        var offset = (stacks || close ? 7.5f : 12.5f) * direction;
        AddSpot(SafeTile(aoes, offset + 2.5f * direction.OrthoL(), offset + 2.5f * direction.OrthoR()));
        return stacks ? $"stack with {ColorPartner(assignment)}, {Direction(direction)}" : $"spread {Direction(direction)}, {(close ? "close" : "far")}";
    }

    private static WPos SafeTile(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes, WDir first, WDir second)
    {
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            if (aoe.Check(_center + first))
            {
                return _center + second;
            }
        }
        return _center + first;
    }

    private string SpotlightsAndBaits(Spotlights2 spotlights, int slot, int index)
    {
        if (_firstSpotlightsCorner is not { } firstCorner)
        {
            return "";
        }
        var frogs = Module.FindComponent<BackUpDance>();
        var second = frogs?.NumCasts >= 4;
        if (frogs == null || frogs.NumCasts >= 8)
        {
            return "";
        }
        var corner = firstCorner != second;
        var color = _colorDirections[Color((PartyRolesConfig.Assignment)index, true)];
        var spotlight = (corner ? color + 45f.Degrees() : color).ToDirection();
        if (_shortSpotlights[slot] != second)
        {
            if (spotlights.Order(slot) == 0)
            {
                return "";
            }
            AddSpot(_center + (corner ? 21.2f : 15f) * spotlight);
            return $"take the {Direction(spotlight)} spotlight";
        }
        var bait = (corner ? color : color + 45f.Degrees()).ToDirection();
        AddSpot(ClosestFrog(frogs, spotlight) + 2.5f * bait);
        return $"bait the frog {Direction(bait)}";
    }

    private static WPos ClosestFrog(BackUpDance frogs, WDir direction)
    {
        var best = _center + 6f * direction;
        var bestScore = 1f;
        var count = frogs.Sources.Count;
        for (var i = 0; i < count; ++i)
        {
            var position = frogs.Sources[i].Position;
            var score = (position - _center).Dot(direction);
            if (score > bestScore)
            {
                best = position;
                bestScore = score;
            }
        }
        return best;
    }

    private string Amphibians(BackUpDance frogs, Moonburn lines, PartyRolesConfig.Assignment assignment)
    {
        var corner = (_colorDirections[Color(assignment, false)] + 45f.Degrees()).ToDirection();
        var x = corner.X > 0f ? 1f : -1f;
        var z = corner.Z > 0f ? 1f : -1f;
        var outerZ = IsSafe(lines, new(7.5f * x, 12f * z));
        var outerX = IsSafe(lines, new(12f * x, 7.5f * z));
        var stripX = !outerZ && !outerX && IsSafe(lines, new(0f, 8f * z));
        if (IsSupport(assignment) == frogs.NumCasts < 4)
        {
            AddSpot(_center + (outerZ ? new WDir(7.5f * x, 12f * z) : outerX ? new WDir(12f * x, 7.5f * z) : stripX ? new WDir(4.3f * x, 8.5f * z) : new WDir(8.5f * x, 4.3f * z)));
            return $"bait the {Direction(corner)} frog";
        }
        AddSpot(_center + (outerZ ? new WDir(0f, 14f * z) : outerX ? new WDir(14f * x, 0f) : default));
        return "stay out of the frog baits";
    }

    private string Spotlight(Spotlights1 spotlights, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var close = IsTank(assignment) || IsMelee(assignment);
        var preferred = Strat switch
        {
            WTFDIGStrat.Latte => new WDir(0f, IsGroup1(assignment) ? -1f : 1f),
            WTFDIGStrat.Toxic when close => IsGroup1(assignment) ? new WDir(-1f, -1f) : new WDir(1f, 1f),
            _ => new WDir(IsGroup1(assignment) ? -1f : 1f, 0f)
        };
        var best = float.MinValue;
        WDir offset = default;
        var towers = CollectionsMarshal.AsSpan(spotlights.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.ForbiddenSoakers[slot] || (tower.Activation - WorldState.CurrentTime).TotalSeconds > 12d)
            {
                continue;
            }
            var position = tower.Position - _center;
            if (position.LengthSq() < 144f == close && position.Dot(preferred) is var score && score > best)
            {
                best = score;
                offset = position;
            }
        }
        if (offset == default || Module.FindComponent<InsideOutOutsideIn>()?.AOEs.Count > 0)
        {
            return "";
        }
        var spotlight = _center + offset;
        var safe = NextSafe(spotlight, slot, actor, DateTime.MaxValue, Module.FindComponent<FunkyFloor>());
        AddSpot(safe);
        var where = $"the {Direction(offset)} spotlight {(close ? "close to" : "far from")} the boss";
        return safe == spotlight ? $"take {where}" : $"wait next to {where} until the floor has gone off";
    }

    private string Flip(FlipToABSide flip, Actor source, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var cleaves = Module.FindComponent<TwoThreeFourSnapTwistDropTheNeedle>() is { } twist ? twist.ActiveAOEs(slot, actor) : [];
        var early = cleaves.Length == 0 && flip.CurrentBaits.Count == 0;
        if (early && (Module.FindComponent<FunkyFloor>() == null || Module.FindComponent<Spotlights1>() != null))
        {
            return "";
        }
        UpdateSafeSide(cleaves);
        var origin = source.Position;
        var stack = flip.LightParty ? "light party stack" : "role stack";
        if (early)
        {
            stack += " next, go";
        }
        if (Strat is WTFDIGStrat.Game8 or WTFDIGStrat.MR)
        {
            var spot = (Strat == WTFDIGStrat.Game8 ? _fixedGame8 : _fixedMR)[(int)assignment];
            AddFlipSpot(origin + (cleaves.Length != 0 ? new(1.5f * _safeSide, spot.Z) : spot), slot, actor);
            return cleaves.Length != 0 ? $"dodge the cleaves, then your fixed spot for the {stack}" : early ? $"{stack} to your fixed spot" : $"{stack}, fixed spot";
        }
        if (flip.LightParty)
        {
            AddFlipSpot(origin + new WDir(2f * _safeSide, IsGroup1(assignment) ? -6.6f : 6.6f), slot, actor);
            return $"{stack} {(IsGroup1(assignment) ? "north" : "south")}";
        }
        var healer = !IsTank(assignment) && IsSupport(assignment);
        AddFlipSpot(origin + (IsTank(assignment) ? new(1.5f * _safeSide, -7.3f) : healer ? new(4.6f * _safeSide, 0f) : new WDir(1.8f * _safeSide, 6.2f)), slot, actor);
        return $"{stack} {(IsTank(assignment) ? "north" : healer ? _safeSide > 0f ? "east" : "west" : "south")}";
    }

    private void AddFlipSpot(WPos spot, int slot, Actor actor)
        => AddSpot(Module.FindComponent<FunkyFloor>() is { } floor ? NextSafe(spot, slot, actor, DateTime.MaxValue, Module.FindComponent<TwoThreeFourSnapTwistDropTheNeedle>(), floor) : spot);

    private void UpdateSafeSide(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes)
    {
        if (aoes.Length != 0)
        {
            _safeSide = aoes[0].Rotation.ToDirection().X > 0f ? -1f : 1f;
        }
    }

    private int Color(PartyRolesConfig.Assignment assignment, bool disco) => (Strat == WTFDIGStrat.Latte || disco && Strat is WTFDIGStrat.Game8 or WTFDIGStrat.Toxic ? _colorsLatte : _colorsHector)[(int)assignment];

    private PartyRolesConfig.Assignment ColorPartner(PartyRolesConfig.Assignment assignment)
    {
        var color = Color(assignment, true);
        for (var i = 0; i < 8; ++i)
        {
            if (i != (int)assignment && Color((PartyRolesConfig.Assignment)i, true) == color)
            {
                return (PartyRolesConfig.Assignment)i;
            }
        }
        return PartyRolesConfig.Assignment.Unassigned;
    }

    private PartyRolesConfig.Assignment Partner(PartyRolesConfig.Assignment assignment, bool crossed)
        => (PartyRolesConfig.Assignment)((int)assignment ^ (crossed && Strat != WTFDIGStrat.Game8 && (Strat != WTFDIGStrat.MR || Module.FindComponent<RideTheWaves>() == null) ? 6 : 4));

    private static bool IsSafe(Moonburn lines, WDir offset)
    {
        var count = lines.Casters.Count;
        for (var i = 0; i < count; ++i)
        {
            if (lines.Casters[i].Check(_center + offset))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsCorner(WPos position) => Math.Abs(position.X - _center.X) > 10f && Math.Abs(position.Z - _center.Z) > 10f;
}

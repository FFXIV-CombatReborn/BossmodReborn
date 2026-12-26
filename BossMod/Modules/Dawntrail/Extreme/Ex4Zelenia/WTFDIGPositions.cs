namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

using static Ex4ZeleniaConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly Ex4ZeleniaConfig _config = Service.Config.Get<Ex4ZeleniaConfig>();
    private readonly List<int> _innerTowers = [with(2)];
    private readonly List<int> _outerTowers = [with(2)];
    private int _bloom;
    private BitMask _roses;
    private BitMask _donuts;
    private int _newNorth = -1;
    private WDir _wedge;
    private bool _budOfValor;
    private bool _firstNear;

    private static readonly float[] _clocks = [180f, 0f, -90f, 90f, -45f, 45f, -135f, 135f];
    private static readonly float[] _clocksYukizuri = [180f, 90f, -90f, 0f, -45f, 45f, -135f, 135f];
    private static readonly float[] _fanNorthSouth = [160f, -160f, 115f, -115f, -20f, 20f, -65f, 65f];
    private static readonly float[] _fanWestEast = [-112.5f, -67.5f, -157.5f, -22.5f, 112.5f, 67.5f, 157.5f, 22.5f];
    private static readonly int[] _pairs = [0, 2, 3, 1, 3, 2, 0, 1];
    private static readonly int[] _pairsYukizuri = [0, 1, 3, 2, 3, 2, 0, 1];
    private static readonly int[] _roseOffsets = [0, 3, 4, 5];
    private static readonly int[] _roses6 = [4, 3, 7, 0, 4, 3, 7, 0];
    private static readonly int[] _roses6Hector = [7, 3, 4, 0, 4, 3, 7, 0];
    private static readonly int[] _roses6NorthSouth = [4, 0, 7, 3, 4, 0, 7, 3];
    private static readonly string[] _tiles = ["NNE", "ENE", "ESE", "SSE", "SSW", "WSW", "WNW", "NNW"];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Yukizuri => _config.WTFDIGStrategy == WTFDIGStrat.Yukizuri;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var bloom = spell.Action.ID switch
        {
            (uint)AID.RosebloodBloom => 1,
            (uint)AID.Roseblood2NdBloom => 2,
            (uint)AID.Roseblood3RdBloom => 3,
            (uint)AID.Roseblood4ThBloom => 4,
            (uint)AID.Roseblood5ThBloom => 5,
            (uint)AID.Roseblood6ThBloom => 6,
            _ => 0
        };
        if (bloom != 0)
        {
            _bloom = bloom;
            _roses = default;
            _newNorth = -1;
            _wedge = default;
            _innerTowers.Clear();
            _outerTowers.Clear();
        }
        else if (spell.Action.ID == (uint)AID.BudOfValor)
        {
            _budOfValor = true;
            _donuts = default;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        switch (iconID)
        {
            case (uint)IconID.Emblazon:
                _roses.Set(Raid.FindSlot(targetID));
                break;
            case (uint)IconID.ShockDonut when _budOfValor:
                _donuts.Set(Raid.FindSlot(actor.InstanceID));
                break;
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (state != 0x00020001u)
        {
            return;
        }
        switch (index)
        {
            case >= 0x14 and <= 0x1B:
                _outerTowers.Add(index - 0x14);
                break;
            case >= 0x2D and <= 0x34:
                _innerTowers.Add(index - 0x2D);
                break;
        }
    }

    public override void Update()
    {
        if (Module.FindComponent<EscelonsFall>() is { NumWaves: 0 } fall && fall.CurMechanic != EscelonsFall.Mechanic.None)
        {
            _firstNear = fall.CurMechanic == EscelonsFall.Mechanic.Near;
        }
        if (_bloom == 3 && _newNorth < 0 && _outerTowers.Count == 4 && Module.FindComponent<FloorTiles>() is { } tiles)
        {
            FloorTiles.AnalyzeTilesForOuterTowers(tiles.InnerActiveTiles, out _newNorth, out _, out _, out _);
        }
        if (_bloom == 4 && _wedge == default && Module.FindComponent<Emblazon>() is { } emblazon)
        {
            _wedge = emblazon.WedgeCenterDirection;
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (_donuts != default && (Module.FindComponent<ShockSpread>()?.CurrentBaits.Count > 0 || Module.FindComponent<AlexandrianBanishII>()?.Stacks.Count > 0))
        {
            return DonutStacks(slot, assignment);
        }

        if (Module.FindComponent<EscelonsFall>() is { } fall && fall.CurMechanic != EscelonsFall.Mechanic.None)
        {
            return WitchHunt(fall, slot, assignment);
        }

        if (Module.FindComponent<RosebloodDrop>()?.ActiveActorsCount > 0)
        {
            return Adds(slot, assignment);
        }

        return _bloom switch
        {
            3 => Bloom3(slot, assignment),
            4 => Bloom4(slot, assignment),
            6 => Bloom6(slot, assignment),
            _ => ""
        };
    }

    private string DonutStacks(int slot, PartyRolesConfig.Assignment assignment)
    {
        var strat = _config.EscelonsFall2;
        var support = IsSupport(assignment);
        switch (strat)
        {
            case WTFDIGEscelonsFall2.NorthSouth:
                AddSpot(new WDir(0f, support ? -6.5f : 6.5f));
                return $"stack {(support ? "north" : "south")} on the hitbox, then fan out";
            case WTFDIGEscelonsFall2.WestEast:
                AddSpot(new WDir(support ? -6.5f : 6.5f, 0f));
                return $"stack {(support ? "west" : "east")} on the hitbox, then fan out";
        }
        if (_donuts[slot])
        {
            var spot = 13f * ClockSpot(assignment);
            AddSpot(spot);
            return $"take your donut out {Direction(spot)}";
        }
        AddSpot(Arena.Center);
        return "stack center";
    }

    private string WitchHunt(EscelonsFall fall, int slot, PartyRolesConfig.Assignment assignment)
    {
        var strat = _config.EscelonsFall2;
        var fan = _donuts != default && strat != WTFDIGEscelonsFall2.Clocks;
        bool first;
        WDir direction;
        if (fan)
        {
            first = !_donuts[slot];
            direction = (strat == WTFDIGEscelonsFall2.NorthSouth ? _fanNorthSouth : _fanWestEast)[(int)assignment].Degrees().ToDirection();
        }
        else
        {
            first = IsSupport(assignment) == _config.WitchHunt switch
            {
                WTFDIGWitchHunt.DPSFirst => false,
                WTFDIGWitchHunt.DPSIn => !_firstNear,
                _ => true
            };
            direction = ClockSpot(assignment);
        }

        var bait = first == ((fall.NumWaves & 1) == 0);
        var close = bait == (fall.CurMechanic == EscelonsFall.Mechanic.Near);
        AddSpot((close ? 3.6f : 9f) * direction);
        return $"{(bait ? "bait" : "avoid")}, go {(close ? "in" : "out")}";
    }

    private string Adds(int slot, PartyRolesConfig.Assignment assignment)
    {
        var support = IsSupport(assignment);
        var hint = support ? "supports west" : "DPS east";
        if (Module.FindComponent<Towers2>() is { } component)
        {
            var towers = CollectionsMarshal.AsSpan(component.Towers);
            var len = towers.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var tower = ref towers[i];
                if (tower.Position.X < Arena.Center.X == support && !tower.ForbiddenSoakers[slot])
                {
                    AddSpot(tower.Position);
                    return $"{hint}, soak your tower";
                }
            }
        }
        return hint;
    }

    private string Bloom3(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_newNorth < 0 || _roses == default || Module.FindComponent<DonutSectorTowers>()?.Towers.Count is null or 0)
        {
            return "";
        }

        var pair = (Yukizuri ? _pairsYukizuri : _pairs)[(int)assignment];
        if (_config.Bloom3 == WTFDIGBloom3.Colors)
        {
            for (var i = 0; i < 4; ++i)
            {
                if ((((_newNorth + 2 * i + 1) & 7) >> 1) == pair)
                {
                    pair = i;
                    break;
                }
            }
        }

        if (!_roses[slot])
        {
            var tower = (_newNorth + 2 * pair) & 7;
            AddSpot(Tile(tower, false));
            return $"soak the outer {_tiles[tower]} tower";
        }
        if (Module.FindComponent<Emblazon>() is not { NumCasts: 0 })
        {
            return "";
        }
        var rose = (_newNorth + _roseOffsets[pair]) & 7;
        AddSpot(Tile(rose, true));
        return $"drop your rose on the inner {_tiles[rose]} tile";
    }

    private string Bloom4(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_wedge == default)
        {
            return "";
        }

        var trueNorth = _config.Bloom4 == WTFDIGBloom4.TrueNorth;
        if (Module.FindComponent<ThornyVine>() is { } chains)
        {
            if (!chains.TethersAssigned)
            {
                AddSpot(-5f * _wedge);
                return "meet for chains";
            }
            var support = IsSupport(assignment);
            var direction = trueNorth ? new WDir(support ? -1f : 1f, 0f) : support ? _wedge.OrthoL() : _wedge.OrthoR();
            AddSpot(14.5f * ActiveSide(direction));
            return $"stretch chains {Direction(direction)}, end on a rose tile";
        }

        if (!_roses[slot] || Module.FindComponent<Emblazon>() is not { NumCasts: 0 })
        {
            return "";
        }

        var left = Angle.FromDirection(_wedge) - 22.5f.Degrees();
        var right = Angle.FromDirection(_wedge) + 22.5f.Degrees();
        var goLeft = IsGroup1(assignment);
        if (trueNorth && Math.Abs(left.ToDirection().X - right.ToDirection().X) > 0.1f)
        {
            var east = goLeft == (_config.WTFDIGStrategy != WTFDIGStrat.Hector);
            goLeft = left.ToDirection().X > right.ToDirection().X == east;
        }
        var tile = TileIndex(goLeft ? left : right);
        var inner = IsInner(assignment);
        AddSpot(Tile(tile, inner));
        return $"drop your rose on the {(inner ? "inner" : "outer")} {_tiles[tile]} tile";
    }

    private string Bloom6(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_roses == default || Module.FindComponent<DonutSectorTowers>()?.Towers.Count is null or 0)
        {
            return "";
        }

        var strat = _config.Bloom6;
        var inner = IsInner(assignment);
        var lb = strat == WTFDIGBloom6.TankLB3 && IsTank(assignment) ? ", use tank LB3" : "";
        if (!_roses[slot])
        {
            var tiles = inner ? _innerTowers : _outerTowers;
            var count = tiles.Count;
            for (var i = 0; i < count; ++i)
            {
                var direction = FloorTiles.TileDirections[tiles[i]];
                if ((strat == WTFDIGBloom6.NorthSouth ? direction.Z : direction.X) < 0f == IsGroup1(assignment))
                {
                    AddSpot(Tile(tiles[i], inner));
                    return $"soak the {(inner ? "inner" : "outer")} {_tiles[tiles[i]]} tower{lb}";
                }
            }
            return "";
        }

        if (Module.FindComponent<Emblazon>() is not { NumCasts: 0 } emblazon)
        {
            return "";
        }
        var tile = (strat == WTFDIGBloom6.NorthSouth ? _roses6NorthSouth : _config.WTFDIGStrategy == WTFDIGStrat.Hector ? _roses6Hector : _roses6)[(int)assignment];
        var innerRing = strat == WTFDIGBloom6.TankLB3;
        if (!innerRing)
        {
            if (emblazon.Towers.Count == 0)
            {
                return $"get ready to drop your rose {_tiles[tile]}";
            }
            innerRing = emblazon.Towers.Ref(0).Shape == FloorTiles.DonutSIn;
        }
        AddSpot(Tile(tile, innerRing));
        return $"drop your rose on the {(innerRing ? "inner" : "outer")} {_tiles[tile]} tile{lb}";
    }

    private WDir ActiveSide(WDir direction)
    {
        if (Module.FindComponent<FloorTiles>() is not { } tiles)
        {
            return direction;
        }
        var angle = Angle.FromDirection(direction);
        var offset = 10f.Degrees();
        var ccw = tiles.OuterActiveTiles[TileIndex(angle + offset)];
        var cw = tiles.OuterActiveTiles[TileIndex(angle - offset)];
        return ccw == cw ? direction : (angle + (ccw ? offset : -offset)).ToDirection();
    }

    private WDir ClockSpot(PartyRolesConfig.Assignment assignment) => (Yukizuri ? _clocksYukizuri : _clocks)[(int)assignment].Degrees().ToDirection();

    private static bool IsInner(PartyRolesConfig.Assignment assignment)
        => assignment is <= PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;

    private static WDir Tile(int index, bool inner) => (inner ? 5.8f : 12f) * FloorTiles.TileDirections[index];

    private static int TileIndex(Angle angle) => ((int)MathF.Round((157.5f - angle.Normalized().Deg) / 45f) + 8) & 7;
}

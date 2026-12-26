namespace BossMod.Dawntrail.Extreme.Ex5Necron;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private enum GrandCrossStage { None, Bait1, Towers1, Towers2, Bait2, Proximity }

    private readonly Ex5NecronConfig _config = Service.Config.Get<Ex5NecronConfig>();
    private readonly WPos[] _hands = new WPos[8];
    private DateTime _handsSpawn;
    private bool _handsBaited;
    private int _safeLane = -1;
    private GrandCrossStage _grandCross;
    private BitMask _grandCrossSpreads;
    private DateTime _towersResolved;

    private static readonly WDir[] _spreads = [new(-16f, -1f), new(16f, -1f), new(-6f, 1f), new(6f, 1f), new(-6f, -1f), new(6f, -1f), new(-16f, 1f), new(16f, 1f)];
    private static readonly WDir[] _handBaits = [new(-2.7f, -2.7f), new(2.7f, -2.7f), new(0f, 3.8f), new(0f, 3.8f), new(0f, -3.8f), new(0f, -3.8f), new(-2.7f, 2.7f), new(2.7f, 2.7f)];
    private static readonly int[] _handColumns = [0, 4, 5, 1, 6, 2, 3, 7];
    private static readonly WDir[] _pairsOut = Mirror(new(-16.5f, -7.8f), new(-8.5f, -2.2f), new(-16.5f, -7.8f), new(-8.5f, -2.2f));
    private static readonly WDir[] _pairsIn = Mirror(new(-4.5f, -14.2f), new(-3f, -7.8f), new(-4.5f, -14.2f), new(-3f, -7.8f));
    private static readonly WDir _lightPartyOut = new(9.8f, -3f);
    private static readonly WDir _lightPartyIn = new(3.8f, -8f);
    private static readonly int[] _colors = [0, 1, 3, 2, 0, 1, 3, 2];

    private static readonly WDir _north4 = new(0f, -6f), _south4 = new(0f, 6f);
    private static readonly WDir _northWest2 = new(-15f, -3f), _northEast2 = new(15f, -3f), _southWest2 = new(-15f, 3f), _southEast2 = new(15f, 3f);
    private static readonly WDir _northWest3 = new(-9f, -12f), _northEast3 = new(9f, -12f), _southWest3 = new(-9f, 12f), _southEast3 = new(9f, 12f);
    private static readonly WDir[][] _towersNormal =
    [
        [_north4, _northWest2],
        [_north4, _northEast2],
        [_south4, _southWest2, _southWest3, _northWest3],
        [_south4, _southEast2, _northEast3, _southEast3],
        [_north4, _northWest2, _southWest3, _northWest3],
        [_north4, _northEast2, _northEast3, _southEast3],
        [_south4, _southWest2, _southWest3, _northWest3],
        [_south4, _southEast2, _northEast3, _southEast3]
    ];
    private static readonly WDir[][] _towersUptime =
    [
        [_north4, _northWest2],
        [_north4, _northEast2],
        [_south4, _southWest2, _southWest3, _southEast3],
        [_south4, _southEast2, _northEast3, _northWest3],
        [_north4, _southEast2, _northEast3, _northWest3],
        [_north4, _northEast2, _northEast3, _northWest3],
        [_south4, _southWest2, _southWest3, _southEast3],
        [_south4, _northWest2, _southWest3, _southEast3]
    ];

    protected override bool Enabled => _config.UseWTFDIG;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.IcyHands1 && WorldState.CurrentTime < _handsSpawn)
        {
            var offset = actor.Position - Arena.Center;
            var column = offset.X < -9f ? 0 : offset.X < 0f ? 1 : offset.X < 9f ? 2 : 3;
            _hands[_handColumns[(offset.Z < 0f ? 0 : 4) + column]] = actor.Position;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FearOfDeath:
                Array.Clear(_hands);
                _handsSpawn = WorldState.FutureTime(2d);
                _handsBaited = false;
                _safeLane = -1;
                break;
            case (uint)AID.GrandCross:
                _grandCross = GrandCrossStage.Bait1;
                _grandCrossSpreads = default;
                break;
            case (uint)AID.GrandCrossBait:
                if (_grandCross is GrandCrossStage.Bait1 or GrandCrossStage.Bait2)
                {
                    ++_grandCross;
                }
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Shock:
                if (WorldState.CurrentTime > _towersResolved)
                {
                    _towersResolved = WorldState.FutureTime(3d);
                    _grandCrossSpreads = default;
                    if (_grandCross is GrandCrossStage.Towers1 or GrandCrossStage.Towers2)
                    {
                        ++_grandCross;
                    }
                }
                break;
            case (uint)AID.GrandCrossProximity:
                _grandCross = GrandCrossStage.None;
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChokingGraspBait)
        {
            _handsBaited = true;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.GrandCross)
        {
            _grandCrossSpreads.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<MassMacabre>() is { } macabre && macabre.Towers.Count != 0)
        {
            return MassMacabreTowers(macabre, slot, assignment);
        }
        if (Module.FindComponent<BlueShockwave>()?.CurrentBaits.Count > 0)
        {
            return TankSwap(assignment);
        }
        if (Module.FindComponent<SmiteOfGloom>()?.Spreads.Count > 0)
        {
            return MementoMoriSpreads(slot, actor, assignment);
        }
        if (Module.FindComponent<TheEndsEmbrace>()?.Spreads.Count > 0)
        {
            return EndsEmbrace(slot, actor, assignment);
        }
        if (!_handsBaited && Module.FindComponent<ChokingGraspBait1>() != null && _hands[(int)assignment] is var hand && hand != default)
        {
            AddSpot(hand + _handBaits[(int)assignment]);
            return "bait your hand away from the party";
        }
        return _grandCross != GrandCrossStage.None ? GrandCross(slot, assignment) : Reaping(assignment);
    }

    private string MassMacabreTowers(MassMacabre macabre, int slot, PartyRolesConfig.Assignment assignment)
    {
        var order = (_config.WTFDIGMassMacabreStrategy == Ex5NecronConfig.WTFDIGMassMacabre.Uptime ? _towersUptime : _towersNormal)[(int)assignment];
        var towers = CollectionsMarshal.AsSpan(macabre.Towers);
        var len = towers.Length;
        var lenOrder = order.Length;
        for (var i = 0; i < lenOrder; ++i)
        {
            var position = Arena.Center + order[i];
            for (var j = 0; j < len; ++j)
            {
                ref var tower = ref towers[j];
                if (tower.Position.AlmostEqual(position, 1f))
                {
                    AddSpot(position);
                    return $"take the {tower.MinSoakers}-player tower {Quadrant(order[i])}{(tower.ForbiddenSoakers[slot] ? ", wait for the vulnerability to drop" : "")}";
                }
            }
        }
        return IsTank(assignment) ? TankSwap(assignment) : "";
    }

    private static string Quadrant(WDir offset) => $"{(offset.Z < 0f ? "N" : "S")}{(offset.X == 0f ? "" : offset.X < 0f ? "W" : "E")}";

    private string TankSwap(PartyRolesConfig.Assignment assignment)
    {
        if (IsTank(assignment))
        {
            AddSpot(Side(assignment, 17.3f, -14.3f));
            return assignment == PartyRolesConfig.Assignment.MT ? "take the first buster NW" : "take the second buster NE";
        }
        AddSpot(new WDir(0f, 2f));
        return "stay mid, away from tanks";
    }

    private string MementoMoriSpreads(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<ChokingGraspMM>() is not { } lines)
        {
            return "";
        }
        var center = Arena.Center;
        var aoes = lines.ActiveAOEs(slot, actor);
        var len = aoes.Length;
        if (len < 5)
        {
            return "";
        }

        BitMask west = default;
        BitMask east = default;
        for (var i = 0; i < len; ++i)
        {
            var offset = aoes[i].Origin - center;
            var row = (int)MathF.Round((offset.Z + 12f) / 6f);
            if (offset.X < 0f)
            {
                west.Set(row);
            }
            else
            {
                east.Set(row);
            }
        }

        var darkEast = east.NumSetBits() > west.NumSetBits();
        var tank = IsTank(assignment);
        var goEast = tank == darkEast;
        var inner = goEast == IsGroup1(assignment);
        var x = (goEast ? 1f : -1f) * (inner ? 6.8f : 17.4f);
        if (tank)
        {
            var lanes = darkEast ? east : west;
            for (var i = 0; i < 5; ++i)
            {
                if (!lanes[i])
                {
                    AddSpot(new WDir(x, -12f + 6f * i));
                    break;
                }
            }
            return $"dark side ({(goEast ? "east" : "west")}), spread {(IsGroup1(assignment) ? "left" : "right")}";
        }

        var blocked = (darkEast ? west : east).LowestSetBit();
        var (front, middle, back) = blocked switch
        {
            0 => (-7.9f, 3f, 14.3f),
            2 => (-14.3f, -4f, 14.3f),
            4 => (-14.3f, -3f, 7.9f),
            _ => (-14.3f, 0f, 14.3f)
        };
        AddSpot(new WDir(x, assignment switch
        {
            PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => front,
            PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => middle,
            _ => back
        }));
        return $"light side ({(goEast ? "east" : "west")}), spread";
    }

    private string EndsEmbrace(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        if (Module.FindComponent<Invitation>() is { } specters)
        {
            var aoes = specters.ActiveAOEs(slot, actor);
            var len = aoes.Length;
            if (len == 2)
            {
                BitMask hit = default;
                for (var i = 0; i < len; ++i)
                {
                    hit.Set((int)MathF.Round((aoes[i].Origin.Z - Arena.Center.Z + 10f) / 10f));
                }
                _safeLane = (~hit).LowestSetBit();
            }
        }
        if (_safeLane is >= 0 and < 3)
        {
            var spread = _spreads[index];
            AddSpot(new WDir(spread.X, -10f + 10f * _safeLane + 2.8f * spread.Z));
            return "drop your puddle in the safe lane";
        }
        if (_hands[index] is var hand && hand != default)
        {
            AddSpot(hand);
        }
        return "drop your puddle where your hand was";
    }

    private string GrandCross(int slot, PartyRolesConfig.Assignment assignment)
    {
        var color = _colors[(int)assignment];
        var intercard = (225f - 90f * color).Degrees().ToDirection();
        var cardinal = (180f - 90f * color).Degrees().ToDirection();
        switch (_grandCross)
        {
            case GrandCrossStage.Bait1:
            case GrandCrossStage.Bait2:
                AddSpot(Arena.Center);
                return $"stack mid, then bait puddles while moving {Direction(intercard)}";
            case GrandCrossStage.Proximity:
                AddSpot(8.2f * intercard);
                return $"stay {Direction(intercard)} for the proximity AOE";
        }

        var first = _grandCross == GrandCrossStage.Towers1;
        var wait = first ? intercard : cardinal;
        var tower = first ? cardinal : intercard;
        var soaking = Module.FindComponent<Shock>()?.Towers.Count > 0;
        if (soaking && !_grandCrossSpreads[slot])
        {
            var lasers = Module.FindComponent<GrandCrossRect>();
            var ready = lasers == null || lasers.NumCasts >= (first ? 2 : 5);
            AddSpot(ready ? 5.5f * tower : 7.6f * wait);
            return ready ? $"soak the {Direction(tower)} tower" : $"wait {Direction(wait)} for the lasers, then soak the {Direction(tower)} tower";
        }
        AddSpot(7.8f * wait);
        return soaking ? $"stay {Direction(wait)} with your spread" : $"wait {Direction(wait)}";
    }

    private string Reaping(PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<Aetherblight>() is not { } aetherblight || aetherblight.Next is not { Length: > 0 } next)
        {
            return "";
        }
        var stacks = Module.FindComponent<Shockwave>()?.CurrentBaits.Count ?? 0;
        if (stacks == 0)
        {
            return "";
        }
        var close = next is "In" or "Middle";
        var last = !aetherblight.Relentless || aetherblight.Hints.Count == 1;
        var index = (int)assignment;
        if (last && stacks > 2)
        {
            AddSpot((close ? _pairsIn : _pairsOut)[index]);
            return $"{(close ? "in" : "out")}, pair with {(PartyRolesConfig.Assignment)(index ^ 4)}";
        }
        var lightParty = close ? _lightPartyIn : _lightPartyOut;
        AddSpot(Side(assignment, lightParty.X, lightParty.Z));
        return $"{(close ? "in" : "out")}{(last ? $", light party stack {(IsGroup1(assignment) ? "west" : "east")}" : "")}";
    }
}

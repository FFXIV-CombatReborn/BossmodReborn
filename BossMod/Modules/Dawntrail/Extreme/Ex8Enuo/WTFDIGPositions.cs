namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

using static Ex8EnuoConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private enum BossAOE { None, Circle, Donut }

    private readonly Ex8EnuoConfig _config = Service.Config.Get<Ex8EnuoConfig>();
    private readonly List<(Actor Chaser, ulong Target, bool Second)> _hunts = [with(2)];
    private readonly List<(ulong Current, ulong Next)> _huntJumps = [with(2)];
    private WDir _growsSafe;
    private BossAOE _growsBoss;
    private int _growsCharges;
    private bool _airy;
    private bool _meltdown;
    private bool _huntsRunning;
    private DateTime _vacuumEnd;
    private DateTime _spreadStart;

    private static readonly WDir[] _clocks = [new(0f, -10.5f), new(0f, 10.5f), new(-10.8f, 0f), new(10.8f, 0f), new(-7.7f, 7.7f), new(7.7f, 7.7f), new(-7.7f, -7.7f), new(7.7f, -7.7f)];
    private static readonly WDir[] _pairsIntercard = [new(-5f, -5f), new(5f, 5f), new(-5f, 5f), new(5f, -5f), new(-5f, 5f), new(5f, 5f), new(-5f, -5f), new(5f, -5f)];
    private static readonly WDir[] _pairsCardinal = [new(0f, -7f), new(0f, 7f), new(-7f, 0f), new(7f, 0f), new(0f, 7f), new(7f, 0f), new(-7f, 0f), new(0f, -7f)];
    private static readonly PartyRolesConfig.Assignment[] _partnersIntercard = [PartyRolesConfig.Assignment.R1, PartyRolesConfig.Assignment.M2, PartyRolesConfig.Assignment.M1, PartyRolesConfig.Assignment.R2,
        PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.H2];
    private static readonly PartyRolesConfig.Assignment[] _partnersCardinal = [PartyRolesConfig.Assignment.R2, PartyRolesConfig.Assignment.M1, PartyRolesConfig.Assignment.R1, PartyRolesConfig.Assignment.M2,
        PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.MT];
    private static readonly int[] _sideHector = [0, 3, 1, 2, 1, 3, 0, 2];
    private static readonly int[] _sideSnake = [0, 2, 1, 3, 1, 3, 0, 2];
    private static readonly int[] _orderACW = [0, 3, 1, 2, 1, 2, 0, 3];
    private static readonly WDir[] _quadrants = [new(-7.2f, -7.2f), new(-7.2f, 7.2f), new(7.2f, -7.2f), new(7.2f, 7.2f)];
    private static readonly WDir[] _quadrantsCW = [new(7.2f, -7.2f), new(7.2f, 7.2f), new(-7.2f, 7.2f), new(-7.2f, -7.2f)];
    private static readonly string[] _slots = ["NNE", "ENE", "ESE", "SSE", "SSW", "WSW", "WNW", "NNW"];

    protected override bool Enabled => _config.UseWTFDIG;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.NaughtGrowsDonut:
                _growsSafe = (caster.Position - Arena.Center).Normalized();
                break;
            case (uint)AID.NaughtGrowsCircle:
                _growsSafe = (Arena.Center - caster.Position).Normalized();
                break;
            case (uint)AID.NaughtGrowsBossDonut:
                _growsBoss = BossAOE.Donut;
                break;
            case (uint)AID.NaughtGrowsBossCircle:
                _growsBoss = BossAOE.Circle;
                break;
            case (uint)AID.AiryEmptiness:
                _airy = true;
                break;
            case (uint)AID.DenseEmptiness:
                _airy = false;
                break;
            case (uint)AID.Meltdown:
                _meltdown = true;
                break;
            case (uint)AID.Meltdown2:
                _meltdown = false;
                _spreadStart = WorldState.FutureTime(0.8d);
                break;
            case (uint)AID.Vacuum:
                _vacuumEnd = WorldState.FutureTime(10.5d);
                break;
            case (uint)AID.NaughtHunts:
                _hunts.Clear();
                _huntJumps.Clear();
                _huntsRunning = false;
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EndlessChaseCast)
        {
            _huntsRunning = true;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.GreatReturnToNothing or (uint)AID.ReturnToNothing)
        {
            _growsCharges = 0;
            _growsSafe = default;
            _growsBoss = BossAOE.None;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        switch (iconID)
        {
            case (uint)IconID.NaughtGrowsWildChargeSingle:
                _growsCharges = 1;
                break;
            case (uint)IconID.NaughtGrowsWildChargeDouble:
                _growsCharges = 2;
                break;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        switch (tether.ID)
        {
            case (uint)TetherID.NaughtHuntFirst:
                var second = _hunts.Count != 0 && _huntsRunning;
                var count = _hunts.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_hunts[i].Chaser == source)
                    {
                        _hunts.RemoveAt(i);
                        break;
                    }
                }
                _hunts.Add((source, tether.Target, second));
                if (second)
                {
                    _huntJumps.Clear();
                }
                break;
            case (uint)TetherID.NaughtHuntJump:
                _huntJumps.Add((source.InstanceID, tether.Target));
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.NaughtHuntChaser)
        {
            _hunts.Clear();
            _huntJumps.Clear();
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var group = IsGroup1(assignment) ? "west" : "east";

        if (Module.FindComponent<LoomingEmptinessKB>()?.Casters.Count > 0)
        {
            var clockwise = _config.Intermission == WTFDIGIntermission.ACW;
            var start = clockwise ? _quadrantsCW[_orderACW[index]] : _quadrants[(_config.Intermission == WTFDIGIntermission.Snake ? _sideSnake : _sideHector)[index]];
            AddSpot(start);
            return $"wait {Direction(start)} with your pair, use knockback immunity";
        }

        if (Module.FindComponent<EmptyShadowTower>() is { } towers && towers.Towers.Count != 0 && Module.FindComponent<VoidalTurbulanceCone>() is { } cones && cones.CurrentBaits.Count != 0)
        {
            return IntermissionTowers(towers, cones.IsBaitTarget(actor), index);
        }

        if (_growsCharges != 0 && _growsSafe != default)
        {
            return NaughtGrows(assignment);
        }

        if (Module.FindComponent<MeltdownSpread>()?.Spreads.Count > 0)
        {
            var spot = _clocks[index];
            if (WorldState.CurrentTime < _spreadStart || Module.FindComponent<MeltdownWait>()?.PlayerStates[slot].Requirement == Components.StayMove.Requirement.Stay2)
            {
                return $"stand still, then spread {Direction(spot)}";
            }
            AddSpot(spot);
            return $"spread {Direction(spot)}";
        }

        if (WorldState.CurrentTime < _vacuumEnd)
        {
            return _meltdown ? "inner safe spot, then stand still" : "inner safe spot, away from the short arcs";
        }

        if (_meltdown)
        {
            AddSpot(Arena.Center);
            return "stack under the boss, then stand still";
        }

        if (Module.FindComponent<DenseAiryEmptiness>()?.CurrentBaits.Count > 0)
        {
            if (!_airy)
            {
                AddSpot(Side(assignment, 6f, 0f));
                return $"light party stack {group}";
            }
            var cardinal = _config.WTFDIGStrategy == WTFDIGStrat.Modified;
            var spot = (cardinal ? _pairsCardinal : _pairsIntercard)[index];
            AddSpot(spot);
            return $"stack {Direction(spot)} with {(cardinal ? _partnersCardinal : _partnersIntercard)[index]}";
        }

        if (Module.FindComponent<GazeOfTheVoidSoaks>() is { } soaks && soaks.TryGetOrb(index >> 1, out var orb, out var first))
        {
            var offset = orb - Arena.Center;
            var distance = offset.Length();
            AddSpot(Math.Min(8.5f, distance) / distance * offset);
            return first ? "pop your yellow orb with your role partner" : $"pop your purple orb with your role partner{(soaks.IsVulnerable(slot) ? ", wait for the vulnerability to drop" : "")}";
        }

        if (Module.FindComponent<DeepFreezeFlares>()?.Spreads.Count > 0)
        {
            if (IsTank(assignment))
            {
                AddSpot(Side(assignment, 10f, -10f));
                return $"take the flare {(IsGroup1(assignment) ? "NW" : "NE")}, then keep moving";
            }
            AddSpot(new WDir(0f, 13.5f));
            return "go south, then keep moving when the cast ends";
        }

        if (Module.FindComponent<ShroudedHoly>()?.Stacks.Count > 0)
        {
            AddSpot(Side(assignment, 8f, 0f));
            return $"light party stack {group}";
        }

        return NaughtHunts(actor);
    }

    private string NaughtGrows(PartyRolesConfig.Assignment assignment)
    {
        var tank = IsTank(assignment);
        var distance = _growsBoss switch
        {
            BossAOE.Circle => tank ? 17f : 14.5f,
            BossAOE.Donut => tank ? 5.2f : 3.5f,
            _ => tank ? 9f : 6.5f
        };
        if (_growsCharges == 1)
        {
            AddSpot(distance * _growsSafe);
            return $"line stack {Direction(_growsSafe)}, {(tank ? "in front with the other tank" : "behind both tanks")}";
        }

        var a = distance * _growsSafe.Rotate(40f.Degrees());
        var b = distance * _growsSafe.Rotate(-40f.Degrees());
        var role = tank ? "in front" : "behind your tank";
        if (Math.Abs(a.X - b.X) < 1f)
        {
            AddSpot(a);
            AddSpot(b);
            return $"light party line stacks {Direction(_growsSafe)}, {role}";
        }
        var spot = a.X < b.X == IsGroup1(assignment) ? a : b;
        AddSpot(spot);
        return $"light party line stack {Direction(spot)}, {role}";
    }

    private string IntermissionTowers(EmptyShadowTower component, bool cone, int index)
    {
        BitMask wanted = default;
        var towers = CollectionsMarshal.AsSpan(component.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            wanted.Set(((int)MathF.Round((157.5f - Angle.FromDirection(towers[i].Position - Arena.Center).Deg) / 45f) + 8) & 7);
        }
        if (cone)
        {
            wanted ^= new BitMask(0xFFul);
        }

        var slot = -1;
        if (_config.Intermission == WTFDIGIntermission.ACW)
        {
            var order = _orderACW[index];
            for (var i = 0; i < 8; ++i)
            {
                if (wanted[i] && --order < 0)
                {
                    slot = i;
                    break;
                }
            }
        }
        else
        {
            var side = (_config.Intermission == WTFDIGIntermission.Snake ? _sideSnake : _sideHector)[index];
            var west = side < 2;
            var north = (side & 1) == 0;
            for (var i = 0; i < 4; ++i)
            {
                var step = north ? i : 3 - i;
                var candidate = west ? 7 - step : step;
                if (wanted[candidate])
                {
                    slot = candidate;
                    break;
                }
            }
        }
        if (slot < 0)
        {
            return "";
        }
        AddSpot((cone ? 14.5f : 25f) * (157.5f - 45f * slot).Degrees().ToDirection());
        return cone ? $"point your cone {_slots[slot]}, between the towers" : $"soak the {_slots[slot]} tower";
    }

    private string NaughtHunts(Actor actor)
    {
        var id = actor.InstanceID;
        var ccw = _config.SecondHuntCCW;
        var center = Arena.Center;
        var countJ = _huntJumps.Count;
        var count = _hunts.Count;
        for (var i = 0; i < count; ++i)
        {
            var (chaser, target, second) = _hunts[i];
            var reverse = second && ccw;
            var direction = reverse ? "counterclockwise" : "clockwise";
            if (target == id)
            {
                if (!_huntsRunning)
                {
                    AddSpot(5f * (Angle.FromDirection(chaser.Position - center) - 60f.Degrees()).ToDirection());
                    return "stay middle until the portals fire, then run clockwise";
                }
                AddSpot(16.5f * (Angle.FromDirection(actor.Position - center) + (reverse ? 25f : -25f).Degrees()).ToDirection());
                return $"run {direction} along the wall";
            }
            for (var j = 0; j < countJ; ++j)
            {
                var (current, next) = _huntJumps[j];
                if (next == id && current == target)
                {
                    AddSpot(16.5f * (Angle.FromDirection(chaser.Position - center) + (ccw ? 70f : -70f).Degrees()).ToDirection());
                    return $"you are next, get ahead of the chaser and run {(ccw ? "counterclockwise" : "clockwise")}";
                }
            }
        }
        return count != 0 && !_huntsRunning ? "stay middle until the portals fire" : "";
    }
}

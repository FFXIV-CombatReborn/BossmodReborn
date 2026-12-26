namespace BossMod.Dawntrail.Savage.M09SVampFatale;

using static M09SVampFataleConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M09SVampFataleConfig _config = Service.Config.Get<M09SVampFataleConfig>();
    private readonly List<(float Angle, WPos Position)> _cells = [with(4)];
    private int _cellSets;
    private BitMask _dropped;

    private static readonly WDir[] _stompToxic = [new(0f, -12f), new(0f, 12f), new(-13.5f, 13.5f), new(13.5f, 13.5f), new(-12f, 0f), new(12f, 0f), new(-13.5f, -13.5f), new(13.5f, -13.5f)];
    private static readonly WDir[] _stompGame8 = [new(0f, -8.8f), new(0f, 8.8f), new(-14.5f, 14.5f), new(14.5f, 14.5f), new(-8.8f, 0f), new(8.8f, 0f), new(-14.5f, -14.5f), new(14.5f, -14.5f)];
    private static readonly Angle[] _puddles = [-157.5f.Degrees(), 22.5f.Degrees(), -67.5f.Degrees(), 112.5f.Degrees(), -22.5f.Degrees(), 67.5f.Degrees(), -112.5f.Degrees(), 157.5f.Degrees()];
    private static readonly string[] _puddleNames = ["NNW", "SSE", "WSW", "ENE", "SSW", "ESE", "WNW", "NNE"];
    private static readonly string[] _ordinals = ["1st", "2nd", "3rd", "4th"];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Game8 => _config.WTFDIGStrategy == WTFDIGStrat.Game8;
    private bool OwnCells(PartyRolesConfig.Assignment assignment) => IsGroup1(assignment) == (_cellSets == 1);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.BloodyBondage)
        {
            return;
        }
        if (_cells.Count is 0 or 4)
        {
            _cells.Clear();
            ++_cellSets;
        }
        var position = spell.LocXZ;
        _cells.Add(((541f - Angle.FromDirection(position - Arena.Center).Deg) % 360f - 1f, position));
        _cells.Sort(static (a, b) => a.Angle.CompareTo(b.Angle));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AetherlettingPuddle)
        {
            _dropped.Set(Raid.FindSlot(spell.TargetID));
        }
    }

    public override void Update()
    {
        if (!_config.UseWTFDIG)
        {
            return;
        }

        if (_cells.Count == 4 && Module.FindComponent<BloodyBondage>()?.Towers is { Count: 4 } cells)
        {
            var towers = CollectionsMarshal.AsSpan(cells);
            var group = _cellSets == 1 ? 0 : 1;
            for (var i = 0; i < 4; ++i)
            {
                ref var tower = ref towers[i];
                for (var j = 0; j < 4; ++j)
                {
                    if (tower.Position.AlmostEqual(_cells[j].Position, 1f))
                    {
                        tower.ForbiddenSoakers = EveryoneExcept((PartyRolesConfig.Assignment)(2 * TowerRole(j) + group));
                        break;
                    }
                }
            }
        }

        if (Module.FindComponent<BloodyBondageUndeadDeathmatch>()?.Towers is { Count: 2 } deathmatch)
        {
            var towers = CollectionsMarshal.AsSpan(deathmatch);
            for (var i = 0; i < 2; ++i)
            {
                ref var tower = ref towers[i];
                tower.ForbiddenSoakers = IsNorthwest(tower.Position)
                    ? EveryoneExcept(PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.M1, PartyRolesConfig.Assignment.R1)
                    : EveryoneExcept(PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.M2, PartyRolesConfig.Assignment.R2);
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<CurseOfTheBombpyre>() is { } bombpyre && bombpyre.IsSpreadTarget(actor))
        {
            return Stomp(slot, actor, assignment);
        }

        if (Module.FindComponent<AetherlettingPuddle>() is { } puddles)
        {
            return Aetherletting(puddles, slot, actor, assignment);
        }

        if (Module.FindComponent<AetherlettingCross>() is { } crosses)
        {
            AddSpot(NearestSafe(Arena.Center, slot, actor, 0.5f, crosses));
            return "stay near the middle for the crosses";
        }

        if (Module.FindComponent<Plummet>() is { } plummet && plummet.Towers.Count != 0)
        {
            return Plummet(plummet, assignment);
        }

        if (Module.FindComponent<FatalFlail>() is { ActiveActorsCount: > 0 } || Module.FindComponent<DeadlyDoornail>() is { ActiveActorsCount: > 0 })
        {
            return IsTank(assignment) || Game8 && IsMelee(assignment) ? $"kill the {(IsGroup1(assignment) ? "north" : "south")} flail"
                : IsMelee(assignment) ? "kill the doornail, switch to a flail if its circle gets too big" : "kill the doornail";
        }

        if (Module.FindComponent<BloodyBondage>()?.Towers.Count > 0 && _cells.Count == 4)
        {
            if (!OwnCells(assignment))
            {
                AddSpot(Arena.Center + 4f * GapDirection(WideGap()));
                return "not your towers, stay close to the boss for the cleaves";
            }
            var index = TowerOrder(assignment);
            AddSpot(_cells[index].Position);
            return $"{_ordinals[index]} tower clockwise from north";
        }

        var amp = Module.FindComponent<UltrasonicAmp>()?.CurrentBaits.Count > 0;
        if (amp || Module.FindComponent<UltrasonicSpreadTank>()?.CurrentBaits.Count > 0 || Module.FindComponent<UltrasonicSpreadRest>()?.CurrentBaits.Count > 0
            || Module.FindComponent<UltrasonicSpreadDPS>()?.CurrentBaits.Count > 0)
        {
            return Cleaves(amp, assignment);
        }

        if (Module.FindComponent<BloodyBondageUndeadDeathmatch>() is { } deathmatch && deathmatch.Towers.Count != 0)
        {
            var group1 = IsGroup1(assignment);
            var towers = CollectionsMarshal.AsSpan(deathmatch.Towers);
            var len = towers.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var tower = ref towers[i];
                if (IsNorthwest(tower.Position) == group1)
                {
                    AddSpot(tower.Position);
                }
            }
            return $"light party tower {(group1 ? "north/west" : "south/east")}";
        }

        return "";
    }

    private string Stomp(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var stomp = Module.FindComponent<VampStomp>();
        var spot = (Game8 ? _stompGame8 : _stompToxic)[(int)assignment];
        var close = IsTank(assignment) || IsMelee(assignment);
        if (close && stomp != null)
        {
            spot = 12f * spot.Normalized();
        }
        var bats = Module.FindComponent<BlastBeat>();
        var position = NearestSafe(Arena.Center + spot, slot, actor, 0.5f, stomp, bats);
        AddSpot(IsSafe(position, slot, actor, 0.5f, stomp, bats) ? position : NextSafe(position, slot, actor, DateTime.MaxValue, stomp, bats));
        return Game8 ? close ? $"dodge the first bats, then pop close {Direction(spot)}" : $"dodge the bats and pop far {Direction(spot)}" : $"dodge near your {Direction(spot)} spot";
    }

    private string Aetherletting(AetherlettingPuddle puddles, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var name = _puddleNames[(int)assignment];
        var cones = Module.FindComponent<AetherlettingCone>();
        var dropped = _dropped[slot];
        var angle = _puddles[(int)assignment];
        var aoes = cones != null ? cones.ActiveAOEs(slot, actor) : [];
        var len = Math.Min(aoes.Length, 2);
        for (var i = 0; i < len; ++i)
        {
            var offset = (angle - aoes[i].Rotation).Normalized();
            if (Math.Abs(offset.Deg) < 25f)
            {
                var shift = dropped ? 12f : 3f;
                angle += (offset.Rad > 0f ? shift : -shift).Degrees();
                break;
            }
        }
        if (dropped)
        {
            AddSpot(len != 0 ? Arena.Center + 4f * angle.ToDirection() : Arena.Center);
            return "back to the middle";
        }
        var target = puddles.IsSpreadTarget(actor);
        AddSpot(Arena.Center + (target ? 19f : 14f) * angle.ToDirection());
        return target ? $"drop your puddle {name} at the edge" : $"wait {name}, drop your puddle at the edge when it is your turn";
    }

    private string Plummet(Plummet plummet, PartyRolesConfig.Assignment assignment)
    {
        if (!IsTank(assignment))
        {
            return "stay out of the red circle";
        }
        var north = assignment == PartyRolesConfig.Assignment.MT;
        var towers = CollectionsMarshal.AsSpan(plummet.Towers);
        var best = towers[0].Position;
        var len = towers.Length;
        for (var i = 1; i < len; ++i)
        {
            if (towers[i].Position.Z < best.Z == north)
            {
                best = towers[i].Position;
            }
        }
        AddSpot(best);
        return $"take the {(north ? "north" : "south")} tower";
    }

    private string Cleaves(bool amp, PartyRolesConfig.Assignment assignment)
    {
        if (_cells.Count != 4)
        {
            return "";
        }
        if (OwnCells(assignment))
        {
            return "kill your cell";
        }

        var wide = WideGap();
        if (amp || IsTank(assignment))
        {
            AddSpot(Arena.Center + 6f * GapDirection(wide));
            return amp ? "light party stack in the wide gap" : "cleave in the wide gap";
        }

        var healer = IsSupport(assignment);
        var first = -1;
        var last = -1;
        for (var i = 1; i < 4; ++i)
        {
            var gap = (wide + i) & 3;
            if (GapSize(gap) > 60f)
            {
                first = first < 0 ? gap : first;
                last = gap;
            }
        }
        if (first < 0)
        {
            return "";
        }
        AddSpot(Arena.Center + 6f * GapDirection(healer != Game8 ? first : last));
        return Game8 ? healer ? "cleave in the 2nd gap clockwise of the wide gap" : "stack in the 1st gap clockwise of the wide gap"
            : healer ? "cleave in the next gap clockwise of the tank" : "stack in the next gap counterclockwise of the tank";
    }

    private int WideGap()
    {
        var wide = 0;
        for (var i = 1; i < 4; ++i)
        {
            if (GapSize(i) > GapSize(wide))
            {
                wide = i;
            }
        }
        return wide;
    }

    private float GapSize(int index) => (_cells[(index + 1) & 3].Angle - _cells[index].Angle + 360f) % 360f;

    private WDir GapDirection(int index) => (180f - _cells[index].Angle - 0.5f * GapSize(index)).Degrees().ToDirection();

    private int TowerOrder(PartyRolesConfig.Assignment assignment)
    {
        var role = (int)assignment >> 1;
        return Game8 ? role switch
        {
            1 => 3,
            2 => 1,
            3 => 2,
            _ => 0
        } : role;
    }

    private int TowerRole(int order) => Game8 ? order switch
    {
        1 => 2,
        2 => 3,
        3 => 1,
        _ => 0
    } : order;

    private bool IsNorthwest(WPos position)
    {
        var offset = position - Arena.Center;
        return offset.X + offset.Z < 0f;
    }
}

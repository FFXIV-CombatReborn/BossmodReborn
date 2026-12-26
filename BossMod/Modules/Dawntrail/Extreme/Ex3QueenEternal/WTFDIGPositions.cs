namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly Ex3QueenEternalConfig _config = Service.Config.Get<Ex3QueenEternalConfig>();
    private Angle? _titheCone;
    private bool _chainsAssigned;
    private bool _earthTowersResolved;
    private bool _firstMeteorsPlaced;
    private DateTime _authorityStart;
    private BitMask _pillars;
    private BitMask _rays;

    private static readonly WPos _center = new(100f, 100f);
    private static readonly WPos _windCenter = new(100f, 92.5f);
    private static readonly WDir[] _proteans = Mirror(new(-18.8f, -16.5f), new(-16f, -10f), new(-11.5f, -4.2f), new(-4.7f, -1.1f));
    private static readonly WDir[] _towers = Mirror(new(-6f, -12f), new(-6f, 0f), new(-10f, -12f), new(-10f, 0f));
    private static readonly WDir[] _meteors = Mirror(new(-5.8f, -10f), new(-5.8f, -4.2f), new(-10.2f, -10f), new(-10.2f, -4.2f));
    private static readonly WDir[] _radicalShift = Mirror(new(-8.4f, -13.3f), new(-4.3f, -5.7f), new(-8.1f, -2f), new(-11.85f, 1.85f));
    private static readonly string[] _corners = ["NE", "NW", "SE", "SW", "NW", "NE", "SW", "SE"];
    private static readonly int[] _westToEast = [0, 7, 3, 4, 1, 6, 2, 5];
    private static readonly int[] _northToSouth = [0, 1, 6, 7, 2, 3, 4, 5];

    protected override bool Enabled => _config.UseWTFDIG;

    public override void Update()
    {
        if (Module.FindComponent<Aethertithe>() is { AOE.Length: > 0 } tithe)
        {
            _titheCone = tithe.AOE[0].Rotation;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GravityPillar && Raid.FindSlot(spell.TargetID) is var slot && slot >= 0)
        {
            _pillars.Set(slot);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AbsoluteAuthorityPuddles)
        {
            _authorityStart = WorldState.CurrentTime;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        switch (tether.ID)
        {
            case (uint)TetherID.MissingLink:
                _chainsAssigned = true;
                break;
            case (uint)TetherID.GravityRay:
                if (Raid.FindSlot(source.InstanceID) is var slot && slot >= 0)
                {
                    _rays.Set(slot);
                }
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.LawsOfEarthBurst:
                _earthTowersResolved = true;
                break;
            case (uint)AID.MeteorImpactPlatform:
                _firstMeteorsPlaced = true;
                break;
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var group = IsGroup1(assignment) ? "west" : "east";

        if (Module.FindComponent<Retribute>() != null && _titheCone is { } cone)
        {
            var coneSide = Math.Sign((int)cone.Deg);
            var middle = coneSide == (IsGroup1(assignment) ? -1 : 1);
            AddSpot(_center + (middle ? new(-0.9f * coneSide, -5.7f) : Side(assignment, 12.5f, -8.8f)));
            return $"light party line stack {(middle ? "middle" : group)}";
        }

        if (Module.FindComponent<Aeroquell>()?.Active == true)
        {
            AddSpot(_windCenter + (IsGroup1(assignment) ? new WDir(-5.6f, -4.4f) : new WDir(5.6f, 4.4f)));
            return $"light party stack {(IsGroup1(assignment) ? "northwest" : "southeast")}";
        }

        if (Module.FindComponent<MissingLink>() != null && IsTethered(actor, (uint)TetherID.MissingLink))
        {
            AddSpot(_center + (IsSupport(assignment) ? new WDir(-10f, 2.7f) : new WDir(9.3f, -18f)));
            return $"stretch the chains {(IsSupport(assignment) ? "southwest" : "northeast")}";
        }

        if (Module.FindComponent<WindOfChange>() != null)
        {
            var pushedEast = actor.FindStatus((uint)SID.WestWindOfChange) != null;
            if (!pushedEast && actor.FindStatus((uint)SID.EastWindOfChange) == null)
            {
                return "";
            }
            AddSpot(_center + new WDir(pushedEast ? -11.3f : 11.3f, IsSupport(assignment) ? 2.5f : -17.5f));
            return $"get knocked {(pushedEast ? "east" : "west")} from the {(IsSupport(assignment) ? "south" : "north")} {(pushedEast ? "west" : "east")} edge";
        }

        if (!_chainsAssigned && Module.FindComponent<AeroquellTwister>() != null)
        {
            AddSpot(_windCenter);
            return "wait in the middle for the chains";
        }

        if (Module.FindComponent<DivideAndConquerBait>() != null)
        {
            AddSpot(_center + _proteans[index]);
            return "fan spread";
        }

        if (Module.FindComponent<DivideAndConquerAOE>() != null)
        {
            return "dodge between the lines";
        }

        if (Module.FindComponent<VirtualShiftEarth>() is { } earth)
        {
            return Earth(earth, slot, actor, assignment);
        }

        if (Module.FindComponent<Coronation>() is { } coronation && coronation.Groups.Count != 0)
        {
            return Laser(coronation, slot, actor);
        }

        if (Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.AbsoluteAuthorityPuddles)
        {
            AddSpot(_center + new WDir(-17.5f, -18.5f));
            return "stack northwest";
        }

        if (Module.FindComponent<AbsoluteAuthorityPuddles>() != null || Module.FindComponent<AbsoluteAuthorityHeel>() != null)
        {
            var progress = (float)Math.Clamp((WorldState.CurrentTime - _authorityStart).TotalSeconds / 8.5d, 0d, 1d);
            AddSpot(_center + new WDir(-17.5f + 36f * progress, -18.5f));
            return progress < 1f ? "walk along the north wall to the northeast corner, drop puddles behind you" : "stay stacked in the northeast corner and mitigate";
        }

        if (Module.FindComponent<AbsoluteAuthorityKnockback>() != null)
        {
            return "use knockback immunity";
        }

        if (Module.FindComponent<Rush>() is { } rush)
        {
            return Icicle(rush, actor);
        }

        if (Module.FindComponent<IceDart>() is { } darts && darts.NumCasts < 8 && (darts.NumCasts != 0 || darts.CurrentBaits.Count != 0))
        {
            return Darts(darts.NumCasts / 2, assignment);
        }

        if (_config.WTFDIGRadicalShift && Module.FindComponent<RadicalShiftAOE>() is { } spread)
        {
            spread.ExtraAISpreadThreshold = 0f;
            AddSpot(_center + _radicalShift[index]);
            return "stay on your spot, it is safe on every platform";
        }
        return "";
    }

    private string Earth(VirtualShiftEarth earth, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var group = IsGroup1(assignment) ? "west" : "east";

        if (Module.FindComponent<LawsOfEarthBurst1>() != null)
        {
            AddSpot(_center + _towers[index]);
            return $"land and take the {_corners[index]} tower on the {group} platform";
        }

        if (Module.FindComponent<LawsOfEarthBurst2>() != null)
        {
            return Empire(earth, slot, assignment);
        }

        if (Module.FindComponent<MeteorImpact>() != null)
        {
            if (_firstMeteorsPlaced)
            {
                AddFloatingSpot(earth, slot, new(0f, -7.5f));
                return "float and drop your meteor in the gap";
            }
            AddSpot(_center + _meteors[index]);
            return $"float, meteor on the {_corners[index]} of the {group} platform";
        }

        if (Module.FindComponent<WeightyBlow>() is { } blow)
        {
            var west = actor.Position.X < _center.X;
            if (CoverSpot(blow, west) is { } cover)
            {
                AddSpot(cover);
            }
            return "land and hide behind a meteor";
        }

        if (!_earthTowersResolved)
        {
            AddFloatingSpot(earth, slot, new(0f, -7.5f));
            return "float to the middle";
        }
        return "";
    }

    private string Empire(VirtualShiftEarth earth, int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_pillars[slot])
        {
            var west = TakesWest(_pillars, slot, assignment);
            AddFloatingSpot(earth, slot, new(west ? -19.2f : 19.2f, -2.4f));
            return $"float {(west ? "west" : "east")} with your AOE";
        }
        if (_rays[slot])
        {
            var west = TakesWest(_rays, slot, assignment);
            AddFloatingSpot(earth, slot, new(west ? -18.5f : 18.5f, -18.5f));
            return $"float to the {(west ? "northwest" : "northeast")} corner with your tether";
        }
        if (_pillars == default || _rays == default)
        {
            return "";
        }

        var order = _westToEast[(int)assignment];
        var rank = 0;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (IsTowerSoaker(i) && _westToEast[(int)AssignmentOf(i)] < order)
            {
                ++rank;
            }
        }
        var westTower = rank < 2;
        var north = true;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (i == slot || !IsTowerSoaker(i))
            {
                continue;
            }
            var otherOrder = _westToEast[(int)AssignmentOf(i)];
            var otherRank = 0;
            for (var j = 0; j < PartyState.MaxPartySize; ++j)
            {
                if (IsTowerSoaker(j) && _westToEast[(int)AssignmentOf(j)] < otherOrder)
                {
                    ++otherRank;
                }
            }
            if (otherRank < 2 == westTower && _northToSouth[(int)AssignmentOf(i)] < _northToSouth[(int)assignment])
            {
                north = false;
            }
        }
        AddSpot(_center + new WDir(westTower ? -8f : 8f, north ? -11f : -1f));
        return $"stay grounded, take the {(north ? "north" : "south")} tower on the {(westTower ? "west" : "east")} platform";
    }

    private bool IsTowerSoaker(int slot) => !_pillars[slot] && !_rays[slot] && AssignmentOf(slot) < PartyRolesConfig.Assignment.Unassigned;

    private bool TakesWest(BitMask targets, int slot, PartyRolesConfig.Assignment assignment)
    {
        foreach (var other in targets.SetBits())
        {
            var otherAssignment = AssignmentOf(other);
            if (other != slot && otherAssignment < PartyRolesConfig.Assignment.Unassigned && IsGroup1(otherAssignment) == IsGroup1(assignment))
            {
                return assignment < otherAssignment;
            }
        }
        return IsGroup1(assignment);
    }

    private void AddFloatingSpot(VirtualShiftEarth earth, int slot, WDir offset)
    {
        if (earth.Flying[slot])
        {
            AddSpot(_center + offset);
        }
    }

    private static WPos? CoverSpot(WeightyBlow blow, bool west)
    {
        var source = new WPos(west ? 92f : 108f, 79.5f);
        Actor? best = null;
        var bestScore = float.MinValue;
        var count = blow.Boulders.Count;
        for (var i = 0; i < count; ++i)
        {
            var boulder = blow.Boulders[i];
            var position = boulder.Position;
            if (position.X < _center.X != west || !VirtualShiftEarth.OnPlatform(position))
            {
                continue;
            }
            var score = position.Z + (Math.Abs(position.X - _center.X) > 8f ? 20f : 0f);
            if (score > bestScore)
            {
                best = boulder;
                bestScore = score;
            }
        }
        return best == null ? null : best.Position + 3.2f * (best.Position - source).Normalized();
    }

    private string Laser(Coronation coronation, int slot, Actor actor)
    {
        var count = coronation.Groups.Count;
        for (var i = 0; i < count; ++i)
        {
            var laser = coronation.Groups[i];
            if (!laser.Contains(actor))
            {
                continue;
            }
            var facing = laser.Source.Rotation.ToDirection();
            var edge = Math.Abs(facing.X) > Math.Abs(facing.Z) ? new WDir(facing.X > 0f ? -1f : 1f, 0f) : new WDir(0f, facing.Z > 0f ? -1f : 1f);
            var corner = edge + (_config.WTFDIGCoronationStrategy == Ex3QueenEternalConfig.WTFDIGCoronation.CCW ? edge.OrthoL() : edge.OrthoR());
            var partner = laser.LeftPartner == actor ? laser.RightPartner : laser.LeftPartner;
            if (partner == null)
            {
                AddSpot(_center + 18.7f * edge);
                AddSpot(_center + 18.7f * corner);
                return $"one of you {Direction(edge)}, the other in the {Direction(corner)} corner";
            }
            var takesEdge = Raid.FindSlot(partner.InstanceID) is not (>= 0 and < PartyState.MaxPartySize and var other) || AssignmentOf(slot) < AssignmentOf(other);
            var own = _center + 18.7f * (takesEdge ? edge : corner);
            if (partner.Position.InCircle(own, 4f) && !actor.Position.InCircle(own, 4f))
            {
                takesEdge = !takesEdge;
            }
            AddSpot(_center + 18.7f * (takesEdge ? edge : corner));
            return takesEdge ? $"{Direction(edge)}, your partner in the {Direction(corner)} corner" : $"{Direction(corner)} corner, your partner {Direction(edge)}";
        }
        return "";
    }

    private static string Icicle(Rush rush, Actor actor)
    {
        var count = rush.CurrentBaits.Count;
        for (var i = 0; i < count; ++i)
        {
            var bait = rush.CurrentBaits[i];
            if (bait.Target != actor)
            {
                continue;
            }
            var source = bait.Source.Position;
            return source.Z > 110f ? $"stretch over the {(Math.Abs(source.X - _center.X) < 6f ? "south" : "north")} bridge, one player at a time"
                : "stretch after the first set crossed, one player at a time per bridge";
        }
        return "";
    }

    private string Darts(int set, PartyRolesConfig.Assignment assignment)
    {
        var melee = assignment is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
        if (set == 0 ? melee : IsTank(assignment))
        {
            AddSpot(_center + Side(assignment, 14.5f, -18.5f));
            var corner = IsGroup1(assignment) ? "northwest" : "northeast";
            return set switch
            {
                0 => $"take a tether over the north bridge to the {corner} corner",
                1 => $"take a tether to the {corner} corner",
                _ => $"invulnerability, keep the tether in the {corner} corner"
            };
        }
        AddSpot(_center + new WDir(0f, melee || IsTank(assignment) ? -3f : 3.5f));
        return "line stack in the middle";
    }
}

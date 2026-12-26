using static BossMod.Dawntrail.Savage.M10STheXtremes.M10STheXtremesConfig;

namespace BossMod.Dawntrail.Savage.M10STheXtremes;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M10STheXtremesConfig _config = Service.Config.Get<M10STheXtremesConfig>();
    private readonly DebuffTracker _debuffs = module.FindComponent<DebuffTracker>()!;
    private WPos _floaterStart;
    private AlleyOopWater.State _alley;
    private Angle _clockNorth;
    private bool _reverse;
    private WPos _waveOrigin;
    private Angle _waveRotation;
    private bool _wave;
    private bool _waveHit;
    private float _varialZ = 1f;
    private BitMask _airFire;
    private BitMask _airWater;

    private static readonly int[] _clock = [0, 4, 6, 2, 5, 3, 7, 1];
    private static readonly string[] _clockNames = ["front", "front right", "right", "back right", "back", "back left", "left", "front left"];
    private static readonly string[] _compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] _ordinals = ["1st", "2nd", "3rd", "4th"];
    private static readonly WDir[] _infernoToxic = [new(4.9f, 12.4f), new(13.9f, -1f), new(-4f, 14.2f), new(15.7f, -6.6f), new(10.2f, 10.4f), new(12.2f, 4.6f), new(-16.3f, 14.4f), new(-9.9f, 14.2f)];
    private static readonly WDir[] _infernoOCE = [new(0f, -19.3f), new(7.4f, -19.3f), new(9.1f, 11.6f), new(9.1f, 3.5f), new(9.1f, -14.1f), new(9.1f, -8.7f), new(-8.7f, -19.3f), new(9.1f, -3.2f)];
    private static readonly WDir[] _firePuddles = [new(13f, 3f), new(19f, 3f), new(13f, -3f), new(19f, -3f)];
    private static readonly WDir[] _varial = [new(5.2f, 18.9f), new(18.7f, 18.7f), new(10.5f, 18.9f), new(19f, 12.5f)];
    private static readonly WDir[] _jumpsToxic = [new(-10.4f, -10.2f), new(9.7f, -10.2f), new(9.6f, 10f), new(-10.2f, 10f)];
    private static readonly WDir[] _jumpsNomnom = [new(16.5f, -16.6f), new(12.6f, 11.4f), new(8f, -16.3f), new(5.6f, 11f)];
    private static readonly WDir[] _jumpsOCE = [new(17.8f, -16f), new(16.6f, 8f), new(9.2f, -17.7f), new(8f, 11.3f)];
    private static readonly WDir[] _splitPuddles = Mirror(new(-19f, -11f), new(-19f, 18.5f), new(-19f, 11f), new(-19f, -18.5f));
    private static readonly WDir[] _splitNear = [new(-4f, -4f), new(4f, -4f), new(0f, 8f), new(0f, 8f), new(-4f, 4f), new(4f, 4f), new(0f, -8f), new(0f, -8f)];
    private static readonly WDir[] _splitFar = Mirror(new(-6f, -4f), new(-6f, 19f), new(-6f, 4f), new(-6f, -19f));
    private static readonly WDir[] _splitPairs = Mirror(new(-9.5f, -13f), new(-9.5f, 12.7f), new(-9.5f, 12.7f), new(-9.5f, -13f));
    private static readonly float[] _boardAnglesBlue = [30f, -30f, 90f, -90f];
    private static readonly float[] _boardAnglesRed = [20f, -20f, 60f, -60f];
    private static readonly float[] _stackAngles = [0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Fire(int slot) => _debuffs.FirePlayers[slot];

    private static int Role(PartyRolesConfig.Assignment assignment) => (int)assignment >> 1;

    public override void Update()
    {
        if (Module.FindComponent<AlleyOopWater>() is { } cones && cones.CurrentState != AlleyOopWater.State.None)
        {
            _alley = cones.CurrentState;
        }

        if (!_config.UseWTFDIG)
        {
            return;
        }

        if (Module.FindComponent<AlleyOopInferno>() is { } inferno)
        {
            inferno.ExtraAISpreadThreshold = 0f;
        }

        if (Module.FindComponent<DeepAerial>()?.Towers is { Count: > 0 } towers)
        {
            towers.Ref(0).ForbiddenSoakers = EveryoneExcept(PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.H2);
        }

        if (Module.FindComponent<DeepImpact>() is { } impact && Module.FindComponent<Pyrorotation>()?.Stacks is { Count: > 0 } stacks)
        {
            BitMask baiter = default;
            for (var i = 0; i < PartyState.MaxPartySize && impact.NumCasts == 0; ++i)
            {
                if (AssignmentOf(i) == PartyRolesConfig.Assignment.OT)
                {
                    baiter.Set(i);
                }
            }
            stacks.Ref(0).ForbiddenPlayers = baiter;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FlameFloaterCast:
                _floaterStart = caster.Position;
                break;
            case (uint)AID.DiversDareRed:
                _floaterStart = default;
                break;
            case (uint)AID.AlleyOopDoubleDipCast:
            case (uint)AID.ReverseAlleyOopCast:
                _reverse = spell.Action.ID == (uint)AID.ReverseAlleyOopCast;
                _clockNorth = spell.Rotation;
                break;
            case (uint)AID.SickestTakeOff:
                _waveOrigin = spell.LocXZ;
                _waveRotation = spell.Rotation;
                _wave = true;
                _waveHit = false;
                break;
            case (uint)AID.DeepVarial:
                _varialZ = spell.LocXZ.Z < Arena.Center.Z ? -1f : 1f;
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SickSwell1:
                _waveHit = true;
                break;
            case (uint)AID.AwesomeSplash:
            case (uint)AID.AwesomeSlab:
                _wave = false;
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.XtremeFiresnaking or (uint)SID.XtremeWatersnaking && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            if (status.ID == (uint)SID.XtremeFiresnaking)
            {
                _airFire.Set(slot);
            }
            else
            {
                _airWater.Set(slot);
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (((M10STheXtremes)Module).DeepBlue() is not { } blue)
        {
            return "";
        }

        if (Module.FindComponent<Firesnaking>() is { Active: true } || Module.FindComponent<XtremeFiresnaking>() is { Active: true })
        {
            var away = blue.Position - Module.PrimaryActor.Position;
            away = away.LengthSq() > 1f ? away.Normalized() : new(-1f, 0f);
            var group1 = IsGroup1(assignment);
            AddSpot(group1 ? blue.Position + 4.5f * away : Module.PrimaryActor.Position - 4.5f * away);
            return group1 ? "group 1 next to the blue boss for the debuffs" : "group 2 next to the red boss for the debuffs";
        }

        if (Module.FindComponent<FlameFloater>() is { Active: true } floater)
        {
            return Floater(floater, slot, actor);
        }

        if (_floaterStart != default)
        {
            return Opening(slot, actor, assignment);
        }

        if (Module.FindComponent<InsaneAirTest>() is { } air)
        {
            return InsaneAir(air, slot, actor, assignment);
        }

        if (Module.FindComponent<DeepAerial>() is { Towers.Count: > 0 })
        {
            var healer = Role(assignment) == 1;
            if (healer)
            {
                AddSpot(Arena.Center);
            }
            return healer ? "healers take the tower" : "leave the tower to the healers";
        }

        if (Module.FindComponent<RedTether>() is { } redTether && Module.FindComponent<BlueTether>() is { } blueTether)
        {
            return Aerial(redTether, blueTether, blue, actor);
        }

        if (Module.FindComponent<AwesomeSplashSlab>() is { Active: true } slab && Module.FindComponent<FreakyPyrotation>() is not { Active: true }
            && Module.FindComponent<AlleyOopWaterAfter>() == null && !Fire(slot))
        {
            return TakeOff(slab, slot, assignment);
        }

        if (Module.FindComponent<AlleyOopWaterAfter>() is { } after)
        {
            if (after.ActiveAOEs(slot, actor).Length != 0)
            {
                return SecondHit(after, blue, slot, actor, assignment);
            }
            if (Module.FindComponent<AlleyOopWater>() is { NumCasts: 0 })
            {
                return Proteans(blue, slot, assignment);
            }
        }

        if (Module.FindComponent<FreakyPyrotation>() is { Active: true })
        {
            var spot = _splitPairs[(int)assignment];
            AddSpot(spot);
            return $"pair stack {Direction(spot)} with {assignment switch
            {
                PartyRolesConfig.Assignment.MT => "R1",
                PartyRolesConfig.Assignment.OT => "R2",
                PartyRolesConfig.Assignment.H1 => "M1",
                PartyRolesConfig.Assignment.H2 => "M2",
                PartyRolesConfig.Assignment.M1 => "H1",
                PartyRolesConfig.Assignment.M2 => "H2",
                PartyRolesConfig.Assignment.R1 => "MT",
                _ => "OT"
            }}";
        }

        if (Module.FindComponent<FlameFloaterSplit>()?.Casters.Count > 0)
        {
            return SplitPuddles(assignment);
        }

        if (Module.FindComponent<AlleyOopInferno>() is { } inferno)
        {
            return inferno.CurrentState switch
            {
                AlleyOopInferno.State.SplitArena => SplitPuddles(assignment),
                AlleyOopInferno.State.DeepVarial => Varial(slot, assignment),
                _ => ""
            };
        }

        if (Module.FindComponent<HotAerial>() is { } jumps)
        {
            return Fire(slot) ? jumps.NumJumps < 4 || _wave ? Jumps(jumps, slot, actor, assignment) : Cutback(slot, actor, assignment)
                : _wave ? "" : jumps.NumJumps < 4 ? "stay near the middle for the wave" : Cutback(slot, actor, assignment);
        }

        if (Module.FindComponent<DeepImpact>() != null)
        {
            return Module.FindComponent<Pyrorotation>() is { } pyro ? FinalStacks(pyro, blue, assignment) : Buster(blue, slot, assignment);
        }

        return "";
    }

    private string Floater(FlameFloater floater, int slot, Actor actor)
    {
        var order = floater.BaitOrder(slot);
        if (order < 0)
        {
            return "stay inside, out of the charges";
        }
        var (wall, side) = FloaterFrame();
        var spot = _config.WTFDIGStrategy == WTFDIGStrat.OCE ? order switch
        {
            0 => 19f * wall + 19f * side,
            1 => 19f * wall - 3.4f * side,
            2 => 13.7f * wall + 19f * side,
            _ => 13.7f * wall - 3.4f * side
        } : order switch
        {
            0 => 19f * wall + 19f * side,
            1 => -4f * wall + 19f * side,
            2 => 14.5f * wall + 14.5f * side,
            _ => 19f * wall - 1.7f * side
        };
        AddSpot(NearestSafe(Arena.Center + spot, slot, actor, 0.3f, floater, Module.FindComponent<FlameFloaterPuddle>()));
        return $"{(order == floater.NumCasts ? "your charge now" : $"{_ordinals[order]} charge")}: {(_config.WTFDIGStrategy == WTFDIGStrat.OCE ? order switch
        {
            0 => "counterclockwise corner",
            1 => "back where the boss started",
            2 => "same corner, next to the fire",
            _ => "where the boss started, next to the fire"
        } : order switch
        {
            0 => "counterclockwise corner",
            1 => "along the counterclockwise wall",
            2 => "back in the corner, inside the fire",
            _ => "back where the boss started"
        })}";
    }

    private (WDir wall, WDir side) FloaterFrame()
    {
        var wall = (_floaterStart - Arena.Center).Normalized();
        return (wall, wall.OrthoL());
    }

    private string Opening(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var (wall, side) = FloaterFrame();
        var oce = _config.WTFDIGStrategy == WTFDIGStrat.OCE;
        if (Module.FindComponent<AlleyOopInferno>() != null)
        {
            var spot = (oce ? _infernoOCE : _infernoToxic)[(int)assignment];
            AddSpot(NearestSafe(Arena.Center + spot.X * wall + spot.Z * side, slot, actor, 0.3f, Module.FindComponent<FlameFloaterPuddle>()));
            return $"drop your puddle along the fire, {(IsTank(assignment) || IsMelee(assignment) ? "close to" : "far from")} the boss";
        }

        if (Module.FindComponent<Pyrorotation>() is { } pyro)
        {
            if (Slice() is not { } slice)
            {
                return "";
            }
            AddSpot(NearestSafe(slice.Apex + (3.5f + 5f * pyro.CastCounter) * slice.Direction, slot, actor, 0.3f, Module.FindComponent<CutbackBlazePuddle>(), Module.FindComponent<PyrorotationPuddle>()));
            return "party stack in the safe slice, step back after each hit";
        }

        if (Slice() != null)
        {
            return "";
        }

        AddSpot(NearestSafe(Module.PrimaryActor.Position + 4.5f * (oce ? wall - side : wall + side).Normalized(), slot, actor, 0.3f, Module.FindComponent<FlameFloaterPuddle>(), Module.FindComponent<AlleyOopInfernoPuddle>()));
        return "stack between the boss and the fire, the slice behind the boss is safe";
    }

    private (WPos Apex, WDir Direction)? Slice()
    {
        var puddles = Module.Enemies((uint)OID.PuddleCutbackBlaze);
        for (var i = puddles.Count - 1; i >= 0; --i)
        {
            if (puddles[i].EventState != 7)
            {
                return (puddles[i].Position, -puddles[i].Rotation.ToDirection());
            }
        }
        return null;
    }

    private string TakeOff(AwesomeSplashSlab slab, int slot, PartyRolesConfig.Assignment assignment)
    {
        var stack = slab.Stacks.Count != 0;
        var group1 = IsGroup1(assignment);
        if (Module.FindComponent<FlameFloaterPuddle>() != null)
        {
            if (!_wave)
            {
                return "";
            }
            AddSpot(new WDir(group1 ? -10.5f : 10.5f, 0f) + (_waveHit ? 5f : -5f) * _waveRotation.ToDirection());
            return $"wave, then light party stack in the {(group1 ? "west" : "east")} half";
        }

        var snaking = _debuffs.WaterPlayers.Any();
        var name = stack ? snaking ? "water stack" : "light party stacks" : "spread";
        if (!_wave)
        {
            return snaking ? $"wave, then {name}" : $"wave, then {name}: {(group1 ? "left" : "right")} side facing the boss";
        }

        var away = _waveRotation.ToDirection();
        var right = away.OrthoL();
        var lane = (_waveOrigin - Arena.Center).Dot(right);
        lane = Math.Abs(lane) > 7f ? Math.Sign(lane) : 0f;
        float across;
        float along;
        if (snaking)
        {
            var east = lane * right.X;
            var role = Role(assignment);
            var toxic = _config.Snaking == WTFDIGSnaking.Toxic;
            along = 5f;
            if (stack)
            {
                across = toxic ? lane == 0f ? -18f : -1f : east < 0f ? -4.5f : east > 0f ? -8f : -13f;
            }
            else if (toxic || east < 0f)
            {
                var wide = lane != 0f;
                across = !toxic ? -5f : wide ? -1f : -18f;
                along = role switch
                {
                    0 => wide ? 18f : 15f,
                    1 => wide ? 3f : 1.6f,
                    2 => wide ? 10.5f : 8.3f,
                    _ => wide ? -4.5f : -5f
                };
            }
            else
            {
                across = (east > 0f ? -10f : -13.5f) + (role is 0 or 2 ? -4f : 4f);
                along += role < 2 ? 4f : -4f;
            }
            AddSpot(new WDir(across, 0f) + (_waveHit ? 10f - along : -along) * away);
            return $"wave, then {name}";
        }

        if (stack)
        {
            across = lane == 0f ? group1 ? -12f : 12f : lane < 0f ? group1 ? -2f : 10f : group1 ? -10f : 2f;
            along = 5f;
        }
        else
        {
            var outer = IsMelee(assignment) || Role(assignment) == 3;
            var column = group1 ? outer ? 0 : 1 : outer ? 3 : 2;
            across = lane == 0f ? column switch
            {
                0 => -17f,
                1 => -9.6f,
                2 => 9.6f,
                _ => 17f
            } : 7.7f * column - (lane < 0f ? 5f : 18.1f);
            along = Role(assignment) switch
            {
                0 => 18f,
                1 => 4f,
                2 => 11f,
                _ => -4f
            };
        }
        AddSpot(across * right + (_waveHit ? 10f - along : -along) * away);
        return $"wave, then {name}: {(group1 ? "left" : "right")} side facing the boss";
    }

    private string Proteans(Actor blue, int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_alley == AlleyOopWater.State.Snaking && Fire(slot))
        {
            var spot = _firePuddles[Role(assignment)];
            AddSpot(spot);
            return $"fire puddles in a box on the east wall: {Direction(new(spot.X - 16f, spot.Z))} corner";
        }

        if (_alley == AlleyOopWater.State.SplitArena && Module.FindComponent<AlleyOopInferno>() != null)
        {
            return SplitPuddles(assignment);
        }

        if (ProteanSpot(blue, assignment) is not { } position)
        {
            return _alley == AlleyOopWater.State.Snaking ? "wait for the blue boss to jump to a west corner" : "";
        }
        AddSpot(position);
        return _alley switch
        {
            AlleyOopWater.State.Snaking => IsTank(assignment) || _config.Snaking == WTFDIGSnaking.Nomnom && IsSupport(assignment) ? "tight cone spread, towards the middle" : "tight cone spread, in the corner",
            AlleyOopWater.State.SplitArena => $"cone spread, {(position.X < Arena.Center.X ? "west" : "east")} half",
            AlleyOopWater.State.PostInsane => $"puddle and cone at the {_compass[_clock[(int)assignment]]} wall",
            _ => $"cone spread, {_clockNames[_clock[(int)assignment]]} of the boss"
        };
    }

    private WPos? ProteanSpot(Actor blue, PartyRolesConfig.Assignment assignment)
    {
        var clock = _clock[(int)assignment];
        switch (_alley)
        {
            case AlleyOopWater.State.Snaking:
                if (Math.Abs(blue.Position.X - Arena.Center.X) < 15f)
                {
                    return null;
                }
                var sign = blue.Position.Z < Arena.Center.Z ? 1f : -1f;
                var angle = Role(assignment) switch
                {
                    0 => 0f,
                    1 => _config.Snaking == WTFDIGSnaking.Nomnom ? 30f : 132f,
                    2 => 180f,
                    _ => _config.Snaking == WTFDIGSnaking.Nomnom ? 150f : 156f
                };
                return blue.Position + new WDir(1f, 0f) + 4f * ((sign > 0f ? 0f : 180f) + sign * angle).Degrees().ToDirection();
            case AlleyOopWater.State.SplitArena:
                return IsGroup1(assignment) == (blue.Position.X < Arena.Center.X) ? blue.Position + _splitNear[(int)assignment] : Arena.Center + _splitFar[(int)assignment];
            case AlleyOopWater.State.PostInsane:
                return Arena.Center + ((clock & 1) == 0 ? 18f : 25.5f) * (180f - 45f * clock).Degrees().ToDirection();
            default:
                return blue.Position + 5.5f * (_clockNorth == default ? blue.Rotation - (45f * clock).Degrees() : _clockNorth - (45f * clock).Degrees()).ToDirection();
        }
    }

    private string SecondHit(AlleyOopWaterAfter after, Actor blue, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (_alley == AlleyOopWater.State.Snaking && Fire(slot) || ProteanSpot(blue, assignment) is not { } spot)
        {
            return "";
        }
        if (!_reverse && _alley is AlleyOopWater.State.BlueOnly or AlleyOopWater.State.PostInsane)
        {
            var origin = _alley == AlleyOopWater.State.BlueOnly ? blue.Position : Arena.Center;
            spot = origin + (spot - origin).Rotate(-22.5f.Degrees());
        }
        AddSpot(NearestSafe(spot, slot, actor, 0.3f, after, Module.FindComponent<AlleyOopInfernoPuddle>(), Module.FindComponent<FlameFloaterPuddle>()));
        return _reverse ? "reverse: stay in your cone" : "double-dip: step into the gap next to your cone";
    }

    private string Varial(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<AwesomeSplashSlabAerial>() is not { } water || Module.FindComponent<DeepVarial>()?.Casters.Count == 0)
        {
            return "";
        }
        var wall = _varialZ > 0f ? "south" : "north";
        if (Fire(slot))
        {
            var fire = _varial[Role(assignment)];
            AddSpot(new WDir(fire.X, _varialZ * fire.Z));
            return $"puddle spread along the {wall} wall, east half";
        }
        if (water.Stacks.Count != 0)
        {
            AddSpot(new WDir(-13.5f, 17f * _varialZ));
            return $"water stack at the {wall} wall, west half";
        }
        var spot = _varial[Role(assignment)];
        AddSpot(new WDir(-spot.X, _varialZ * spot.Z));
        return $"water spread along the {wall} wall, west half";
    }

    private string Jumps(HotAerial jumps, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var order = Role(assignment);
        var toxic = _config.Snaking == WTFDIGSnaking.Toxic;
        var lane = _waveOrigin.X - Arena.Center.X;
        var middle = _wave && Math.Abs(lane) < 7f;
        if (jumps.NumJumps >= 4)
        {
            AddSpot(!middle ? new(toxic ? lane < 0f ? 7f : -9f : 3f, 0f) : _waveHit ? new(3f, 0f) : toxic ? new(-9f, 0f) : new WDir(-8.5f, 7f * _waveRotation.ToDirection().Z));
            return "stay out of the wave and away from the water players";
        }
        if (order != jumps.NumJumps)
        {
            AddSpot(middle ? new(8.1f, -_varialZ) : new WDir(3f, 0f));
            return order < jumps.NumJumps ? "jump baited, back to the middle" : $"you bait the {_ordinals[order]} jump, wait near the middle";
        }
        var spot = toxic ? _jumpsToxic[order] : _config.Snaking == WTFDIGSnaking.OCE ? _jumpsOCE[order] : _jumpsNomnom[order];
        if (order == 3 && middle && _config.Snaking == WTFDIGSnaking.Nomnom)
        {
            spot = new(8.3f, 6.8f);
        }
        AddSpot(NearestSafe(Arena.Center + (toxic ? spot : new WDir(spot.X, _varialZ * spot.Z)), slot, actor, 0.5f, Module.FindComponent<SickestTakeOff>(), Module.FindComponent<AlleyOopInfernoPuddle>(), Module.FindComponent<PyrorotationPuddle>()));
        return $"bait the {_ordinals[order]} jump {(toxic ? $"on the {Direction(spot)} marker" : order is 0 or 2 ? "far from the corner puddles" : "close to the corner puddles")}";
    }

    private string Cutback(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var red = Module.PrimaryActor.Position;
        var fire = Fire(slot);
        WDir offset;
        string hint;
        if (_config.Snaking != WTFDIGSnaking.Nomnom)
        {
            offset = new(0f, fire ? 4.5f : -3.5f);
            hint = fire ? "stack south of the red boss, then into the slice north" : "north of the red boss, in the safe slice";
        }
        else if (!fire)
        {
            offset = new(-6f, 0f);
            hint = "west of the red boss, in the safe slice";
        }
        else if (IsTank(assignment))
        {
            offset = new(7.5f, 0f);
            hint = "go far east to aim the safe slice west";
        }
        else
        {
            offset = new(1f, 0f);
            hint = "stack tight under the red boss";
        }
        AddSpot(NearestSafe(red + offset, slot, actor, 0.3f, Module.FindComponent<SickestTakeOff>(), Module.FindComponent<AlleyOopInfernoPuddle>(), Module.FindComponent<PyrorotationPuddle>()));
        return hint;
    }

    private string Buster(Actor blue, int slot, PartyRolesConfig.Assignment assignment)
    {
        if (_debuffs.WaterPlayers.Any())
        {
            if (Slice() is not { } slice)
            {
                return "";
            }
            var bait = IsTank(assignment) && !Fire(slot);
            AddSpot(slice.Apex + (bait ? 14f : 3f) * slice.Direction);
            return bait ? "bait the tankbuster far away in the safe slice" : "stay close to the boss in the safe slice";
        }

        var offset = Arena.Center - blue.Position;
        var direction = offset.LengthSq() > 9f ? offset.Normalized() : blue.Rotation.ToDirection();
        if (assignment == PartyRolesConfig.Assignment.MT)
        {
            AddSpot(blue.Position + 9.5f * direction);
            return "be the furthest for the tankbuster";
        }
        AddSpot(blue.Position - 2f * direction);
        return "stay close to the boss, away from the tankbuster";
    }

    private string FinalStacks(Pyrorotation pyro, Actor blue, PartyRolesConfig.Assignment assignment)
    {
        var red = Module.PrimaryActor.Position;
        var offset = blue.Position - red;
        var direction = offset.LengthSq() > 1f ? offset.Normalized() : new(0f, 1f);
        if (assignment == PartyRolesConfig.Assignment.OT && Module.FindComponent<DeepImpact>() is { NumCasts: 0 })
        {
            AddSpot(blue.Position + 9.5f * (22.5f + 45f * MathF.Floor(direction.OrthoL().ToAngle().Deg / 45f)).Degrees().ToDirection());
            return "bait the tankbuster far from the party";
        }
        AddSpot(red + Math.Max(offset.Length(), 6f) * direction.Rotate((-70f * pyro.CastCounter).Degrees()));
        return "party stack under the blue boss, then rotate clockwise around the red boss";
    }

    private string SplitPuddles(PartyRolesConfig.Assignment assignment)
    {
        var spot = _splitPuddles[(int)assignment];
        AddSpot(spot);
        return $"{(IsGroup1(assignment) ? "west" : "east")} half, puddle at the {(spot.Z < 0f ? "north" : "south")} corner";
    }

    private string Aerial(RedTether redTether, BlueTether blueTether, Actor blue, Actor actor)
    {
        if (actor.FindStatus((uint)SID.WateryGrave) != null)
        {
            return "";
        }
        var side = blue.Position.X < Arena.Center.X ? -1f : 1f;
        var red = Module.PrimaryActor.Position - Arena.Center;
        var first = Math.Abs(red.X) > 8f;
        if (redTether.IsBaitTarget(actor))
        {
            var north = red.Z > 0f;
            AddSpot(new WDir(first ? -1.5f * Math.Sign(red.X) : 0f, north ? -19f : 19f));
            return $"fire tether: {(north ? "north" : "south")}, through the orb";
        }
        if (blueTether.IsBaitTarget(actor))
        {
            var north = blue.Position.Z > Arena.Center.Z;
            AddSpot(new WDir(10f * side, north ? -16.5f : 16.5f));
            return $"water tether: straight {(north ? "north" : "south")}, parallel to the fire";
        }
        AddSpot(first ? new(1.5f * side, red.Z > 0f ? 6.5f : -6.5f) : new WDir(-7f * side, 0f));
        return "hit the orb, stay out of the lanes";
    }

    private string InsaneAir(InsaneAirTest air, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var blue = InsaneAirBlue(air, slot, assignment);
        var color = blue ? "blue" : "red";
        if (air.Current(blue) is not { } board)
        {
            if (air.Abilities.Count != 0)
            {
                return "";
            }
            AddSpot(blue ? new WDir(-7f, -14.5f) : new WDir(7f, 14.5f));
            return $"start with the {color} boss";
        }

        var offset = board.Position - Arena.Center;
        var center = offset.LengthSq() < 1f;
        var outward = !center ? offset.Normalized() : air.Current(!blue) is { } other ? (board.Position - other.Position).Normalized() : new(0f, -1f);
        var cones = Module.FindComponent<BlastingSnapPuddle>();
        var circles = Module.FindComponent<PyrorotationPuddle>();
        switch (board.Mechanic)
        {
            case InsaneAirTest.Mechanic.Spread:
                AddSpot(BoardSpot(board.Position, outward.Rotate((blue ? _boardAnglesBlue : _boardAnglesRed)[Role(assignment)].Degrees()), slot, actor, cones, circles) ?? board.Position);
                return $"cones around the {color} board, M-T-H-R clockwise";
            case InsaneAirTest.Mechanic.Stack:
                for (var i = 0; i < 8; ++i)
                {
                    if (BoardSpot(board.Position, outward.Rotate(_stackAngles[i].Degrees()), slot, actor, cones, circles) is { } stack)
                    {
                        AddSpot(stack);
                        break;
                    }
                }
                return $"light party stack behind the {color} board";
            default:
                if (IsTank(assignment))
                {
                    AddSpot(board.Position);
                    return $"take the tankbuster on the {color} board";
                }
                AddSpot(NearestSafe(board.Position + 9.5f * (center ? outward : -outward), slot, actor, 0.5f, cones, circles));
                return $"stay away from the {color} board, it is a tankbuster";
        }
    }

    private WPos? BoardSpot(WPos board, WDir direction, int slot, Actor actor, BlastingSnapPuddle? cones, PyrorotationPuddle? circles)
    {
        for (var distance = 5f; distance >= 1f; distance -= 0.5f)
        {
            var position = board + distance * direction;
            if (Arena.InBounds(position) && IsSafe(position, slot, actor, 0.2f, cones, circles))
            {
                return position;
            }
        }
        return null;
    }

    private bool InsaneAirBlue(InsaneAirTest air, int slot, PartyRolesConfig.Assignment assignment)
    {
        var fire = _airFire[slot];
        if (!fire && !_airWater[slot])
        {
            return IsGroup1(assignment);
        }

        var cleanses = 0;
        var busters = 0;
        var others = 0;
        var abilities = CollectionsMarshal.AsSpan(air.Abilities);
        var len = abilities.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var ability = ref abilities[i];
            if (ability.Mechanic == InsaneAirTest.Mechanic.Tankbuster)
            {
                ++busters;
            }
            else if (ability.IsBlue == fire)
            {
                ++others;
                if (ability.Resolved)
                {
                    ++cleanses;
                }
            }
        }
        var swapped = Role(assignment) switch
        {
            0 => busters != 0,
            1 => _config.WTFDIGStrategy != WTFDIGStrat.OCE || others != 0,
            2 => cleanses >= 1,
            _ => cleanses >= 2
        };
        return fire == swapped;
    }
}

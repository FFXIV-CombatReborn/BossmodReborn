namespace BossMod.Dawntrail.Savage.M07SBruteAbombinator;

using static M07SBruteAbombinatorConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private static readonly M07SBruteAbombinatorConfig _config = Service.Config.Get<M07SBruteAbombinatorConfig>();
    private bool _rangedSeeds;
    private bool _southeastSafe;
    private int _puddleWaves;
    private DateTime _puddleWaveEnd;
    private DateTime _seedStart;
    private bool _pairsNext;
    private int _tetheredHealer = -1;
    private BitMask _colorSeeds;
    private readonly List<Components.GenericAOEs.AOEInstance> _danger = [with(12)];

    private static readonly AOEShapeCircle _seed = new(6f);
    private static readonly WDir[] _intercardSeeds = [new(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f), new(-1f, 1f), new(1f, 1f), new(-1f, -1f), new(1f, -1f)];
    private static readonly WDir[] _toxicSeeds = [new(-1f, -1f), new(1f, -1f), new(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f), new(-1f, 1f), new(1f, 1f)];
    private static readonly WDir[] _toxicColors = [new(-1f, -1f), new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f), new(-1f, -1f), new(1f, -1f)];
    private static readonly WDir[] _cardinals = [new(0f, -1f), new(0f, 1f), new(-1f, 0f), new(1f, 0f), new(-1f, 0f), new(1f, 0f), new(0f, -1f), new(0f, 1f)];
    private static readonly float[] _clocks = [0f, 180f, 90f, -90f, 135f, -135f, 45f, -45f];
    private static readonly WDir[] _swingAlpha = [new(-11.9f, 1f), new(12.7f, 1f), new(7.9f, 14f), new(15.8f, 14f), new(-7.9f, 6.5f), new(7.9f, 6.5f), new(-7.9f, 15.5f), new(17.3f, 8f)];
    private static readonly WDir[] _swingMR = [new(-11.9f, 1f), new(12.7f, 1f), new(-8f, 15f), new(8f, 14f), new(-7.9f, 6.7f), new(8f, 6.7f), new(-11.7f, 21.5f), new(9.2f, 21.6f)];
    private static readonly WDir[] _swingGame8 = [new(-8.3f, 8f), new(8.3f, 5.8f), new(-11f, 15.5f), new(12.7f, 12.7f), new(-10.5f, 1.4f), new(13.8f, 1.4f), new(-9.9f, 23f), new(10f, 21.5f)];
    private static readonly WDir[] _swingShortWall = [new(-12f, 0.8f), new(12f, 0.8f), new(-9.3f, 14f), new(9.3f, 14f), new(-8.4f, 5.9f), new(8.4f, 5.9f), new(-8.6f, 23.7f), new(8.6f, 23.7f)];
    private static readonly WDir[] _swingShortWallGame8 = [new(-8.3f, 8f), new(8.3f, 8f), new(-11f, 15.5f), new(11f, 15.5f), new(-11.5f, 1.4f), new(11.5f, 1.4f), new(-9.9f, 23f), new(9.9f, 23f)];
    private static readonly WDir[] _swingSquare = [new(-16.4f, 1f), new(16.4f, 1f), new(-8f, 16.5f), new(8f, 16.5f), new(-8f, 1f), new(8f, 1f), new(-16.4f, 16.5f), new(16.4f, 16.5f)];
    private static readonly WDir[] _swingSquareGame8 = [new(-8.3f, 7.5f), new(8.3f, 7.5f), new(-14f, 13.5f), new(14f, 13.5f), new(-11.3f, 1f), new(11.3f, 1f), new(-10.5f, 21.6f), new(10.5f, 21.6f)];
    private static readonly WDir[] _fixedSpots = [new(12f, 2.8f), new(0.4f, 0.3f), new(32.4f, 11.3f), new(38.8f, 13.9f), new(14.5f, 8.8f), new(22.6f, 5.3f), new(34.9f, 21.9f), new(44.9f, 16.4f)];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Phase1 => Arena.Center.Z > 50f;
    private bool LongArena => !Phase1 && !Arena.InBounds(Arena.Center + new WDir(16f, 0f));

    public override void Update()
    {
        if (_config.UseWTFDIG)
        {
            if (Module.FindComponent<ElectrogeneticForce>() is { } swing)
            {
                swing.ExtraAISpreadThreshold = 0f;
            }
            if (Module.FindComponent<StrangeSeeds>() is { } strange)
            {
                strange.ExtraAISpreadThreshold = 0f;
            }
        }

        if (Module.FindComponent<ThornsOfDeath>() is { } thorns && LongArena)
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                if (thorns.TetheredPlayers[i] && AssignmentOf(i) is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2)
                {
                    _tetheredHealer = i;
                }
            }
        }

        if (LongArena && Module.FindComponent<StrangeSeeds>()?.NumFinishedSpreads >= 8)
        {
            _pairsNext = true;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SporeSac:
                _southeastSafe = true;
                break;
            case (uint)AID.Pollen:
                if (spell.LocXZ.InCircle(Arena.Center + new WDir(5.5f, 5.5f), 3f))
                {
                    _southeastSafe = false;
                }
                break;
            case (uint)AID.KillerSeeds:
                _pairsNext = false;
                break;
            case (uint)AID.StrangeSeeds:
                if (!LongArena)
                {
                    _colorSeeds.Set(Raid.FindSlot(spell.TargetID));
                }
                break;
            case (uint)AID.SinisterSeeds:
                CheckSeedStart();
                if (WorldState.CurrentTime > _puddleWaveEnd)
                {
                    ++_puddleWaves;
                    _puddleWaveEnd = WorldState.FutureTime(1d);
                }
                break;
            case (uint)AID.SinisterSeedsSpread:
                CheckSeedStart();
                if (Raid.FindSlot(spell.TargetID) is >= 0 and < PartyState.MaxPartySize and var slot)
                {
                    _rangedSeeds = !IsClose(AssignmentOf(slot));
                }
                break;
        }

        void CheckSeedStart()
        {
            if (WorldState.CurrentTime > _seedStart.AddSeconds(20d))
            {
                _seedStart = WorldState.CurrentTime;
                _puddleWaves = 0;
            }
        }
    }

    public static bool SeedsDropFirst(BossModule module, DateTime activation)
        => _config.UseWTFDIG && module.FindComponent<StrangeSeeds>() is { Spreads.Count: not 0 } strange && activation > strange.Spreads.Ref(0).Activation.AddSeconds(3d);

    private static bool IsClose(PartyRolesConfig.Assignment assignment) => IsTank(assignment) || IsMelee(assignment);

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var glower = Module.FindComponent<GlowerPower>();
        var swing = Module.FindComponent<BrutalSwing>();
        if (glower != null || LongArena && swing != null)
        {
            var line = glower != null ? glower.ActiveAOEs(slot, actor) : default;
            if (line.Length == 0 && swing != null)
            {
                line = swing.ActiveAOEs(slot, actor);
            }
            if (line.Length != 0)
            {
                return Swing(line[0].Origin, line[0].Rotation, slot, actor, assignment);
            }
        }

        if (Module.FindComponent<AbominableBlink>()?.CurrentBaits is { Count: > 0 } flares)
        {
            return Flare(flares.Ref(0).Target == actor, assignment);
        }

        var pollen = Module.FindComponent<Pollen>();
        if (pollen?.Casters.Count > 0)
        {
            return PollenSpot(assignment);
        }

        if ((pollen != null || Module.FindComponent<SporeSac>() != null) && (Phase1 || IsClose(assignment)))
        {
            return PollenWait(slot, actor, assignment);
        }

        if (_pairsNext || Module.FindComponent<KillerSeeds>()?.Stacks.Count > 0)
        {
            return Pairs(slot, actor, assignment);
        }

        if (Module.FindComponent<StrangeSeeds>() is { } strange && (LongArena || strange.Spreads.Count != 0 || strange.NumFinishedSpreads != 0 || Module.FindComponent<LashingLariat>() != null))
        {
            return LongArena ? Seeds(strange, slot, actor, assignment) : ColorSeeds(strange, slot, actor, assignment);
        }

        if (Module.FindComponent<SinisterSeedsSpread>() is { } sinister)
        {
            if (sinister.Spreads.Count != 0)
            {
                return SinisterSeeds(sinister.IsSpreadTarget(actor), slot, actor, assignment);
            }
            if (!Phase1 && WorldState.CurrentTime > _seedStart.AddSeconds(20d))
            {
                AddSpot(PuddlePath(0, assignment, _southeastSafe));
                return IsClose(assignment) ? "get ready at the northwest of the boss" : "get ready on the left side of your wall";
            }
        }

        if (Module.FindComponent<Impact>()?.Stacks.Count > 0)
        {
            return ImpactStacks(slot, actor, assignment);
        }

        if (Module.FindComponent<TheUnpotted>()?.CurrentBaits.Count > 0)
        {
            return Clock(assignment);
        }

        var puddles = Module.FindComponent<SinisterSeedsAOE>();
        if (Module.FindComponent<PulpSmash>()?.NumFinishedStacks == 0 || !Phase1 && puddles != null && Module.FindComponent<SinisterSeedsSpread>() == null)
        {
            var southwest = !Phase1 && _rangedSeeds;
            AddSpot(NextSafe(Arena.Center + (southwest ? new WDir(-12.5f, 12.5f) : default), slot, actor, DateTime.MaxValue, puddles, Module.FindComponent<TendrilsOfTerrorPrediction>(), Module.FindComponent<TendrilsOfTerror>(), Module.FindComponent<RootsOfEvil>()));
            return $"stack {(southwest ? "southwest" : "in the middle")}, then clock spots";
        }

        return !Phase1 && !LongArena && Module.FindComponent<ThornsOfDeath>() != null && (Module.FindComponent<SporeSac>() != null || Module.FindComponent<Pollen>() != null) ? WallTether(slot, actor, assignment) : "";
    }

    private string PollenWait(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var spot = new WDir(0f, -5.5f);
        if (Phase1)
        {
            var first = PuddlePath(0, assignment, true) - Arena.Center;
            var second = PuddlePath(0, assignment, false) - Arena.Center;
            spot = 0.5f * (first + second);
        }
        AddSpot(NearestSafe(Arena.Center + spot, slot, actor, 0.4f, Module.FindComponent<SporeSac>()));
        return $"wait {Direction(spot)}, the safe spots show up next";
    }

    private string PollenSpot(PartyRolesConfig.Assignment assignment)
    {
        var close = IsClose(assignment);
        if (!Phase1)
        {
            if (close)
            {
                AddSpot(Arena.Center + (_southeastSafe ? -5.5f : 5.5f) * new WDir(1f, _southeastSafe ? 1f : -1f));
                return "safe spot next to the boss";
            }
            var wall = _cardinals[(int)assignment];
            var corner = wall.X != 0f ? new WDir(wall.X, _southeastSafe ? -wall.X : wall.X) : new WDir(_southeastSafe ? -wall.Z : wall.Z, wall.Z);
            AddSpot(Arena.Center + 17f * corner);
            return $"safe corner of your wall, {Direction(corner)}";
        }
        AddSpot(PuddlePath(0, assignment, _southeastSafe));
        return close ? "safe spot next to the boss" : _config.WTFDIGStrategy == WTFDIGStrat.Toxic ? "safe spot, further away from the boss than the melee" : "safe corner away from the boss";
    }

    private WPos PuddlePath(int step, PartyRolesConfig.Assignment assignment, bool southeastSafe)
    {
        var close = IsClose(assignment);
        var group1 = IsGroup1(assignment);
        var side = southeastSafe ? 1f : -1f;
        if (!Phase1)
        {
            if (close)
            {
                return Arena.Center + (_config.P3 == WTFDIGPhase3.Game8
                    ? step switch { 0 => new WDir(-7.9f, -7.3f), 1 => new(0f, -7.3f), 2 => new(7.9f, -6.3f), _ => new(7.4f, 1.9f) }
                    : step switch { 0 => new WDir(-5.3f, -5.3f), 1 => new(2.2f, -6.8f), 2 => new(7.7f, -1.4f), _ => new(5.3f, 5.7f) });
            }
            var wall = _cardinals[(int)assignment];
            var along = _config.P3 == WTFDIGPhase3.Game8 ? wall.X != 0f ? new WDir(0f, -1f) : new(1f, 0f) : new WDir(wall.Z, -wall.X);
            return Arena.Center + 18.7f * wall + (-14.7f + 7.8f * step) * along;
        }

        WDir offset;
        switch (_config.WTFDIGStrategy)
        {
            case WTFDIGStrat.Toxic:
                var alongSouth = group1 == side > 0f;
                offset = step switch
                {
                    0 => close ? new(5f, 5f) : new(8.6f, 8.6f),
                    1 => close ? new(10.7f, 10.5f) : new(14.9f, 14.7f),
                    2 => close ? alongSouth ? new(5.7f, 17.4f) : new(17.4f, 5.7f) : alongSouth ? new(7.2f, 18.5f) : new(18.5f, 7.2f),
                    _ => close ? alongSouth ? new(-2.1f, 18.2f) : new(18.2f, -2.1f) : alongSouth ? new(-0.8f, 18.5f) : new(18.5f, -0.8f)
                };
                offset = new(side * offset.X, offset.Z);
                break;
            case WTFDIGStrat.Kindred:
                if (close)
                {
                    var start = group1 ? southeastSafe ? -135f : -45f : southeastSafe ? 45f : 135f;
                    offset = 7.6f * (start - 75f * step).Degrees().ToDirection();
                }
                else
                {
                    offset = step switch { 0 => new(16.5f, 16.5f), 1 => new(7f, 18.7f), 2 => new(-3.5f, 18.7f), _ => new(-13.5f, 18.7f) };
                    offset = southeastSafe ? new WDir(offset.Z, -offset.X) : offset;
                    offset = group1 ? -offset : offset;
                }
                break;
            case WTFDIGStrat.MR when close:
                offset = step switch { 0 => new(8.6f, 8.3f), 1 => new(9.3f, 0.6f), 2 => new(1.2f, 0.4f), _ => new(0.6f, 8.7f) };
                offset = new(side * offset.X, offset.Z);
                break;
            case WTFDIGStrat.Game8 when close:
                offset = step switch { 0 => new(5.2f, 5.2f), 1 => new(-3.6f, 5.2f), 2 => new(-3f, -3.1f), _ => new(5.1f, -3.2f) };
                offset = southeastSafe ? offset : new(-offset.Z, offset.X);
                break;
            default:
                var south = assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
                offset = _config.WTFDIGStrategy == WTFDIGStrat.MR
                    ? step switch { 0 => new(17f, 17f), 1 => new(7.8f, 17.8f), 2 => new(0f, 11f), _ => new(0f, 1f) }
                    : step switch { 0 => new(17f, 16.5f), 1 => new(7f, 18f), 2 => new(-1f, 17.8f), _ => new(0f, 8.7f) };
                offset = new((south ? -side : side) * offset.X, south ? offset.Z : -offset.Z);
                break;
        }
        return Arena.Center + offset;
    }

    private string Swing(WPos boss, Angle rotation, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var forward = rotation.ToDirection();
        var alongX = Math.Abs(forward.X) > 0.5f;
        var square = !LongArena;
        var wall = (alongX ? square ? 20f : 12.5f : square ? 20f : 25f) * -forward;
        var origin = alongX ? new WPos(Arena.Center.X + wall.X, boss.Z) : new WPos(boss.X, Arena.Center.Z + wall.Z);
        var left = (-forward).OrthoL();
        var group = IsGroup1(assignment) ? "left" : "right";

        WDir spot;
        if (square)
        {
            spot = (_config.P3 == WTFDIGPhase3.Game8 ? _swingSquareGame8 : _swingSquare)[index];
        }
        else if (!alongX)
        {
            spot = (_config.P2 == WTFDIGPhase2.Game8 ? _swingShortWallGame8 : _swingShortWall)[index];
        }
        else if (_config.P2 == WTFDIGPhase2.Game8)
        {
            spot = _swingGame8[index];
        }
        else
        {
            spot = (_config.P2 == WTFDIGPhase2.MR ? _swingMR : _swingAlpha)[index];
            group = spot.X < 0f ? "on the small side" : "on the large side";
            var toEdge = new WDir(0f, boss.Z > Arena.Center.Z ? 1f : -1f);
            if (left.Dot(toEdge) < 0f)
            {
                left = -left;
            }
        }
        AddSpot(NextSafe(origin + spot.Z * forward - spot.X * left, slot, actor, DateTime.MaxValue, Module.FindComponent<BrutalSwing>(), Module.FindComponent<TendrilsOfTerror>(), Module.FindComponent<Sporesplosion>()));
        return $"spread {group}{(group is "left" or "right" ? " facing the boss" : "")}";
    }

    private string Flare(bool marked, PartyRolesConfig.Assignment assignment)
    {
        if (!LongArena)
        {
            return "";
        }
        var toBoss = Module.PrimaryActor.Position - Arena.Center;
        var end = toBoss.Z > 0f ? 1f : -1f;
        var side = toBoss.X > 0f ? 1f : -1f;
        var game8 = _config.P2 == WTFDIGPhase2.Game8;
        if (marked)
        {
            AddSpot(Arena.Center + new WDir(11.7f * side, (game8 ? -24.3f : 24.3f) * end));
            return game8 ? "take the flare to the far corner" : "take the flare to the corner next to the boss";
        }
        AddSpot(Arena.Center + new WDir(game8 ? 8f * side : 0f, (game8 ? 11f : -5f) * end));
        return IsTank(assignment) ? "provoke if the other tank has the flare" : game8 ? "stay close to the boss" : "stay away from the flare corner";
    }

    private WPos LongSpot(WDir fromCorner)
    {
        var toBoss = Module.PrimaryActor.Position - Arena.Center;
        return Arena.Center + new WDir((toBoss.X > 0f ? 1f : -1f) * (12.5f - fromCorner.Z), (toBoss.Z > 0f ? 1f : -1f) * (25f - fromCorner.X));
    }

    private bool BossNorth => Module.PrimaryActor.Position.Z < Arena.Center.Z;

    private string Seeds(StrangeSeeds strange, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var marked = strange.IsSpreadTarget(actor);
        if (_config.P2 == WTFDIGPhase2.Fixed)
        {
            _danger.Clear();
            if (Module.FindComponent<TendrilsOfTerror>() is { AOEs.Count: not 0 } vines)
            {
                _danger.AddRange(vines.ActiveAOEs(slot, actor));
            }
            else if (!marked && Module.FindComponent<TendrilsOfTerrorPrediction>() is { } prediction)
            {
                _danger.AddRange(prediction.ActiveAOEs(slot, actor));
            }
            var count = strange.Spreads.Count;
            for (var i = 0; i < count; ++i)
            {
                if (Raid.FindSlot(strange.Spreads.Ref(i).Target.InstanceID) is >= 0 and var other && other != slot && AssignmentOf(other) is < PartyRolesConfig.Assignment.Unassigned and var role)
                {
                    _danger.Add(new(_seed, LongSpot(_fixedSpots[(int)role])));
                }
            }
            AddSpot(NearestSafe(LongSpot(_fixedSpots[(int)assignment]), 0.4f, CollectionsMarshal.AsSpan(_danger)));
            return marked ? "drop the seed on your spot" : _danger.Count != 0 ? "dodge the vines, then back to your spot" : "stay on your spot";
        }

        var green = (strange.NumFinishedSpreads / 2 & 1) == 0;
        var healer = assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
        var (shortWall, longWall) = _config.P2 switch
        {
            WTFDIGPhase2.Game8 => (assignment == PartyRolesConfig.Assignment.R1, assignment == PartyRolesConfig.Assignment.R2),
            WTFDIGPhase2.MR => (assignment == PartyRolesConfig.Assignment.H1, assignment == PartyRolesConfig.Assignment.H2),
            _ => (healer && slot == _tetheredHealer, assignment == PartyRolesConfig.Assignment.R1)
        };
        WDir spot;
        if (shortWall)
        {
            spot = BossNorth ? green ? new(1f, 23.7f) : new(3.9f, 17.1f) : green ? new(49f, 1f) : new(46.1f, 8.4f);
        }
        else if (longWall)
        {
            spot = green ? new(25f, 24f) : new(36.5f, 20.6f);
        }
        else
        {
            var corner = _config.P2 == WTFDIGPhase2.Game8 ? IsMelee(assignment) : IsSupport(assignment);
            spot = marked ? corner ? green ? new(1f, 1f) : new(3.9f, 7.9f) : green ? new(25f, 1f) : new(22f, 8.3f) : new(12.9f, 4f);
        }
        AddSpot(NextSafe(LongSpot(spot), slot, actor, DateTime.MaxValue, Module.FindComponent<TendrilsOfTerrorPrediction>(), Module.FindComponent<TendrilsOfTerror>()));
        return marked ? $"drop the seed {(green ? "at the wall" : "one step inside")}" : shortWall || longWall ? "keep your wall tether short, follow the seed spots" : "stay in front of the boss, no seed on you";
    }

    private string Pairs(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (!LongArena)
        {
            var direction = _cardinals[(int)assignment];
            AddSpot(Arena.Center + (_config.P3 is WTFDIGPhase3.Hector or WTFDIGPhase3.Game8 ? 18.7f : 15f) * direction);
            return $"pair {Direction(direction)} {(_config.P3 is WTFDIGPhase3.Hector or WTFDIGPhase3.Game8 ? "on the wall" : "one tile from the wall")}";
        }

        WDir northCorner = BossNorth ? new(1.2f, 23.8f) : new(48.8f, 1.2f);
        WDir spot;
        string where;
        if (_config.P2 == WTFDIGPhase2.Fixed)
        {
            (spot, where) = assignment switch
            {
                PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 => (new(1.2f, 1.2f), "corner next to the boss"),
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M2 => (new(25f, 1.2f), "middle of the boss wall"),
                PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => (new(25f, 23.8f), "middle of the opposite wall"),
                _ => (new WDir(48.8f, 1.2f), "far corner of the boss wall")
            };
        }
        else
        {
            var corner = _config.P2 == WTFDIGPhase2.Locked ? assignment == PartyRolesConfig.Assignment.R2 || slot == _tetheredHealer : assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1;
            (spot, where) = assignment switch
            {
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => (new(1.2f, 1.2f), "corner next to the boss"),
                PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => (new(25f, 1.2f), "middle of the boss wall"),
                _ => corner ? (northCorner, "northwest corner") : (new WDir(25f, 23.8f), "middle of the opposite wall")
            };
        }
        AddSpot(NextSafe(LongSpot(spot), slot, actor, DateTime.MaxValue, Module.FindComponent<TendrilsOfTerrorPrediction>(), Module.FindComponent<TendrilsOfTerror>()));
        return $"pair, {where}";
    }

    private string ColorSeeds(StrangeSeeds strange, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var direction = (_config.P3 == WTFDIGPhase3.Toxic ? _toxicColors : _intercardSeeds)[(int)assignment];
        var active = strange.Spreads.Count != 0;
        var waiting = !active && strange.NumFinishedSpreads == 0;
        var drops = active ? strange.IsSpreadTarget(actor) : !_colorSeeds[slot];
        var toBoss = Module.PrimaryActor.Position - Arena.Center;
        var spot = drops ? (waiting ? 6.5f : 9.9f) * direction : IsClose(assignment) && toBoss.LengthSq() > 225f ? 11f * toBoss.Normalized() : default;
        AddSpot(NextSafe(Arena.Center + spot, slot, actor, active ? strange.Spreads.Ref(0).Activation : DateTime.MaxValue,
            Module.FindComponent<LashingLariat>(), Module.FindComponent<BrutalSwing>(), Module.FindComponent<TendrilsOfTerrorPrediction>(), Module.FindComponent<TendrilsOfTerror>()));
        return drops ? $"{(active ? "drop the seed" : "get ready at your color spot,")} {Direction(direction)}" : active ? "no seed on you, stay between the seed markers" : "you already dropped your seed, stay away from the color spots";
    }

    private string SinisterSeeds(bool marked, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var puddles = Module.FindComponent<SinisterSeedsAOE>();
        if (!Phase1)
        {
            if (!marked)
            {
                AddPuddleSpot();
                return _rangedSeeds ? "bait the puddles clockwise around the boss" : "bait the puddles along your wall, counterclockwise";
            }
            var wall = _rangedSeeds || _config.P3 == WTFDIGPhase3.Game8;
            var seed = wall ? _cardinals[index] : _intercardSeeds[index];
            AddSpot(NearestSafe(Arena.Center + (_rangedSeeds ? 18.7f : 9.9f) * seed, slot, actor, 0.3f, puddles));
            return $"drop the seed {Direction(seed)}{(_rangedSeeds ? " at the wall" : "")}";
        }

        var strat = _config.WTFDIGStrategy;
        if (!marked)
        {
            AddPuddleSpot();
            return strat switch
            {
                WTFDIGStrat.Toxic => $"bait one puddle to the corner, then go {(IsGroup1(assignment) ? "clockwise" : "counterclockwise")}",
                WTFDIGStrat.Kindred => "bait the puddles clockwise",
                WTFDIGStrat.MR when _rangedSeeds => "bait the puddles north, into the middle, then south",
                _ => _rangedSeeds ? "bait the puddles clockwise, tight in the middle" : $"bait the puddles {(assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 ? "south" : "north")}, then come in"
            };
        }
        if (strat == WTFDIGStrat.Kindred && _rangedSeeds)
        {
            var clockwise = assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
            var direction = KindredCorner(assignment);
            direction = clockwise == direction.X * direction.Z > 0f ? new(0f, direction.Z) : new WDir(direction.X, 0f);
            AddSpot(NearestSafe(Arena.Center + 18.7f * direction, slot, actor, 0.3f, puddles));
            return $"drop the seed {Direction(direction)} at the wall";
        }
        var toxic = strat == WTFDIGStrat.Toxic;
        var corner = (toxic ? _toxicSeeds : _intercardSeeds)[index];
        var spot = Arena.Center + 9.2f * corner;
        for (var i = 1; toxic && i <= 12 && !IsSafe(spot, slot, actor, 0.3f, puddles); ++i)
        {
            spot = Arena.Center + (9.2f - 0.92f * i) * corner;
        }
        AddSpot(NearestSafe(spot, slot, actor, 0.3f, puddles));
        return $"drop the seed {Direction(corner)}";

        void AddPuddleSpot()
        {
            var next = PuddlePath(Math.Min(_puddleWaves, 3), assignment, _southeastSafe);
            AddSpot(_puddleWaves > 3 ? next : NextSafe(next, slot, actor, DateTime.MaxValue, puddles));
        }
    }

    private WDir KindredCorner(PartyRolesConfig.Assignment assignment)
    {
        var x = IsGroup1(assignment) != (IsClose(assignment) && !_southeastSafe) ? -1f : 1f;
        return new(x, _southeastSafe ? -x : x);
    }

    private WPos ImpactSpot(PartyRolesConfig.Assignment assignment)
    {
        if (_config.WTFDIGStrategy != WTFDIGStrat.Kindred)
        {
            return Arena.Center + Side(assignment, 5.3f, 0f);
        }
        return Arena.Center + (_rangedSeeds ? 5.7f * KindredCorner(assignment) : new(IsGroup1(assignment) != (!IsClose(assignment) && !_southeastSafe) ? -5.3f : 5.3f, 0f));
    }

    private string ImpactStacks(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var spot = ImpactSpot(assignment);
        AddSpot(NextSafe(spot, slot, actor, DateTime.MaxValue, Module.FindComponent<SinisterSeedsAOE>(), Module.FindComponent<TendrilsOfTerrorPrediction>(), Module.FindComponent<TendrilsOfTerror>()));
        return $"light party stack {Direction(spot - Arena.Center)}";
    }

    private string Clock(PartyRolesConfig.Assignment assignment)
    {
        var game8 = Phase1 ? _config.WTFDIGStrategy == WTFDIGStrat.Game8 : _config.P3 == WTFDIGPhase3.Game8;
        var corner = !Phase1 && _rangedSeeds;
        var front = corner && _config.P3 == WTFDIGPhase3.MR ? -45f.Degrees() : game8 || corner ? Module.PrimaryActor.Rotation : 180f.Degrees();
        var direction = (front + _clocks[(int)assignment].Degrees()).ToDirection();
        AddSpot(Module.PrimaryActor.Position + 8.5f * direction);
        return $"clock spot {Direction(direction)}";
    }

    private string WallTether(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (IsTank(assignment) || IsMelee(assignment))
        {
            return "";
        }
        var direction = _cardinals[(int)assignment];
        AddSpot(NextSafe(Arena.Center + 17.5f * direction, slot, actor, DateTime.MaxValue, Module.FindComponent<SporeSac>()));
        return $"take the {Direction(direction)} wall tether";
    }
}

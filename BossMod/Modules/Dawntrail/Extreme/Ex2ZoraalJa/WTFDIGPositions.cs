namespace BossMod.Dawntrail.Extreme.Ex2ZoraalJa;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly Ex2ZoraalJaConfig _config = Service.Config.Get<Ex2ZoraalJaConfig>();
    private readonly List<Actor> _line = module.Enemies((uint)OID.ProjectionOfTurmoil);
    private BitMask _projected;

    private const float HalfSqrt2 = 0.70710677f;
    private static readonly WPos _mainPlatform = new(100f, 100f);
    private static readonly WDir[] _conga = [new(-5.5f, -21.2f), new(5.5f, -21.2f), new(0f, -1.7f), new(0f, 4.6f), new(0f, -14.8f), new(0f, -8.3f), new(0f, 11.4f), new(0f, 17.4f)];
    private static readonly string[] _congaHints = ["take the first hit solo, northwest", "take the first hit solo, northeast", "3rd in line", "4th in line", "1st in line", "2nd in line", "5th in line", "last in line"];
    private static readonly float[] _drumRows = [2.5f, -2.5f, 7.5f, -7.5f, 2.5f, -2.5f, 7.5f, -7.5f];

    protected override bool Enabled => _config.UseWTFDIG;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ProjectionOfTurmoil)
        {
            _projected = default;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Projection && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _projected.Set(slot);
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<RegicidalRage>()?.Active == true)
        {
            var behindZ = Module.PrimaryActor.Rotation.ToDirection().Z >= 0f ? -9f : 9f;
            AddSpot(NearestSafe(_mainPlatform + (IsTank(assignment) ? Side(assignment, 12f, -2.5f) : new(0f, behindZ)), slot, actor, 1f, Module.FindComponent<MultidirectionalDivideMain>(), Module.FindComponent<MultidirectionalDivideExtra>()));
            return IsTank(assignment) ? $"grab a tether, take it {(IsGroup1(assignment) ? "west" : "east")}" : "stack behind the boss, away from the tanks";
        }

        if (Module.FindComponent<ProjectionOfTurmoil>() != null && Module.FindComponent<BitterWhirlwind>() == null)
        {
            return Conga(slot, actor, assignment);
        }

        if (Module.FindComponent<DrumOfVollok>() is { } drum && drum.Stacks.Count != 0)
        {
            return Drum(drum, actor, assignment);
        }

        if (Module.FindComponent<ChasmOfVollokFangLarge>() is { } swords && swords.AOEs.Count != 0)
        {
            return Tile(swords, actor, assignment);
        }

        return Module.FindComponent<BurningChains>() != null && IsTethered(actor, (uint)TetherID.BurningChains) ? "break the chains, cross with the tornado if you have not used it" : "";
    }

    private string Conga(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (!_projected[slot] || actor.FindStatus((uint)SID.Projection) != null)
        {
            AddSpot(OutsideCleave(_mainPlatform + _conga[(int)assignment]));
            return _congaHints[(int)assignment];
        }
        if (_line.Count == 0)
        {
            return "";
        }
        AddSpot(OutsideCleave(new(_mainPlatform.X, _line[0].Position.Z - 2f)));
        return "follow the line and share the next hit";
    }

    private string Drum(DrumOfVollok drum, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var marked = false;
        var count = drum.Stacks.Count;
        for (var i = 0; i < count; ++i)
        {
            if (drum.Stacks[i].Target == actor)
            {
                marked = true;
                break;
            }
        }
        var (across, north) = PlatformAxes();
        AddSpot(_mainPlatform + (marked ? 1.25f : 4f) * across + _drumRows[(int)assignment] * north);
        var partner = (PartyRolesConfig.Assignment)((int)assignment ^ 4);
        return marked ? $"pair with {partner}, stay behind them" : $"pair with {partner}, get knocked to the other platform";
    }

    private string Tile(ChasmOfVollokFangLarge swords, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var (across, north) = PlatformAxes();
        var far = (actor.Position - _mainPlatform).Dot(across) > 15f;
        var platform = far ? _mainPlatform + 30f * across : _mainPlatform;
        var inner = far ? -across : across;
        for (var side = 1; side >= -1; side -= 2)
        {
            var quadrant = platform + 5f * inner + 5f * side * north;
            if (Covered(swords, quadrant))
            {
                continue;
            }
            var innerTile = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
            var northTile = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R2;
            AddSpot(quadrant + (innerTile ? 2.5f : -2.5f) * inner + (northTile ? 2.5f : -2.5f) * north);
            return $"take your own tile, {(innerTile ? "inner" : "outer")} {(northTile ? "north" : "south")}";
        }
        return "";
    }

    private static bool Covered(ChasmOfVollokFangLarge swords, WPos position)
    {
        var count = swords.AOEs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (swords.AOEs[i].Check(position))
            {
                return true;
            }
        }
        return false;
    }

    private (WDir across, WDir north) PlatformAxes() => Arena.Center.X >= _mainPlatform.X ? (new(HalfSqrt2, -HalfSqrt2), new(-HalfSqrt2, -HalfSqrt2)) : (new(-HalfSqrt2, -HalfSqrt2), new(HalfSqrt2, -HalfSqrt2));

    private WPos OutsideCleave(WPos position)
    {
        if (Module.FindComponent<HalfFull>() is { } cleave)
        {
            var aoes = cleave.ActiveAOEs(default, Module.PrimaryActor);
            if (aoes.Length != 0)
            {
                ref readonly var aoe = ref aoes[0];
                var direction = aoe.Rotation.ToDirection();
                var depth = (position - aoe.Origin).Dot(direction);
                if (depth > -1f)
                {
                    return position - (depth + 1f) * direction;
                }
            }
        }
        return position;
    }
}

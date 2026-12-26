namespace BossMod.Dawntrail.Extreme.Ex7Doomtrain;

using static Ex7DoomtrainConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly struct ArcaneSpot(float x, float z, bool platform = false)
    {
        public readonly WDir Offset = new(x, z);
        public readonly bool Platform = platform;
    }

    private readonly Ex7DoomtrainConfig _config = Service.Config.Get<Ex7DoomtrainConfig>();

    private static readonly WDir[] _spreadsHector = [new(-9f, -13.8f), new(9.3f, -13.8f), new(-9.1f, 13.9f), new(9.3f, 13.9f), new(-4f, -7f), new(4f, -7f), new(-0.7f, 13.9f), new(2.6f, 1.7f)];
    private static readonly WDir[] _pairsHector = Mirror(new(-6.8f, -9.6f), new(-7.4f, 3.2f), new(-6.8f, -9.6f), new(-7.4f, 3.2f));
    private static readonly WDir[] _spreadsGame8 = [new(-7.5f, -12.8f), new(7.5f, -12.8f), new(-7f, 3.5f), new(5.8f, 4.3f), new(-5f, -4.3f), new(6.6f, -3.7f), new(-5.2f, 12.8f), new(5.6f, 12.8f)];
    private static readonly WDir[] _pairsGame8 = [new(-6.8f, -7.6f), new(4.3f, -7.6f), new(-6.8f, 10.8f), new(5f, 10.3f), new(-6.8f, -7.6f), new(4.3f, -7.6f), new(-6.8f, 10.8f), new(5f, 10.3f)];
    private static readonly WDir[] _bigSpreads = [new(-9.2f, -14f), new(9.4f, -14f), new(-9.1f, 4.1f), new(9.4f, 4.1f), new(0.2f, -14f), new(0.2f, -5.4f), new(-9.1f, -4.9f), new(9.4f, -4.9f)];
    private static readonly WDir[] _bigSpreadsCar5 = [new(-9.4f, -14.4f), new(9.4f, -14.4f), new(-5.9f, 3.6f), new(8.5f, 3.5f), new(0.2f, -14.4f), new(0f, -5.3f), new(-9.4f, -4.3f), new(9.4f, -5.3f)];

    private static readonly WDir[] _trainStacks = [new(-10f, -9.7f), new(10.5f, -9f), new(0f, -7.5f), new(0f, 6.6f), new(0f, -7.5f), new(0f, 6.6f), new(0f, -7.5f), new(0f, 6.6f)];
    private static readonly WDir[] _trainSpreads = [new(-10f, -9.6f), new(10.5f, -9f), new(0f, -13.4f), new(0f, 12.7f), new(0f, -4.7f), new(0f, 4.4f), new(-9.9f, 7.8f), new(10.2f, 7.7f)];
    private static readonly WDir[] _trainSpreadsSlide6 = [new(-12f, -5.5f), new(12f, -5.5f), new(0f, -12.2f), new(-5.4f, 12f), new(-3.8f, 0.6f), new(3.8f, 0.6f), new(0f, -5.4f), new(5.2f, 12f)];
    private static readonly WDir[] _trainStacksStatic = [new(-10f, -9.7f), new(10.5f, -9f), new(0f, -5.5f), new(0f, 5.5f), new(0f, -5.5f), new(0f, 5.5f), new(0f, -5.5f), new(0f, 5.5f)];
    private static readonly WDir[] _trainSpreadsStatic = [new(-10f, -9.6f), new(10.5f, -9f), new(0f, -5.6f), new(0f, 5.4f), new(-5f, 0f), new(5f, 0f), new(0f, -13.6f), new(0f, 13.5f)];
    private static readonly WDir[] _trainStacksGame8 = [new(-8.8f, -8.5f), new(8.8f, -8.5f), new(0f, -3.4f), new(0f, 6.7f), new(0f, -3.4f), new(0f, -3.4f), new(0f, 6.7f), new(0f, 6.7f)];
    private static readonly WDir[] _trainSpreadsGame8 = [new(-8.8f, -8.5f), new(8.8f, -8.5f), new(0f, -10f), new(0f, 6f), new(-5.4f, -0.5f), new(5.4f, -0.5f), new(-6f, 10.5f), new(6f, 10.5f)];

    private static readonly ArcaneSpot[] _arcaneTanksMelees4 = [new(9f, 4f, true), new(8.3f, -13.7f), new(9.1f, -13.9f), new(-7.9f, -13.9f)];
    private static readonly ArcaneSpot[] _arcaneHealersRanged4 = [new(-9f, 13.2f, true), new(8.4f, 12.3f), new(-8.9f, -12.1f), new(-9f, 13f, true)];
    private static readonly ArcaneSpot[] _arcaneTanksMelees6 = [new(8.9f, 13.7f), new(7.8f, -13.6f), new(9.1f, -12.2f), new(-8.1f, -13f)];
    private static readonly ArcaneSpot[] _arcaneHealersRanged6 = [new(-9f, 13.7f, true), new(8f, 12.5f), new(-9f, -4f, true), new(-9f, 13.7f, true)];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Game8 => _config.WTFDIGStrategy == WTFDIGStrat.Game8;

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var car = Module.FindComponent<ArenaChanges>()?.Car ?? 1u;

        if (Module.FindComponent<AetherialRay>()?.NextSource is { } train)
        {
            return Intermission(train, assignment);
        }

        if (Module.FindComponent<HailOfThunder>() is { } arcane)
        {
            return ArcaneRevelation(arcane, assignment, car);
        }

        if (Module.FindComponent<DeadMansOverdraught>() is { Active: true } overdraught)
        {
            var pairs = overdraught.Stacks.Count != 0;
            if (Module.FindComponent<DeadMansExpress>()?.ActiveKnockbacks(slot, actor).Length > 0 || Module.FindComponent<DeadMansWindpipe>()?.ActiveKnockbacks(slot, actor).Length > 0)
            {
                return pairs ? "pairs after the knockback" : "spread after the knockback";
            }
            AddSpot((pairs ? Game8 ? _pairsGame8 : _pairsHector : Game8 ? _spreadsGame8 : _spreadsHector)[index]);
            return pairs ? $"pair with {(PartyRolesConfig.Assignment)(index ^ 4)}" : "spread";
        }

        if (Module.FindComponent<Plummet>() is { } plummet && plummet.Spreads.Count is var spreads && spreads != 0)
        {
            if (Game8)
            {
                if (spreads != 2)
                {
                    return "";
                }
                AddSpot(Side(assignment, 8f, -13.5f));
                return $"light party {(IsGroup1(assignment) ? "NW" : "NE")}";
            }
            if (spreads < 4)
            {
                return "";
            }
            AddSpot((car == 5u ? _bigSpreadsCar5 : _bigSpreads)[index]);
            return "big spread";
        }

        if (Module.FindComponent<LightningBurst>()?.CurrentBaits.Count > 0)
        {
            if (IsTank(assignment))
            {
                AddSpot(Side(assignment, 8.4f, -13.4f));
                return $"take your buster {(IsGroup1(assignment) ? "NW" : "NE")}";
            }
            return "stay away from the tanks";
        }

        if (Module.FindComponent<DerailmentSiege>()?.Towers.Count > 0)
        {
            return Tower(assignment, car);
        }
        return "";
    }

    private string Tower(PartyRolesConfig.Assignment assignment, uint car)
    {
        var soaker = car switch
        {
            4u => PartyRolesConfig.Assignment.MT,
            5u => PartyRolesConfig.Assignment.OT,
            _ => PartyRolesConfig.Assignment.Unassigned
        };
        return soaker == PartyRolesConfig.Assignment.Unassigned ? car == 3u ? "everyone stacks in the tower" : ""
            : assignment == soaker ? "invuln and soak the tower alone" : $"stay out, {soaker} invulns the tower";
    }

    private string Intermission(WPos train, PartyRolesConfig.Assignment assignment)
    {
        var mechanic = Module.FindComponent<AetherocharAetherosote>();
        var stacks = mechanic?.Stacks.Count > 0;
        var spreads = mechanic?.Spreads.Count > 0;
        var tank = IsTank(assignment);
        var baits = Module.FindComponent<AetherialRay>()?.CurrentBaits.Count > 0;
        if (!stacks && !spreads && !(tank && baits))
        {
            return "";
        }

        var index = (int)assignment;
        var strat = _config.Intermission;
        var offset = (strat switch
        {
            WTFDIGIntermission.Slide6 => spreads ? _trainSpreadsSlide6 : _trainStacks,
            WTFDIGIntermission.Static => spreads ? _trainSpreadsStatic : _trainStacksStatic,
            WTFDIGIntermission.Game8 => spreads ? _trainSpreadsGame8 : _trainStacksGame8,
            _ => spreads ? _trainSpreads : _trainStacks
        })[index];

        var isStatic = strat == WTFDIGIntermission.Static && !tank && (stacks || assignment < PartyRolesConfig.Assignment.R1);
        if (!isStatic)
        {
            var north = (train - Arena.Center).Normalized();
            offset = -offset.Z * north + offset.X * north.OrthoR();
        }
        AddSpot(offset);
        return tank ? $"buster {(IsGroup1(assignment) ? "left" : "right")} facing the ghost train"
            : spreads ? isStatic ? "spread (static spot)" : "spread"
            : isStatic ? $"stack {Direction(offset)}"
            : $"{(offset.Dot(train - Arena.Center) > 0f ? "stack close to" : "stack away from")} the ghost train";
    }

    private string ArcaneRevelation(HailOfThunder arcane, PartyRolesConfig.Assignment assignment, uint car)
    {
        var tank = IsTank(assignment);
        if (car == 4u ? _config.ArcaneCheese : Game8)
        {
            AddSpot(new WDir(tank ? -8.3f : 8.3f, -13.5f));
            return tank ? "stack NW with the other tank, ignore the moving AOE" : "stack NE, ignore the moving AOE";
        }

        var next = arcane.NextPosition;
        if (next < 0)
        {
            return "";
        }
        var front = assignment is <= PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
        var spot = (car == 4u ? front ? _arcaneTanksMelees4 : _arcaneHealersRanged4 : front ? _arcaneTanksMelees6 : _arcaneHealersRanged6)[next];
        AddSpot(spot.Offset);
        return $"stack {Direction(spot.Offset)} with {(front ? "tanks and melees" : "healers and ranged")}{(spot.Platform ? " on the platform" : "")}";
    }
}

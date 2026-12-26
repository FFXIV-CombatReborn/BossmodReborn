namespace BossMod.Dawntrail.Savage.M06SSugarRiot;

using static M06SSugarRiotConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M06SSugarRiotConfig _config = Service.Config.Get<M06SSugarRiotConfig>();

    private static readonly WPos _center = new(100f, 100f);
    private static readonly WDir[] _corners = [new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f)];
    private static readonly WDir[] _stickyClocks = [new(0f, -5.7f), new(0f, 5.6f), new(-5.7f, 0f), new(6.6f, 0f), new(-5.7f, 5.8f), new(5.7f, 5.8f), new(-6.2f, -6.1f), new(6.2f, -6.1f)];
    private static readonly WDir[] _stickyModified = [new(0f, -2.3f), new(0f, 1.2f), new(-6.1f, 0f), new(6.3f, 0f), new(-3.5f, 5.2f), new(3.5f, 5.2f), new(-3.8f, -5.5f), new(3.8f, -5.5f)];
    private static readonly WDir[] _gridToxicA = [new(-8.3f, 0.5f), new(-12.8f, -12.7f), new(15.8f, -9.4f), new(-10f, 15.1f), new(-7.5f, -7.2f), new(1.6f, -8.5f), new(15.6f, 1.4f), new(2.8f, 15.2f)];
    private static readonly WDir[] _gridToxicB = [new(-4.8f, -3.5f), new(-14.5f, -14.5f), new(10f, -15.6f), new(-4.6f, 11.2f), new(-13.7f, -3.6f), new(-5f, -14f), new(9.5f, -2.1f), new(7.9f, 11.9f)];
    private static readonly WDir[] _gridGame8A = [new(1.8f, -9.9f), new(2.9f, 15f), new(-10.3f, 2.7f), new(15.9f, 2.7f), new(-10.3f, 15.3f), new(15.5f, 16f), new(-12.4f, -12.3f), new(15.5f, -10.6f)];
    private static readonly WDir[] _gridGame8B = [new(-3.6f, -14.4f), new(-2.9f, 10.6f), new(-16f, -1.6f), new(10.5f, -1.6f), new(-13.3f, 11.7f), new(9.2f, 11.9f), new(-15f, -15f), new(9.9f, -15f)];
    private static readonly WDir[] _gridMRA = [new(-12.9f, -13.3f), new(2.1f, -10.6f), new(1.3f, 13.5f), new(13.7f, 0.6f), new(-10.8f, 1f), new(-6.9f, -7.3f), new(-12.5f, 13.3f), new(14f, -12.7f)];
    private static readonly WDir[] _gridMRB = [new(-14f, -15.2f), new(-4.8f, -15.2f), new(-1.9f, 10.2f), new(10.8f, -3.1f), new(-14f, -5.5f), new(-5.2f, -5.5f), new(-13.8f, 11.9f), new(10.2f, -15.2f)];
    private static readonly WDir[] _gridLatteA = [new(1.2f, 5.5f), new(3.6f, -7.9f), new(-10.2f, 16.4f), new(16.7f, 16.4f), new(-11.6f, 2.9f), new(16.4f, 3.3f), new(-10.2f, -10.2f), new(16.6f, -10.2f)];
    private static readonly WDir[] _gridLatteB = [new(-5f, -4f), new(-3.3f, -16.7f), new(-13.5f, 12f), new(8f, 12f), new(-16.7f, -3.8f), new(10f, -3.3f), new(-16.7f, -16.7f), new(10f, -16.7f)];
    private static readonly WPos[] _southTowers = [new(85f, 114f), new(98f, 117f), new(105f, 117f), new(100f, 108f), new(91f, 117f), new(92f, 110f), new(112f, 116f), new(107f, 111f)];
    private static readonly WPos[] _southTowersGame8 = [new(98f, 117f), new(105f, 117f), new(85f, 114f), new(92f, 110f), new(91f, 117f), new(112f, 116f), new(100f, 108f), new(107f, 111f)];

    private readonly WPos?[] _landings = new WPos?[PartyState.MaxPartySize];
    private readonly (WPos tower, WPos stand, WPos land)[] _dashes = new (WPos, WPos, WPos)[PartyState.MaxPartySize];
    private BitMask _stormTargets;
    private Island? _stormCloud;
    private bool _firstTowersDone;
    private readonly List<WPos>[] _puddles = [[], []];

    protected override bool Enabled => _config.UseWTFDIG;

    private WTFDIGStrat Strat => _config.WTFDIGStrategy;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.LightningStorm)
        {
            _stormTargets.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.LevinDrop:
            case (uint)AID.LevinMerengue:
                _stormTargets = default;
                _stormCloud = null;
                break;
            case (uint)AID.Explosion:
                _firstTowersDone = true;
                break;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if ((uint)slot < (uint)_landings.Length && _landings[slot] is { } landing && actor.FindStatus((uint)SID.Wingmark) is { } wingmark)
        {
            hints.ForbiddenDirections.Add((Angle.FromDirection(landing - actor.Position) + 180f.Degrees(), 176f.Degrees(), wingmark.ExpireAt));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if ((uint)pcSlot < (uint)_landings.Length && _landings[pcSlot] is { } landing)
        {
            Arena.AddLine(pc.Position, landing, Colors.Safe);
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        _landings[slot] = null;
        if (Module.FindComponent<ColorClash>() is { PartnerStack: { } partners } clash && Module.FindComponent<SingleDoubleStyle1>() is { } painting && painting.AOEs.Count != 0)
        {
            return DoubleStyle(painting, partners, clash.Stacks.Count != 0, slot, assignment);
        }

        if (Module.FindComponent<StickyMousse>() is { } sticky && (sticky.Spreads.Count != 0 || sticky.Stacks.Count != 0))
        {
            return Sticky(sticky, slot, actor, assignment);
        }

        var heavenBombs = Module.FindComponent<QuicksandDoubleStyleHeavenBomb>();
        var paintBombs = Module.FindComponent<QuicksandDoubleStylePaintBomb>();
        if (heavenBombs?.Targets[slot] == true || paintBombs?.Targets[slot] == true)
        {
            return Bombs(paintBombs?.Targets[slot] == true, assignment);
        }

        if (Module.FindComponent<HeatingBurningUp>() is { } defamations && (defamations.Spreads.Count != 0
            || actor.Role != Role.Healer && actor.FindStatus((uint)SID.HeatingUp) is { } heating && (heating.ExpireAt - WorldState.CurrentTime).TotalSeconds < 14d))
        {
            return defamations.Spreads.Count != 0 && defamations.Spreads.Ref(0).Target.Role == Role.Healer ? HealerDefamations(defamations, slot, actor, assignment) : ShortDefamations(defamations, slot, actor);
        }

        if (Module.FindComponent<Adds>() is { } adds)
        {
            return Wave(adds.Phase, assignment);
        }

        if (Module.FindComponent<TasteOfThunderFire>() is { } river && (river.Spreads.Count != 0 || river.Stacks.Count != 0))
        {
            return River(river.Stacks.Count != 0, slot, actor, assignment);
        }

        if (_stormTargets != default)
        {
            return Storm(slot, actor, assignment);
        }

        if (Module.FindComponent<MousseDripTowers>() is { } towers)
        {
            if (towers.Towers.Count != 0)
            {
                return Tower(towers, slot, actor, assignment);
            }
            if (!_firstTowersDone)
            {
                var close = IsTank(assignment) || IsMelee(assignment);
                AddSpot(close ? new WPos(99.5f, 112f) : IsGroup1(assignment) ? new WPos(88f, 93f) : new WPos(113.5f, 92f));
                return $"{(close ? "south" : IsGroup1(assignment) ? "northwest" : "northeast")} island before the bridges disappear";
            }
        }
        return "";
    }

    private string DoubleStyle(SingleDoubleStyle1 painting, bool partners, bool landed, int slot, PartyRolesConfig.Assignment assignment)
    {
        WDir corner = default;
        for (var i = 0; i < 4; ++i)
        {
            if (IsSafe(painting, _center + 11.5f * _corners[i]) && IsSafe(painting, _center + 17f * _corners[i]))
            {
                corner = _corners[i];
                break;
            }
        }
        if (corner == default)
        {
            return partners ? "partner stacks after the dash" : "light party stacks after the dash";
        }
        var outward = corner.Normalized();
        var left = (-outward).OrthoL();
        WDir offset;
        string where;
        if (partners)
        {
            (offset, where) = ((int)assignment & 3) switch
            {
                0 => (16.3f * outward, "front"),
                1 => (24.4f * outward, "back"),
                2 => (15.8f * outward + 9.9f * left, "left"),
                _ => (15.8f * outward - 9.9f * left, "right")
            };
        }
        else
        {
            var group1 = IsGroup1(assignment);
            offset = 18f * outward + (group1 ? 5.6f : -5.6f) * left;
            where = group1 ? "left" : "right";
        }
        var stack = partners ? $"stack {where} with {(PartyRolesConfig.Assignment)((int)assignment ^ 4)}" : $"light party stack {where}";
        if (!landed)
        {
            var aim = offset.Dot(left) switch
            {
                > 1f => partners ? 7f : 5.6f,
                < -1f => partners ? -7f : -5.6f,
                _ => 0f
            };
            var stand = partners && aim == 0f ? offset - 34f * outward : -14f * outward;
            _landings[slot] = _center + stand + 34f * (aim == 0f ? outward : MathF.Sqrt(1f - aim * aim / 1156f) * outward + aim / 34f * left);
            AddSpot(_center + stand);
            return $"stand across and face the {Direction(corner)} corner for the dash, then {stack}";
        }
        AddSpot(_center + offset);
        return $"{stack} (facing the boss)";
    }

    private static bool IsSafe(SingleDoubleStyle1 painting, WPos position)
    {
        var count = painting.AOEs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (painting.AOEs[i].Check(position))
            {
                return false;
            }
        }
        return true;
    }

    private string Sticky(StickyMousse sticky, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (sticky.Spreads.Count != 0)
        {
            AddSpot(_center + (Strat is WTFDIGStrat.Game8 or WTFDIGStrat.Latte ? _stickyModified : _stickyClocks)[(int)assignment]);
            return "clock spots";
        }

        var own = 0;
        var other = 0;
        WPos ownPosition = default;
        var count = sticky.Stacks.Count;
        for (var i = 0; i < count; ++i)
        {
            var target = sticky.Stacks[i].Target;
            if (target == actor)
            {
                return "you are rooted, the stack comes to you";
            }
            if (Raid.FindSlot(target.InstanceID) is var targetSlot && targetSlot >= 0 && IsGroup1(AssignmentOf(targetSlot)) == IsGroup1(assignment))
            {
                ++own;
                ownPosition = target.Position;
            }
            else
            {
                ++other;
            }
        }
        if (own == 1 && other == 1)
        {
            AddSpot(ownPosition);
            return "stack on the rooted player of your light party";
        }
        for (var i = 0; i < count; ++i)
        {
            AddSpot(sticky.Stacks[i].Target.Position);
        }
        return "both rooted players are in one light party, split 4-4";
    }

    private string ShortDefamations(HeatingBurningUp defamations, int slot, Actor actor)
    {
        var cacti = Module.FindComponent<SprayPain1>();
        WDir stack;
        WDir tank;
        WDir dps;
        switch (Strat)
        {
            case WTFDIGStrat.Hector:
                (stack, tank, dps) = (default, new(-17f, -17f), new(-17f, 17f));
                break;
            case WTFDIGStrat.Toxic:
                (stack, tank, dps) = (new(-6.7f, -13.3f), new(-17.5f, 17f), new(17f, 17.5f));
                break;
            case WTFDIGStrat.Latte:
                (stack, tank, dps) = (new(0f, -2.8f), new(-18f, -18f), new(17.5f, -18f));
                break;
            default:
                (stack, tank, dps) = (new(0f, -15f), new(-17.3f, 4f), new(17.8f, 4.7f));
                break;
        }
        if (defamations.Spreads.Count == 0 || defamations.IsSpreadTarget(actor))
        {
            if (Strat == WTFDIGStrat.Game8)
            {
                return "defamation, away from the stack in the north";
            }
            var spot = actor.Role == Role.Tank ? tank : dps;
            AddCactusSafe(spot);
            return $"defamation {Direction(spot)}";
        }
        AddCactusSafe(stack);
        return $"stack {(stack.LengthSq() < 25f ? "in the middle" : "north")}";

        void AddCactusSafe(WDir spot) => AddSpot(NextSafe(_center + spot, slot, actor, DateTime.MaxValue, cacti));
    }

    private string HealerDefamations(HeatingBurningUp defamations, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var cactus = -1;
        if (Module.FindComponent<SprayPain2>() is { } cacti)
        {
            var aoes = cacti.ActiveAOEs(slot, actor);
            var len = aoes.Length;
            for (var i = 0; i < 4 && cactus < 0; ++i)
            {
                for (var j = 0; j < len; ++j)
                {
                    if (aoes[j].Check(_center + 17.5f * _corners[i]))
                    {
                        cactus = i;
                        break;
                    }
                }
            }
        }
        var healer = actor.Role == Role.Healer;
        var first = IsGroup1(assignment);
        int corner;
        if (Strat == WTFDIGStrat.Game8)
        {
            corner = healer ? first ? 0 : 2 : 1;
            if (corner == cactus)
            {
                corner = 3;
            }
        }
        else if (cactus < 0)
        {
            return "";
        }
        else if (!healer)
        {
            corner = (cactus + 2) & 3;
        }
        else
        {
            var clockwise = (cactus + 1) & 3;
            var counterclockwise = (cactus + 3) & 3;
            corner = Strat == WTFDIGStrat.Latte ? _corners[clockwise].X < _corners[counterclockwise].X == first ? clockwise : counterclockwise : first ? clockwise : counterclockwise;
        }
        AddSpot(_center + 17.5f * _corners[corner]);
        return healer ? $"defamation in the {Direction(_corners[corner])} corner" : $"stack in the {Direction(_corners[corner])} corner";
    }

    private string Bombs(bool paint, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<Quicksand>() is not { AOE.Length: > 0 } quicksand)
        {
            return "";
        }
        var toQuicksand = quicksand.AOE[0].Origin - _center;
        if (toQuicksand.LengthSq() < 25f)
        {
            return "";
        }
        var forward = toQuicksand.Normalized();
        var right = forward.OrthoR();
        if (Strat != WTFDIGStrat.Game8 && Math.Abs(forward.Z) > 0.5f)
        {
            right = new(1f, 0f);
        }
        var close = IsTank(assignment) || IsMelee(assignment);
        AddSpot(_center + (paint ? 3f : -5.5f) * forward + (IsGroup1(assignment) ? -1f : 1f) * (close ? 4.3f : 13f) * right);
        return paint ? "drop your bomb inside the quicksand" : "stay out of the quicksand and face it";
    }

    private string Wave(int wave, PartyRolesConfig.Assignment assignment)
    {
        var strat = _config.Adds;
        var healer = assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
        var northwest = strat is WTFDIGAdds.Cleave or WTFDIGAdds.Toxic ? PartyRolesConfig.Assignment.R2 : PartyRolesConfig.Assignment.R1;
        switch (wave)
        {
            case 1:
                return assignment switch
                {
                    PartyRolesConfig.Assignment.MT => $"tank the boss and Mu {(strat is WTFDIGAdds.Game8 or WTFDIGAdds.MR ? "southeast" : "east")}",
                    PartyRolesConfig.Assignment.OT => "tank Yan west",
                    _ => strat switch
                    {
                        WTFDIGAdds.Toxic when IsMelee(assignment) => "hit Yan",
                        WTFDIGAdds.Toxic => "stack on the boss to bait the cat",
                        WTFDIGAdds.Latte => IsMelee(assignment) ? "kill Yan, then help the main tank" : "kill the cat, then Yan",
                        _ => "stack on Yan to bait the cat"
                    }
                };
            case 2:
                if (assignment == PartyRolesConfig.Assignment.MT)
                {
                    return "bring Mu to the northeast ray";
                }
                if (assignment == northwest)
                {
                    return "take the northwest ray, first puddle northwest, then go south";
                }
                var northeast = strat switch
                {
                    WTFDIGAdds.Cleave => healer,
                    WTFDIGAdds.Game8 => assignment == PartyRolesConfig.Assignment.H2,
                    WTFDIGAdds.MR => assignment == PartyRolesConfig.Assignment.H1,
                    WTFDIGAdds.Toxic => assignment == PartyRolesConfig.Assignment.R1,
                    _ => assignment == PartyRolesConfig.Assignment.R2
                };
                return northeast ? $"{(strat == WTFDIGAdds.Cleave ? "one healer takes" : "take")} the northeast ray, first puddle northeast, then go south"
                    : strat == WTFDIGAdds.Toxic ? "kill the northwest ray, then the northeast ray" : "kill the northeast ray, then the northwest ray";
            case 3:
                return assignment switch
                {
                    PartyRolesConfig.Assignment.MT => "bring Mu to the Jabberwock west, take the first stun",
                    PartyRolesConfig.Assignment.OT => "tank Yan north",
                    PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => "go southeast if the Jabberwock targets you",
                    PartyRolesConfig.Assignment.M1 => "kill the Jabberwock, take the second stun",
                    PartyRolesConfig.Assignment.M2 => "kill the Jabberwock, take the third stun",
                    _ => strat == WTFDIGAdds.Game8 ? "kill the cat, help with the Jabberwock" : "kill the Jabberwock, then Mu"
                };
            default:
                return assignment switch
                {
                    PartyRolesConfig.Assignment.MT => strat is WTFDIGAdds.Game8 or WTFDIGAdds.MR ? "bring Mu to the southeast ray" : "bring Mu to the Jabberwock, take the first stun",
                    PartyRolesConfig.Assignment.OT => strat is WTFDIGAdds.Game8 or WTFDIGAdds.MR ? "tank both Yan north, take the first Jabberwock stun" : "tank both Yan southwest",
                    PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => $"go {(strat is WTFDIGAdds.Cleave or WTFDIGAdds.Game8 ? "south" : "southeast")} if the Jabberwock targets you",
                    PartyRolesConfig.Assignment.M1 => "kill the Jabberwock, take the second stun",
                    PartyRolesConfig.Assignment.M2 => "kill the Jabberwock, take the third stun",
                    PartyRolesConfig.Assignment.R1 => "take the southwest ray",
                    _ => "take the southeast ray"
                };
        }
    }

    private string River(bool stacks, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<SingleDoubleStyle1>() is not { } arrows || arrows.AOEs.Count == 0)
        {
            return stacks ? "light party stacks in the river" : "spread outside the river";
        }
        var patternA = IsSafe(arrows, _center + new WDir(-10f, -10f));
        var changes = Module.FindComponent<ArenaChanges>();
        if (stacks)
        {
            var middle = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
            WDir spot;
            if (middle)
            {
                spot = patternA ? new(3f, 2f) : new(-1.5f, -2f);
            }
            else if (patternA)
            {
                spot = Strat == WTFDIGStrat.Latte ? new(1f, -10f) : new(-12.1f, 4.3f);
            }
            else
            {
                spot = new(-15.8f, 8.3f);
            }
            AddSpot(NearestSafe(_center + spot, slot, actor, 0.5f, arrows, changes));
            return middle ? "light party stack in the middle of the river" : $"light party stack far in the river, {Direction(spot)}";
        }
        var grid = Strat switch
        {
            WTFDIGStrat.Game8 => patternA ? _gridGame8A : _gridGame8B,
            WTFDIGStrat.MR => patternA ? _gridMRA : _gridMRB,
            WTFDIGStrat.Latte => patternA ? _gridLatteA : _gridLatteB,
            _ => patternA ? _gridToxicA : _gridToxicB
        };
        AddSpot(NearestSafe(_center + grid[(int)assignment], slot, actor, 0.5f, arrows, changes));
        return "spread outside the river";
    }

    private string Storm(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var marked = _stormTargets[slot];
        var support = IsSupport(assignment);
        if (Module.FindComponent<Highlightning>() is { AOE.Length: > 0 } cloud)
        {
            _stormCloud ??= IslandOf(cloud.AOE[0].Origin);
        }
        if (_stormCloud is not { } cloudIsland)
        {
            return marked ? $"leave the bridge {(support ? "clockwise" : "counterclockwise")}" : "stay on the bridge";
        }
        var bolts = Module.FindComponent<LightningBolt>();
        if (!marked)
        {
            AddSpot(NextSafe(cloudIsland switch
            {
                Island.NW => new WPos(107.2f, 105.5f),
                Island.NE => new WPos(91.6f, 103.5f),
                _ => new WPos(101.2f, 91f)
            }, slot, actor, DateTime.MaxValue, bolts));
            return "stay on the bridge away from the cloud";
        }
        var target = cloudIsland switch
        {
            Island.NW => support ? Island.S : Island.NE,
            Island.NE => support ? Island.NW : Island.S,
            _ => support ? Island.NE : Island.NW
        };
        AddSpot(NextSafe(target switch
        {
            Island.NW => new WPos(86f, 88.5f),
            Island.NE => new WPos(115f, 91.5f),
            _ => new WPos(99f, 116f)
        }, slot, actor, DateTime.MaxValue, bolts));
        return $"leave the bridge {(support ? "clockwise" : "counterclockwise")}, to the {IslandName(target)} island";
    }

    private string Tower(MousseDripTowers component, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var dashing = actor.FindStatus((uint)SID.Wingmark) != null;
        var stunned = Module.FindComponent<Wingmark>()?.StunStatus[slot] == true;
        var towers = CollectionsMarshal.AsSpan(component.Towers);
        var len = towers.Length;
        Span<int> counts = stackalloc int[3];
        counts.Clear();
        for (var i = 0; i < len; ++i)
        {
            ++counts[(int)IslandOf(towers[i].Position)];
        }
        var main = counts[(int)Island.NW] > 2 ? Island.NW : counts[(int)Island.NE] > 2 ? Island.NE : Island.S;
        var remaining = (towers[0].Activation - WorldState.CurrentTime).TotalSeconds;
        var close = IsTank(assignment) || IsMelee(assignment);

        if (main == Island.S && counts[(int)Island.S] > 4)
        {
            var spot = (Strat == WTFDIGStrat.Game8 ? _southTowersGame8 : _southTowers)[(int)assignment];
            if (dashing)
            {
                AddDash(slot, actor, spot);
            }
            else if (remaining < 8.2d && !stunned)
            {
                AddTowerSpot(spot, towers, slot, actor);
            }
            return $"{(dashing ? "dash south, " : "")}eight towers south, take the {Direction(spot - new WPos(98.5f, 113f))} one";
        }

        var island = close ? main : main switch
        {
            Island.S => IsGroup1(assignment) ? Island.NW : Island.NE,
            Island.NE => IsGroup1(assignment) ? Island.S : Island.NW,
            _ => IsGroup1(assignment) ? Island.NE : Island.S
        };
        Span<WPos> options = stackalloc WPos[8];
        var found = 0;
        for (var i = 0; i < len; ++i)
        {
            if (IslandOf(towers[i].Position) == island)
            {
                options[found++] = towers[i].Position;
            }
        }
        if (found == 0)
        {
            return "";
        }
        options = options[..found];

        if (!close && main == Island.S && Module.FindComponent<MousseDripStack>() is { } drips && drips.Stacks.Count != 0)
        {
            var path = PuddlePath(island, options);
            var next = drips.NumCasts / 2;
            if (next < path.Count)
            {
                AddSpot(path[next]);
            }
            return $"stack with your partner, {4 - next} more puddles, keep them off the towers";
        }

        var show = main == Island.S ? close || remaining < 7.7d : remaining < 8.2d && !stunned;
        if (!close && main == Island.S && Strat == WTFDIGStrat.Latte)
        {
            if (show)
            {
                for (var i = 0; i < found; ++i)
                {
                    AddTowerSpot(options[i], towers, slot, actor);
                }
            }
            return $"{IslandName(island)} island, {(IsSupport(assignment) ? "tower closest to the last puddle" : "tower furthest from the last puddle")}";
        }
        var tower = close ? found == 4 ? MainTower(options, main, assignment) : options[0] : SideTower(options, island, main, assignment);
        if (dashing)
        {
            AddDash(slot, actor, tower);
            return $"dash to the {IslandName(island)} island, take the tower {Direction(tower - Centroid(options))}";
        }
        if (close && main == Island.S && Module.FindComponent<Moussacre>() != null)
        {
            var side = tower.X < 99.5f ? -1f : 1f;
            AddSpot(new WPos(99.4f, 111.6f) + (tower.Z > 113.5f ? new WDir(4.9f * side, 6.2f) : new(7.8f * side, 0.3f)));
            return $"bait your cone {(tower.Z > 113.5f ? "south" : "")}{(side < 0f ? "west" : "east")} of the boss, then take the tower {Direction(tower - Centroid(options))}";
        }
        if (show)
        {
            AddTowerSpot(tower, towers, slot, actor);
        }
        return $"{IslandName(island)} island, take the tower {Direction(tower - Centroid(options))}";
    }

    private void AddTowerSpot(WPos tower, Span<Components.GenericTowers.Tower> towers, int slot, Actor actor)
    {
        var flash = Module.FindComponent<TasteOfThunderAOE>();
        var baited = flash == null ? (towers[0].Activation - WorldState.CurrentTime).TotalSeconds < 3d : flash.Casters.Count != 0 || flash.NumCasts != 0;
        if (baited)
        {
            AddSpot(NearestSafe(tower, slot, actor, 0.3f, flash));
            return;
        }
        var best = float.MinValue;
        var spot = tower;
        for (var i = 0; i < 24; ++i)
        {
            var direction = (15f * i).Degrees().ToDirection();
            var candidate = tower + 3.7f * direction;
            if (!Arena.InBounds(candidate) || !Arena.InBounds(candidate + 0.7f * direction) || !IsSafe(candidate, slot, actor, 0.3f, Module.FindComponent<MousseDripVoidzone>()))
            {
                continue;
            }
            var closest = float.MaxValue;
            var len = towers.Length;
            for (var j = 0; j < len; ++j)
            {
                closest = Math.Min(closest, (towers[j].Position - candidate).LengthSq() + (towers[j].Position.AlmostEqual(tower, 1f) ? 1000f : 0f));
            }
            if (closest > best)
            {
                best = closest;
                spot = candidate;
            }
        }
        AddSpot(spot);
    }

    private List<WPos> PuddlePath(Island island, Span<WPos> towers)
    {
        var path = _puddles[(int)island];
        if (path.Count != 0)
        {
            return path;
        }
        var towerCenter = Centroid(towers);
        for (var step = 0; step < 4; ++step)
        {
            var best = float.MaxValue;
            WPos spot = default;
            for (var x = 80; x <= 120; ++x)
            {
                for (var z = 80; z <= 110; ++z)
                {
                    var candidate = new WPos(x, z);
                    var cost = step == 0 ? -(candidate - towerCenter).LengthSq() : (candidate - path[^1]).LengthSq();
                    if (cost < best && IslandOf(candidate) == island && FitsPuddle(candidate, towers, path))
                    {
                        best = cost;
                        spot = candidate;
                    }
                }
            }
            if (spot == default)
            {
                break;
            }
            path.Add(spot);
        }
        return path;
    }

    private bool FitsPuddle(WPos candidate, Span<WPos> towers, List<WPos> path)
    {
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            if (candidate.InCircle(towers[i], 6.5f))
            {
                return false;
            }
        }
        var count = path.Count;
        for (var i = 0; i < count; ++i)
        {
            if (candidate.InCircle(path[i], 5.5f))
            {
                return false;
            }
        }
        for (var i = 0; i < 4; ++i)
        {
            if (!Arena.InBounds(candidate + 1f * (90f * i).Degrees().ToDirection()))
            {
                return false;
            }
        }
        return true;
    }

    private void AddDash(int slot, Actor actor, WPos tower)
    {
        ref var dash = ref _dashes[slot];
        if (dash.tower != tower)
        {
            dash = (tower, default, default);
            var from = IslandOf(actor.Position);
            var to = IslandOf(tower);
            var best = float.MaxValue;
            for (var ring = 0; ring <= 8; ++ring)
            {
                for (var i = 0; i < (ring == 0 ? 1 : 16); ++i)
                {
                    var land = tower + 2f * ring * (22.5f * i).Degrees().ToDirection();
                    if (IslandOf(land) != to || !Arena.InBounds(land))
                    {
                        continue;
                    }
                    for (var j = 0; j < 72; ++j)
                    {
                        var stand = land + 34f * (5f * j).Degrees().ToDirection();
                        var cost = 6f * ring + (stand - actor.Position).Length();
                        if (cost < best && IslandOf(stand) == from && Arena.InBounds(stand) && Arena.InBounds(stand + 0.5f * (stand - land).Normalized()))
                        {
                            best = cost;
                            dash = (tower, stand, land);
                        }
                    }
                }
            }
        }
        if (dash.stand != default)
        {
            _landings[slot] = dash.land;
            AddSpot(dash.stand);
        }
    }

    private WPos MainTower(Span<WPos> towers, Island main, PartyRolesConfig.Assignment assignment)
    {
        var tank = IsTank(assignment);
        if (main == Island.S)
        {
            Sort(towers, new(1f, 0f));
            var pair = IsGroup1(assignment) ? towers[..2] : towers[2..];
            return pair[0].Z > pair[1].Z == (tank == (Strat != WTFDIGStrat.Game8)) ? pair[0] : pair[1];
        }
        if (Strat == WTFDIGStrat.MR)
        {
            Sort(towers, new(0f, 1f));
            return towers[assignment switch
            {
                PartyRolesConfig.Assignment.MT => 0,
                PartyRolesConfig.Assignment.M1 => 1,
                PartyRolesConfig.Assignment.M2 => 2,
                _ => 3
            }];
        }
        Sort(towers, (Centroid(towers) - _center).OrthoR());
        if (Strat == WTFDIGStrat.Game8)
        {
            return towers[assignment switch
            {
                PartyRolesConfig.Assignment.M2 => 0,
                PartyRolesConfig.Assignment.OT => 1,
                PartyRolesConfig.Assignment.MT => 2,
                _ => 3
            }];
        }
        var side = IsGroup1(assignment) ? towers[..2] : towers[2..];
        return (side[0] - _center).LengthSq() > (side[1] - _center).LengthSq() == tank ? side[0] : side[1];
    }

    private WPos SideTower(Span<WPos> towers, Island island, Island main, PartyRolesConfig.Assignment assignment)
    {
        if (towers.Length < 2)
        {
            return towers[0];
        }
        var healer = IsSupport(assignment);
        if (Strat == WTFDIGStrat.Game8)
        {
            Sort(towers, (IslandCenter(main) - IslandCenter(island)).OrthoR());
            return towers[healer ? ^1 : 0];
        }
        return (towers[0] - _center).LengthSq() < (towers[1] - _center).LengthSq() == healer ? towers[0] : towers[1];
    }

    private static void Sort(Span<WPos> towers, WDir axis)
    {
        var len = towers.Length;
        for (var i = 1; i < len; ++i)
        {
            for (var j = i; j > 0 && (towers[j] - towers[j - 1]).Dot(axis) < 0f; --j)
            {
                (towers[j], towers[j - 1]) = (towers[j - 1], towers[j]);
            }
        }
    }

    private static WPos Centroid(Span<WPos> towers)
    {
        WDir total = default;
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            total += towers[i] - _center;
        }
        return _center + total / len;
    }

    private static Island IslandOf(WPos position) => Islands.At(position);

    private static WPos IslandCenter(Island island) => island switch
    {
        Island.NW => new(87f, 92f),
        Island.NE => new(115f, 92f),
        _ => new(100f, 115f)
    };

    private static string IslandName(Island island) => island switch
    {
        Island.NW => "northwest",
        Island.NE => "northeast",
        _ => "south"
    };
}

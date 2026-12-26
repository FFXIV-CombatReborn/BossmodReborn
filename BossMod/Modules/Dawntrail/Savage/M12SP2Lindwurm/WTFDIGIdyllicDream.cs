namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

using static M12S2LindwurmConfig;
using static PartyRolesConfig;

sealed partial class WTFDIGPositions
{
    private sealed record Plan(int[] Group, WDir[] Stack, WDir[] Wait, WDir[] Defamation);

    private readonly List<(WPos Position, Element Element)> _towers = [with(8)];
    private readonly Element[] _elements = new Element[PartyState.MaxPartySize];
    private BitMask _farTowers;
    private BitMask _lightVuln;

    private static readonly int[] _dnGroups = [0, 0, 1, 1, 0, 0, 1, 1];
    private static readonly int[] _caroGroups = [0, 0, 0, 0, 1, 1, 1, 1];
    private static readonly WDir[] _sideStacks = [new(8.3f, 0f), new(-8.3f, 0f)];
    private static readonly WDir[] _southWait = [new(1.8f, 6.5f), new(-1.8f, 6.5f)];
    private static readonly WDir[] _northCorners = [new(13.3f, -13.3f), new(-13.3f, -13.3f)];
    private static readonly Plan _dn = new(_dnGroups, [new(0f, -8.3f), new(0f, 8.3f)], [new(0f, -17.3f), new(0f, 17.3f)], [new(18.7f, 0f), new(-18.7f, 0f)]);
    private static readonly Plan _dnUptime = new(_dnGroups, _sideStacks, _southWait, _northCorners);
    private static readonly Plan _cozy = new([0, 0, 1, 1, 1, 1, 0, 0], [new(0f, -8.2f), new(8.6f, 0.4f)], [new(4.6f, -5.8f), new(5.3f, -4.9f)], [new(-18.6f, 0f), new(0f, 18.6f)]);
    private static readonly Plan _caro = new(_caroGroups, [new(11f, 0.6f), new(-11f, 0.6f)], [new(17.7f, 0.8f), new(-17.7f, 0.8f)], [new(0f, -19f), new(0f, 19f)]);
    private static readonly Plan _caroUptime = new(_caroGroups, _sideStacks, _southWait, _northCorners);
    private static readonly Plan _emergency = new([0, 1, 1, 1, 1, 0, 0, 0], [new(-5.2f, -4.6f), new(5.2f, -4.6f)], [new(-5f, -8.6f), new(5f, -8.6f)], [new(-13.3f, 13.3f), new(13.3f, 13.3f)]);
    private static readonly WDir[] _platformCorners = [new(-9.1f, -4.9f), new(9.1f, 4.9f), new(-18.9f, -4.9f), new(18.9f, 4.9f), new(-9.1f, 4.9f), new(9.1f, -4.9f), new(-18.9f, 4.9f), new(18.9f, -4.9f)];
    private static readonly WDir[] _platformDodges = [new(7.5f, 0f), new(-7.5f, 0f), new(14f, -6.5f), new(-14f, -6.5f), new(14f, 6.5f), new(-14f, 6.5f)];

    private bool CaroFamily => _config.WTFDIGIdyllic is IdyllicStrategy.Caro or IdyllicStrategy.CaroUptime;
    private bool Emergency => _config.WTFDIGIdyllic == IdyllicStrategy.EmergencyMeeting;

    private Plan CurrentPlan => _config.WTFDIGIdyllic switch
    {
        IdyllicStrategy.DNUptime => _dnUptime,
        IdyllicStrategy.Cozy => _cozy,
        IdyllicStrategy.Caro => _caro,
        IdyllicStrategy.CaroUptime => _caroUptime,
        IdyllicStrategy.EmergencyMeeting => _emergency,
        _ => _dn
    };

    private void UpdateIdyllic()
    {
        if (Module.FindComponent<IdyllicDreamArena>() == null)
        {
            if (_towers.Count != 0)
            {
                _towers.Clear();
                Array.Clear(_elements);
                _farTowers = _lightVuln = default;
            }
            return;
        }
        if (Module.FindComponent<IdyllicDreamElementalMeteor>() is not { Meteors.Count: 8 } meteors || _towers.Count == 8)
        {
            return;
        }
        for (var i = 0; i < 8; ++i)
        {
            var meteor = meteors.Meteors[i];
            _towers.Add((meteor.Actor.Position, meteor.Element));
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.LightResistanceDownII)
        {
            _lightVuln.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.CosmicKiss)
        {
            return;
        }
        var count = _towers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (position, element) = _towers[i];
            if (!position.AlmostEqual(caster.Position, 1.5f))
            {
                continue;
            }
            for (var j = 0; j < PartyState.MaxPartySize; ++j)
            {
                if (Raid[j] is { } player && player.Position.InCircle(position, 3.5f))
                {
                    _elements[j] = element;
                    _farTowers[j] = Math.Abs(position.X - Arena.Center.X) > 14f;
                }
            }
        }
    }

    private int TowerAt(WDir corner)
    {
        var best = -1;
        var bestDist = 36f;
        var count = _towers.Count;
        for (var i = 0; i < count; ++i)
        {
            var dist = (_towers[i].Position - Arena.Center - corner).LengthSq();
            if (dist < bestDist)
            {
                bestDist = dist;
                best = i;
            }
        }
        return best;
    }

    private int TowerFor(Assignment assignment)
    {
        var corner = _platformCorners[(int)assignment];
        var own = TowerAt(corner);
        var other = TowerAt(new(corner.X, -corner.Z));
        if (own < 0 || other < 0)
        {
            return own;
        }
        var partner = (Assignment)((int)assignment ^ 4);
        return IsBlocked(assignment, own) || IsBlocked(partner, other) ? other : own;
    }

    private bool IsBlocked(Assignment assignment, int tower)
    {
        if (_towers[tower].Element is not (Element.Wind or Element.Dark))
        {
            return false;
        }
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (AssignmentOf(i) == assignment)
            {
                return _lightVuln[i];
            }
        }
        return false;
    }

    private string ResolveIdyllic(int slot, Actor actor, Assignment assignment, IdyllicDreamArena arena)
    {
        var staging = Module.FindComponent<IdyllicDreamStaging>();
        var gusher = Module.FindComponent<IdyllicDreamPowerGusherSnakingKick>();
        if (Module.FindComponent<IdyllicDreamManaBurstPlayer>() is { } defamations && staging != null)
        {
            return ResolveReplay(slot, actor, assignment, arena, staging, gusher, defamations);
        }
        if (Module.FindComponent<LindwurmsPortent>() != null || Module.FindComponent<LindwurmsStoneIII>() != null && Module.FindComponent<IdyllicDreamElementalMeteor>() == null)
        {
            return ResolvePortents(slot, actor);
        }
        if (Module.FindComponent<IdyllicDreamWurmStackSpread>() is { } tethers && staging != null)
        {
            return ResolveTethers(slot, actor, arena, staging, tethers);
        }
        if (Module.FindComponent<IdyllicDreamElementalMeteor>() is { } meteors)
        {
            return ResolveTowers(slot, assignment, meteors);
        }
        if (gusher is { Visible: true })
        {
            return ResolveStoredCones(slot, actor, assignment, gusher);
        }
        if (gusher is { WatchTeleport: true })
        {
            return SafePlatformHint(gusher);
        }
        if (staging == null || staging.PlayersBySlot[slot] is not { } clone)
        {
            return "";
        }
        if (staging.WurmsAssigned)
        {
            AddSpot(_platformCorners[(int)assignment]);
            return $"{(IsGroup1(assignment) ? "west" : "east")} platform next";
        }
        return ResolveIdyllicTether(staging, clone);
    }

    private string ResolveIdyllicTether(IdyllicDreamStaging staging, IdyllicDreamStaging.PlayerClone clone)
    {
        if (staging.WurmsOrganized)
        {
            var count = staging.WurmClones.Count;
            for (var i = 0; i < count; ++i)
            {
                var wurm = staging.WurmClones[i];
                if (clone.WantedRole == wurm.AssignedRole)
                {
                    var offset = wurm.Actor.Position - Arena.Center;
                    AddSpot(offset.LengthSq() > 4f ? wurm.Actor.Position - 1.5f * offset.Normalized() : wurm.Actor.Position);
                }
            }
        }
        var clock = _clockNames[(int)clone.Clock];
        var role = clone.WantedRole;
        if (Emergency)
        {
            return $"{clock} clone: {((int)clone.Clock is >= 3 and <= 6 ? "defamation" : "stack")} tether";
        }
        if (role is not { } wanted)
        {
            return $"{clock} clone";
        }
        var quadrant = ((int)wanted & 3) switch
        {
            0 => "N/NE",
            1 => "E/SE",
            2 => "S/SW",
            _ => "W/NW"
        };
        return $"{clock} clone: {((int)wanted < 4 ? "stack" : "defamation")} tether from {quadrant}";
    }

    private string ResolveStoredCones(int slot, Actor actor, Assignment assignment, IdyllicDreamPowerGusherSnakingKick gusher)
    {
        var side = IsGroup1(assignment) ? -1f : 1f;
        if (Module.FindComponent<IdyllicDreamStaging>() == null)
        {
            return ResolveBlackHoleClone(actor, side, gusher);
        }
        var north = Arena.Center + new WDir(9.5f * side, -9.5f);
        var northSafe = IsSafe(north, slot, actor, 0.7f, gusher);
        AddSpot(northSafe ? north : Arena.Center + new WDir(9.5f * side, 9.5f));
        return $"{(northSafe ? "north" : "south")} is safe, {(side < 0f ? "west" : "east")} side";
    }

    private string ResolveBlackHoleClone(Actor actor, float side, IdyllicDreamPowerGusherSnakingKick gusher)
    {
        var south = Arena.Center + new WDir(0f, -7f);
        var stored = gusher.Stored;
        if (stored.Length == 0 && gusher.Portaled.Length == 0)
        {
            return "";
        }
        if (stored.Length != 0 ? IsSafe(south, 0.7f, stored) : FiresSideways(gusher.Portaled))
        {
            AddSpot(south);
            return "stand south of the clone";
        }
        var offset = actor.Position.X - Arena.Center.X;
        if (Math.Abs(offset) > 3f)
        {
            side = Math.Sign(offset);
        }
        var spot = Arena.Center + new WDir(9f * side, -12.3f);
        var reach = 6d * ((gusher.ShownActivation - WorldState.CurrentTime).TotalSeconds - 1d);
        AddSpot((spot - actor.Position).Length() < reach ? spot : Arena.Center + new WDir(18.6f * side, 3f));
        return "stand to the side of the clone";
    }

    private static bool FiresSideways(ReadOnlySpan<Components.GenericAOEs.AOEInstance> cones) => cones.Length != 0 && Math.Abs(cones[0].Rotation.ToDirection().X) > 0.7f;

    private string ResolveTowers(int slot, Assignment assignment, IdyllicDreamElementalMeteor meteors)
    {
        var resolving = meteors.DrawIcons;
        var tower = resolving && meteors.GetAssignedTower(slot) is >= 0 and var assigned && assigned < _towers.Count ? assigned : TowerFor(assignment);
        if (tower < 0)
        {
            AddSpot(_platformCorners[(int)assignment]);
            return "tower corner";
        }
        var (position, element) = _towers[tower];
        if (!resolving)
        {
            AddSpot(position);
            return $"remember: {element} tower";
        }
        var platform = new WPos(position.X < Arena.Center.X ? 86f : 114f, 100f);
        switch (element)
        {
            case Element.Wind:
                AddSpot(position + 1.5f * (new WPos(200f - platform.X, 100f) - position).Normalized());
                return "wind tower, get knocked to the other platform";
            case Element.Dark:
                AddSpot(position + 1.8f * (position - platform).Normalized());
                return "doom tower, point the line outside";
            case Element.Fire:
                AddSpot(position);
                return "fire tower, then don't move";
            default:
                AddSpot(position);
                return "earth tower, then leave the twister";
        }
    }

    private string ResolvePortents(int slot, Actor actor)
    {
        var element = _elements[slot];
        if (element == Element.None)
        {
            return "";
        }
        if (actor.FindStatus((uint)SID.HotBlooded) != null)
        {
            return "don't move";
        }
        var west = actor.Position.X < Arena.Center.X;
        var near = CaroFamily ? element == Element.Earth : Emergency ? element == Element.Fire : !_farTowers[slot];
        var offset = element switch
        {
            Element.Wind => CaroFamily ? new(6.5f, -4.7f) : Emergency ? new(6.7f, -6f) : new(9f, 0f),
            Element.Dark => CaroFamily ? new(5f, -1.2f) : Emergency ? new(4.7f, -1.9f) : new(7f, -6f),
            _ => near ? CaroFamily ? new(8f, -1.8f) : Emergency ? new(7.5f, -3f) : new WDir(west ? 11f : 10f, west ? -5f : -3f)
                : CaroFamily ? new(6.5f, 4.9f) : Emergency ? new(6.7f, 6f) : new(14f, 9f)
        };
        AddSpot(NearestSafe(Arena.Center + new WDir(west ? -offset.X : offset.X, offset.Z), slot, actor, 0.5f, Module.FindComponent<LindwurmsStoneIII>()));
        return element switch
        {
            Element.Wind => "wind: far cone on you",
            Element.Dark => "doom: near cone on you",
            _ => near ? "take the near cone" : "take the far cone"
        };
    }

    private string ResolveTethers(int slot, Actor actor, IdyllicDreamArena arena, IdyllicDreamStaging staging, IdyllicDreamWurmStackSpread tethers)
    {
        if (staging.PlayersBySlot[slot] is not { } clone || tethers.Stored.Count == 0)
        {
            return "";
        }
        var plan = CurrentPlan;
        var group = plan.Group[(int)clone.Clock];
        var spreads = tethers.Stored[0].Shape == CloneShape.Spread;
        var own = false;
        for (var i = 0; i < 2 && i < tethers.Stored.Count; ++i)
        {
            own |= tethers.Stored[i].Target == actor;
        }
        if (arena.State == 0)
        {
            AddSpot((spreads ? own ? plan.Defamation : plan.Wait : plan.Stack)[group]);
        }
        var stack = Direction(plan.Stack[group]);
        return spreads ? own ? $"defamation {Direction(plan.Defamation[group])}" : $"wait for defamations, then stack {stack}" : $"stack {stack}";
    }

    private string SafePlatform(IdyllicDreamPowerGusherSnakingKick gusher)
    {
        var stored = gusher.Stored;
        var len = stored.Length;
        for (var i = 0; i < len; ++i)
        {
            var x = stored[i].Origin.X - Arena.Center.X;
            if (stored[i].Shape is AOEShapeCircle && Math.Abs(x) > 8f)
            {
                return x < 0f ? "east platform" : "west platform";
            }
        }
        return "";
    }

    private string SafePlatformHint(IdyllicDreamPowerGusherSnakingKick gusher)
    {
        var platform = SafePlatform(gusher);
        if (platform.Length == 0)
        {
            return "";
        }
        return gusher.Portaled.Length != 0 ? $"remember: {platform} safe, then {(FiresSideways(gusher.Portaled) ? "south" : "sides")} of the black hole clone" : $"remember: {platform} safe";
    }

    private string ResolveReplay(int slot, Actor actor, Assignment assignment, IdyllicDreamArena arena, IdyllicDreamStaging staging, IdyllicDreamPowerGusherSnakingKick? gusher, IdyllicDreamManaBurstPlayer defamations)
    {
        var second = Module.FindComponent<IdyllicDreamPlayerCastCounter>()?.NumCasts >= 4;
        if (second && gusher != null && gusher.Stored.Length != 0)
        {
            for (var i = 0; i < 6; ++i)
            {
                var position = Arena.Center + _platformDodges[i];
                if (IsSafe(position, 0.7f, gusher.Stored))
                {
                    AddSpot(position);
                    return $"{(position.X < Arena.Center.X ? "west" : "east")} platform, {(i < 2 ? "inner side" : i < 4 ? "north side" : "south side")}";
                }
            }
            return "";
        }

        var cardinals = false;
        var count = staging.PlayerClones.Count;
        for (var i = 0; i < count; ++i)
        {
            var clone = staging.PlayerClones[i];
            cardinals |= clone.SpawnOrder == (second ? 1 : 0) && ((int)clone.Clock & 1) == 0;
        }
        var spot = Arena.Center + ReplaySpot(assignment, cardinals);
        var towers = Module.FindComponent<IdyllicDreamHeavySlamPlayer>();
        if (towers != null && towers.Towers.Count != 0)
        {
            var best = towers.Towers[0].Position;
            for (var i = 1; i < towers.Towers.Count; ++i)
            {
                var position = towers.Towers[i].Position;
                if ((position - spot).LengthSq() < (best - spot).LengthSq())
                {
                    best = position;
                }
            }
            if (!spot.InCircle(best, 4.7f))
            {
                spot = best + 4f * (best - Arena.Center).Normalized();
            }
        }
        var hint = $"{(cardinals ? "cardinal" : "intercardinal")} clones, stack {Direction(spot - Arena.Center)}";
        var goal = NearestSafe(spot, slot, actor, 0.5f, defamations);
        if (arena.State == 0)
        {
            AddSpot(goal);
            return hint;
        }
        if (Arena.InBounds(goal) && goal.X < Arena.Center.X == actor.Position.X < Arena.Center.X)
        {
            AddSpot(goal);
        }
        var platform = gusher != null ? SafePlatform(gusher) : "";
        return platform.Length != 0 ? $"next: {hint}, then {platform}" : $"next: {hint}";
    }

    private WDir ReplaySpot(Assignment assignment, bool cardinals)
    {
        if (CaroFamily)
        {
            return IsGroup1(assignment) ? cardinals ? new(-18f, 0f) : new(-12.7f, 12.7f) : cardinals ? new(18f, 0f) : new(12.7f, -12.7f);
        }
        if (Emergency)
        {
            return IsGroup1(assignment) ? cardinals ? new(0f, -18f) : new(-12.7f, -12.7f) : cardinals ? new(18f, 0f) : new(12.7f, -12.7f);
        }
        return IsTank(assignment) ? cardinals ? new(12.9f, -3.4f) : new(12.3f, 8.1f) : cardinals ? new(3.6f, -13.2f) : new(12.3f, -8.1f);
    }
}

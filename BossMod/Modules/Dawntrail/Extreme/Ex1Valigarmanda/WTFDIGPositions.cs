namespace BossMod.Dawntrail.Extreme.Ex1Valigarmanda;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly Ex1ValigarmandaConfig _config = Service.Config.Get<Ex1ValigarmandaConfig>();
    private uint _stance;
    private WPos _mountainFire;
    private Angle _mountainFireRotation;

    private static readonly WDir[] _pairsOut = Mirror(new(-4.2f, 10.5f), new(-15.3f, 7f), new(-4.2f, 10.5f), new(-15.3f, 7f));
    private static readonly WDir[] _pairsCone = Mirror(new(-13.1f, -13.6f), new(-18.4f, -8f), new(-13.1f, -13.6f), new(-18.4f, -8f));
    private static readonly WDir[] _pairsDonut = Mirror(new(-4.5f, -4.4f), new(-4.6f, 4f), new(-4.5f, -4.4f), new(-4.6f, 4f));
    private static readonly WDir[] _spreads = Mirror(new(-16f, -11.5f), new(-4.8f, 0.8f), new(-5f, -11.5f), new(-16.5f, 0.6f));

    protected override bool Enabled => _config.UseWTFDIG;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SusurrantBreathAOE:
            case (uint)AID.SlitheringStrikeAOE:
            case (uint)AID.StranglingCoilAOE:
                _stance = spell.Action.ID;
                break;
            case (uint)AID.MountainFireTower:
                _mountainFire = spell.LocXZ;
                _mountainFireRotation = spell.Rotation;
                break;
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var index = (int)assignment;
        var group = IsGroup1(assignment) ? "west" : "east";

        if (Module.FindComponent<CharringCataclysm>()?.Stacks.Count > 0)
        {
            var (spots, dodge) = _stance switch
            {
                (uint)AID.SusurrantBreathAOE => (_pairsCone, "cone"),
                (uint)AID.SlitheringStrikeAOE => (_pairsOut, "out"),
                _ => (_pairsDonut, "in")
            };
            AddSpot(spots[index]);
            return $"{dodge}, pair with {(PartyRolesConfig.Assignment)(index ^ 4)}";
        }

        if (Module.FindComponent<FireScourgeOfFire>() is { } inferno && inferno.Stacks.Count != 0)
        {
            var remaining = inferno.RemainingCasts();
            AddSpot(Side(assignment, 5f, remaining switch
            {
                >= 3 => 4.5f,
                2 => -3f,
                _ => -10.5f
            }));
            return $"light party stack {group}, walk north after each hit";
        }

        if (Module.FindComponent<IceScourgeOfFireIce>() is { Active: true } fireIce)
        {
            if (fireIce.IsSpreadTarget(actor))
            {
                AddSpot(Side(assignment, 13f, -13.6f));
                return $"take ice to the north {group} corner";
            }
            AddSpot(Side(assignment, 4.3f, 6.5f));
            return $"stack {group}";
        }

        if (Module.FindComponent<ThunderScourgeOfFire>()?.Stacks.Count > 0)
        {
            AddSpot(Side(assignment, 4.5f, 7f));
            return $"light party stack {group}, same height as your stack";
        }

        if (Module.FindComponent<FireIceScourgeOfThunder>()?.Spreads.Count > 0)
        {
            AddSpot(_spreads[index]);
            return "spread";
        }

        if (Module.FindComponent<MountainFire>() is { } tower && tower.Towers.Count != 0)
        {
            if (IsTank(assignment) && !tower.Towers.Ref(0).ForbiddenSoakers[slot] && (tower.NumCasts != 0 || assignment == PartyRolesConfig.Assignment.MT))
            {
                AddSpot(_mountainFire);
                return "soak the tower";
            }
            AddSpot(_mountainFire - 6f * _mountainFireRotation.ToDirection());
            return "hide directly behind the soaking tank";
        }

        if (Module.FindComponent<CalamitousCry>()?.Source is { } source)
        {
            AddSpot(source.Position + (IsTank(assignment) ? 10f : 14f) * LineStackAngle(assignment).ToDirection());
            return $"line stack {group}, {(IsTank(assignment) ? "in front" : "behind tank")}";
        }

        return Module.FindComponent<RuinfallTower>()?.Towers.Count > 0 ? IsTank(assignment) ? "knockback immunity, soak the tower with both tanks" : "use knockback immunity" : "";
    }

    private Angle LineStackAngle(PartyRolesConfig.Assignment assignment)
    {
        var preferred = (IsGroup1(assignment) ? -35f : 35f).Degrees();
        if (Module.FindComponent<CalamitousEcho>()?.Casters is not { } cones)
        {
            return preferred;
        }
        var best = preferred;
        var bestDistance = float.MaxValue;
        var count = cones.Count;
        for (var i = 0; i < count; ++i)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                var gap = cones[i].Rotation + (side * 17.5f).Degrees();
                var distance = (gap - preferred).Normalized().Abs().Rad;
                if (distance < bestDistance)
                {
                    best = gap;
                    bestDistance = distance;
                }
            }
        }
        return best;
    }
}

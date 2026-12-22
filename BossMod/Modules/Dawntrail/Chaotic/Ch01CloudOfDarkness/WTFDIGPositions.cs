namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

using static Ch01CloudOfDarknessWTFDIG;

sealed class WTFDIGPositions(BossModule module) : BossComponent(module)
{
    private readonly Ch01CloudOfDarknessConfig _config = Service.Config.Get<Ch01CloudOfDarknessConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly List<WPos> _spots = [with(2)];
    private BitMask _inner;
    private BitMask _outer;
    private BitMask _seeds;
    private BitMask _tethered;
    private bool _phase2Start;
    private bool _swapping;
    private DateTime _swapped;
    private bool _vines;
    private bool _chasers;
    private bool? _pivotCW;

    private int Alliance => _config.WTFDIGAlliance == Ch01CloudOfDarknessConfig.WTFDIGAllianceLetter.Auto ? WorldState.Party.AllianceIndex : (int)_config.WTFDIGAlliance - 1;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_config.UseWTFDIG && slot < PartyState.MaxPartySize && Alliance < 0)
        {
            hints.Add("WTFDIG: alliance not detected, select it in the settings", false);
            return;
        }

        var (mechanic, note) = UpdateSpots(slot, actor);
        if (mechanic != Mechanic.None && (_spots.Count != 0 || note.Length != 0))
        {
            hints.Add($"WTFDIG: {Describe(mechanic)}{(note.Length != 0 ? mechanic == Mechanic.Pairs ? $" with {note}" : $" ({note})" : "")}", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        UpdateSpots(pcSlot, pc);
        var count = _spots.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.ZoneCircleOutline(_spots[i], 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.InnerDarkness:
                _inner.Set(Raid.FindSlot(actor.InstanceID));
                break;
            case (uint)SID.OuterDarkness:
                _outer.Set(Raid.FindSlot(actor.InstanceID));
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.InnerDarkness:
                _inner.Clear(Raid.FindSlot(actor.InstanceID));
                break;
            case (uint)SID.OuterDarkness:
                _outer.Clear(Raid.FindSlot(actor.InstanceID));
                break;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.EvilSeed)
        {
            _seeds.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ThornyVine)
        {
            _vines = false;
            _tethered.Set(Raid.FindSlot(source.InstanceID));
            _tethered.Set(Raid.FindSlot(tether.Target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ThornyVine)
        {
            _tethered.Clear(Raid.FindSlot(source.InstanceID));
            _tethered.Clear(Raid.FindSlot(tether.Target));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.DelugeOfDarkness2:
                _phase2Start = true;
                break;
            case (uint)AID.EvilSeedAOE:
                _seeds = default;
                break;
            case (uint)AID.ThornyVine:
                _vines = true;
                break;
            case (uint)AID.ChaosCondensedParticleBeam:
            case (uint)AID.DiffusiveForceParticleBeam:
                _vines = false;
                _tethered = default;
                break;
            case (uint)AID.ActivePivotParticleBeamCW:
                _pivotCW = true;
                break;
            case (uint)AID.ActivePivotParticleBeamCCW:
                _pivotCW = false;
                break;
            case (uint)AID.LoomingChaosBoss:
                _swapping = true;
                break;
            case (uint)AID.FeintParticleBeam:
                _chasers = true;
                break;
            case (uint)AID.FloodOfDarkness2:
                _phase2Start = false;
                _swapping = false;
                _swapped = default;
                _chasers = false;
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.LoomingChaosAOE:
                _swapping = false;
                _swapped = WorldState.FutureTime(2d);
                break;
            case (uint)AID.ActivePivotParticleBeamAOE:
                _pivotCW = null;
                break;
            case (uint)AID.FeintParticleBeamAOEFirst:
                _chasers = false;
                break;
        }
    }

    private (Mechanic mechanic, string note) UpdateSpots(int slot, Actor actor)
    {
        _spots.Clear();
        if (!_config.UseWTFDIG || slot is < 0 or >= PartyState.MaxPartySize || actor.IsDead)
        {
            return default;
        }
        var alliance = Alliance;
        var assignment = _roles[Raid.Members[slot].ContentId];
        if (alliance < 0 || assignment >= PartyRolesConfig.Assignment.Unassigned)
        {
            return default;
        }

        var inner = _inner[slot];
        var started = inner || _outer[slot];
        if (!started && !_phase2Start)
        {
            return Phase1(actor, assignment, alliance);
        }

        var strat = GetStrat(_config.WTFDIGStrategy);
        ref readonly var plan = ref strat.Plans[alliance * 8 + (int)assignment];
        var area = plan.Area;
        var role = plan.Slot;
        if (!started)
        {
            if (IsTile(area))
            {
                AddSpot(strat, role, Mechanic.Idle, area, actor);
            }
            else
            {
                _spots.Add(new(area == Area.W ? 73.5f : 126.5f, 100f));
            }
            return (Mechanic.Idle, "");
        }

        if (_swapped != default && WorldState.CurrentTime > _swapped)
        {
            var offset = actor.Position - Arena.Center;
            area = inner ? (Area)((offset.X < 0f ? 0 : 1) + (offset.Z < 0f ? 0 : 2)) : offset.X < 0f ? Area.W : Area.E;
            role = inner ? plan.SwappedTile : plan.SwappedPlatform;
        }
        if (role < 0 || IsTile(area) != inner)
        {
            return default;
        }

        var mechanic = CurrentMechanic(slot, actor, inner);
        switch (mechanic)
        {
            case Mechanic.None:
                return default;
            case Mechanic.InnerTowers:
                AddInnerTower(strat, role, area);
                return (mechanic, $"movement priority {strat.TilePriority}");
            case Mechanic.VineBreak when inner:
                return (mechanic, $"stretch east-west, movement priority {strat.TilePriority}");
            case Mechanic.ChaserRun:
                return (mechanic, "don't overtake the AOE ahead");
        }
        var note = AddSpot(strat, role, mechanic, area, actor);
        if (mechanic == Mechanic.Seeds && inner && note.Length == 0)
        {
            note = $"priority {strat.TilePriority}";
        }
        return (mechanic, note);
    }

    private (Mechanic mechanic, string note) Phase1(Actor actor, PartyRolesConfig.Assignment assignment, int alliance)
    {
        if (_config.WTFDIGStrategy == Ch01CloudOfDarknessConfig.WTFDIGStrat.Idyll)
        {
            return default;
        }

        var side = alliance - 1f;

        if (Module.FindComponent<Flare>() is { } flare && flare.Spreads.Count != 0)
        {
            if (flare.IsSpreadTarget(actor))
            {
                _spots.Add(side == default ? new(100f, 102.5f) : new(100f + 27.2f * side, 76.3f));
                return (Mechanic.Flare, "");
            }
            _spots.Add(new(100f, 66.5f));
            return (Mechanic.FlareStack, "");
        }

        if (Module.FindComponent<UnholyDarkness>()?.Stacks.Count > 0)
        {
            if (_config.WTFDIGStrategy == Ch01CloudOfDarknessConfig.WTFDIGStrat.CODCAR)
            {
                var group1 = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;
                _spots.Add(new(100f + 13.1f * side, side == default ? group1 ? 74.7f : 84.8f : group1 ? 70.7f : 81.2f));
                return (Mechanic.LightParty, "");
            }
            if (side == default)
            {
                _spots.Add(new(94.4f, 87f));
                _spots.Add(new(105.6f, 87f));
            }
            else
            {
                _spots.Add(new(100f + 22f * side, 71.7f));
                _spots.Add(new(100f + 16f * side, 81.6f));
            }
            return (Mechanic.LightParty, "one stack per healer");
        }

        if (Module.FindComponent<RapidSequenceParticleBeam>()?.Source != null)
        {
            var tank = actor.Role == Role.Tank;
            _spots.Add(side == default ? new(100f, tank ? 73.5f : 82.6f) : new(100f + (tank ? 12f : 17f) * side, tank ? 70.5f : 74f));
            return (Mechanic.RapidBeam, tank ? "in front" : "behind tanks");
        }

        if (Module.FindComponent<BladeOfDarkness>() == null && Module.FindComponent<EnaeroEndeath>() is { } knockback)
        {
            var sources = knockback.ActiveKnockbacks(default, actor);
            if (sources.Length != 0)
            {
                var aero = sources[0].Kind == Components.GenericKnockback.Kind.AwayFromOrigin;
                var distance = aero ? 10f : 24f;
                _spots.Add(side == default ? new(100f, 76.3f + distance) : new(100f + distance * side, 76.3f));
                return (aero ? Mechanic.Aero : Mechanic.Death, "or use knockback immunity");
            }
        }
        return default;
    }

    private string AddSpot(Strat strat, int role, Mechanic mechanic, Area area, Actor actor)
    {
        var spots = strat.Slots[role];
        var len = spots.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var spot = ref spots[i];
            if (spot.Mechanic != mechanic)
            {
                continue;
            }

            var positions = spot.Positions;
            var tile = IsTile(area);
            var index = tile ? (int)area : area - Area.W;
            if (mechanic == Mechanic.Pivot)
            {
                _spots.Add(_pivotCW == false ? MirrorX(positions[index ^ 1]) : positions[index]);
            }
            else if (tile || positions.Length == 2)
            {
                _spots.Add(positions[index]);
            }
            else
            {
                AddChoice(positions[2 * index], positions[2 * index + 1], mechanic, actor);
            }
            return spot.Note;
        }
        return "";
    }

    private void AddChoice(WPos first, WPos second, Mechanic mechanic, Actor actor)
    {
        if (mechanic == Mechanic.Towers)
        {
            if (IsActiveTower(first))
            {
                _spots.Add(first);
            }
            else if (IsActiveTower(second))
            {
                _spots.Add(second);
            }
            return;
        }
        var position = actor.Position;
        _spots.Add((first - position).LengthSq() <= (second - position).LengthSq() ? first : second);
    }

    private void AddInnerTower(Strat strat, int role, Area area)
    {
        var towers = Module.FindComponent<ParticleConcentration>()?.Towers;
        var count = towers?.Count ?? 0;
        WPos single = default;
        WPos shared = default;
        for (var i = 0; i < count; ++i)
        {
            var tower = towers![i];
            var offset = tower.Position - Arena.Center;
            if (tower.MinSoakers == 3 || (offset.X < 0f ? 0 : 1) + (offset.Z < 0f ? 0 : 2) != (int)area)
            {
                continue;
            }
            if (tower.MinSoakers == 1)
            {
                single = tower.Position;
            }
            else
            {
                shared = tower.Position;
            }
        }
        if (single == default || shared == default)
        {
            return;
        }

        var owner = 0;
        for (var i = 0; i < 3; ++i)
        {
            if (TowerHome(strat.Slots[i], area).AlmostEqual(single, 2f))
            {
                owner = i;
                break;
            }
        }
        _spots.Add(role == owner ? single : shared);
    }

    private static WPos TowerHome(Spot[] spots, Area area)
    {
        WPos home = default;
        var len = spots.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var spot = ref spots[i];
            if (spot.Mechanic == Mechanic.InnerTowers)
            {
                return spot.Positions[(int)area];
            }
            if (spot.Mechanic == Mechanic.Idle)
            {
                home = spot.Positions[(int)area];
            }
        }
        return home;
    }

    private Mechanic CurrentMechanic(int slot, Actor actor, bool inner)
    {
        if (_swapping)
        {
            return Mechanic.Swap;
        }
        if (Module.FindComponent<GhastlyGloomCross>()?.Casters.Count > 0)
        {
            return Mechanic.Cross;
        }
        if (Module.FindComponent<GhastlyGloomDonut>()?.Casters.Count > 0)
        {
            return Mechanic.Donut;
        }
        if (Module.FindComponent<DiffusiveForceParticleBeam>()?.Spreads.Count > 0)
        {
            return Mechanic.AOEs;
        }
        if (Module.FindComponent<ChaosCondensedParticleBeam>()?.Source != null)
        {
            return Mechanic.WildCharge;
        }
        if (_seeds[slot])
        {
            return Mechanic.Seeds;
        }
        if (_tethered[slot])
        {
            return Mechanic.VineBreak;
        }
        if (_pivotCW != null)
        {
            return Mechanic.Pivot;
        }

        var towers = Module.FindComponent<ParticleConcentration>()?.Towers.Count > 0;
        if (!inner)
        {
            return AddMechanic(actor) switch
            {
                ThirdArtOfDarknessCleave.Mechanic.Stack => Mechanic.Pairs,
                ThirdArtOfDarknessCleave.Mechanic.Spread => Mechanic.Spread,
                ThirdArtOfDarknessCleave.Mechanic.Left or ThirdArtOfDarknessCleave.Mechanic.Right => Mechanic.None,
                _ => towers ? Mechanic.Towers : _vines ? Mechanic.Vines : Mechanic.None
            };
        }

        if (_chasers)
        {
            return Mechanic.Chasers;
        }
        if (Module.FindComponent<FeintParticleBeam>() is { } feint && feint.Chasers.Count != 0)
        {
            return feint.IsChaserTarget(actor) ? Mechanic.ChaserRun : Mechanic.None;
        }
        if (towers)
        {
            return Mechanic.InnerTowers;
        }
        return Module.FindComponent<ActivePivotParticleBeam>()?.Sequences.Count > 0 ? Mechanic.None : Mechanic.Idle;
    }

    private ThirdArtOfDarknessCleave.Mechanic AddMechanic(Actor actor)
    {
        var cleave = Module.FindComponent<ThirdArtOfDarknessCleave>();
        if (cleave != null)
        {
            var side = actor.PosRot.X - Arena.Center.X;
            foreach (var (add, mechanics) in cleave.Mechanics)
            {
                if ((add.PosRot.X - Arena.Center.X) * side > 0f && mechanics.Count != 0)
                {
                    return mechanics[0].mechanic;
                }
            }
        }
        return ThirdArtOfDarknessCleave.Mechanic.None;
    }

    private bool IsActiveTower(WPos position)
    {
        var towers = Module.FindComponent<ParticleConcentration>()?.Towers;
        var count = towers?.Count ?? 0;
        for (var i = 0; i < count; ++i)
        {
            if (towers![i].Position.AlmostEqual(position, 1f))
            {
                return true;
            }
        }
        return false;
    }
}

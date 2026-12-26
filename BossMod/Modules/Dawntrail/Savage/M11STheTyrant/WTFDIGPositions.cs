namespace BossMod.Dawntrail.Savage.M11STheTyrant;

using static M11STheTyrantConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M11STheTyrantConfig _config = Service.Config.Get<M11STheTyrantConfig>();
    private int _puddleWaves;
    private DateTime _lastPuddles;
    private WDir _danceNorth;
    private BitMask _landedNorth;
    private BitMask _breathNorth;
    private BitMask _tethered;
    private readonly WDir[] _corners = new WDir[PartyState.MaxPartySize];
    private int _northPrey = -1;
    private int _southPrey = -1;
    private float _northSafe = 1f;
    private readonly WPos[] _stampede = new WPos[PartyState.MaxPartySize];
    private readonly List<WPos> _solo = [with(2)];
    private readonly List<WPos> _pairs = [with(2)];

    private static readonly WDir[] _rawAxe = [new(0f, -6.1f), new(0f, -6.1f), new(-6.4f, 13.6f), new(6.4f, 13.6f), new(-5f, 4.9f), new(5f, 4.9f), new(-16.4f, 7.4f), new(16.4f, 7.4f)];
    private static readonly WDir[] _stardust = [new(0f, -5.5f), new(5.8f, 0f), new(0f, 5.5f), new(-7.3f, 0f)];
    private static readonly string[] _stardustNames = ["north", "east", "south", "west"];
    private static readonly WDir[] _meteors = [new(5f, -5f), new(-5f, 5f), new(-5f, -5f), new(-10f, 10f), new(-15f, 15f), new(5f, -5f)];
    private static readonly WDir[] _stampedePath = [default, new(0f, -6.8f), new(6.8f, -2.8f), new(6.6f, 3.8f), new(0f, 7.2f), new(-6.5f, 3.8f), new(-7.5f, -2.8f)];
    private static readonly WDir[] _preyPath = [new(10f, -18.5f), new(4.5f, -18.5f), new(-1f, -18.5f), new(-6.5f, -18.5f), new(-3.5f, -13f), new(2.5f, -13.3f)];
    private static readonly WDir[] _intercards = [new(-0.7071f, -0.7071f), new(0.7071f, -0.7071f), new(-0.7071f, 0.7071f), new(0.7071f, 0.7071f)];
    private static readonly string[] _intercardNames = ["northwest", "northeast", "southwest", "southeast"];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool TankRangedNorth => _config.Split is WTFDIGSplit.Toxic or WTFDIGSplit.Hector;

    private static int Role(PartyRolesConfig.Assignment assignment) => (int)assignment >> 1;

    private bool NorthTower(PartyRolesConfig.Assignment assignment)
        => TankRangedNorth ? Role(assignment) is 0 or 3 : IsGroup1(assignment) == IsSupport(assignment);

    public override void Update()
    {
        if (Module.FindComponent<AtomicImpact>() is { } impact)
        {
            if (_northPrey < 0 && impact.Prey.NumSetBits() >= 2 && Module.FindComponent<MammothMeteor>() is { Casters.Count: > 0 } meteors)
            {
                AssignPrey(impact.Prey, meteors);
            }
        }
        else
        {
            _northPrey = _southPrey = -1;
        }

        if (Module.FindComponent<MajesticMeteowrath>() is { } wrath)
        {
            var baits = CollectionsMarshal.AsSpan(wrath.CurrentBaits);
            var len = baits.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var bait = ref baits[i];
                if (Raid.FindSlot(bait.Target.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot && !_tethered[slot])
                {
                    var offset = bait.Source.Position - Arena.Center;
                    var opposite = Math.Abs(offset.X) > Math.Abs(offset.Z) ? new WDir(-Math.Sign(offset.X), 0f) : new WDir(0f, -Math.Sign(offset.Z));
                    _corners[slot] = opposite + opposite.OrthoR();
                    _tethered.Set(slot);
                }
            }
        }
        else if (Module.FindComponent<NWayFireball>() == null)
        {
            _tethered = default;
        }

        if (Module.FindComponent<EyeOfTheHurricane>() == null)
        {
            _danceNorth = default;
        }

        if (Module.FindComponent<Cometite>() == null)
        {
            _puddleWaves = 0;
        }

        var solo = Module.FindComponent<CosmicKissTowers>();
        var pairs = Module.FindComponent<WeightyImpactTowers>();
        if (solo?.Towers.Count == 2 && pairs?.Towers.Count == 2)
        {
            if (_solo.Count == 0)
            {
                AssignTowers(solo, pairs);
            }
        }
        else if (_solo.Count != 0)
        {
            _solo.Clear();
            _pairs.Clear();
            Array.Clear(_stampede);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Cometite when _lastPuddles.AddSeconds(1d) < WorldState.CurrentTime:
                ++_puddleWaves;
                _lastPuddles = WorldState.CurrentTime;
                break;
            case (uint)AID.FireBreath:
                AssignBreath();
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.ExplosionTower)
        {
            return;
        }
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (Raid[i] is { } player && player.Position.InCircle(caster.Position, 4f))
            {
                _landedNorth[i] = Components.GenericKnockback.AwayFromSource(player.Position, caster.Position, 23f).Z < 100f;
            }
        }
    }

    private void AssignBreath()
    {
        _breathNorth = default;
        if (Module.FindComponent<FireBreathMeteowrath>() is not { } baits)
        {
            return;
        }
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (Raid[i] is not { } player)
            {
                continue;
            }
            if (baits.TetherSource(player) is { } source)
            {
                _breathNorth[i] = source.Position.Z > 100f;
                continue;
            }
            var north = _landedNorth[i];
            for (var j = 0; j < PartyState.MaxPartySize; ++j)
            {
                if (j != i && baits.Prey[j] && Raid[j] is { } other && other.Position.X < 100f == player.Position.X < 100f && _landedNorth[j] == north && baits.TetherSource(other) == null)
                {
                    north = player.Position.Z < other.Position.Z || player.Position.Z == other.Position.Z && i < j;
                }
            }
            _breathNorth[i] = north;
        }
    }

    private void AssignPrey(BitMask prey, MammothMeteor meteors)
    {
        var casters = CollectionsMarshal.AsSpan(meteors.Casters);
        var len = casters.Length;
        for (var i = 0; i < len; ++i)
        {
            var offset = casters[i].Origin - Arena.Center;
            if (offset.Z < 0f)
            {
                _northSafe = offset.X < 0f ? 1f : -1f;
            }
            else
            {
                _northSafe = offset.X < 0f ? -1f : 1f;
            }
        }

        var first = prey.LowestSetBit();
        prey.Clear(first);
        var second = prey.LowestSetBit();
        if (Raid[first] is not { } a || Raid[second] is not { } b)
        {
            return;
        }
        var offsetA = a.Position - Arena.Center;
        var offsetB = b.Position - Arena.Center;
        var north = offsetA.Z < offsetB.Z;
        if (_config.Ecliptic != WTFDIGEcliptic.Uptime && offsetA.Z < 0f == offsetB.Z < 0f)
        {
            north = offsetA.X * _northSafe > offsetB.X * _northSafe;
        }
        _northPrey = north ? first : second;
        _southPrey = north ? second : first;
    }

    private void AssignTowers(CosmicKissTowers solo, WeightyImpactTowers pairs)
    {
        Sort(_solo, solo.Towers);
        Sort(_pairs, pairs.Towers);

        var ecliptic = _config.Ecliptic;
        var flexes = 0;
        ReadOnlySpan<PartyRolesConfig.Assignment> order = ecliptic == WTFDIGEcliptic.Uptime
            ? [PartyRolesConfig.Assignment.R1, PartyRolesConfig.Assignment.R2, PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.H2]
            : [PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.R1, PartyRolesConfig.Assignment.R2];
        for (var i = 0; i < 4; ++i)
        {
            var slot = SlotOf(order[i]);
            if (slot < 0 || slot == _northPrey || slot == _southPrey)
            {
                continue;
            }
            _stampede[slot] = _pairs[ecliptic != WTFDIGEcliptic.Toxic && flexes++ != 0 ? 1 : 0];
        }
        Place(PartyRolesConfig.Assignment.MT, _solo[0]);
        Place(PartyRolesConfig.Assignment.OT, _solo[1]);
        Place(PartyRolesConfig.Assignment.M1, _pairs[ecliptic == WTFDIGEcliptic.Toxic ? 1 : 0]);
        Place(PartyRolesConfig.Assignment.M2, _pairs[1]);

        if (_config.UseWTFDIG)
        {
            Forbid(solo.Towers, 1);
            Forbid(pairs.Towers, 2);
        }

        void Place(PartyRolesConfig.Assignment assignment, WPos tower)
        {
            var slot = SlotOf(assignment);
            if (slot >= 0)
            {
                _stampede[slot] = tower;
            }
        }

        void Sort(List<WPos> sorted, List<Components.GenericTowers.Tower> towers)
        {
            sorted.Add(towers[0].Position);
            sorted.Insert(Clockwise(towers[1].Position) < Clockwise(towers[0].Position) ? 0 : 1, towers[1].Position);
        }

        float Clockwise(WPos position) => (540f - Angle.FromDirection(position - Arena.Center).Deg) % 360f;

        void Forbid(List<Components.GenericTowers.Tower> list, int needed)
        {
            var towers = CollectionsMarshal.AsSpan(list);
            for (var i = 0; i < towers.Length; ++i)
            {
                ref var tower = ref towers[i];
                BitMask others = default;
                var soakers = 0;
                for (var j = 0; j < PartyState.MaxPartySize; ++j)
                {
                    if (_stampede[j].AlmostEqual(tower.Position, 1f))
                    {
                        ++soakers;
                    }
                    else
                    {
                        others.Set(j);
                    }
                }
                if (soakers == needed)
                {
                    tower.ForbiddenSoakers = others;
                }
            }
        }
    }

    private int SlotOf(PartyRolesConfig.Assignment assignment)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (AssignmentOf(i) == assignment)
            {
                return i;
            }
        }
        return -1;
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<RawSteelTrophyAxe>() is { Active: true })
        {
            AddSpot(Module.PrimaryActor.Position + _rawAxe[(int)assignment]);
            return IsTank(assignment) ? "tanks stack north" : IsMelee(assignment) ? "spread, close to the boss" : "spread, far from the boss";
        }

        if (Module.FindComponent<RawSteelTrophyScythe>() is { CurrentBaits.Count: > 0 })
        {
            AddSpot(Module.PrimaryActor.Position + (IsTank(assignment) ? Side(assignment, 5f, -5f) : new WDir(0f, 7.4f)));
            return IsTank(assignment) ? $"tank cone {(IsGroup1(assignment) ? "northwest" : "northeast")}" : "party stack south";
        }

        if (Module.FindComponent<Cometite>() != null)
        {
            var spread = Module.FindComponent<Comet>() is { Active: true };
            if (_puddleWaves >= 3 && spread)
            {
                return "spread";
            }
            var wave = Math.Min(_puddleWaves, 3);
            AddSpot(_stardust[wave]);
            return wave < 3 ? $"bait puddle {wave + 1} together {_stardustNames[wave]} of the boss, then clockwise" : "stack west of the boss";
        }

        if (Module.FindComponent<AssaultWeapons>() is { Active: true, EnableHints: true } weapons)
        {
            AddSpot(weapons.Spot(assignment));
            return weapons.Weapons.Ref(0).Type switch
            {
                AssaultWeapons.WeaponType.Sword => $"sword: light party stack, {(IsGroup1(assignment) ? "left" : "right")} facing the boss",
                AssaultWeapons.WeaponType.Axe => "axe: party stack towards the middle",
                _ => $"scythe: cone spread inside, relative {ClockName(assignment)}"
            };
        }

        if (Module.FindComponent<EyeOfTheHurricane>() is { Active: true } && Module.FindComponent<Explosion>() is { Casters.Count: > 0 } lines)
        {
            return Dance(lines, slot, actor, assignment);
        }

        if (Module.FindComponent<PowerfulGust>() is { NumCasts: 0 } && Module.FindComponent<MaelstromBaitSafeSpots>()?.Spot(assignment) is { } tornado)
        {
            AddSpot(tornado);
            return $"bait the {(assignment switch
            {
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.R1 => "north",
                PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 => "west",
                PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => "east",
                _ => "south"
            })} tornado outwards";
        }

        if (Module.FindComponent<GreatWallOfFire>() is { Source: not null } wall)
        {
            if (!IsTank(assignment))
            {
                AddSpot(Module.PrimaryActor.Position + new WDir(0f, 6.5f));
                return "stay south of the boss, out of the tank line";
            }
            var second = wall.NumCasts != 0;
            var front = assignment == PartyRolesConfig.Assignment.MT != second;
            AddSpot(Module.PrimaryActor.Position + (front ? 5f : 7.5f) * (second ? 135f : 180f).Degrees().ToDirection());
            return $"{(second ? "2nd hit: rotate 45 degrees clockwise" : "1st hit: north")}, {(front ? "in front" : "behind the other tank")}";
        }

        if (Module.FindComponent<OrbitalOmen>() != null)
        {
            return assignment == PartyRolesConfig.Assignment.MT ? "point the boss north" : "boss flanks are safe, dodge into the first lines after they go off";
        }

        if (Module.FindComponent<CosmicKiss>() is { } kiss)
        {
            return Meteorain(kiss, slot, actor, assignment);
        }

        if (Module.FindComponent<MeteorainComets>() is { Comets.Count: > 0 })
        {
            AddSpot(Module.FindComponent<TripleTyrannhilation>()?.Best ?? Arena.Center + new WDir(-17.8f, 17.8f));
            return "hide behind the meteors southwest";
        }

        if (Module.FindComponent<FlatlinerKB>() is { Casters.Count: > 0 })
        {
            var landing = Conga(assignment);
            AddSpot((landing.Length() - 15f) * landing.Normalized());
            return $"get knocked {(IsGroup1(assignment) ? "west" : "east")}";
        }

        if (Module.FindComponent<ArenaChanges>()?.IsSplit == true)
        {
            return Split(slot, actor, assignment);
        }

        if (Module.FindComponent<AtomicImpact>() is { } impact)
        {
            return Stampede(impact, slot, assignment);
        }

        if (Module.FindComponent<HeartbreakKick>() is { Towers.Count: > 0 })
        {
            AddSpot(Arena.Center);
            return "everyone stacks in the tower";
        }

        return "";
    }

    private static string ClockName(PartyRolesConfig.Assignment assignment) => assignment switch
    {
        PartyRolesConfig.Assignment.MT => "north",
        PartyRolesConfig.Assignment.OT => "south",
        PartyRolesConfig.Assignment.H1 => "west",
        PartyRolesConfig.Assignment.H2 => "east",
        PartyRolesConfig.Assignment.M1 => "southwest",
        PartyRolesConfig.Assignment.M2 => "southeast",
        PartyRolesConfig.Assignment.R1 => "northwest",
        _ => "northeast"
    };

    private string Dance(Explosion lines, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (_danceNorth == default)
        {
            for (var i = 0; i < 4 && _danceNorth == default; ++i)
            {
                var north = (180f - 90f * i).Degrees().ToDirection();
                var safe = true;
                for (var j = 0; j < 4 && safe; ++j)
                {
                    safe = IsSafe(Arena.Center + PairSpot(north, j), slot, actor, 0.5f, lines);
                }
                if (safe)
                {
                    _danceNorth = north;
                }
            }
            if (_danceNorth == default)
            {
                return "pair stacks in the gaps";
            }
        }
        var close = IsTank(assignment) || IsMelee(assignment);
        var west = IsGroup1(assignment);
        AddSpot(PairSpot(_danceNorth, (close ? 0 : 2) + (west ? 0 : 1)));
        return $"pair stack relative {(close ? west ? "west" : "east" : west ? "southwest" : "southeast")} with {(assignment switch
        {
            PartyRolesConfig.Assignment.MT => "M1",
            PartyRolesConfig.Assignment.OT => "M2",
            PartyRolesConfig.Assignment.H1 => "R1",
            PartyRolesConfig.Assignment.H2 => "R2",
            PartyRolesConfig.Assignment.M1 => "MT",
            PartyRolesConfig.Assignment.M2 => "OT",
            PartyRolesConfig.Assignment.R1 => "H1",
            _ => "H2"
        })}, the open side is south";
    }

    private static WDir PairSpot(WDir north, int index)
    {
        var side = (index & 1) == 0 ? north.OrthoL() : north.OrthoR();
        return index < 2 ? 8.5f * side : 7.5f * side - 17.5f * north;
    }

    private string Meteorain(CosmicKiss kiss, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var set = kiss.NumCasts / 2;
        if (IsTank(assignment))
        {
            if (set == 0)
            {
                AddSpot(new WDir(-3.4f, -3.4f));
                return "tanks in front of the northwest line stack";
            }
            var tethers = Module.FindComponent<CometTethers>()?.Tethers;
            var count = tethers?.Count ?? 0;
            Actor? comet = null;
            Actor? source = null;
            for (var i = 0; i < count; ++i)
            {
                var target = tethers![i].Target.OID == (uint)OID.Comet ? tethers[i].Target : ClosestComet(tethers[i].Source, tethers[i].Target);
                if (target != null && (comet == null || target.Position.Z < comet.Position.Z == (assignment == PartyRolesConfig.Assignment.MT)))
                {
                    comet = target;
                    source = tethers[i].Source;
                }
            }
            if (comet != null && source != null)
            {
                AddSpot(comet.Position + 5f * (source.Position - comet.Position).Normalized());
            }
            return assignment == PartyRolesConfig.Assignment.OT ? "take the southwest tether" : set == 2 ? "take the northwest tether" : "take the northeast tether";
        }

        if (set < 3)
        {
            var role = 2 * (set == 0 ? 2 : set == 1 ? 1 : 3);
            var first = SlotOf((PartyRolesConfig.Assignment)role);
            var second = SlotOf((PartyRolesConfig.Assignment)(role + 1));
            var expected = slot == first || slot == second;
            if (kiss.CurrentBaits.Count == 0)
            {
                if (expected)
                {
                    AddSpot(Module.PrimaryActor.Position + (slot == first ? 2f : -2f) * _meteors[2 * set].Normalized());
                    return "get close to bait a meteor";
                }
            }
            else if (kiss.IsBaitTarget(actor))
            {
                var index = 2 * set + (slot == first ? 0 : slot == second ? 1 : first >= 0 && Raid[first] is { } other && !kiss.IsBaitTarget(other) ? 0 : 1);
                AddSpot(_meteors[index]);
                return $"drop your meteor {Direction(_meteors[index])}{(index is 3 or 4 ? ", in line with the others" : "")}";
            }
        }

        var west = set is 0 or 2;
        var direction = new WDir(west ? -0.7071f : 0.7071f, -0.7071f);
        if (set == 0)
        {
            AddSpot(7.9f * direction);
            return "line stack northwest, behind the tanks";
        }
        var comets = Module.FindComponent<MeteorainComets>()!.Comets;
        var len = comets.Count;
        for (var i = 0; i < len; ++i)
        {
            var offset = comets[i].Position - Arena.Center;
            if (offset.Dot(direction) > 0.8f * offset.Length())
            {
                AddSpot(comets[i].Position + 2.7f * offset.Normalized());
                break;
            }
        }
        return $"line stack {(west ? "northwest" : "northeast")}, behind the meteor";
    }

    private Actor? ClosestComet(Actor source, Actor target)
    {
        var comets = Module.FindComponent<MeteorainComets>()!.Comets;
        var count = comets.Count;
        var direction = (target.Position - source.Position).Normalized();
        Actor? closest = null;
        var best = float.MaxValue;
        for (var i = 0; i < count; ++i)
        {
            var offset = comets[i].Position - source.Position;
            var distance = Math.Abs(offset.Dot(direction.OrthoL()));
            if (distance < best)
            {
                best = distance;
                closest = comets[i];
            }
        }
        return closest;
    }

    private WDir Conga(PartyRolesConfig.Assignment assignment)
    {
        var order = TankRangedNorth ? Role(assignment) switch
        {
            0 => 0,
            1 => 3,
            2 => 2,
            _ => 1
        } : IsGroup1(assignment) ? Role(assignment) switch
        {
            0 => 1,
            1 => 0,
            2 => 2,
            _ => 3
        } : Role(assignment) switch
        {
            0 => 2,
            1 => 3,
            2 => 1,
            _ => 0
        };
        return Side(assignment, 15.5f, -6f + 4f * order);
    }

    private string Split(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var west = actor.Position.X < 100f;
        var side = west ? -1f : 1f;

        var towers = Module.FindComponent<ExplosionTowers>();
        var remaining = Math.Abs(Arena.Center.X - 100f) > 1f;
        if (Module.FindComponent<ArcadionAvalancheSmash>() is { Casters.Count: > 0 } smash && (smash.Risky || towers is not { Towers.Count: > 0 }))
        {
            var platform = remaining ? Arena.Center : new WPos(100f + 16f * side, 100f);
            for (var i = 0; i < 4; ++i)
            {
                var corner = platform + new WDir((i & 1) == 0 ? -8.5f : 8.5f, i < 2 ? -18.5f : 18.5f);
                if (IsSafe(corner, slot, actor, 0.5f, smash))
                {
                    AddSpot(corner);
                    return "dodge into the safe corner";
                }
            }
            return "";
        }

        if (remaining)
        {
            AddSpot(new WPos(Arena.Center.X < 100f ? 89f : 111f, 100f + 0.5f * Conga(assignment).Z));
            return "stay on the inner half, the outer edge disappears";
        }

        if (towers is { EnableHints: true, Towers.Count: > 0 } && Module.FindComponent<SplitArenaHints>()?.TowerSpot(slot, actor, NorthTower(assignment)) is { } tower)
        {
            AddSpot(tower);
            var offset = tower - new WPos(100f + 16f * side, tower.Z < 100f ? 88.75f : 111.25f);
            return $"{(tower.Z < 100f ? "north" : "south")} tower, get knocked to the {(Math.Abs(offset.X) > Math.Abs(offset.Z) ? "other" : "same")} platform";
        }

        if (Module.FindComponent<MassiveMeteor>() is { } stacks)
        {
            AddSpot(new WPos(100f + 8.5f * side, 100f));
            return stacks.Active ? "light party stack in the middle of your platform" : "gather in the middle of your platform";
        }

        if (Module.FindComponent<FireBreathMeteowrath>() is not { } baits)
        {
            if (Module.FindComponent<MajesticMeteor>() != null)
            {
                return "";
            }
            AddSpot(new WDir(0.6f * Conga(assignment).X, Conga(assignment).Z));
            return IsGroup1(assignment) ? "group 1 west" : "group 2 east";
        }

        if (towers != null)
        {
            return "take the tower in your quadrant next";
        }

        var tethered = baits.TetherSource(actor);
        if (baits.CurrentBaits.Count == 0)
        {
            AddSpot(new WPos(100f + (tethered != null ? 12.5f : 7.2f) * side, _landedNorth[slot] ? 98f : 102f));
            return tethered != null ? "tethered: stay away from the boss until the markers are out" : "close to the boss to bait the fire breath";
        }

        var north = _breathNorth[slot] ? -1f : 1f;
        var name = north < 0f ? "north" : "south";
        if (!baits.EnableHints)
        {
            var sets = Module.FindComponent<MajesticMeteor>()?.NumSets ?? 0;
            AddSpot(new WPos(100f + 7.2f * side, 100f + 6.5f * Math.Min(sets, 2) * north));
            return $"bait puddles along the inner edge, going {name}";
        }

        if (tethered != null)
        {
            AddSpot(Module.FindComponent<SplitArenaHints>()?.TetherSpot(tethered) ?? new WPos(100f + 16f * side, 100f + 19.6f * north));
            return $"stretch your tether to the {name} edge";
        }
        if (Module.FindComponent<SplitArenaHints>() is { } hints)
        {
            AddSpot(hints.BreathSpot(west, _breathNorth[slot], _config.Split == WTFDIGSplit.Toxic ? 11.6f : 12.2f));
        }
        return $"fire breath on the safe corner of the {name} marker";
    }

    private string Stampede(AtomicImpact impact, int slot, PartyRolesConfig.Assignment assignment)
    {
        var ecliptic = _config.Ecliptic;
        if (Module.FindComponent<NWayFireball>() is { CurrentBaits.Count: > 0 } fireball)
        {
            return Fireball(fireball.CurrentBaits.Ref(0).NumTargets == 2, slot, assignment);
        }

        if (Module.FindComponent<MajesticMeteowrath>() is { CurrentBaits.Count: > 0 })
        {
            if (_tethered[slot])
            {
                AddSpot(19f * _corners[slot]);
                return $"stretch your tether to the {Direction(_corners[slot])} corner";
            }
            AddSpot(Arena.Center);
            return "no tether: under the boss";
        }

        var storm = Module.FindComponent<MajesticMeteorStorm>();
        if (_solo.Count != 0 && _stampede[slot] != default)
        {
            var tower = _stampede[slot];
            var edge = ecliptic != WTFDIGEcliptic.Toxic && IsMelee(assignment);
            var name = $"{Direction(tower - Arena.Center)} {(IsTank(assignment) ? "tank" : "pair")} tower";
            if (storm is { Casters.Count: > 0 })
            {
                AddSpot(_stampedePath[6]);
                return $"wait for the last puddle, then {name}";
            }
            AddSpot(edge ? tower + 3f * (Arena.Center - tower).Normalized() : tower);
            return $"{name}{(ecliptic == WTFDIGEcliptic.Toxic || IsTank(assignment) ? "" : edge ? ", on the edge" : ", dead center")}";
        }

        if (storm == null)
        {
            AddSpot(Arena.Center);
            return "under the boss, wait for the tethers";
        }

        if (slot == _northPrey || slot == _southPrey)
        {
            var north = slot == _northPrey;
            var hits = impact.NumHits[slot];
            var side = north ? _northSafe : -_northSafe;
            if (hits < 6)
            {
                var spot = _preyPath[hits];
                AddSpot(new WDir(side * spot.X, north ? spot.Z : -spot.Z));
                return $"drop puddles along the {(north ? "north" : "south")} wall";
            }
            AddSpot(new WDir(0f, north ? -6f : 6f));
            return "puddles done";
        }

        if (impact.Prey == default)
        {
            if (IsTank(assignment) || IsMelee(assignment))
            {
                AddSpot(Arena.Center);
                return "stack under the boss";
            }
            if (ecliptic == WTFDIGEcliptic.Uptime)
            {
                AddSpot(new WDir(0f, assignment switch
                {
                    PartyRolesConfig.Assignment.R1 => -13.2f,
                    PartyRolesConfig.Assignment.R2 => -9.1f,
                    PartyRolesConfig.Assignment.H1 => 8.6f,
                    _ => 12.4f
                }));
                return "bait the markers, R1 R2 H1 H2 from north to south";
            }
            var start = Side(assignment, 10f, Role(assignment) == 3 ? -10f : 10f);
            AddSpot(start);
            return $"bait the markers {Direction(start)}";
        }

        AddSpot(_stampedePath[Math.Min(storm.NumSets, 6)]);
        return "bait puddles together: middle, north, then clockwise";
    }

    private string Fireball(bool two, int slot, PartyRolesConfig.Assignment assignment)
    {
        var waiting = Module.FindComponent<MajesticMeteowrath>() is { CurrentBaits.Count: > 0 };
        if (_tethered[slot])
        {
            var corner = _corners[slot];
            if (waiting)
            {
                AddSpot(19f * corner);
                return $"stretch your tether to the {Direction(corner)} corner";
            }
            AddSpot(two ? new WDir(11f * corner.X, 0f) : 12f * corner);
            return two ? $"join the {(corner.X < 0f ? "west" : "east")} line stack from behind" : $"join the {Direction(corner)} line stack from behind";
        }

        var ecliptic = _config.Ecliptic;
        var north = slot == _northPrey;
        var south = slot == _southPrey;
        int index;
        float distance;
        switch (ecliptic)
        {
            case WTFDIGEcliptic.Uptime:
                index = north ? 0 : south ? 3 : assignment == PartyRolesConfig.Assignment.M1 || !IsMelee(assignment) ? 1 : 2;
                distance = two ? north || south ? 2.6f : 5.2f : 4.2f;
                break;
            case WTFDIGEcliptic.Fixed:
                index = north ? 0 : south ? 1 : assignment == PartyRolesConfig.Assignment.M1 || !IsMelee(assignment) ? 2 : 3;
                distance = two && (north || south) ? 8.2f : 4.8f;
                break;
            default:
                index = north ? 0 : south ? 3 : IsMelee(assignment) ? 1 : 2;
                distance = !two ? 4f : north || south ? 4.8f : 2.6f;
                break;
        }
        var intercard = _intercards[index];
        if (waiting)
        {
            distance = Math.Min(distance, 3.2f);
        }
        AddSpot(two ? new WDir(intercard.X < 0f ? -distance : distance, 0f) : distance * intercard);
        return $"bait the {(two ? intercard.X < 0f ? "west" : "east" : _intercardNames[index])} line stack{(waiting ? " after the tethers" : two ? distance > 4f ? ", further out" : ", close" : "")}";
    }
}

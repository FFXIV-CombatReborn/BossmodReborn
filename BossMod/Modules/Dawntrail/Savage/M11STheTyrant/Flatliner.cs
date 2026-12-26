namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class FlatlinerKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Flatliner1, 15f, true)
{
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => !ArenaChanges.SplitBounds.Contains(pos - ArenaChanges.ArenaCenter);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref var kb = ref Casters.Ref(0);
        hints.AddForbiddenZone(new SDIntersection([new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.WestCenter, kb.Origin, 15f, 9f, 19f),
            new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.EastCenter, kb.Origin, 15f, 9f, 19f)]), kb.Activation);
    }
}

sealed class ExplosionTowers(BossModule module) : Components.CastTowers(module, (uint)AID.ExplosionTower, 4f, 2, 2)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        ref var tower = ref Towers.Ref(Towers.Count - 1);
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Position.X < 100f != tower.Position.X < 100f)
            {
                tower.ForbiddenSoakers.Set(slot);
            }
        }
    }
}

sealed class ExplosionTowerKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private readonly ExplosionTowers _towers = module.FindComponent<ExplosionTowers>()!;
    private static readonly AOEShapeCircle _circle = new(4f);
    private const float Distance = 23f;
    private readonly Knockback[] _knockback = new Knockback[1];
    private float _safeSide;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        var towers = CollectionsMarshal.AsSpan(_towers.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (actor.Position.InCircle(tower.Position, 4f))
            {
                _knockback[0] = new(tower.Position, Distance, tower.Activation, _circle, ignoreImmunes: true);
                return _knockback;
            }
        }
        return [];
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => !Arena.InBounds(pos) || _safeSide * (pos.X - 100f) < 0f;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        _safeSide = spell.Action.ID switch
        {
            (uint)AID.ArcadionAvalanche_Pick1 or (uint)AID.ArcadionAvalanche_Pick2 => 1f,
            (uint)AID.ArcadionAvalanche_Pick3 or (uint)AID.ArcadionAvalanche_Pick4 => -1f,
            _ => _safeSide
        };
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_towers.EnableHints)
        {
            return;
        }
        var towers = CollectionsMarshal.AsSpan(_towers.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.ForbiddenSoakers[slot])
            {
                continue;
            }
            var circle = new SDCircle(tower.Position, 4f);
            var west = new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.WestCenter, tower.Position, Distance, 9.5f, 19.5f);
            var east = new SDKnockbackInAABBRectAwayFromOrigin(ArenaChanges.EastCenter, tower.Position, Distance, 9.5f, 19.5f);
            hints.AddForbiddenZone(_safeSide == 0f ? new SDIntersection([circle, west, east]) : new SDIntersection([circle, _safeSide < 0f ? west : east]), tower.Activation);
        }
    }
}

sealed class FireBreathMeteowrath : Components.GenericBaitAway
{
    public readonly List<(Actor Source, Actor Target, bool Stretched)> Tethers = [with(4)];
    public BitMask Prey;
    public const float StretchDistance = 48f;

    private static readonly AOEShapeRect _breath = new(80f, 3f);
    private static readonly AOEShapeRect _wrath = new(80f, 5f);

    public FireBreathMeteowrath(BossModule module) : base(module) => EnableHints = false;

    public Actor? TetherSource(Actor actor)
    {
        var count = Tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Tethers[i].Target == actor)
            {
                return Tethers[i].Source;
            }
        }
        return null;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is (uint)TetherID.ShortTether or (uint)TetherID.LongTether && WorldState.Actors.Find(tether.Target) is { } target)
        {
            Tethers.Add((source, target, tether.ID == (uint)TetherID.LongTether));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        for (var i = Tethers.Count - 1; i >= 0; --i)
        {
            if (Tethers[i].Source == source)
            {
                Tethers.RemoveAt(i);
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.CosmicKissIcon)
        {
            Prey.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.FireBreath)
        {
            return;
        }

        var activation = Module.CastFinishAt(spell, 0.8d);
        var count = Tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            CurrentBaits.Add(new(Tethers[i].Source, Tethers[i].Target, _wrath, activation));
        }
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            if (Prey[party[i].Item1])
            {
                CurrentBaits.Add(new(Module.PrimaryActor, party[i].Item2, _breath, activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FireBreath1:
                ++NumCasts;
                Prey = default;
                RemoveBaits(_breath);
                break;
            case (uint)AID.MajesticMeteowrathFirst:
                ++NumCasts;
                RemoveBaits(_wrath);
                break;
        }
    }

    private void RemoveBaits(AOEShapeRect shape)
    {
        for (var i = CurrentBaits.Count - 1; i >= 0; --i)
        {
            if (CurrentBaits[i].Shape == shape)
            {
                CurrentBaits.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!EnableHints)
        {
            return;
        }
        base.AddHints(slot, actor, hints);
        if (CurrentBaits.Count != 0 && TetherSource(actor) is { } source)
        {
            hints.Add("Stretch tether!", actor.Position.InCircle(source.Position, StretchDistance));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }
        var activation = CurrentBaits.Ref(0).Activation;
        if (EnableHints)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            if (TetherSource(actor) is { } source)
            {
                hints.AddForbiddenZone(new SDCircle(source.Position, StretchDistance), activation);
            }
        }
        BitMask targets = default;
        var count = CurrentBaits.Count;
        for (var i = 0; i < count; ++i)
        {
            targets.Set(Raid.FindSlot(CurrentBaits[i].Target.InstanceID));
        }
        hints.AddPredictedDamage(targets, activation);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = Tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Tethers[i].Target == pc)
            {
                Arena.AddLine(Tethers[i].Source.Position, pc.Position, Tethers[i].Stretched ? Colors.Safe : Colors.Danger);
            }
        }
    }
}

sealed class MajesticMeteorain(BossModule module) : Components.GenericAOEs(module, (uint)AID.MajesticMeteorain)
{
    private static readonly AOEShapeRect _rect = new(60f, 5f);
    private readonly List<AOEInstance> _aoes = [with(2)];
    public bool Risky;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            aoes[i].Risky = Risky;
        }
        return aoes;
    }

    public float SafeX(bool west)
    {
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            var x = _aoes[i].Origin.X;
            if (x < 100f == west)
            {
                return x is 79f or 111f ? west ? 85f : 117f : west ? 83f : 115f;
            }
        }
        return west ? 84f : 116f;
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is >= 0x16 and <= 0x19 && state == 0x00200010u)
        {
            _aoes.Add(new(_rect, new(index switch
            {
                0x16 => 79f,
                0x17 => 89f,
                0x18 => 111f,
                _ => 121f
            }, 75f), default, WorldState.FutureTime(35d)));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FireBreath)
        {
            var aoes = CollectionsMarshal.AsSpan(_aoes);
            var len = aoes.Length;
            for (var i = 0; i < len; ++i)
            {
                aoes[i].Activation = Module.CastFinishAt(spell, 0.8d);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Risky = false;
            _aoes.Clear();
        }
    }
}

sealed class MajesticMeteor(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MajesticMeteorBaits, 6f)
{
    public int NumSets;
    private DateTime _lastSet;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction && _lastSet.AddSeconds(1d) < WorldState.CurrentTime)
        {
            ++NumSets;
            _lastSet = WorldState.CurrentTime;
        }
    }
}

sealed class SplitArenaHints(BossModule module) : BossComponent(module)
{
    private readonly M11STheTyrantConfig _config = Service.Config.Get<M11STheTyrantConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private BitMask _known;
    private BitMask _north;
    private int _towerSet;
    private bool _towersActive;
    private float _safeSide;

    public override void Update()
    {
        var active = Module.FindComponent<ExplosionTowers>()?.Towers.Count > 0;
        if (active && !_towersActive)
        {
            ++_towerSet;
        }
        _towersActive = active;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        _safeSide = spell.Action.ID switch
        {
            (uint)AID.ArcadionAvalanche_Pick1 or (uint)AID.ArcadionAvalanche_Pick2 => 1f,
            (uint)AID.ArcadionAvalanche_Pick3 or (uint)AID.ArcadionAvalanche_Pick4 => -1f,
            _ => _safeSide
        };
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FireBreath1 or (uint)AID.MajesticMeteowrathFirst)
        {
            var party = Raid.WithSlot();
            var len = party.Length;
            for (var i = 0; i < len; ++i)
            {
                var (slot, p) = party[i];
                _known.Set(slot);
                _north[slot] = p.Position.Z < 100f;
            }
        }
    }

    public WPos TetherSpot(Actor source) => new(Module.FindComponent<MajesticMeteorain>()?.SafeX(source.Position.X > 100f) ?? (source.Position.X > 100f ? 84f : 116f), source.Position.Z < 100f ? 119.6f : 80.4f);

    public WPos BreathSpot(bool west, bool north, float distance = 12f)
    {
        var x = Module.FindComponent<MajesticMeteorain>()?.SafeX(west) ?? (west ? 84f : 116f);
        if (Module.FindComponent<FireBreathMeteowrath>() is { } baits)
        {
            var tethers = CollectionsMarshal.AsSpan(baits.Tethers);
            var len = tethers.Length;
            for (var i = 0; i < len; ++i)
            {
                var source = tethers[i].Source.Position;
                if (source.X < 100f == west && Math.Abs(source.Z - 100f) > 10f)
                {
                    distance = Math.Abs(x - 100f) > 16f ? 13.7f : 12.6f;
                    break;
                }
            }
        }
        return new(x, 100f + (north ? -distance : distance));
    }

    public WPos? TowerSpot(int slot, Actor actor, bool roleNorth)
    {
        if (_towerSet > 1 && !_known[slot] || Module.FindComponent<ExplosionTowers>() is not { } explosion)
        {
            return null;
        }
        var north = _towerSet > 1 ? _north[slot] : roleNorth;
        var west = actor.Position.X < 100f;
        var towers = CollectionsMarshal.AsSpan(explosion.Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            var tower = towers[i].Position;
            if (tower.X < 100f == west && tower.Z < 100f == north)
            {
                var cross = _towerSet < 3 ? Module.FindComponent<FireBreathMeteowrath>()?.TetherSource(actor) is { } source && source.Position.X < 100f == west : _safeSide != 0f && _safeSide < 0f != west;
                return tower + (cross ? new WDir(west ? 1.5f : -1.5f, 0f) : new WDir(0f, north ? 1.5f : -1.5f));
            }
        }
        return null;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_config.UseWTFDIG)
        {
            return;
        }

        if (Module.FindComponent<FireBreathMeteowrath>() is { CurrentBaits.Count: > 0 } baits)
        {
            if (baits.TetherSource(pc) is { } source)
            {
                Arena.ZoneCircleOutline(TetherSpot(source), 1f, Colors.Safe);
            }
            else if (baits.Prey[pcSlot])
            {
                Arena.ZoneCircleOutline(BreathSpot(pc.Position.X < 100f, true), 1f, Colors.Safe);
                Arena.ZoneCircleOutline(BreathSpot(pc.Position.X < 100f, false), 1f, Colors.Safe);
            }
            return;
        }

        var assignment = _roles[Raid.Members[pcSlot].ContentId];
        if (assignment != PartyRolesConfig.Assignment.Unassigned && TowerSpot(pcSlot, pc, assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2) is { } spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}

sealed class MassiveMeteor(BossModule module) : Components.StackWithIcon(module, (uint)IconID.MassiveMeteorIcon, (uint)AID.MassiveMeteorHit, 6f, 6.2d, 4, 4, 5)
{
    public int NumCasts;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == StackAction)
        {
            ++NumCasts;
            var stacks = CollectionsMarshal.AsSpan(Stacks);
            var len = stacks.Length;
            for (var i = 0; i < len; ++i)
            {
                stacks[i].Activation = WorldState.FutureTime(1.5d);
            }
        }
    }
}

sealed class ArcadionAvalanche(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ArcadionAvalanche_Pick1, (uint)AID.ArcadionAvalanche_Pick2,
    (uint)AID.ArcadionAvalanche_Pick3, (uint)AID.ArcadionAvalanche_Pick4], new AOEShapeRect(40f, 20f));
sealed class ArcadionAvalancheSmash(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ArcadionAvalanche_Smash1, (uint)AID.ArcadionAvalanche_Smash2,
    (uint)AID.ArcadionAvalanche_Smash3, (uint)AID.ArcadionAvalanche_Smash4], new AOEShapeRect(40f, 20f));

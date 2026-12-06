namespace BossMod.Stormblood.Ultimate.UWU;

// P1 opener: icon target hides behind the off-tank east of garuda, everyone else avoids the east half
// TODO: verify width
sealed class P1MistralSongBoss(BossModule module) : Components.GenericWildCharge(module, 5f, (uint)AID.MistralSongBoss, 40f)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MistralSong)
        {
            Source = Module.PrimaryActor;
            Activation = WorldState.FutureTime(5.2d);
            var party = Raid.WithSlot(true, true, true);
            var len = party.Length;
            for (var i = 0; i < len; ++i)
            {
                var (slot, p) = party[i];
                PlayerRoles[slot] = p == actor ? PlayerRole.TargetNotFirst : p.Role == Role.Tank && Module.PrimaryActor.TargetID != p.InstanceID ? PlayerRole.Share : PlayerRole.Avoid;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Source == null)
        {
            return;
        }

        switch (PlayerRoles[slot])
        {
            case PlayerRole.TargetNotFirst:
                hints.AddForbiddenZone(new SDPrecisePosition(new(107.2f, 100f), new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), Activation);
                break;
            case PlayerRole.Share:
                hints.AddForbiddenZone(new SDPrecisePosition(new(106.2f, 100f), new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), Activation);
                break;
            case PlayerRole.Avoid:
                hints.AddForbiddenZone(new SDRect(Source.Position, new WDir(1f, default), 100f, default, 50f), Activation);
                break;
        }
    }
}

// each sister charges at the closest player; tanks intercept, everyone else keeps away from the sisters
sealed class P1MistralSongAdds : Components.CastCounter
{
    public bool EnableHints;
    private readonly DateTime _activation;
    private readonly List<Actor> _sisters;
    private readonly List<Actor> _targets = [];
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    public P1MistralSongAdds(BossModule module) : base(module, (uint)AID.MistralSongAdds)
    {
        _activation = WorldState.FutureTime(6.9d);
        _sisters = [.. module.Enemies((uint)OID.GarudaSister)];
        _sisters.Sort(static (a, b) => a.InstanceID.CompareTo(b.InstanceID));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets.Count == 0 || !EnableHints)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var count = _sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            if (party.ClosestTo(_sisters[i].Position) is { } target)
            {
                if (target == actor && actor.Role != Role.Tank)
                {
                    hints.Add("GTFO from add!");
                }
                else if (target.Role != Role.Tank && actor.Role == Role.Tank)
                {
                    hints.Add("Intercept add!");
                }
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _targets.Contains(player) ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var party = Raid.WithoutSlot();
        var count = _sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            var sister = _sisters[i];
            Arena.Actor(sister, Colors.Object, true);
            if (party.ClosestTo(sister.Position) is { } target)
            {
                Arena.AddLine(sister.Position, target.Position, Colors.Danger);
            }
        }

        if (_config.P1MistralSongFixedLocation && pc.Role != Role.Tank)
        {
            var loc = new WPos(_config.P1MistralSongX, _config.P1MistralSongZ);
            Arena.AddCircleUnfilled(loc, 2f, pc.Position.InCircle(loc, 2f) ? Colors.Safe : Colors.Danger);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MistralSong)
        {
            _targets.Add(actor);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _sisters.Count;
        if (assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT)
        {
            if (count == 2 && EnableHints)
            {
                var mtIndex = ClockwiseFromNorth(_sisters[0]) <= ClockwiseFromNorth(_sisters[1]) ? 0 : 1;
                var mine = _sisters[assignment == PartyRolesConfig.Assignment.MT ? mtIndex : 1 - mtIndex];
                var toCenter = Arena.Center - mine.Position;
                hints.AddForbiddenZone(new SDInvertedRect(mine.Position, toCenter.Normalized(), Math.Min(6f, toCenter.Length()), default, 2f), _activation);
            }
        }
        else if (_config.P1MistralSong2 == UWUConfig.MistralSong2Strategy.NA)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(new(107f, 107f), 1.5f), _activation);
        }
        else
        {
            for (var i = 0; i < count; ++i)
            {
                hints.AddForbiddenZone(new SDCircle(_sisters[i].Position, 19.5f), _activation);
            }
        }

        BitMask tanks = default;
        var party = Raid.WithSlot();
        for (var i = 0; i < count; ++i)
        {
            var closest = ClosestSlot(party, _sisters[i].Position);
            if (closest >= 0)
            {
                tanks.Set(closest);
            }
        }

        hints.AddPredictedDamage(tanks, _activation, AIHints.PredictedDamageType.Tankbuster);
        hints.AddPredictedDamage(new BitMask(0xFFu & ~tanks.Raw), _activation, AIHints.PredictedDamageType.Raidwide);
    }

    private float ClockwiseFromNorth(Actor sister)
    {
        var deg = 190f - (sister.Position - Arena.Center).ToAngle().Deg;
        deg %= 360f;
        return deg < 0f ? deg + 360f : deg;
    }

    private static int ClosestSlot((int, Actor)[] party, WPos origin)
    {
        var res = -1;
        var minDistSq = float.MaxValue;
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var p = ref party[i];
            var distSq = (p.Item2.Position - origin).LengthSq();
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                res = p.Item1;
            }
        }
        return res;
    }
}

sealed class P1GreatWhirlwind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GreatWhirlwind, 8f);

// P5 suppression: each sister charges the closest player that is on the same side as one of the icon targets
sealed class P4MistralSong(BossModule module) : Components.CastCounter(module, (uint)AID.MistralSongAdds)
{
    private BitMask _targets;
    private readonly List<Actor> _sisters = module.Enemies((uint)OID.GarudaSister);
    private readonly List<(Actor source, Actor? target)> _pairs = [];

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MistralSong)
        {
            var slot = Raid.FindSlot(targetID);
            if (slot >= 0)
            {
                _targets.Set(slot);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var target = _pairs[i].target;
            if (actor.Role == Role.Tank && target != null && target.Role != Role.Tank)
            {
                hints.Add("Intercept add!");
                return;
            }
        }
        for (var i = 0; i < count; ++i)
        {
            if (_pairs[i].target == actor)
            {
                hints.Add("GTFO from add!");
                return;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (p, t) = _pairs[i];
            Arena.Actor(p, Colors.Object, true);
            if (t != null)
            {
                Arena.AddLine(p.Position, t.Position, Colors.Danger);
            }
        }
    }

    public override void Update()
    {
        _pairs.Clear();
        if (_targets == default)
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        var halfAngle = 90f.Degrees();
        var count = _sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            var sister = _sisters[i];
            var origin = sister.Position;
            Actor? closest = null;
            var minDistSq = float.MaxValue;
            for (var j = 0; j < len; ++j)
            {
                var candidate = party[j].Item2;
                var off = candidate.Position - origin;
                var distSq = off.LengthSq();
                if (distSq > 1600f || distSq >= minDistSq)
                {
                    continue;
                }
                // candidate has to be within 90 degrees of the direction towards one of the icon targets
                for (var k = 0; k < len; ++k)
                {
                    if (_targets[party[k].Item1] && candidate.Position.InCone(origin, sister.DirectionTo(party[k].Item2), halfAngle))
                    {
                        closest = candidate;
                        minDistSq = distSq;
                        break;
                    }
                }
            }
            _pairs.Add((sister, closest));
        }
    }
}

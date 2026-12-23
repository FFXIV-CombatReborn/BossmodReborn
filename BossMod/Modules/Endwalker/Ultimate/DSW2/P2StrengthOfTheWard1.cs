namespace BossMod.Endwalker.Ultimate.DSW2;

// spreads
sealed class P2StrengthOfTheWard1LightningStorm : Components.UniformStackSpread
{
    public P2StrengthOfTheWard1LightningStorm(BossModule module) : base(module, default, 5f)
    {
        AddSpreads(Raid.WithoutSlot(true, true, true), WorldState.FutureTime(9.7d));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.LightningStormAOE)
        {
            Spreads.Clear();
        }
    }
}

// charges
sealed class P2StrengthOfTheWard1SpiralThrust(BossModule module) : Components.GenericAOEs(module, (uint)AID.SpiralThrust, "GTFO from charge aoe!")
{
    private readonly List<Actor> _knights = [];
    private readonly DateTime _activation = module.WorldState.FutureTime(9.6d);

    private static readonly AOEShapeRect _shape = new(52f, 8f);

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _knights.Count;
        if (count == 0)
        {
            return [];
        }

        var aoesLen = count;
        if (_aoesBuffer.Length < aoesLen)
        {
            _aoesBuffer = new AOEInstance[aoesLen];
        }

        var aoes = _aoesBuffer;
        for (var i = 0; i < count; ++i)
        {
            var k = _knights[i];
            aoes[i] = new(_shape, k.Position, k.Rotation, _activation);
        }
        return aoes.AsSpan(0, aoesLen);
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x1E43 && actor.OID is (uint)OID.SerVellguine or (uint)OID.SerPaulecrain or (uint)OID.SerIgnasse)
        {
            _knights.Add(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _knights.Remove(caster);
            ++NumCasts;
        }
    }
}

sealed class P2StrengthOfTheWard1Spots(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _knights = [];
    private bool _done;

    private Angle? SafeAxis()
    {
        if (_knights.Count < 3)
        {
            return null;
        }

        Angle best = default;
        var bestScore = -1f;
        for (var i = 0; i < 4; ++i)
        {
            var axis = (i * 45f).Degrees();
            var score = float.MaxValue;
            foreach (var k in _knights)
            {
                var diff = Math.Abs((k.Rotation - axis).Normalized().Deg) % 180f;
                score = Math.Min(score, Math.Min(diff, 180f - diff));
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = axis;
            }
        }
        return best;
    }

    private WPos? Spot(Actor actor)
    {
        if (_done || SafeAxis() is not { } axis)
        {
            return null;
        }

        var center = Arena.Center;
        var dir = axis.ToDirection();
        var players = Raid.WithoutSlot(false, true, true);
        if (players.Length != 8)
        {
            return null;
        }

        var byProjection = new List<Actor>(players);
        byProjection.Sort((a, b) => (b.Position - center).Dot(dir).CompareTo((a.Position - center).Dot(dir)));
        var index = byProjection.IndexOf(actor);
        if (index < 0)
        {
            return null;
        }

        var end = index < 4 ? axis : axis + 180f.Degrees();
        var group = byProjection.GetRange(index < 4 ? 0 : 4, 4);
        var endDir = end.ToDirection();
        var ortho = endDir.OrthoL();
        group.Sort((a, b) => (a.Position - center).Dot(ortho).CompareTo((b.Position - center).Dot(ortho)));
        var middle = new List<Actor> { group[1], group[2] };
        middle.Sort((a, b) => (a.Position - center).Dot(endDir).CompareTo((b.Position - center).Dot(endDir)));

        if (actor == group[0])
        {
            return center + 20f * (end - 19f.Degrees()).ToDirection();
        }
        if (actor == group[3])
        {
            return center + 20f * (end + 19f.Degrees()).ToDirection();
        }
        return center + (actor == middle[0] ? 13.4f : 20f) * endDir;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(actor) is { } spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pc) is { } spot)
        {
            Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe);
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x1E43 && actor.OID is (uint)OID.SerVellguine or (uint)OID.SerPaulecrain or (uint)OID.SerIgnasse && !_knights.Contains(actor))
        {
            _knights.Add(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.SpiralThrust)
        {
            _done = true;
        }
    }
}

// rings
sealed class P2StrengthOfTheWard1HeavyImpact(BossModule module) : HeavyImpact(module, 8.2d);

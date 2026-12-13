namespace BossMod.Stormblood.Ultimate.UWU;

// upheaval knockback: AI picks the direction that doesn't land in a bomb or outside the inner part of the arena
sealed class P3Upheaval(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Upheaval, 24f, true)
{
    private readonly ArcList _safeAngles = new(default, default);
    private WPos? _safeSpot;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _safeAngles.Center = spell.LocXZ;
            _safeAngles.Radius = 29f;
            _safeAngles.Forbidden.Clear();
            _safeAngles.ForbidInverseCircle(Arena.Center, 16f);
            var bombs = Module.Enemies((uint)OID.BombBoulder);
            var count = bombs.Count;
            for (var i = 0; i < count; ++i)
            {
                _safeAngles.ForbidCircle(bombs[i].Position, 6.3f);
            }
            RecalculateSafeSpot();
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.BombBoulder && Casters.Count != 0)
        {
            _safeAngles.ForbidCircle(actor.Position, 6.3f);
            RecalculateSafeSpot();
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count != 0 && _safeSpot is { } spot)
        {
            hints.AddForbiddenZone(new SDPrecisePosition(spot, new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), CollectionsMarshal.AsSpan(Casters)[0].Activation);
        }
    }

    private void RecalculateSafeSpot()
    {
        // stand 4y from titan in the middle of the widest safe arc
        _safeSpot = null;
        var bestWidth = 0f;
        foreach (var (min, max) in _safeAngles.Allowed(1f.Degrees()))
        {
            var width = max.Rad - min.Rad;
            if (width > bestWidth)
            {
                bestWidth = width;
                _safeSpot = _safeAngles.Center + ((max + min) * 0.5f).ToDirection() * 4f;
            }
        }
    }
}

sealed class P3Burst(BossModule module) : Components.GenericAOEs(module, (uint)AID.Burst)
{
    private readonly List<Actor> _bombs = module.Enemies((uint)OID.BombBoulder);
    private readonly Dictionary<ulong, DateTime?> _bombActivation = [];

    private static readonly AOEShape _shape = new AOEShapeCircle(6.3f);

    private readonly List<AOEInstance> _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _bombs.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = _aoesBuffer;
        aoes.Clear();
        for (var i = 0; i < count; ++i)
        {
            var b = _bombs[i];
            var activation = _bombActivation.GetValueOrDefault(b.InstanceID);
            if (activation != null)
            {
                aoes.Add(new(_shape, b.Position, b.Rotation, Module.CastFinishAt(b.CastInfo, 0, activation.Value)));
            }
        }
        return CollectionsMarshal.AsSpan(aoes);
    }

    public override void Update()
    {
        var count = _bombs.Count;
        if (count == 0)
        {
            return;
        }

        for (var i = 0; i < count; ++i)
        {
            var b = _bombs[i];
            if (!_bombActivation.ContainsKey(b.InstanceID))
            {
                _bombActivation[b.InstanceID] = WorldState.FutureTime(6.5d);
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _bombActivation[caster.InstanceID] = null;
        }
    }
}

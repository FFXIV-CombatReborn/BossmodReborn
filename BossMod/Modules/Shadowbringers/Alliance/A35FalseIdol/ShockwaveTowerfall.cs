namespace BossMod.Shadowbringers.Alliance.A35FalseIdol;

sealed class Towerfall(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(2)];
    private static readonly AOEShapeRect rect = new(70f, 7f);
    private int numKnockbacks;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => numKnockbacks == 2 ? CollectionsMarshal.AsSpan(_aoes) : [];

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Tower)
        {
            _aoes.Add(new(rect, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(30.2d), risky: false));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ShockwaveKB:
                ++numKnockbacks;
                break;
            case (uint)AID.TowerfallVisual:
                var count = _aoes.Count;
                var aoes = CollectionsMarshal.AsSpan(_aoes);
                for (var i = 0; i < count; ++i)
                {
                    ref var aoe = ref aoes[i];
                    aoe.Risky = true;
                }
                break;
            case (uint)AID.Towerfall:
                numKnockbacks = 0;
                _aoes.Clear();
                break;
        }
    }
}

sealed class ShockwaveKB(BossModule module) : Components.GenericKnockback(module, (uint)AID.ShockwaveKB)
{
    private readonly List<Knockback> _kbs = [with(2)];
    private readonly ArenaChanges _arena = module.FindComponent<ArenaChanges>()!;
    private readonly List<SafeWall> walls = [with(20)];
    private WPos? safeSpot;
    private DateTime spotActivation;
    private WPos firstOrigin;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kbs.Count != 0 ? CollectionsMarshal.AsSpan(_kbs)[..1] : [];

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x00010002u && safeSpot == null && actor.OID == (uint)OID.Tower)
        {
            var towers = Module.Enemies((uint)OID.Tower);
            var pos = actor.Position;
            for (var i = towers.Count - 1; i >= 0; --i)
            {
                var t = towers[i];
                if (t != actor && !t.IsDestroyed)
                {
                    safeSpot = pos + 8f * (t.Position - pos).Normalized();
                    spotActivation = WorldState.FutureTime(10.5d);
                    break;
                }
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _kbs.Add(new(spell.LocXZ, 35f, Module.CastFinishAt(spell), safeWalls: walls));
            if (walls.Count == 0)
            {
                NumCasts = 0;
                firstOrigin = spell.LocXZ;
                var center = Arena.Center;
                var edges = PolygonUtil.EnumerateEdges(CollectionsMarshal.AsSpan(new Polygon(caster.Position, 7.5f, 20).Contour(center)));
                var len = edges.Length;
                for (var i = 0; i < len; ++i)
                {
                    ref readonly var edge = ref edges[i];
                    walls.Add(new(edge.Item1 + center, edge.Item2 + center));
                }
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (_kbs.Count != 0 && spell.Action.ID == WatchedAction)
        {
            _kbs.RemoveAt(0);
            safeSpot = null;
            if (_kbs.Count == 0)
            {
                walls.Clear();
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (safeSpot is WPos spot)
        {
            Arena.ZoneCircle(spot, 0.75f, Colors.SafeFromAOE);
        }
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        var aoes = CollectionsMarshal.AsSpan(_arena.AOEs);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var aoe = ref aoes[i];
            if (aoe.Check(pos))
            {
                return true;
            }
        }
        return !Arena.InBounds(pos);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_kbs.Count != 0)
        {
            ref readonly var kb = ref _kbs.Ref(0);
            var act = kb.Activation;
            if (!IsImmune(slot, act))
            {
                var loc = kb.Origin;
                var center = Arena.Center;
                var isFirst = loc == firstOrigin;
                // square intentionally smaller for optimal knockbacks
                if (isFirst && safeSpot is WPos spot)
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(spot, 0.75f), act);
                }
                else if (isFirst)
                {
                    var dir = (loc - center).Normalized();
                    var landing = center + (center - loc) + 3f * dir;
                    hints.AddForbiddenZone(new SDKnockbackInAABBSquareAwayFromOriginPlusRectAOE(center, loc, 35f, 20f, landing, dir, 15f, 7f), act);
                }
                else
                {
                    hints.AddForbiddenZone(new SDKnockbackInAABBSquareAwayFromOrigin(center, loc, 35f, 20f), act);
                }
            }
        }
        else if (safeSpot is WPos spot && !IsImmune(slot, spotActivation))
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 0.75f), spotActivation);
        }
    }
}

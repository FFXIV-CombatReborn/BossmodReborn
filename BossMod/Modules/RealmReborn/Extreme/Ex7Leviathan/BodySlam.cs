namespace BossMod.RealmReborn.Extreme.Ex7Leviathan;

sealed class BodySlamAOE(BossModule module) : Components.GenericAOEs(module, (uint)AID.BodySlam)
{
    private AOEInstance[] _aoe = [];
    private WPos _prevPosition = module.PrimaryActor.Position;
    private readonly AOEShapeRect rect = new(34.5f, 5f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        var primary = Module.PrimaryActor;
        var pos = primary.Position;
        if (pos == _prevPosition)
        {
            return;
        }
        _prevPosition = pos;
        _aoe = Ex7Leviathan.IsBodySlamPosition(pos) ? [new(rect, pos.Quantized(), primary.Rotation, WorldState.FutureTime(2.6d))] : [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BodySlam)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class BodySlamKB(BossModule module) : Components.GenericKnockback(module, stopAtWall: true)
{
    private Knockback[] _kb = [];
    private WPos _prevPosition = module.PrimaryActor.Position;
    private const float Distance = 25f;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kb;

    public override void Update()
    {
        var pos = Module.PrimaryActor.Position;
        if (pos == _prevPosition)
        {
            return;
        }
        _prevPosition = pos;
        if (Ex7Leviathan.IsBodySlamPosition(pos))
        {
            Start(pos, 4.8d);
        }
        else
        {
            _kb = [];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BodySlam:
                Start(caster.Position, 2.2d);
                break;
            case (uint)AID.BodySlamNorth:
            case (uint)AID.BodySlamSouth:
                ++NumCasts;
                _kb = [];
                break;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.Railings && state == 0x00040008u)
        {
            StopAtWall = false;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (StopAtWall || _kb.Length == 0)
        {
            return;
        }
        ref readonly var kb = ref _kb[0];
        if (!IsImmune(slot, kb.Activation))
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBRectFixedDirection(Arena.Center, Distance * kb.Direction.ToDirection(), 14f, 19f), kb.Activation);
        }
    }

    private void Start(WPos source, double delay) => _kb = [new(Arena.Center, Distance, WorldState.FutureTime(delay), direction: source.Z < Arena.Center.Z ? 180f.Degrees() : default, kind: Kind.DirForward)];
}

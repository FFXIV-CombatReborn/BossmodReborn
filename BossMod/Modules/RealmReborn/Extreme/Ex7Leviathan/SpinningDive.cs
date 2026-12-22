namespace BossMod.RealmReborn.Extreme.Ex7Leviathan;

sealed class SpinningDive(BossModule module) : Components.GenericAOEs(module)
{
    private AOEInstance[] _aoe = [];
    public static readonly AOEShapeRect Rect = new(50.5f, 8f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.SpinningDiveHelper)
        {
            _aoe = [new(Rect, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(1.4d))];
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.SpinningDiveHelper)
        {
            _aoe = [];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.SpinningDive or (uint)AID.SpinningDiveSide)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class SpinningDiveKB(BossModule module) : Components.GenericKnockback(module, stopAtWall: true)
{
    private Knockback[] _kb = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kb;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.SpinningDiveHelper)
        {
            _kb = [new(actor.Position.Quantized(), 10f, WorldState.FutureTime(1.4d), SpinningDive.Rect, actor.Rotation)];
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.SpinningDiveHelper)
        {
            _kb = [];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.SpinningDive or (uint)AID.SpinningDiveSide)
        {
            ++NumCasts;
            _kb = [];
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.Railings && state == 0x00040008u)
        {
            StopAtWall = false;
        }
    }
}

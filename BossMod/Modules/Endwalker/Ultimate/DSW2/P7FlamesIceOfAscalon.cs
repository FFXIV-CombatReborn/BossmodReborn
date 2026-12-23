namespace BossMod.Endwalker.Ultimate.DSW2;

sealed class P7FlamesIceOfAscalon(BossModule module) : Components.GenericAOEs(module)
{
    private AOEInstance[] _aoe = [];

    private readonly AOEShapeCircle _shapeOut = new(8f);
    private readonly AOEShapeDonut _shapeIn = new(8f, 50f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.GenericMechanic && actor.OID == (uint)OID.DragonKingThordan)
        {
            _aoe = [new(status.Extra == 0x12B ? _shapeIn : _shapeOut, actor.Position, default, Module.CastFinishAt(actor.CastInfo, actor.CastInfo?.Action.ID == (uint)AID.AkhMornsEdge ? 0.7d : 1.1d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FlamesOfAscalon or (uint)AID.IceOfAscalon)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

namespace BossMod.Stormblood.Ultimate.UWU;

sealed class P4CeruleumVent(BossModule module) : Components.GenericAOEs(module, (uint)AID.CeruleumVent)
{
    private Actor? _source;
    private DateTime _activation;

    private static readonly AOEShapeCircle _shape = new(14f);

    public bool Active => _source != null;

    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_source != null)
        {
            _oneAOEInstance[0] = new(_shape, _source.Position, _source.Rotation, _activation);
            return _oneAOEInstance;
        }
        return [];
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor.OID == (uint)OID.UltimaWeapon && id == 0x1E43)
        {
            _source = actor;
            _activation = WorldState.FutureTime(10.1d);
        }
    }
}

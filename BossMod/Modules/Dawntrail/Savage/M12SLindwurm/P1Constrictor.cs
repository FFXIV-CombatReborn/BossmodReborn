namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class Constrictor(BossModule module) : Components.GenericAOEs(module, (uint)AID.Constrictor, "GTFO from the coil!")
{
    private static readonly AOEShapeCircle _circle = new(13f);
    private AOEInstance[] _aoe = [];
    private int _spins;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            SetActivation(Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SkinsplitterBoss:
                if (++_spins == CruelCoil.TotalSpins)
                {
                    SetActivation(WorldState.FutureTime(5.9d));
                }
                break;
            case (uint)AID.Constrictor:
                ++NumCasts;
                _aoe = [];
                break;
        }
    }

    private void SetActivation(DateTime activation) => _aoe = [new(_circle, Arena.Center, default, activation)];
}

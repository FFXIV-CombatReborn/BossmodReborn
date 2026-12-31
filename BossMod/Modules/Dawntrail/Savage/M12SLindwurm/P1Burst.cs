namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class Burst(BossModule module) : Components.GenericAOEs(module, (uint)AID.Burst)
{
    private static readonly AOEShapeCircle _circle = new(12f);
    private readonly List<AOEInstance> _aoes = [with(6)];
    public bool Risky = true;

    public bool Active => _aoes.Count != 0;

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

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x00100020u && actor.OID == (uint)OID.BurstBlob)
        {
            AddAOE(actor.Position.Quantized(), WorldState.FutureTime(6.7d));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            AddAOE(spell.LocXZ, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoes.Clear();
        }
    }

    private void AddAOE(WPos position, DateTime activation)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            if (aoes[i].Origin.AlmostEqual(position, 1f))
            {
                aoes[i].Activation = activation;
                return;
            }
        }
        _aoes.Add(new(_circle, position, default, activation));
    }
}

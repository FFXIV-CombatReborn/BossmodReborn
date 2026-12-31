namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class CruelCoil(BossModule module) : Components.GenericAOEs(module)
{
    public const int TotalSpins = 7;
    private static readonly AOEShapeDonut _ring = new(9f, 13.5f);
    private AOEInstance[] _aoe = [];
    private int _hits;
    private bool _finished;

    public Angle? Gap;
    public int Spins;
    public DateTime NextHit => _aoe.Length != 0 ? _aoe[0].Activation : DateTime.MaxValue;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_aoe.Length != 0)
        {
            ref var aoe = ref _aoe[0];
            aoe.Risky = aoe.Activation.AddSeconds(-2.5d) < WorldState.CurrentTime;
        }
        return _aoe;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Bind && Spins == 0)
        {
            SetRing(null);
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (state != 0x00010001u)
        {
            return;
        }
        if (index == 0x0A)
        {
            SetRing(null);
        }
        else if (index is >= 0x02 and <= 0x09)
        {
            SetRing(((index - 0x02) * -45f + 180f).Degrees());
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SkinsplitterBoss:
                ++Spins;
                _hits = 0;
                SetActivation(0.5d);
                break;
            case (uint)AID.Skinsplitter:
                if (++_hits < 2)
                {
                    SetActivation(0.6d);
                }
                else if (Spins < TotalSpins)
                {
                    SetActivation(4.5d);
                }
                else
                {
                    _aoe = [];
                }
                break;
            case (uint)AID.Constrictor:
                _finished = true;
                _aoe = [];
                Gap = null;
                Arena.Bounds = M12SLindwurm.DefaultBounds;
                break;
        }
    }

    private void SetRing(Angle? gap)
    {
        if (_finished)
        {
            return;
        }
        Gap = gap;
        var closed = gap == null;
        Arena.Bounds = new ArenaBoundsCustom([new Rectangle(Arena.Center, 20f, 15f)], [new DonutSegmentV(Arena.Center, 9.5f, 13.5f, (gap ?? default) + 180f.Degrees(), (closed ? 180f : 160f).Degrees(), 128)]);
    }

    private void SetActivation(double delay) => _aoe = [new(_ring, Arena.Center, default, WorldState.FutureTime(delay))];
}

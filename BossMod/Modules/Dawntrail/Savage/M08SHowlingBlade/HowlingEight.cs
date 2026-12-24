namespace BossMod.Dawntrail.Savage.M08SHowlingBlade;

sealed class Mooncleaver2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Mooncleaver2, 8f);

sealed class HowlingEight(BossModule module) : Components.GenericTowers(module)
{
    private static readonly double[] delays = [1d, 0.9d, 0.8d, 0.6d, 0.5d, 0.4d, 1.8d];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.HowlingEightFirst1 or (uint)AID.HowlingEightRest1)
        {
            Towers.Add(new(spell.LocXZ, 8f, 8, 8, activation: Module.CastFinishAt(spell)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        var hit = id switch
        {
            >= (uint)AID.HowlingEightFirst1 and <= (uint)AID.HowlingEightFirst8 => (int)(id - (uint)AID.HowlingEightFirst1),
            >= (uint)AID.HowlingEightRest1 and <= (uint)AID.HowlingEightRest8 => (int)(id - (uint)AID.HowlingEightRest1),
            _ => -1
        };
        if (hit < 0)
        {
            return;
        }
        if (hit == 0)
        {
            ++NumCasts;
        }
        if (hit == 7)
        {
            Towers.Clear();
        }
        else if (Towers.Count != 0)
        {
            Towers.Ref(0).Activation = WorldState.FutureTime(delays[hit]);
        }
    }
}

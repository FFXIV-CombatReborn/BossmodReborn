namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

sealed class StockBreak(BossModule module) : Components.GenericStackSpread(module)
{
    public int NumCasts;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.StockBreak)
        {
            Stacks.Add(new(actor, 6f, 8, 8, WorldState.FutureTime(8.2d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.StockBreak1:
                ++NumCasts;
                UpdateActivation();
                break;
            case (uint)AID.StockBreak2:
            case (uint)AID.StockBreak3:
                UpdateActivation();
                break;
            case (uint)AID.StockBreak4:
                ++NumCasts;
                Stacks.Clear();
                break;
        }

        void UpdateActivation()
        {
            if (Stacks.Count != 0)
            {
                Stacks.Ref(0).Activation = WorldState.FutureTime(1.1d);
            }
        }
    }
}

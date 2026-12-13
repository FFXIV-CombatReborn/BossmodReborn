namespace BossMod.Endwalker.Savage.P6SHegemone;

// TODO: improve...
sealed class AetheronecrosisPredation(BossModule module) : BossComponent(module)
{
    public int NumCastsAetheronecrosis;
    public int NumCastsDualPredation;
    private readonly int[] _orders = new int[PartyState.MaxPartySize];
    private BitMask _vulnSnake;
    private BitMask _vulnWing;

    public bool Active => (_vulnSnake | _vulnWing).Any();

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_orders[slot] > 0)
        {
            hints.Add($"Order: {_orders[slot]}, side: {(_vulnSnake[slot] ? "wing" : _vulnWing[slot] ? "snake" : "???")}", false);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.GlossalResistanceDown:
                _vulnSnake.Set(Raid.FindSlot(actor.InstanceID));
                break;
            case (uint)SID.ChelicResistanceDown:
                _vulnWing.Set(Raid.FindSlot(actor.InstanceID));
                break;
            case (uint)SID.Aetheronecrosis:
                var slot = Raid.FindSlot(actor.InstanceID);
                if (slot >= 0)
                {
                    _orders[slot] = (status.ExpireAt - WorldState.CurrentTime).TotalSeconds switch
                    {
                        < 10 => 2,
                        < 14 => 3,
                        < 18 => 4,
                        _ => 1,
                    };
                }
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.GlossalResistanceDown:
                _vulnSnake.Clear(Raid.FindSlot(actor.InstanceID));
                break;
            case (uint)SID.ChelicResistanceDown:
                _vulnWing.Clear(Raid.FindSlot(actor.InstanceID));
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Aetheronecrosis:
                ++NumCastsAetheronecrosis;
                break;
            case (uint)AID.GlossalPredation:
                ++NumCastsDualPredation;
                break;
        }
    }
}

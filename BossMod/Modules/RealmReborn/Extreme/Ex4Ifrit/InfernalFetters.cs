namespace BossMod.RealmReborn.Extreme.Ex4Ifrit;

sealed class InfernalFetters(BossModule module) : BossComponent(module)
{
    public BitMask Fetters;
    private int _fettersStrength;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Fetters[slot] && actor.Role != Role.Tank)
        {
            var party = Raid.WithSlot(false, true, true);
            for (var i = 0; i < party.Length; ++i)
            {
                var (s, partner) = party[i];
                if (s != slot && Fetters[s])
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(partner.Position, 10f)); // TODO: tweak range...
                    break;
                }
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor) => Fetters[playerSlot] ? PlayerPriority.Normal : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Fetters.NumSetBits() > 1)
        {
            var from = Raid[Fetters.LowestSetBit()];
            var to = Raid[Fetters.HighestSetBit()];
            if (from != null && to != null)
            {
                Arena.AddLine(from.Position, to.Position, _fettersStrength > 1 ? Colors.Danger : Colors.Safe);
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.InfernalFetters)
        {
            Fetters.Set(Raid.FindSlot(actor.InstanceID));
            _fettersStrength = status.Extra;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.InfernalFetters)
        {
            Fetters.Clear(Raid.FindSlot(actor.InstanceID));
            _fettersStrength = 0;
        }
    }
}

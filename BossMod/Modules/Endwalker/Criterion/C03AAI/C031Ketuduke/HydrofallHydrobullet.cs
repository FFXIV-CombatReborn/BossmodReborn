namespace BossMod.Endwalker.VariantCriterion.C03AAI.C031Ketuduke;

sealed class HydrofallHydrobullet(BossModule module) : Components.UniformStackSpread(module, 6f, 15f)
{
    public struct Mechanic
    {
        public bool Spread;
        public BitMask Targets;
        public DateTime Activation;
    }

    public int ActiveMechanic = -1;
    public List<Mechanic> Mechanics = [];

    public void Activate(int index)
    {
        if (ActiveMechanic == index)
        {
            return;
        }

        ActiveMechanic = index;
        Stacks.Clear();
        Spreads.Clear();
        if (index >= 0 && index < Mechanics.Count)
        {
            ref var m = ref Mechanics.AsSpan()[index];
            if (m.Spread)
            {
                AddSpreads(Raid.WithSlot(true, true, true).IncludedInMask(m.Targets).Actors(), m.Activation);
            }
            else
            {
                AddStacks(Raid.WithSlot(true, true, true).IncludedInMask(m.Targets).Actors(), m.Activation);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var firstMech = Math.Max(ActiveMechanic, 0);
        if (Mechanics.Count > firstMech)
        {
            var sb = new StringBuilder();
            for (var i = firstMech; i < Mechanics.Count; ++i)
            {
                if (i > firstMech)
                {
                    sb.Append(" -> ");
                }

                sb.Append(Mechanics[i].Spread ? "Spread" : "Stack");
            }
            hints.Add(sb.ToString());
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.HydrofallTarget or (uint)SID.HydrobulletTarget && Mechanics.Count > 0)
        {
            ref var m = ref Mechanics.AsSpan()[Mechanics.Count - 1];
            if (m.Spread != (status.ID == (uint)SID.HydrobulletTarget))
            {
                ReportError($"Unexpected SID: {status.ID}");
                return;
            }
            m.Targets.Set(Raid.FindSlot(actor.InstanceID));
            m.Activation = status.ExpireAt;
            if (ActiveMechanic == Mechanics.Count - 1)
            {
                if (m.Spread)
                {
                    AddSpread(actor, status.ExpireAt);
                }
                else
                {
                    AddStack(actor, status.ExpireAt);
                }
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Hydrofall:
                Mechanics.Add(new() { Spread = false });
                break;
            case (uint)AID.Hydrobullet:
                Mechanics.Add(new() { Spread = true });
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.HydrofallSecond:
                Mechanics.Add(new() { Spread = false });
                break;
            case (uint)AID.HydrobulletSecond:
                Mechanics.Add(new() { Spread = true });
                break;
            case (uint)AID.NHydrofallAOE:
            case (uint)AID.SHydrofallAOE:
                if (ActiveMechanic >= 0 && ActiveMechanic < Mechanics.Count && !Mechanics[ActiveMechanic].Spread)
                {
                    Activate(ActiveMechanic + 1);
                }

                break;
            case (uint)AID.NHydrobulletAOE:
            case (uint)AID.SHydrobulletAOE:
                if (ActiveMechanic >= 0 && ActiveMechanic < Mechanics.Count && Mechanics[ActiveMechanic].Spread)
                {
                    Activate(ActiveMechanic + 1);
                }

                break;
        }
    }
}

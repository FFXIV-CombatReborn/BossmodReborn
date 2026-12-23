namespace BossMod.Stormblood.Ultimate.UWU;

abstract class FlamingCrush(BossModule module) : Components.UniformStackSpread(module, 4f, default, 6, 6)
{
    protected BitMask Avoid;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.FlamingCrush)
        {
            AddStack(actor, WorldState.FutureTime(5.1d), Avoid);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FlamingCrush)
        {
            Stacks.Clear();
        }
    }
}

// during P2, everyone except searing wind targets (typically two healers) should stack
sealed class P2FlamingCrush : FlamingCrush
{
    public P2FlamingCrush(BossModule module) : base(module)
    {
        if (module.FindComponent<P2SearingWind>() is { } searingWind)
        {
            var spreads = CollectionsMarshal.AsSpan(searingWind.Spreads);
            for (var i = 0; i < spreads.Length; ++i)
            {
                var slot = Raid.FindSlot(spreads[i].Target.InstanceID);
                if (slot >= 0)
                {
                    Avoid.Set(slot);
                }
            }
        }
    }
}

// during P4 (annihilation), everyone should stack (except maybe ranged/caster that will handle mesohigh)
sealed class P4FlamingCrush(BossModule module) : FlamingCrush(module)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        // dodge left/right together along a line south of the center
        if (Stacks.Count != 0)
        {
            if (!EnableHints)
            {
                hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), Stacks[0].Activation, AIHints.PredictedDamageType.Shared);
            }

            var z = assignment == PartyRolesConfig.Assignment.R1 ? 99f : 97f;
            hints.AddForbiddenZone(new SDInvertedRect(new WPos(94f, z), new WPos(106f, z), 0.51f), Stacks[0].Activation);
        }
    }
}

// during P5 (suppression), everyone except mesohigh handler (typically tank) should stack
sealed class P5FlamingCrush : FlamingCrush
{
    public P5FlamingCrush(BossModule module) : base(module)
    {
        var party = Raid.WithSlot(true, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Role != Role.Healer && p.FindStatus((uint)SID.ThermalLow) != null)
            {
                Avoid.Set(slot);
            }
        }
    }
}

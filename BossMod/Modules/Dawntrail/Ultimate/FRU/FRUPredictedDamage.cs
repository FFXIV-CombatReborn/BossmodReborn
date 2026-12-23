namespace BossMod.Dawntrail.Ultimate.FRU;

static class FRUPredictedDamage
{
    public static void AddStackSpread(AIHints hints, BossModule module, Components.GenericStackSpread comp)
    {
        BitMask spreadMask = default;
        var spreadActivation = DateTime.MaxValue;
        var spreads = CollectionsMarshal.AsSpan(comp.ActiveSpreads);
        for (var i = 0; i < spreads.Length; ++i)
        {
            ref var s = ref spreads[i];
            spreadMask.Set(module.Raid.FindSlot(s.Target.InstanceID));
            spreadActivation = spreadActivation < s.Activation ? spreadActivation : s.Activation;
        }

        if (spreadMask != default)
        {
            hints.AddPredictedDamage(spreadMask, spreadActivation);
        }

        BitMask stackMask = default;
        var stackActivation = DateTime.MaxValue;
        var party = module.Raid.WithSlot();
        var stacks = CollectionsMarshal.AsSpan(comp.ActiveStacks);
        for (var i = 0; i < stacks.Length; ++i)
        {
            ref var s = ref stacks[i];
            for (var j = 0; j < party.Length; ++j)
            {
                var slot = party[j].Item1;
                if (!s.ForbiddenPlayers[slot])
                {
                    stackMask.Set(slot);
                }
            }

            stackActivation = stackActivation < s.Activation ? stackActivation : s.Activation;
        }

        if (stackMask != default)
        {
            hints.AddPredictedDamage(stackMask, stackActivation, AIHints.PredictedDamageType.Shared);
        }
    }

    public static void AddBaits(AIHints hints, BossModule module, Components.GenericBaitAway comp, AIHints.PredictedDamageType type)
    {
        BitMask mask = default;
        var activation = DateTime.MaxValue;
        var baits = CollectionsMarshal.AsSpan(comp.CurrentBaits);
        for (var i = 0; i < baits.Length; ++i)
        {
            ref var b = ref baits[i];
            mask.Set(module.Raid.FindSlot(b.Target.InstanceID));
            activation = activation < b.Activation ? activation : b.Activation;
        }

        if (mask != default)
        {
            hints.AddPredictedDamage(mask, activation, type);
        }
    }

    public static void AddTowers(AIHints hints, BossModule module, Components.GenericTowers comp)
    {
        var party = module.Raid.WithSlot();
        var towers = CollectionsMarshal.AsSpan(comp.Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref var t = ref towers[i];
            BitMask mask = default;
            for (var j = 0; j < party.Length; ++j)
            {
                ref var p = ref party[j];
                if (!t.ForbiddenSoakers[p.Item1] && t.IsInside(p.Item2))
                {
                    mask.Set(p.Item1);
                }
            }

            if (mask != default)
            {
                hints.AddPredictedDamage(mask, t.Activation);
            }
        }
    }

    public static void AddParty(AIHints hints, BossModule module, DateTime activation, AIHints.PredictedDamageType type = AIHints.PredictedDamageType.Raidwide)
    {
        BitMask mask = default;
        var party = module.Raid.WithSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            mask.Set(party[i].Item1);
        }

        if (mask != default)
        {
            hints.AddPredictedDamage(mask, activation, type);
        }
    }
}

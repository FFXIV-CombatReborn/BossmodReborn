namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class RawSteelTrophyCounter(BossModule module) : Components.CastCounterMulti(module, [(uint)AID.RawSteel_Impact, (uint)AID.RawSteel_TankCones]);

sealed class RawSteelTrophyAxe(BossModule module) : Components.GenericStackSpread(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.RawSteelTrophyAxe)
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        var spread = WorldState.FutureTime(9.4d);
        BitMask nonTanks = default;
        Actor? tank = null;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Role != Role.Tank)
            {
                nonTanks.Set(slot);
                Spreads.Add(new(p, 6f, spread));
            }
            else if (tank == null || p.InstanceID == Module.PrimaryActor.TargetID)
            {
                tank = p;
            }
        }
        if (tank != null)
        {
            Stacks.Add(new(tank, 6f, 2, 2, WorldState.FutureTime(8.3d), nonTanks));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.RawSteel_TankStack:
                Stacks.Clear();
                break;
            case (uint)AID.RawSteel_Impact:
                Spreads.Clear();
                break;
        }
    }
}

sealed class RawSteelTrophyScythe(BossModule module) : Components.GenericBaitAway(module, (uint)AID.RawSteel_TankCones, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeCone _cone = new(60f, 45f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.RawSteelTrophyScythe)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var len = party.Length;
        var activation = WorldState.FutureTime(9.4d);
        for (var i = 0; i < len; ++i)
        {
            if (party[i].Role == Role.Tank)
            {
                CurrentBaits.Add(new(Module.PrimaryActor, party[i], _cone, activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class RawSteelTrophyScytheStack(BossModule module) : Components.GenericBaitStack(module, (uint)AID.RawSteel_HeavyHitter)
{
    private static readonly AOEShapeCone _cone = new(60f, 22.5f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.RawSteelTrophyScythe)
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        BitMask tanks = default;
        Actor? target = null;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Role == Role.Tank)
            {
                tanks.Set(slot);
            }
            else if (target == null || p.Role == Role.Healer && target.Role != Role.Healer)
            {
                target = p;
            }
        }
        if (target != null)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, target, _cone, WorldState.FutureTime(9.4d), tanks));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            CurrentBaits.Clear();
        }
    }
}

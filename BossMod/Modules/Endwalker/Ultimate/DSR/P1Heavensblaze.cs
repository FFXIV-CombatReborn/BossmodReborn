namespace BossMod.Endwalker.Ultimate.DSR;

// TODO: consider adding invuln hint for tether tank?..
sealed class P1HolyShieldBash : Components.BaitAwayTethers
{
    public P1HolyShieldBash(BossModule module) : base(module, new AOEShapeRect(80f, 4f), (uint)TetherID.HolyShieldBash, (uint)AID.HolyShieldBash, activationDelay: 5.1d)
    {
        BaiterPriority = PlayerPriority.Danger;
        // TODO: consider selecting specific tank rather than any
        ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(a => a.Role != Role.Tank).Mask();
    }
}

// note: this is not really a 'bait', but component works well enough
sealed class P1HolyBladedance(BossModule module) : Components.GenericBaitAway(module, (uint)AID.HolyBladedanceAOE, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.HolyShieldBash && WorldState.Actors.Find(spell.MainTargetID) is var target && target != null)
        {
            CurrentBaits.Add(new(caster, target, new AOEShapeCone(16f, 45f.Degrees()), WorldState.FutureTime(3.1d)));
        }
        else if (spell.Action.ID == WatchedAction)
        {
            foreach (ref var b in CurrentBaits.AsSpan())
            {
                b.Activation = WorldState.FutureTime(0.4d);
            }
        }
    }
}

sealed class P1Heavensblaze(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Heavensblaze, 4f, 7, 7)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        // bladedance target shouldn't stack
        if (spell.Action.ID == (uint)AID.HolyShieldBash)
        {
            foreach (ref var s in Stacks.AsSpan())
            {
                s.ForbiddenPlayers.Set(Raid.FindSlot(spell.MainTargetID));
            }
        }
    }
}

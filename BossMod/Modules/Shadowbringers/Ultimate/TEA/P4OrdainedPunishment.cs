namespace BossMod.Shadowbringers.Ultimate.TEA;

sealed class P4OrdainedCapitalPunishment(BossModule module) : Components.GenericSharedTankbuster(module, (uint)AID.OrdainedCapitalPunishmentAOE, 4f)
{
    public override void Update()
    {
        Target = Source != null ? WorldState.Actors.Find(Source.TargetID) : null;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.OrdainedCapitalPunishment)
        {
            Source = caster;
            Activation = Module.CastFinishAt(spell, 3.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            Activation = WorldState.FutureTime(1.1d);
        }
    }
}

// TODO: dedicated tankbuster component with tankswap hint
sealed class P4OrdainedPunishment(BossModule module) : Components.BaitAwayCast(module, (uint)AID.OrdainedPunishment, 5f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

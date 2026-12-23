namespace BossMod.Stormblood.Ultimate.UCOB;

// TODO: generalize to tankswap
sealed class P1DeathSentence(BossModule module) : BossComponent(module)
{
    private Actor? _caster;
    private ulong _targetId;
    private DateTime _activation;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_caster == null || _caster.TargetID != _targetId)
        {
            return;
        }

        if (actor.InstanceID == _targetId)
        {
            hints.Add("Pass aggro!");
        }
        else if (actor.Role == Role.Tank)
        {
            hints.Add("Taunt!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.AddPredictedDamage(BitMask.Build(Raid.FindSlot(_targetId)), _activation, AIHints.PredictedDamageType.Tankbuster);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DeathSentence)
        {
            _caster = caster;
            _targetId = spell.TargetID;
            _activation = Module.CastFinishAt(spell);
        }
    }
}

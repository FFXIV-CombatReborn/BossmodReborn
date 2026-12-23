namespace BossMod.Endwalker.Ultimate.TOP;

sealed class P6FlashGale : Components.GenericBaitAway
{
    private readonly Actor? _source;
    public DateTime NextActivation;

    private static readonly AOEShapeCircle _shape = new(5);

    public P6FlashGale(BossModule module) : base(module, centerAtTarget: true, damageType: AIHints.PredictedDamageType.Tankbuster)
    {
        _source = module.Enemies((uint)OID.BossP6)[0];
        ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(p => p.Role != Role.Tank).Mask();
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_source != null)
        {
            var mainTarget = WorldState.Actors.Find(_source.TargetID);
            var farTarget = Raid.WithoutSlot(false, true, true).FarthestFrom(_source.Position);
            if (mainTarget != null)
            {
                CurrentBaits.Add(new(_source, mainTarget, _shape, NextActivation));
            }

            if (farTarget != null)
            {
                CurrentBaits.Add(new(_source, farTarget, _shape, NextActivation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FlashGale)
        {
            ++NumCasts;
            NextActivation = WorldState.FutureTime(3.15d);
        }
    }
}

namespace BossMod.Shadowbringers.Ultimate.TEA;

sealed class P2SuperJump(TEA module) : Components.GenericBaitAway(module, (uint)AID.SuperJumpAOE, centerAtTarget: true, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private readonly AOEShapeCircle _shape = new(10f);
    private DateTime _activation = module.WorldState.FutureTime(4.3d);

    public override void Update()
    {
        CurrentBaits.Clear();
        var source = module.BruteJustice();
        var target = source != null ? Raid.WithoutSlot(false, true, true).FarthestFrom(source.Position) : null;
        if (source != null && target != null)
        {
            CurrentBaits.Add(new(source, target, _shape, _activation));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SuperJump)
        {
            _activation = Module.CastFinishAt(spell, 0.3d);
        }
    }
}

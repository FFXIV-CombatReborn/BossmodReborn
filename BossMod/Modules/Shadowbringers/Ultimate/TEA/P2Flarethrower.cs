namespace BossMod.Shadowbringers.Ultimate.TEA;

sealed class P2Flarethrower(BossModule module) : Components.GenericBaitAway(module, (uint)AID.FlarethrowerP2AOE, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private Actor? _source;
    private DateTime _activation;

    private readonly AOEShapeCone _shape = new(100f, 45f.Degrees());

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_source != null && Raid.WithoutSlot(false, true, true).ClosestTo(_source.Position) is var target && target != null)
        {
            CurrentBaits.Add(new(_source, target, _shape, _activation));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (_source != null && CurrentBaits.Exists(b => b.Target == actor) && Module.Enemies((uint)OID.LiquidRage).Exists(r => !_shape.Check(r.Position, _source.Position, Angle.FromDirection(actor.Position - _source.Position))))
        {
            hints.Add("Aim towards tornado!");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlarethrowerP2)
        {
            _source = caster;
            _activation = Module.CastFinishAt(spell, 0.3d);
            ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(a => a.InstanceID != caster.TargetID).Mask(); // TODO: unsure about this... assumes BJ main target should bait
        }
    }
}

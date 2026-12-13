namespace BossMod.Endwalker.Unreal.Un3Sophia;

// shows all three demiurges + handles directional parry from first; the reason is to simplify condition checks
sealed class Demiurges(BossModule module) : Components.DirectionalParry(module, [(uint)OID.Demiurge1, (uint)OID.Demiurge2, (uint)OID.Demiurge3])
{

    public bool AddsActive => ActiveActorsCount != 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var sides = spell.Action.ID switch
        {
            (uint)AID.VerticalKenoma => Side.Front | Side.Back,
            (uint)AID.HorizontalKenoma => Side.Left | Side.Right,
            _ => Side.None
        };
        if (sides != Side.None)
        {
            PredictParrySide(caster.InstanceID, sides);
        }
    }
}

sealed class DivineSpark(BossModule module) : Components.CastGaze(module, (uint)AID.DivineSpark);
sealed class GnosticRant(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GnosticRant, new AOEShapeCone(40f, 135f.Degrees()));
sealed class GnosticSpear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GnosticSpear, new AOEShapeRect(20.75f, 2f));
sealed class RingOfPain(BossModule module) : Components.VoidzoneAtCastTarget(module, 5f, (uint)AID.RingOfPain, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.RingOfPain), 1.7f);

sealed class Infusion(BossModule module) : Components.GenericWildCharge(module, 5f, (uint)AID.Infusion)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Source = caster;
            foreach (var (slot, player) in Raid.WithSlot(false, true, true))
            {
                PlayerRoles[slot] = player.InstanceID == spell.TargetID ? PlayerRole.Target : PlayerRole.Share;
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Source = null;
        }
    }
}

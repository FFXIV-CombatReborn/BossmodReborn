namespace BossMod.Stormblood.Quest.Job.RedMage;

abstract class StackWithAlly(BossModule module, uint action, uint allyOID, float radius) : BossComponent(module)
{
    private Actor? Ally => Module.PrimaryActor.CastInfo?.Action.ID == action ? Module.GetActor(allyOID) : null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Ally is { IsDead: false } ally)
        {
            hints.Add($"Stack with {ally.Name}!", !actor.Position.InCircle(ally.Position, radius));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (Ally is { IsDead: false } ally)
        {
            Arena.ZoneCircle(ally.Position, radius, Colors.SafeFromAOE);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Ally is { IsDead: false } ally)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(ally.Position, radius), Module.CastFinishAt(Module.PrimaryActor.CastInfo));
        }
    }
}

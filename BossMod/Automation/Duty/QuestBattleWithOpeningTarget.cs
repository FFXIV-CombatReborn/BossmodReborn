namespace BossMod.QuestBattle;

internal abstract class QuestBattleWithOpeningTarget(WorldState ws, uint openingTargetOID) : QuestBattle(ws)
{
    private bool _openingTargetSelected;

    public override void AddQuestAIHints(Actor player, AIHints hints)
    {
        hints.PrioritizeAll();
        if (_openingTargetSelected)
        {
            return;
        }

        _openingTargetSelected = World.Actors.Find(player.TargetID)?.OID == openingTargetOID;
        if (!_openingTargetSelected)
        {
            hints.PrioritizeTargetsByOID(openingTargetOID, 1);
        }
    }
}

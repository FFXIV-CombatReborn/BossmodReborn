namespace BossMod;

[ConfigKey("actions.outofcombat")]
[ConfigDisplay(Name = "Automatic out-of-combat utility actions", Parent = typeof(ActionTweaksConfig), Order = -10, Tags = ["peloton"])]
class OutOfCombatActionsConfig : ConfigNode
{
    [PropertyDisplay("Enabled")]
    public bool Enabled = false;

    [PropertyDisplay("Auto use Peloton when moving out of combat", depends: nameof(Enabled))]
    public bool AutoPeloton = false;
}

// Tweak to automatically use out-of-combat convenience actions (peloton, pet summoning, etc).
public sealed class OutOfCombatActionsTweak : IDisposable
{
    private readonly OutOfCombatActionsConfig _config = Service.Config.Get<OutOfCombatActionsConfig>();
    private readonly WorldState _ws;
    private readonly EventSubscriptions _subscriptions;
    private DateTime _nextAutoPeloton;

    public OutOfCombatActionsTweak(WorldState ws)
    {
        _ws = ws;
        _subscriptions = new
        (
            ws.Actors.StatusGain.Subscribe(OnStatusGain),
            ws.Actors.StatusLose.Subscribe(OnStatusLose)
        );
    }

    public void Dispose() => _subscriptions.Dispose();

    public void FillActions(Actor player, AIHints hints)
    {
        if (!_config.Enabled || !_config.AutoPeloton || player.InCombat || _ws.Client.CountdownRemaining != null || player.MountId != 0 || player.ClassCategory != ClassCategory.PhysRanged || _ws.CurrentTime < _nextAutoPeloton)
        {
            return;
        }

        foreach (var s in player.Statuses)
        {
            if (s.ID is 418u or 2648u)
            {
                return;
            }
        }

        var movementThreshold = 5f * _ws.Frame.Duration;
        if (player.LastFrameMovement.LengthSq() >= movementThreshold * movementThreshold)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Peloton), player, ActionQueue.Priority.VeryLow);
        }
    }

    private void OnStatusGain(Actor actor, int index)
    {
        if (actor != _ws.Party.Player())
        {
            return;
        }

        switch (actor.Statuses[index].ID)
        {
            case (uint)BRD.SID.Peloton:
                _nextAutoPeloton = actor.Statuses[index].ExpireAt.AddSeconds(-1);
                break;
        }
    }

    private void OnStatusLose(Actor actor, int index)
    {
        if (actor != _ws.Party.Player())
        {
            return;
        }

        switch (actor.Statuses[index].ID)
        {
            case (uint)BRD.SID.Peloton:
                if (_ws.CurrentTime < _nextAutoPeloton)
                {
                    _nextAutoPeloton = _ws.FutureTime(1); // if peloton expired earlier than expected, don't recast immediately - this could've been caused by entering combat, status is lost few frames before combat flag is set
                }

                break;
        }
    }
}

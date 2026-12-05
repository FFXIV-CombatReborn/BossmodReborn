namespace BossMod;

// This tweak controls auto attacks to prevent early pulls and to enable them asap when pulling, changing targets or starting casts.
public sealed class AutoAutosTweak(WorldState ws, AIHints hints)
{
    private static readonly ActionTweaksConfig _config = Service.Config.Get<ActionTweaksConfig>();
    private bool _lastActionDisabledAutos;

    public const float PrePullThreshold = 0.5f; // effect result delay for autos

    public bool Enabled => _config.AutoAutos && !ws.IsPvPArea;

    public bool ShouldPreventAutoActivation(uint spellId)
    {
        var actionData = Service.LuminaRow<Lumina.Excel.Sheets.Action>(spellId);
        _lastActionDisabledAutos = actionData?.AutoAttackBehaviour is 3 or 6 or 7;
        return Enabled && ws.Client.CountdownRemaining > PrePullThreshold && !(ws.Party.Player()?.InCombat ?? false);
    }

    public bool GetDesiredState(bool currentState, ulong targetId)
    {
        if (_config.PyreticThreshold > 0f && hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Pyretic && hints.ImminentSpecialMode.activation < ws.FutureTime(_config.PyreticThreshold))
        {
            return false; // pyretic => disable autos
        }

        if (!Enabled || _lastActionDisabledAutos)
        {
            return currentState;
        }

        var player = ws.Party.Player();
        if (player == null || player.IsDead)
        {
            return currentState;
        }

        var target = ws.Actors.Find(targetId);
        if (target == null || target.IsAlly)
        {
            return currentState;
        }

        var statuses = player.Statuses.AsSpan();
        var len = statuses.Length;
        for (var i = 0; i < len; ++i)
        {
            if (statuses[i].ID is 418u or 2648u)
            {
                return currentState;
            }
        }

        var enemy = hints.FindEnemy(target);

        if ((_config.PreventForbiddenTargets || AI.AIManager.Instance?.Beh != null || Autorotation.MiscAI.NormalMovement.Instance != null) && (enemy?.Priority == AIHints.Enemy.PriorityForbidden || enemy?.Spikes == true))
        {
            return false;
        }

        return player.InCombat || ws.Client.CountdownRemaining <= PrePullThreshold; // no reason not to enable autos!
    }
}

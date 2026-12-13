namespace BossMod;

// Tweak to automatically dismount when trying to use an action and failing due to being mounted.
public sealed class AutoDismountTweak(WorldState ws)
{
    private readonly ActionTweaksConfig _config = Service.Config.Get<ActionTweaksConfig>();
    private static readonly Dictionary<uint, bool> _canUseWhileMountedCache = [];
    private static readonly Dictionary<uint, bool> _allowAutoDismountCache = [];

    public bool AutoDismountEnabled => _config.AutoDismount;

    public bool IsMountPreventingAction(ActionID action) => IsMountPreventingAction(ws, action);

    public static bool IsMountPreventingAction(WorldState ws, ActionID action)
    {
        var player = ws.Party.Player();
        if (player == null || player.MountId == 0)
        {
            return false;
        }

        bool canUseWhileMounted;
        switch (action.Type)
        {
            case ActionType.Spell:
                if (!_canUseWhileMountedCache.TryGetValue(action.ID, out canUseWhileMounted))
                {
                    var data = Service.LuminaRow<Lumina.Excel.Sheets.Action>(action.ID);
                    canUseWhileMounted = data != null && (data.Value.CanUseWhileMounted || data.Value.SecondaryCostType == 25);
                    _canUseWhileMountedCache[action.ID] = canUseWhileMounted;
                }
                break;
            case ActionType.General:
                canUseWhileMounted = action.ID == 20;
                break;
            default:
                canUseWhileMounted = false;
                break;
        }
        return !canUseWhileMounted;
    }

    public bool AllowAutoDismount()
    {
        var mountId = ws.Party.Player()?.MountId ?? 0;
        if (!_allowAutoDismountCache.TryGetValue(mountId, out var allowed))
        {
            allowed = Service.LuminaRow<Lumina.Excel.Sheets.Mount>(mountId)?.Order >= 0;
            _allowAutoDismountCache[mountId] = allowed;
        }
        return allowed;
    }

    public bool AllowManualDismount() => ws.Party.Player() is { MountId: > 0 };
}

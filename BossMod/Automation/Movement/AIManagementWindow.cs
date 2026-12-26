using Dalamud.Interface;
using RebornMaterial;

namespace BossMod.AI;

sealed class AIManagementWindow : UIWindow
{
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private const string _windowID = "###AI debug window";
    private static M3Segment[] PositionalSegments => [new(Loc.T("Any")), new(Loc.T("Flank")), new(Loc.T("Rear")), new(Loc.T("Front"))];
    private static M3Segment[] ModeSegments =>
    [
        new(Loc.T("Full"), FontAwesomeIcon.Running, Loc.T("Dodges mechanics, follows and goes to positionals.")),
        new(Loc.T("Positional only"), FontAwesomeIcon.Crosshairs, Loc.T("Only moves you to your target's flank or rear while you're in melee range. Never dodges mechanics or follows.")),
    ];

    private readonly AIManager _manager;
    private readonly EventSubscriptions _subscriptions;
    private bool _distancesExpanded;

    public AIManagementWindow(AIManager manager) : base(_windowID, false, new(100f, 100f))
    {
        WindowName = $"Automovement: Off{_windowID}";
        _manager = manager;
        _subscriptions = new
        (
            _config.Modified.ExecuteAndSubscribe(() => IsOpen = _config.DrawUI)
        );
        RespectCloseHotkey = false;
    }

    protected override void Dispose(bool disposing)
    {
        _subscriptions.Dispose();
        base.Dispose(disposing);
    }

    public void SetVisible(bool vis)
    {
        if (_config.DrawUI != vis)
        {
            _config.DrawUI = vis;
            _config.Modified.Fire();
        }
    }

    public override void Draw()
    {
        if (M3.IsInitialized)
        {
            DrawThemed();
        }
    }

    public override void OnClose() => SetVisible(false);

    public void UpdateTitle() => WindowName = $"Automovement: {(_manager.Beh != null ? "On" : "Off")}{_windowID}";

    private void DrawThemed()
    {
        var full = _config.MovementMode == AIMovementMode.Full;
        var positionalsUsed = !full || _config.FollowTarget || _config.AlwaysGoToPositional;
        var modified = false;

        AIControls.EnabledRow(_manager, false);
        modified |= AIControls.FollowRow(AIControls.Label(nameof(AIConfig.FollowSlot)), null, _config, _manager.WorldState);

        var mode = (int)_config.MovementMode;
        if (M3Widgets.RowSegmented($"{AIControls.Label(nameof(AIConfig.MovementMode))}###ai_mode", ref mode, ModeSegments) && mode != (int)_config.MovementMode)
        {
            _config.MovementMode = (AIMovementMode)mode;
            modified = true;
        }

        M3Widgets.SectionLabel(Loc.T("Quick toggles"));
        var flow = new M3Flow();
        modified |= ToggleChip(ref flow, "##ai_pause", Loc.T("Pause movement"), FontAwesomeIcon.Pause, ref _config.ForbidMovement, nameof(AIConfig.ForbidMovement));
        modified |= ToggleChip(ref flow, "##ai_follow_target", Loc.T("Follow target"), FontAwesomeIcon.Crosshairs, ref _config.FollowTarget, nameof(AIConfig.FollowTarget), full);
        modified |= ToggleChip(ref flow, "##ai_mounted", Loc.T("Idle while mounted"), FontAwesomeIcon.Horse, ref _config.ForbidAIMovementMounted, nameof(AIConfig.ForbidAIMovementMounted));
        modified |= ToggleChip(ref flow, "##ai_actions", Loc.T("Use actions"), FontAwesomeIcon.Bolt, ref _config.AllowActions, nameof(AIConfig.AllowActions));
        modified |= ToggleChip(ref flow, "##ai_pick_targets", Loc.T("Pick targets"), FontAwesomeIcon.HandPointer, ref _config.PickTargets, nameof(AIConfig.PickTargets), _config.AllowActions);
        modified |= ToggleChip(ref flow, "##ai_manual_target", Loc.T("Manual targeting"), FontAwesomeIcon.MousePointer, ref _config.ManualTarget2, nameof(AIConfig.ManualTarget2), _config.AllowActions && _config.PickTargets);
        modified |= ToggleChip(ref flow, "##ai_auto_target", Loc.T("Automatic targeting"), FontAwesomeIcon.Bullseye, ref _config.AutoTarget, nameof(AIConfig.AutoTarget), _config.AllowActions);
        modified |= ToggleChip(ref flow, "##ai_near_target", Loc.T("Stay near your target"), FontAwesomeIcon.CompressArrowsAlt, ref _config.StayNearTarget, nameof(AIConfig.StayNearTarget), full);
        modified |= ToggleChip(ref flow, "##ai_fates", Loc.T("FATE helper"), FontAwesomeIcon.Flag, ref _config.FateHelper, nameof(AIConfig.FateHelper));

        M3Widgets.SectionLabel(Loc.T("Positional"));
        var positional = (int)_config.DesiredPositional;
        if (M3Widgets.RowSegmented($"{AIControls.Label(nameof(AIConfig.DesiredPositional))}###ai_positional", ref positional, PositionalSegments, enabled: positionalsUsed) && positional != (int)_config.DesiredPositional)
        {
            _config.DesiredPositional = (Positional)positional;
            modified = true;
        }
        modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.FollowRSRDesiredPositional))}###ai_rsr", ref _config.FollowRSRDesiredPositional, enabled: positionalsUsed);

        using (var card = M3ExpandableCard.Begin("ai_distances", Loc.T("Distances and timing"), ref _distancesExpanded, FontAwesomeIcon.RulerHorizontal))
        {
            if (card.Expanded)
            {
                modified |= Slider(nameof(AIConfig.MaxDistanceToSlot), ref _config.MaxDistanceToSlot, 30f, "%.1f y", 0.1f, full);
                modified |= Slider(nameof(AIConfig.PreferredDistance), ref _config.PreferredDistance, 3f, "%.1f y", 0.1f, true);
                var delay = (float)_config.MoveDelay;
                if (Slider(nameof(AIConfig.MoveDelay), ref delay, 2f, "%.2f s", 0.05f, true))
                {
                    _config.MoveDelay = delay;
                    modified = true;
                }
                modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.UseObstacleMaps))}###ai_obstacles", ref _config.UseObstacleMaps);
                modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.UseNavReborn))}###ai_navreborn", ref _config.UseNavReborn, enabled: _config.UseObstacleMaps);
                M3Tooltip.Hovered(AIControls.Tooltip(nameof(AIConfig.UseNavReborn)));
                modified |= AIControls.DistanceThresholdRows(_config, full && _config.FollowTarget);
            }
        }

        M3Text.Draw(NavigationText(), M3TextStyle.Faint);
        AIControls.OverrideNote(_config);

        if (modified)
        {
            _config.Modified.Fire();
        }
    }

    private static bool ToggleChip(ref M3Flow flow, string id, string label, FontAwesomeIcon icon, ref bool value, string field, bool enabled = true)
    {
        flow.Next(M3Widgets.ChipWidth(label, icon));
        if (!M3Widgets.Chip(id, label, value, icon, AIControls.Tooltip(field), enabled: enabled))
        {
            return false;
        }

        value = !value;
        return true;
    }

    private static bool Slider(string field, ref float value, float max, string format, float step, bool enabled)
        => M3Widgets.RowDragFloat($"{AIControls.Label(field)}###ai_{field}", ref value, 0f, max, format, enabled: enabled, step: step);

    private string NavigationText()
    {
        if (_manager.Controller.NaviTargetPos is not { } destination)
        {
            return Loc.T("Not moving");
        }

        var player = _manager.WorldState.Party.Player();
        return player != null
            ? Loc.F("Moving to {0:f1}, {1:f1} ({2:f1} y away)", destination.X, destination.Z, (destination - player.Position).Length())
            : Loc.F("Moving to {0:f1}, {1:f1}", destination.X, destination.Z);
    }
}

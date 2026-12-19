using BossMod.AI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Autorotation;

public sealed class PlanWindow : UIWindow
{
    private readonly PlanManager _mgr;
    private readonly ActionManagerEx _amex;
    private readonly PlannerConfig _config = Service.Config.Get<PlannerConfig>();
    private readonly EventSubscriptions _subscriptions;

    public PlanWindow(PlanManager mgr, ActionManagerEx amex, Action openConfig) : base("Cooldown plan", false, new(400f, 400f), ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoFocusOnAppearing)
    {
        _mgr = mgr;
        _amex = amex;
        _subscriptions = new
        (
            _config.Modified.ExecuteAndSubscribe(() => IsOpen = _config.ShowUI)
        );
        RespectCloseHotkey = false;
        TitleBarButtons.Add(new() { Icon = FontAwesomeIcon.Cog, IconOffset = new(1), Click = _ => openConfig() });
    }

    protected override void Dispose(bool disposing)
    {
        _subscriptions.Dispose();
        base.Dispose(disposing);
    }

    public void SetVisible(bool vis)
    {
        if (_config.ShowUI != vis)
        {
            _config.ShowUI = vis;
            _config.Modified.Fire();
        }
    }

    public override void PreOpenCheck()
    {
        DrawPositional();
    }

    public override bool DrawConditions() => _mgr.WorldState.Party.Player() != null;

    public override void Draw()
    {
        var player = _mgr.Player;
        if (player == null)
        {
            return;
        }

        DrawRotationSelector(_mgr, AIManager.Instance);

        var activeModule = _mgr.Bossmods.ActiveModule;
        if (activeModule != null)
        {
            ImGui.TextUnformatted(Loc.T("CD Plan:"));

            if (activeModule.Info?.PlanLevel > 0)
            {
                ImGui.SameLine();
                var plans = _mgr.Plans.GetPlans(activeModule.GetType(), player.Class);
                var newSel = UIPlanDatabaseEditor.DrawPlanCombo(plans, plans.SelectedIndex, "###root");
                if (newSel != plans.SelectedIndex)
                {
                    plans.SelectedIndex = newSel;
                    _mgr.Plans.ModifyManifest(activeModule.GetType(), player.Class);
                }

                ImGui.SameLine();
                if (UIMisc.M3Button(plans.SelectedIndex >= 0 ? Loc.T("Edit") : Loc.T("New")))
                {
                    if (plans.SelectedIndex < 0)
                    {
                        var plan = PlanFactory.Create(activeModule.Info, player.Class, PlanFactory.NextName(_mgr.Plans, activeModule.GetType(), player.Class));
                        _mgr.Plans.ModifyPlan(null, plan);
                        plans.SelectedIndex = plans.Plans.IndexOf(plan);
                        _mgr.Plans.ModifyManifest(activeModule.GetType(), player.Class);
                    }
                    UIPlanDatabaseEditor.StartPlanEditor(_mgr.Plans, plans.Plans[plans.SelectedIndex], activeModule.StateMachine);
                }
                ImGui.SameLine();
                if (UIMisc.M3Button(Loc.T("Manage")))
                {
                    RebornUI.MaterialUI.OpenPlans(activeModule.GetType());
                }

                if (newSel >= 0)
                {
                    DrawPlanStatus(player);
                }
            }
        }

        // TODO: more fancy action history/queue...
        ImGui.TextUnformatted(Loc.F("Modules: {0}", _mgr));
        var activePreset = AIManager.Instance?.Preset;
        var anyTransient = false;
        if (activePreset != null)
        {
            foreach (var m in activePreset.Modules)
            {
                if (m.TransientSettings.Count > 0)
                {
                    anyTransient = true;
                    break;
                }
            }
        }
        if (anyTransient)
        {
            ImGui.SameLine();
            using (ImRaii.PushColor(ImGuiCol.Text, RebornUI.MaterialUI.TextColor(0xff00ff00)))
            {
                UIMisc.IconText(FontAwesomeIcon.BoltLightning);
            }

            if (ImGui.IsItemHovered())
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted(Loc.T("Transient strategies:"));
                foreach (var m in activePreset!.Modules)
                {
                    if (m.TransientSettings.Count == 0)
                    {
                        continue;
                    }

                    ImGui.TextUnformatted($"> {m.Type.FullName}");
                    using var indent = ImRaii.PushIndent();
                    foreach (var s in m.TransientSettings)
                    {
                        var track = m.Definition.Configs[s.Track];
                        ImGui.TextUnformatted($"{track.InternalName} = {track.ToDisplayString(s.Value)}");
                    }
                }
            }
        }

        ImGui.TextUnformatted(Loc.F("GCD={0:f3}, AnimLock={1:f3}+{2:f3}, Combo={3:f3}, RBIn={4:f3}", _mgr.WorldState.Client.Cooldowns[ActionDefinitions.GCDGroup].Remaining, _amex.EffectiveAnimationLock, _amex.AnimationLockDelayEstimate, _amex.ComboTimeLeft, _mgr.Bossmods.RaidCooldowns.NextDamageBuffIn()));
        foreach (var a in _mgr.Hints.ActionsToExecute.Entries)
        {
            ImGui.TextUnformatted($"> {a.Action} ({a.Priority:f2}) @ ({a.Target?.Name ?? "<none>"})");
        }
    }

    public override void OnClose() => SetVisible(false);

    private void DrawPlanStatus(Actor player)
    {
        if (_mgr.PlanSuspended)
        {
            using (ImRaii.PushColor(ImGuiCol.Text, RebornUI.MaterialUI.TextColor(Colors.TextColor2)))
            {
                ImGui.TextUnformatted(_mgr.SuspendReason.Length > 0 ? _mgr.SuspendReason : Loc.T("Suspended"));
            }
            ImGui.SameLine();
            if (UIMisc.M3Button(Loc.T("Resume")))
            {
                _mgr.PlanSuspended = false;
            }
            return;
        }

        var execution = _mgr.Planner;
        if (execution?.Plan == null)
        {
            ImGui.TextUnformatted(Loc.T("The plan starts with the countdown or the pull"));
            return;
        }

        ImGui.TextUnformatted(_mgr.BossModPressesPlannedActions ? Loc.T("BossMod presses the planned actions") : Loc.T("Rotation Solver Reborn presses the planned actions"));
        var upcoming = execution.GetUpcomingPlannedActions(_mgr.WorldState, _mgr.PlayerSlot, 60);
        var shown = 0;
        foreach (var a in upcoming)
        {
            if (a.WindowEndIn < 0)
            {
                continue;
            }
            ImGui.BulletText(a.ActivationIn > 0 ? Loc.F("{0} in {1:f0}s", a.OptionName, a.ActivationIn) : Loc.F("{0} now ({1:f0}s left)", a.OptionName, a.WindowEndIn));
            if (++shown >= 3)
            {
                break;
            }
        }
        if (shown == 0)
        {
            ImGui.TextUnformatted(Loc.T("Nothing planned in the next minute"));
        }
    }

    internal static bool DrawRotationSelector(PlanManager mgr, AIManager? ai = null)
    {
        var modified = false;
        if (mgr.Player == null)
        {
            return modified;
        }

        ImGui.TextUnformatted(Loc.T("Presets:"));

        ImGui.SameLine();

        using (ImRaii.PushColor(ImGuiCol.Button, Colors.ButtonPushColor1, mgr.PlanSuspended))
        using (ImRaii.PushColor(ImGuiCol.ButtonHovered, Colors.ButtonPushColor3, mgr.PlanSuspended))
        using (ImRaii.PushColor(ImGuiCol.ButtonActive, Colors.ButtonPushColor4, mgr.PlanSuspended))
        {
            if (UIMisc.M3Button(Loc.T("Disabled")))
            {
                mgr.PlanSuspended = !mgr.PlanSuspended;
                modified |= true;
            }
        }

        if (ai == null)
        {
            return modified;
        }

        foreach (var p in ai.Presets.PresetsForClass(mgr.Player.Class))
        {
            ImGui.SameLine();
            using var col = ImRaii.PushColor(ImGuiCol.Button, Colors.ButtonPushColor2, ai.Preset == p);
            using var colHovered = ImRaii.PushColor(ImGuiCol.ButtonHovered, Colors.ButtonPushColor5, ai.Preset == p);
            using var colActive = ImRaii.PushColor(ImGuiCol.ButtonActive, Colors.ButtonPushColor6, ai.Preset == p);
            if (UIMisc.M3Button(p.Name))
            {
                ai.SetPreset(ai.Preset == p ? null : p, true);
                modified |= true;
            }
        }

        return modified;
    }

    private void DrawPositional()
    {
        var pos = _mgr.Hints.RecommendedPositional;
        if (_config.ShowPositionals && pos.Target != null && !pos.Target.Omnidirectional)
        {
            var color = PositionalColor(pos.Imminent, pos.Correct);
            switch (pos.Pos)
            {
                case Positional.Flank:
                    Camera.Instance?.DrawWorldCone(pos.Target.PosRot.XYZ(), pos.Target.HitboxRadius + 3.5f, pos.Target.Rotation + 90.Degrees(), 45.Degrees(), color);
                    Camera.Instance?.DrawWorldCone(pos.Target.PosRot.XYZ(), pos.Target.HitboxRadius + 3.5f, pos.Target.Rotation - 90.Degrees(), 45.Degrees(), color);
                    break;
                case Positional.Rear:
                    Camera.Instance?.DrawWorldCone(pos.Target.PosRot.XYZ(), pos.Target.HitboxRadius + 3.5f, pos.Target.Rotation + 180.Degrees(), 45.Degrees(), color);
                    break;
            }
        }
    }

    private static uint PositionalColor(bool imminent, bool correct) => imminent
        ? (correct ? Colors.PositionalColor1 : Colors.PositionalColor2)
        : (correct ? Colors.PositionalColor3 : Colors.PositionalColor4);
}

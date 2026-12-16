using BossMod.Autorotation;
using Dalamud.Game.ClientState.Conditions;
using System.Diagnostics;

namespace BossMod;

sealed class FrameUpdate(WorldState ws, AIHints hints, WorldStateGameSync wsSync, PartyRolesManager partyRoles, BossModuleManager bossmod, ZoneModuleManager zonemod,
    AIHintsBuilder hintsBuilder, ActionManagerEx amex, MovementOverride movementOverride, PlanManager planner, AI.AIManager ai, AI.Broadcast broadcast, DTRProvider dtr, HintExecutor hintExecutor)
{
    private TimeSpan _prevUpdateTime;

    public void Run()
    {
        var tsStart = Stopwatch.GetTimestamp();
        SyncWorld();
        UpdateEncounters();
        BuildEncounterHints();
        RunPlan();
        RunAutomovement();
        amex.FinishActionGather();
        DrawInterface();
        hintExecutor.Execute();
        Camera.Instance?.DrawWorldPrimitives();
        _prevUpdateTime = Stopwatch.GetElapsedTime(tsStart);
    }

    private void SyncWorld()
    {
        dtr.Update();
        Camera.Instance?.Update();
        wsSync.Update(_prevUpdateTime);
        partyRoles.Update();
    }

    private void UpdateEncounters()
    {
        bossmod.Update();
        zonemod.ActiveModule?.Update();
    }

    private void BuildEncounterHints()
    {
        var moveImminent = movementOverride.IsMoveRequested() && (!amex.PreventMovingWhileCasting || movementOverride.IsForceUnblocked());
        hintsBuilder.Update(hints, PartyState.PlayerSlot, moveImminent);
        amex.QueueManualActions();
    }

    private void RunPlan() => planner.Update(amex.AnimationLockDelayEstimate, movementOverride.IsMoving(), Service.Condition[ConditionFlag.DutyRecorderPlayback]);

    private void RunAutomovement()
    {
        ai.Update();
        broadcast.Update();
    }

    private void DrawInterface()
    {
        var uiHidden = Service.GameGui.GameUiHidden || Service.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Service.Condition[ConditionFlag.WatchingCutscene78] || Service.Condition[ConditionFlag.WatchingCutscene];
        UpdateScreenRiskBorder(uiHidden);
        if (!uiHidden)
        {
            Service.WindowSystem?.Draw();
        }
    }

    private void UpdateScreenRiskBorder(bool uiHidden)
    {
        var config = BossModuleManager.Config;
        var module = bossmod.ActiveModule;
        var pc = ws.Party[PartyState.PlayerSlot];
        var enabled = config.ShowScreenRiskBorder && !uiHidden && module != null && pc != null && !pc.IsDead;
        var haveRisks = enabled && config.ScreenRiskBorderIntensity > 0f && module!.HasRiskHintsForPlayer(PartyState.PlayerSlot, pc!);

        Camera.Instance?.UpdateScreenRiskBorder(enabled, haveRisks, Colors.Enemy, config.ScreenRiskBorderIntensity);
    }
}

namespace BossMod.Autorotation;

// the manager contains a set of rotation module instances corresponding to the selected plan
public sealed class PlanManager : IRotationModuleHost, IDisposable
{
    private readonly record struct ActiveModule(int DataIndex, RotationModuleDefinition Definition, StrategyModule Module);

    public bool PlanSuspended
    {
        get;
        set
        {
            var changed = field != value;
            DirtyActiveModules(changed);
            SuspendReason = value ? field ? SuspendReason : "Suspended manually" : "";
            field = value;
            if (changed)
            {
                PlannedActionsChanged?.Invoke();
            }
        }
    }

    public string SuspendReason { get; private set; } = "";

    public bool BossModPressesPlannedActions => Planner?.Plan is { } plan && plan.Executor switch
    {
        PlanExecutor.BossMod => true,
        PlanExecutor.RotationSolver => false,
        _ => !(_rotationSolverActive?.Invoke() ?? false)
    };

    private readonly Func<bool>? _rotationSolverActive;
    private bool _lastBossModPresses;

    public static readonly PlannerConfig Config = Service.Config.Get<PlannerConfig>();
    public readonly PlanDatabase Plans;
    public BossModuleManager Bossmods { get; }
    public int PlayerSlot { get; set; }
    public AIHints Hints { get; }
    public PlanExecution? Planner;

    // raised whenever the active plan (and therefore the set of upcoming planned actions) changes; used by external IPC users (RSR) to know when to re-poll
    public event Action? PlannedActionsChanged;

    private readonly EventSubscriptions _subscriptions;
    private readonly TargetResolver _targets;
    private readonly LineOfSightFixer _los;
    private List<ActiveModule>? ActiveModules;
    private bool WantsLoSFix
    {
        get
        {
            var count = ActiveModules?.Count;
            for (var i = 0; i < count; ++i)
            {
                if (ActiveModules![i].Module.WantsLoSFix)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public WorldState WorldState => Bossmods.WorldState;
    public ulong PlayerInstanceId => WorldState.Party.Members[PlayerSlot].InstanceId;
    public Actor? Player => WorldState.Party[PlayerSlot];
    public DateTime CombatStart { get; private set; }
    public LineOfSightFix? LoSFix => _los.Fix;

    public PlanManager(PlanDatabase plans, BossModuleManager bmm, AIHints hints, int playerSlot = PartyState.PlayerSlot, Func<bool>? rotationSolverActive = null)
    {
        _rotationSolverActive = rotationSolverActive;
        Plans = plans;
        Bossmods = bmm;
        PlayerSlot = playerSlot;
        Hints = hints;
        _targets = new(WorldState, hints, bmm, () => PlayerSlot);
        _los = new(WorldState, hints, () => PlayerSlot, () => WantsLoSFix);
        _subscriptions = new
        (
            WorldState.Actors.Added.Subscribe(a => DirtyActiveModules(PlayerInstanceId == a.InstanceID)),
            WorldState.Actors.Removed.Subscribe(a => DirtyActiveModules(PlayerInstanceId == a.InstanceID)),
            WorldState.Actors.ClassChanged.Subscribe(a => DirtyActiveModules(PlayerInstanceId == a.InstanceID)),
            WorldState.Actors.InCombatChanged.Subscribe(OnCombatChanged),
            WorldState.Actors.IsDeadChanged.Subscribe(OnDeadChanged),
            WorldState.Actors.CastEvent.Subscribe(OnCastEvent),
            WorldState.Actors.StatusGain.Subscribe((a, idx) => DirtyActiveModules(PlayerInstanceId == a.InstanceID && Transformation.IsTransformStatus(a.Statuses[idx]))),
            WorldState.Actors.StatusLose.Subscribe((a, idx) => DirtyActiveModules(PlayerInstanceId == a.InstanceID && Transformation.IsTransformStatus(a.Statuses[idx]))),
            WorldState.Party.Modified.Subscribe(op => DirtyActiveModules(op.Slot == PlayerSlot)),
            WorldState.Client.ActionRequested.Subscribe(OnActionRequested),
            WorldState.Client.CountdownChanged.Subscribe(OnCountdownChanged),
            WorldState.IsPvPAreaChanged.Subscribe(a => DirtyActiveModules(true))
        );
    }

    public void Suspend(string reason)
    {
        PlanSuspended = true;
        SuspendReason = reason;
    }

    public void Dispose()
    {
        if (ActiveModules != null)
        {
            var count = ActiveModules.Count;
            for (var i = 0; i < count; ++i)
            {
                ActiveModules[i].Module.Dispose();
            }
            ActiveModules = null;
        }
        _subscriptions.Dispose();
        _los.Dispose();
    }

    public void Update(float estimatedAnimLockDelay, bool isMoving, bool dutyRecorder)
    {
        // see whether current plan matches what should be active, and update if not; only rebuild actions if there is no active override
        var expectedPlan = CalculateExpectedPlan();
        if (Planner?.Module != Bossmods.ActiveModule || Planner?.Plan != expectedPlan)
        {
            Service.Log($"[RMM] Changing active plan: '{Planner?.Plan?.Guid}' -> '{expectedPlan?.Guid}'");
            Planner = Bossmods.ActiveModule != null ? new(Bossmods.ActiveModule, expectedPlan) : null;
            DirtyActiveModules(true);
            PlannedActionsChanged?.Invoke();
        }

        var bossModPresses = BossModPressesPlannedActions;
        if (bossModPresses != _lastBossModPresses)
        {
            _lastBossModPresses = bossModPresses;
            DirtyActiveModules(true);
            PlannedActionsChanged?.Invoke();
        }

        // rebuild modules if needed
        ActiveModules ??= !PlanSuspended && Planner?.Plan != null ? RebuildActiveModules(Planner.Plan.Modules) : [];

        // trying to change target or use actions is a waste of cpu cycles during duty recorder playback
        if (dutyRecorder)
        {
            return;
        }

        // forced target update
        if (Hints.ForcedTargetSource <= HintSource.Plan && !PlanSuspended && Planner?.ActiveForcedTarget(WorldState, PlayerSlot) is var forced && forced != null)
        {
            Hints.SetForcedTarget(forced.Target != StrategyTarget.Automatic
                ? ResolveTargetOverride(forced.Target, forced.TargetParam)
                : (ResolveTargetOverride(StrategyTarget.EnemyWithHighestPriority, 0) ?? Bossmods.ActiveModule?.GetDefaultTarget(PlayerSlot)), HintSource.Plan);
        }

        // auto actions
        var target = Hints.ForcedTarget ?? WorldState.Actors.Find(Player?.TargetID ?? 0);
        var count = ActiveModules.Count;
        for (var i = 0; i < count; ++i)
        {
            var m = ActiveModules[i];
            var values = Planner?.ActiveStrategyOverrides(m.DataIndex, WorldState, PlayerSlot) ?? throw new InvalidOperationException("Plan is null, but there are active modules");
            m.Module.Execute(values, target, estimatedAnimLockDelay, isMoving);
        }
    }

    public Actor? ResolveTargetOverride(StrategyTarget strategy, int param) => _targets.ResolveTargetOverride(strategy, param);

    public IEnumerable<Actor> ResolvePartyMembers(StrategyTarget strategy, int param) => _targets.ResolvePartyMembers(strategy, param);

    public WPos ResolveTargetLocation(StrategyTarget strategy, int param, float off1, float off2) => _targets.ResolveTargetLocation(strategy, param, off1, off2);

    public override string ToString() => DescribeModules(", ", static m => m.Module.GetType().Name);

    private string DescribeModules(string separator, Func<ActiveModule, string> describe)
    {
        var modules = ActiveModules;
        if (modules == null || modules.Count == 0)
        {
            return "";
        }
        var sb = new StringBuilder();
        var count = modules.Count;
        for (var i = 0; i < count; ++i)
        {
            if (i > 0)
            {
                sb.Append(separator);
            }
            sb.Append(describe(modules[i]));
        }
        return sb.ToString();
    }

    private Plan? CalculateExpectedPlan()
    {
        var player = Player;
        if (player == null || Bossmods.ActiveModule == null)
        {
            return null; // nothing loaded/active, so no plan
        }

        if (Bossmods.ActiveModule.StateMachine.ActiveState == null && WorldState.Client.CountdownRemaining == null)
        {
            return null; // neither pull nor prepull
        }

        var plans = Plans.GetPlans(Bossmods.ActiveModule.GetType(), player.Class);
        return plans.SelectedIndex >= 0 ? plans.Plans[plans.SelectedIndex] : null;
    }

    // TODO: consider not recreating modules that were active and continue to be active?
    private List<ActiveModule> RebuildActiveModules<T>(List<T> modules) where T : IRotationModuleData
    {
        List<ActiveModule> res = [];
        var player = Player;
        if (player != null)
        {
            var isRPMode = Transformation.HasTransformationStatus(player);
            var count = modules.Count;
            for (var i = 0; i < count; ++i)
            {
                if (RotationModuleRegistry.IsAutomovementModule(modules[i].Type) || !_lastBossModPresses && PlanFactory.IsActionModule(modules[i].Definition))
                {
                    continue;
                }

                var def = modules[i].Definition;
                if (!def.Classes[(int)player.Class] || player.Level < def.MinLevel || player.Level > def.MaxLevel)
                {
                    continue;
                }

                if (!def.CanUseWhileRoleplaying && isRPMode)
                {
                    continue;
                }

                var compat = def.PvP switch
                {
                    PvPCompatibility.None => !WorldState.IsPvPArea,
                    PvPCompatibility.PvPOnly => WorldState.IsPvPArea,
                    _ => true
                };

                if (!compat || !Integrity.Accept(modules[i].Type, modules[i].Builder))
                {
                    continue;
                }

                res.Add(new(i, def, modules[i].Builder(this, player)));
            }
        }
        return res;
    }

    private void DirtyActiveModules(bool condition)
    {
        if (!condition || ActiveModules == null)
        {
            return;
        }

        var count = ActiveModules.Count;
        for (var i = 0; i < count; ++i)
        {
            ActiveModules[i].Module.Dispose();
        }
        ActiveModules = null;
    }

    private void OnCombatChanged(Actor actor)
    {
        if (PlayerInstanceId != actor.InstanceID)
        {
            return; // don't care
        }

        CombatStart = actor.InCombat ? WorldState.CurrentTime : default; // keep track of combat time in case rotation modules want to do something special in openers

        if (!actor.InCombat && PlanSuspended && Config.ResumePlanOnCombatEnd)
        {
            Service.Log("[RMM] Player exits combat => resume plan");
            PlanSuspended = false;
        }
        else if (actor.InCombat && WorldState.Client.CountdownRemaining > Config.EarlyPullThreshold)
        {
            // player enters combat while countdown is in progress => force disable
            Service.Log("[RMM] Player ninja pulled => suspend plan");
            Suspend("Suspended: pulled before the countdown ended");
        }

        // some jank: we can't check value of this.Planner because the expected plan isn't loaded until either countdown starts or boss is pulled, and BMM doesn't activate the module until after this event fires, so the best we can do is check what the plan is expected to be
        else if (actor.InCombat && WorldState.Client.CountdownRemaining == null && Config.PlannedPullSafety && Bossmods.LoadedModules is [var mod] && Plans.GetPlans(mod.GetType(), actor.Class).SelectedIndex >= 0)
        {
            Service.Log("[RMM] Boss pulled without countdown => suspend plan");
            Suspend("Suspended: pulled without a countdown");
        }
    }

    private void OnDeadChanged(Actor actor)
    {
        if (PlayerInstanceId != actor.InstanceID)
        {
            return; // don't care
        }

        // note: if combat ends while player is dead, we'll resume the plan, which is desirable
        if (actor.IsDead && actor.InCombat && Config.SuspendPlanOnDeath)
        {
            // player died in combat => force disable (otherwise there's a risk of dying immediately after rez)
            Service.Log("[RMM] Player died in combat => suspend plan");
            Suspend("Suspended: you died in combat");
        }
        // else: player either died outside combat (no need to touch anything) or rez'd (unless player cleared override, we stay in force disable mode)
    }

    private void OnCountdownChanged(ClientState.OpCountdownChange op)
    {
        if (op.Value == null && !(Player?.InCombat ?? false))
        {
            // countdown ended and player is not in combat - so either it was cancelled, or pull didn't happen => clear manual overrides
            // note that if pull will happen regardless after this, we'll start executing plan normally (without prepull part)
            Service.Log("[RMM] Countdown expired or aborted => resume plan");
            PlanSuspended = false;
        }
    }

    private void OnActionRequested(ClientState.OpActionRequest op)
    {
#if DEBUG
        Service.Log($"[RMM] Exec #{op.Request.SourceSequence} {op.Request.Action} @ {op.Request.TargetID:X} [{DescribeModules(" --- ", static m => m.Module.DescribeState())}]");
#endif
    }

    private void OnCastEvent(Actor actor, ActorCastEvent cast)
    {
#if DEBUG
        if (cast.SourceSequence != 0 && WorldState.Party.Members[PlayerSlot].InstanceId == actor.InstanceID)
        {
            Service.Log($"[RMM] Cast #{cast.SourceSequence} {cast.Action} @ {cast.MainTargetID:X} [{DescribeModules(" --- ", static m => m.Module.DescribeState())}]");
        }
#endif

        if (cast.Action.ID == 6276u && Config.SuspendPlanOnLuring)
        {
            Service.Log("[RMM] Luring Trap triggered => suspend plan");
            Suspend("Suspended: a Luring Trap was triggered");
        }
    }
}

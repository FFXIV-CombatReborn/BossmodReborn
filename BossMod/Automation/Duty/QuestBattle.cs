using BossMod.Pathfinding.Mesh;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;
using System.Threading;

namespace BossMod.QuestBattle;

public record struct Waypoint(Vector3 Position, bool Pathfind = true);

public enum NavigationStrategy
{
    // keep moving to destination even if in combat
    Continue,
    // clear waypoints upon entering combat
    Stop,
    // clear waypoints upon entering combat, repath when combat ends
    Pause,
}

public sealed class QuestObjective(WorldState ws)
{
    public readonly WorldState World = ws;
    public string Name { get; private set; } = "";
    public readonly List<Waypoint> Connections = [];
    public NavigationStrategy NavigationStrategy = NavigationStrategy.Pause;

    public string DisplayName
    {
        get
        {
            if (Name.Length > 0)
            {
                return Name;
            }

            if (Connections.Count > 0)
            {
                return Utils.Vec3String(Connections[^1].Position);
            }

            return "<none>";
        }
    }

    public bool ForceStopNavigation;
    public bool Completed;

    public Action<Actor, AIHints>? AddAIHints;
    public Action<Actor>? OnModelStateChanged;
    public Action<Actor, ActorStatus>? OnStatusGain;
    public Action<Actor, ActorStatus>? OnStatusLose;
    public Action<Actor>? OnActorEventStateChanged;
    public Action<Actor, ushort>? OnEventObjectStateChanged;
    public Action<Actor, ushort, ushort>? OnEventObjectAnimation;
    public Action<Actor>? OnActorCreated;
    public Action<Actor>? OnActorDestroyed;
    public Action<Actor>? OnActorCombatChanged;
    public Action<Actor>? OnActorKilled;
    public Action<Actor>? OnActorTargetableChanged;
    public Action<Actor, ActorCastEvent>? OnEventCast;
    public Action<WorldState.OpMapEffect>? OnMapEffect;
    public Action<WorldState.OpDirectorUpdate>? OnDirectorUpdate;
    public Action<ClientState.OpDutyActionsChange>? OnDutyActionsChange;
    public Action<ConditionFlag, bool>? OnConditionChange;
    public Action? OnNavigationComplete;
    public Action? Update;

    public QuestObjective Named(string name)
    {
        Name = name;
        return this;
    }

    public QuestObjective WithConnection(Vector3 conn) => WithConnection(new Waypoint(conn));
    public QuestObjective WithConnection(Waypoint conn)
    {
        Connections.Add(conn);
        return this;
    }

    public QuestObjective WithConnections(params Vector3[] connections)
    {
        Connections.EnsureCapacity(Connections.Count + connections.Length);
        for (var i = 0; i < connections.Length; ++i)
        {
            Connections.Add(new Waypoint(connections[i]));
        }
        return this;
    }
    public QuestObjective WithConnections(params Waypoint[] connections)
    {
        Connections.AddRange(connections);
        return this;
    }

    public QuestObjective With(Action<QuestObjective> act)
    {
        act(this);
        return this;
    }

    public QuestObjective MoveHint(WPos destination, float weight = 0.5f)
    {
        AddAIHints += (player, hints) =>
        {
            hints.GoalZones.Add(p => p.InCircle(destination, 2) ? weight : 0);
        };
        return this;
    }

    public QuestObjective MoveHint(Vector3 destination) => MoveHint(new WPos(destination.XZ()));

    public QuestObjective PauseForCombat(bool pause)
    {
        NavigationStrategy = pause ? NavigationStrategy.Pause : NavigationStrategy.Continue;
        return this;
    }

    public QuestObjective StopOnCombat()
    {
        NavigationStrategy = NavigationStrategy.Stop;
        return this;
    }

    public QuestObjective CompleteOnTargetable(uint oid, bool targetable)
    {
        OnActorTargetableChanged += (act) => CompleteIf(act.OID == oid && act.IsTargetable == targetable);
        return this;
    }

    public QuestObjective CompleteOnCreated(uint oid)
    {
        OnActorCreated += (act) => CompleteIf(act.OID == oid);
        return this;
    }

    public QuestObjective CompleteOnKilled(uint oid, int required = 1)
    {
        var killed = 0;
        OnActorKilled += (act) =>
        {
            if (act.OID == oid && ++killed >= required)
            {
                Completed = true;
            }
        };
        return this;
    }

    public QuestObjective CompleteOnDestroyed(uint oid)
    {
        OnActorDestroyed += (act) => CompleteIf(act.OID == oid);
        return this;
    }

    public QuestObjective CompleteOnState7(uint oid)
    {
        OnActorEventStateChanged += (act) => CompleteIf(act.OID == oid && act.EventState == 7);
        return this;
    }

    public QuestObjective ThenWait(float seconds)
    {
        var until = DateTime.MaxValue;
        OnNavigationComplete += () => until = World.FutureTime(seconds);
        Update += () => CompleteIf(World.CurrentTime > until);
        return this;
    }

    public QuestObjective Hints(Action<Actor, AIHints> addHints)
    {
        AddAIHints += addHints;
        return this;
    }

    public QuestObjective WithInteract<OID>(OID targetOid, bool allowInCombat = false) where OID : Enum
        => WithInteract((uint)(object)targetOid, allowInCombat);

    public QuestObjective WithInteract(uint targetOid, bool allowInCombat = false)
    {
        AddAIHints += (player, hints) =>
        {
            if (!player.InCombat || allowInCombat)
            {
                hints.InteractWithOID(World, targetOid);
            }
        };
        return this;
    }

    public QuestObjective CompleteAtDestination()
    {
        OnNavigationComplete += () => Completed = true;
        return this;
    }

    public static QuestObjective Combat(WorldState ws, params Vector3[] connections)
        => new QuestObjective(ws).WithConnections(connections)
            .With(obj =>
            {
                obj.OnActorCombatChanged += (act) => obj.CompleteIf(act.OID == 0 && !act.InCombat);
            });

    public static QuestObjective StandardInteract(WorldState ws, uint oid, params Vector3[] connections) => new QuestObjective(ws)
        .WithConnections(connections)
        .WithInteract(oid)
        .CompleteOnState7(oid);

    public override string ToString() => $"{Name}{(Connections.Count == 0 ? "" : Utils.Vec3String(Connections[^1].Position))}";

    public void CompleteIf(bool c) => Completed |= c;
}

public abstract class QuestBattle : ZoneModule
{
    private readonly EventSubscriptions _subscriptions;
    private readonly ZoneModuleConfig _config = Service.Config.Get<ZoneModuleConfig>();

    public List<QuestObjective> Objectives = [];
    public int CurrentObjectiveIndex { get; private set; }
    public QuestObjective? CurrentObjective => CurrentObjectiveIndex >= 0 && CurrentObjectiveIndex < Objectives.Count ? Objectives[CurrentObjectiveIndex] : null;

    // these fields are moved here from QBD
    private readonly record struct NavigationWaypoint(Vector3 Position, bool SpecifiedInPath);
    private Task<List<NavigationWaypoint>>? PathfindTask;
    private List<NavigationWaypoint> CurrentWaypoints = [];
    private int CurrentObjectiveNavigationProgress;
    //private List<Waypoint> CurrentConnections = [];
    private bool Paused;
    private const float Tolerance = 0.25f;
    private NavRouter? _router;
    private readonly Lock _routerLock = new();
    private bool _combatFlag;
    private bool _playerLoaded;

    // and these are from QBW
    private delegate void AbandonDuty(bool a1);
    private readonly AbandonDuty? _abandonDuty;
    private readonly List<WPos> _debugWaymarks = [];

    // low-resolution bounds centered on player character, with radius roughly equal to object load range
    // this allows AI to pathfind to any priority target regardless of distance, as long as it's loaded - this makes it easier to complete quest objectives which require combat
    // note that precision for aoe avoidance will obviously suffer
    public static readonly ArenaBoundsSquare OverworldBounds = new(100, default, 2.5f);

    protected static Vector3 V3(float x, float y, float z) => new(x, y, z); // TODO: this is cruft, remove...
    private static void Log(string msg) => Service.Log($"[QBD] {msg}");

    protected QuestBattle(WorldState ws) : base(ws)
    {
#pragma warning disable CA2214 // TODO: this is kinda working rn, but still not good...
        Objectives = DefineObjectives(ws);
#pragma warning restore CA2214

        _subscriptions = new(
            ws.Actors.EventStateChanged.Subscribe(act => CurrentObjective?.OnActorEventStateChanged?.Invoke(act)),
            ws.Actors.CastEvent.Subscribe((a, b) => CurrentObjective?.OnEventCast?.Invoke(a, b)),
            ws.Actors.StatusLose.Subscribe((act, ix) => CurrentObjective?.OnStatusLose?.Invoke(act, act.Statuses[ix])),
            ws.Actors.StatusGain.Subscribe((act, ix) => CurrentObjective?.OnStatusGain?.Invoke(act, act.Statuses[ix])),
            ws.Actors.ModelStateChanged.Subscribe(act => CurrentObjective?.OnModelStateChanged?.Invoke(act)),
            ws.Actors.Added.Subscribe(act => CurrentObjective?.OnActorCreated?.Invoke(act)),
            ws.Actors.Removed.Subscribe(act => CurrentObjective?.OnActorDestroyed?.Invoke(act)),
            ws.Actors.InCombatChanged.Subscribe(act => CurrentObjective?.OnActorCombatChanged?.Invoke(act)),
            ws.Actors.IsDeadChanged.Subscribe(act =>
            {
                if (act.IsDead)
                {
                    CurrentObjective?.OnActorKilled?.Invoke(act);
                }
            }),
            ws.Actors.EventObjectStateChange.Subscribe((act, u) => CurrentObjective?.OnEventObjectStateChanged?.Invoke(act, u)),
            ws.Actors.EventObjectAnimation.Subscribe((act, p1, p2) => CurrentObjective?.OnEventObjectAnimation?.Invoke(act, p1, p2)),
            ws.DirectorUpdate.Subscribe(op => CurrentObjective?.OnDirectorUpdate?.Invoke(op)),
            ws.MapEffect.Subscribe(op => CurrentObjective?.OnMapEffect?.Invoke(op)),
            ws.Actors.IsTargetableChanged.Subscribe(act => CurrentObjective?.OnActorTargetableChanged?.Invoke(act)),
            ws.Client.DutyActionsChanged.Subscribe(op => CurrentObjective?.OnDutyActionsChange?.Invoke(op))
        );

        // TODO: get rid of stuff below, this is bad...
        Service.Condition?.ConditionChange += OnConditionChange;

        //_subscriptions = new(
        //    ObjectiveChanged.Subscribe(OnObjectiveChanged),
        //    ObjectiveCleared.Subscribe(OnObjectiveCleared)
        //);

        if (Service.PluginInterface != null)
        {
            _abandonDuty = Marshal.GetDelegateForFunctionPointer<AbandonDuty>(Service.SigScanner.ScanText("E8 ?? ?? ?? ?? 41 B2 01 EB 39"));
        }
    }

    protected override void Dispose(bool disposing)
    {
        _subscriptions.Dispose();
        lock (_routerLock)
        {
            _router = null;
        }

        // TODO: get rid of stuff below, this is bad...
        Service.Condition?.ConditionChange -= OnConditionChange;

        base.Dispose(disposing);
    }

    public override void Update()
    {
        if (!_config.EnableQuestBattles)
        {
            return;
        }

        if (!_playerLoaded)
        {
            var player = World.Party.Player();
            if (player != null)
            {
                _playerLoaded = true;
                if (CurrentObjective != null)
                {
                    TryPathfind(player.PosRot.XYZ(), CurrentObjective.Connections);
                }
            }
        }

        if (PathfindTask?.IsCompletedSuccessfully ?? false)
        {
            CurrentWaypoints = PathfindTask.Result;
            PathfindTask = null;
        }
    }

    public override void CalculateAIHints(int playerSlot, Actor player, AIHints hints)
    {
        if (AI.AIManager.Instance?.Beh == null || !_config.EnableQuestBattles)
        {
            return;
        }

        var restartPathfind = false;

        // update combat flag (TODO: the name is not great...)
        var flag = HaveTarget(player, hints);
        if (flag != _combatFlag)
        {
            _combatFlag = flag;
            if (flag)
            {
                if (CurrentObjective is QuestObjective obj && obj.NavigationStrategy is NavigationStrategy.Stop or NavigationStrategy.Pause)
                {
                    CurrentWaypoints.Clear();
                    PathfindTask = null;
                }
            }
            else
            {
                if (CurrentObjective is QuestObjective obj && obj.NavigationStrategy == NavigationStrategy.Pause)
                {
                    Log($"player exited combat, retrying pathfind");
                    restartPathfind = true;
                }
            }
        }

        var curObjective = CurrentObjective;
        if (curObjective != null)
        {
            curObjective.Update?.Invoke();
            if (curObjective.Completed)
            {
                ++CurrentObjectiveIndex;
                restartPathfind |= OnObjectiveChanged();
            }
        }

        curObjective = CurrentObjective;
        if (curObjective != null)
        {
            curObjective.AddAIHints?.Invoke(player, hints);

            if (restartPathfind)
            {
                var connections = curObjective.Connections;
                TryPathfind(player.PosRot.XYZ(), connections[Math.Min(CurrentObjectiveNavigationProgress, connections.Count)..]);
            }

            if (!Paused && !World.Party.Members[playerSlot].InCutscene)
            {
                MoveNext(player, curObjective, hints);
            }
        }

        AddQuestAIHints(player, hints);
    }

    public void DrawDebugInfo()
    {
        if (UIMisc.Button("Leave duty", !ImGui.GetIO().KeyShift, "Hold shift to leave"))
        {
            _abandonDuty?.Invoke(false);
        }

        ImGui.SameLine();
        UIMisc.HelpMarker("Attempt to leave duty by directly sending the \"abandon duty\" packet, which may be able to bypass the out-of-combat restriction. Only works in some duties.");

        ImGui.Text($"Module: {GetType().Name}");
        DrawObjectives();

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.TextUnformatted($"Zone: {World.CurrentZone} / CFC: {World.CurrentCFCID}");
        ImGui.SameLine();
        DrawGenerateModule();
        if (World.Party.Player() is Actor player)
        {
            ImGui.TextUnformatted($"Position: {Utils.Vec3String(player.PosRot.XYZ())}");
            ImGui.SameLine();
            if (ImGui.Button("Copy vec"))
            {
                var x = player.PosRot.X;
                var y = player.PosRot.Y;
                var z = player.PosRot.Z;
                ImGui.SetClipboardText($"new Vector3({x:F2}f, {y:F2}f, {z:F2}f)");
            }
            ImGui.SameLine();
            if (ImGui.Button("Copy connection"))
            {
                var x = player.PosRot.X;
                var y = player.PosRot.Y;
                var z = player.PosRot.Z;
                ImGui.SetClipboardText($".WithConnection(new Vector3({x:F2}f, {y:F2}f, {z:F2}f))");
            }
            if (World.Actors.Find(player.TargetID) is Actor tar)
            {
                ImGui.TextUnformatted($"Target: {tar.Name} ({tar.Type}; {tar.OID:X}) (hb={tar.HitboxRadius})");
                ImGui.TextUnformatted($"Distance: {player.DistanceToHitbox(tar)}");
                ImGui.TextUnformatted($"Angle: {player.AngleTo(tar)}");
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Record position"))
            {
                _debugWaymarks.Add(player.Position);
            }

            if (ImGui.Button("Copy all"))
            {
                var sb = new StringBuilder();
                for (var i = 0; i < _debugWaymarks.Count; ++i)
                {
                    if (i > 0)
                    {
                        sb.Append(", ");
                    }
                    var w = _debugWaymarks[i];
                    sb.Append($"new({w.X:F2}f, {w.Z:F2}f)");
                }
                ImGui.SetClipboardText(sb.ToString());
            }

            foreach (var w in _debugWaymarks)
            {
                ImGui.TextUnformatted($"{w}");
            }
        }
    }

    public virtual List<QuestObjective> DefineObjectives(WorldState ws) => [];
    public virtual void AddQuestAIHints(Actor player, AIHints hints) { }


    public static bool HaveTarget(Actor player, AIHints hints)
    {
        if (player.InCombat)
        {
            return true;
        }

        foreach (var target in hints.PriorityTargetsSpan)
        {
            if (hints.PathfindMapBounds.Contains(target.Actor.Position - hints.PathfindMapCenter))
            {
                return true;
            }
        }
        return false;
    }

    // returns true if we want to restart pathfinding
    private bool OnObjectiveChanged()
    {
        var obj = CurrentObjective;
        CurrentObjectiveNavigationProgress = 0;
        Log($"next objective: {obj}");
        CurrentWaypoints.Clear();
        PathfindTask = null;
        return obj != null && (!_combatFlag || obj.NavigationStrategy == NavigationStrategy.Continue);
    }

    private void TryPathfind(Vector3 start, List<Waypoint> connections, int maxRetries = 5)
    {
        //CurrentConnections = connections;

        if (connections.Count == 0)
        {
            return;
        }

        if (Service.PluginInterface == null)
        {
            Service.Log($"[QBD] UIDev detected, returning player's current position for waypoint");
            CurrentWaypoints = [new(start, true)];
            return;
        }

        List<Waypoint> points = [new Waypoint(start), .. connections];
        PathfindTask = Task.Run(() => TryPathfind(points, 0));
    }

    private List<NavigationWaypoint> TryPathfind(List<Waypoint> connectionPoints, int startIndex)
    {
        var result = new List<NavigationWaypoint>();
        if (connectionPoints.Count - startIndex < 2)
        {
            Log($"pathfind called with too few points (need 2, got {connectionPoints.Count - startIndex})");
            return result;
        }

        NavRouter? router = null;
        for (var i = startIndex + 1; i < connectionPoints.Count && router == null; ++i)
        {
            if (connectionPoints[i].Pathfind)
            {
                var needed = new List<Vector3>(connectionPoints.Count - startIndex);
                for (var j = startIndex; j < connectionPoints.Count; ++j)
                {
                    needed.Add(connectionPoints[j].Position);
                }
                router = GetRouter(needed);
                if (router == null)
                {
                    break;
                }
            }
        }

        for (var i = startIndex; i + 1 < connectionPoints.Count; ++i)
        {
            var start = connectionPoints[i];
            var end = connectionPoints[i + 1];
            if (!end.Pathfind)
            {
                if (i == startIndex)
                {
                    result.Add(new(start.Position, false));
                }
                result.Add(new(end.Position, true));
                continue;
            }

            var path = router?.FindPath(start.Position, end.Position);
            if (path == null || path.Count == 0)
            {
                Log($"pathfind from {Utils.Vec3String(start.Position)} to {Utils.Vec3String(end.Position)} failed, moving directly");
                result.Add(new(end.Position, true));
                continue;
            }

            var sb = new StringBuilder();
            for (var k = 0; k < path.Count; ++k)
            {
                if (k > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(Utils.Vec3String(path[k]));
                result.Add(new NavigationWaypoint(path[k], k == path.Count - 1));
            }
            Log(sb.ToString());
        }
        router?.ReleaseScratch();
        return result;
    }

    private NavRouter? GetRouter(List<Vector3> needed)
    {
        lock (_routerLock)
        {
            var zone = World.CurrentZone;
            if (_router is { } existing && existing.Territory == zone)
            {
                var covered = true;
                foreach (var p in needed)
                {
                    if (!existing.Covers(p))
                    {
                        covered = false;
                        break;
                    }
                }
                if (covered)
                {
                    return existing;
                }
            }

            var all = new List<Vector3>(needed);
            foreach (var objective in Objectives)
            {
                foreach (var c in objective.Connections)
                {
                    all.Add(c.Position);
                }
            }

            foreach (var points in (List<Vector3>[])[all, needed])
            {
                try
                {
                    var router = NavRouter.BuildAround(zone, points);
                    Log($"route grid built for zone {zone}: {router.Grid.Count} spans, {router.Grid.MemoryBytes / 1048576f:f1} MiB, {router.BuildMs:f0}ms");
                    _router = router;
                    return router;
                }
                catch (Exception ex)
                {
                    Log($"route grid build failed ({points.Count} points): {ex.Message}");
                }
            }
            return null;
        }
    }

    private void MoveNext(Actor player, QuestObjective objective, AIHints hints)
    {
        if (CurrentWaypoints.Count == 0)
        {
            return;
        }

        if (_config.ShowWaypoints)
        {
            DrawWaypoints(player.PosRot.XYZ());
        }

        var nextwp = CurrentWaypoints[0];
        var playerPos = player.PosRot.XYZ();
        var direction = nextwp.Position - playerPos;
        if (direction.XZ().Length() < Tolerance)
        {
            if (nextwp.SpecifiedInPath)
            {
                ++CurrentObjectiveNavigationProgress;
            }

            CurrentWaypoints.RemoveAt(0);
            if (CurrentWaypoints.Count == 0)
            {
                objective.OnNavigationComplete?.Invoke();
            }

            MoveNext(player, objective, hints);
        }
        else
        {
            Dash(player, direction, hints);
            hints.ForcedMovement = direction;
        }
    }

    enum ActionsProhibitedStatus : uint
    {
        OutOfTheAction = 2109,
        InEvent = 1268,
    }

    private void Dash(Actor player, Vector3 direction, AIHints hints)
    {
        if (!_config.UseDash || player.MountId > 0)
        {
            return;
        }

        var statuses = player.Statuses;
        for (var i = 0; i < statuses.Length; ++i)
        {
            var s = statuses[i];
            if ((ActionsProhibitedStatus)s.ID is ActionsProhibitedStatus.OutOfTheAction or ActionsProhibitedStatus.InEvent || s.ID != 0u && Transformation.IsTransformStatus(s))
            {
                return;
            }
        }

        var moveDistance = direction.Length();
        var moveAngle = Angle.FromDirection(new WDir(direction.XZ()));

        ActionID dashAction = default;
        var dashDistance = float.MaxValue;

        switch (player.Class)
        {
            case Class.PCT:
                dashAction = ActionID.MakeSpell(PCT.AID.Smudge);
                dashDistance = 15;
                break;
            case Class.DRG:
                dashAction = ActionID.MakeSpell(DRG.AID.ElusiveJump);
                dashDistance = 15;
                moveAngle = Angle.FromDirection(-moveAngle.ToDirection());
                break;
            case Class.WHM:
                dashAction = ActionID.MakeSpell(WHM.AID.AetherialShift);
                dashDistance = 15;
                break;
            case Class.RPR:
                dashAction = ActionID.MakeSpell(RPR.AID.HellsIngress);
                dashDistance = 15;
                break;
            case Class.DNC:
                dashAction = ActionID.MakeSpell(DNC.AID.EnAvant);
                dashDistance = 10;
                break;
            case Class.NIN:
                if (player.FindStatus(NIN.SID.Hidden) != null)
                {
                    return;
                }

                if (moveDistance > 20)
                {
                    var destination = direction / (moveDistance / 20);
                    hints.ActionsToExecute.Push(ActionID.MakeSpell(NIN.AID.Shukuchi), null, ActionQueue.Priority.Low, targetPos: player.PosRot.XYZ() + destination);
                }
                return;
        }

        if (moveDistance > dashDistance)
        {
            hints.ActionsToExecute.Push(dashAction, null, ActionQueue.Priority.Low, facingAngle: moveAngle);
        }
    }

    public void OnConditionChange(ConditionFlag flag, bool value) => CurrentObjective?.OnConditionChange?.Invoke(flag, value); // TODO: this should be redesigned

    private void DrawWaypoints(Vector3 playerPos)
    {
        var start = playerPos;
        var current = true;
        foreach (var wp in CurrentWaypoints)
        {
            Camera.Instance?.DrawWorldLine(start, wp.Position, current ? Colors.Safe : Colors.Danger);
            current = false;
            start = wp.Position;
        }
    }

    private void DrawObjectives()
    {
        if (ImGui.Button(Paused ? "Resume" : "Pause"))
        {
            Paused ^= true;
        }

        ImGui.SameLine();

        if (ImGui.Button("Skip current step"))
        {
            ++CurrentObjectiveIndex;
        }

        ImGui.SameLine();
        if (ImGui.Button("Restart from step 1"))
        {
            CurrentObjectiveIndex = 0;
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        for (var i = 0; i < Objectives.Count; ++i)
        {
            var n = Objectives[i];
            var highlight = i == CurrentObjectiveIndex;
            using var c = ImRaii.PushColor(ImGuiCol.Text, RebornMaterial.M3.TextColor(highlight ? ImGuiColors.DalamudWhite : ImGuiColors.DalamudGrey));
            ImGui.TextUnformatted($"#{i + 1} {n.DisplayName}");
            if (highlight)
            {
                foreach (var vec in CurrentWaypoints)
                {
                    if (vec.SpecifiedInPath)
                    {
                        UIMisc.IconText(FontAwesomeIcon.Star);
                        ImGui.SameLine();
                    }
                    ImGui.TextUnformatted(Utils.Vec3String(vec.Position));
                }
            }
        }
    }

    private void DrawGenerateModule()
    {
        if (World.CurrentCFCID == 0)
        {
            return;
        }

        if (ImGui.Button("Generate module stub"))
        {
            var cfc = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(World.CurrentCFCID);
            if (cfc == null)
            {
                return;
            }

            string name;
            if (cfc.Value.ContentLinkType == 5)
            {
                var qb = Service.LuminaRow<Lumina.Excel.Sheets.QuestBattle>(cfc.Value.Content.RowId)!;
                var quest = Service.LuminaRow<Lumina.Excel.Sheets.Quest>(qb.Value.Quest.RowId)!;
                name = quest.Value.Name.ToString();
            }
            else
            {
                name = cfc.Value.Name.ToString();
            }

            var expansion = cfc.Value.ClassJobLevelSync switch
            {
                > 0 and <= 50 => "ARealmReborn",
                > 50 and <= 60 => "Heavensward",
                > 60 and <= 70 => "Stormblood",
                > 70 and <= 80 => "Shadowbringers",
                > 80 and <= 90 => "Endwalker",
                > 90 and <= 100 => "Dawntrail",
                _ => "Unknown"
            };

            var questname = Utils.StringToIdentifier(name);

            var module = $"namespace BossMod.QuestBattle.{expansion};\n" +
                        $"\n" +
                        $"[ZoneModuleInfo(BossModuleInfo.Maturity.Contributed, {World.CurrentCFCID})]\n" +
                        $"internal class {questname}(WorldState ws) : QuestBattle(ws)\n" +
                        "{\n" +
                        "   public override List<QuestObjective> DefineObjectives(WorldState ws) => [\n" +
                        "       new QuestObjective(ws)\n" +
                        "   ];\n" +
                        "}\n";

            ImGui.SetClipboardText(module);
        }
    }
}

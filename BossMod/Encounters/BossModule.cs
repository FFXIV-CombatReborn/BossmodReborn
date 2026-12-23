using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod;

// base for boss modules - provides all the common features, so that look is standardized
// by default, module activates (transitions to phase 0) whenever "primary" actor becomes both targetable and in combat (this is how we detect 'pull') - though this can be overridden if needed
public abstract class BossModule : IDisposable
{
    public readonly WorldState WorldState;
    public Actor PrimaryActor;
    public static readonly BossModuleConfig WindowConfig = Service.Config.Get<BossModuleConfig>();
    public readonly MiniArena Arena;
    public readonly BossModuleRegistry.Info? Info;
    public readonly StateMachine StateMachine;
    public readonly Pathfinding.ObstacleMapManager Obstacles;
    public readonly bool OnlyLoadIfTargetable;
    public virtual bool ShouldLoad(WPos playerPos) => true;

    private readonly EventSubscriptions _subscriptions;
    private ArenaBoundsCustom? _arenaProjectionLayerOwner;
    private WPos _arenaProjectionLayerCenter;
    private readonly Dictionary<ulong, (Vector3 Pos, int Layer)> _actorArenaProjectionLayers = [];
    private readonly BossComponent.TextHints _cachedPlayerHints = [];
    private uint _cachedPlayerHintsFrame = uint.MaxValue;
    private int _cachedPlayerHintsSlot = -1;
    private Actor? _cachedPlayerHintsActor;
    private bool _cachedPlayerHintsHaveRisks;
    private int _cachedPlayerHintsComponentCount = -1;
    private readonly BossComponent.GlobalHints _cachedGlobalHints = [];
    private readonly BossComponent.MovementHints _cachedMovementHints = [];

    public Event<BossModule, BossComponent?, string> Error = new();

    public PartyState Raid => WorldState.Party;
    public WPos Center => Arena.Center;
    public ArenaBounds Bounds => Arena.Bounds;

    // Optional notes shown in a separate window while this encounter is loaded but not yet pulled.
    // Override this in an encounter module to opt in; each entry is rendered as a separate bullet.
    public virtual string[] PrePullHints => [];

    // per-oid enemy lists; filled on first request
    public readonly Dictionary<uint, List<Actor>> RelevantEnemies = []; // key = actor OID

    public List<Actor> Enemies(uint oid)
    {
        if (!RelevantEnemies.TryGetValue(oid, out var entry))
        {
            entry = [];
            foreach (var actor in WorldState.Actors.Actors.Values)
            {
                if (actor.OID == oid)
                {
                    entry.Add(actor);
                }
            }
            RelevantEnemies[oid] = entry;
        }
        return entry;
    }

    public List<Actor> Enemies(uint[] enemies)
    {
        List<Actor> relevantEnemies = [];
        var len = enemies.Length;
        for (var i = 0; i < len; ++i)
        {
            var enemy = enemies[i];
            if (!RelevantEnemies.TryGetValue(enemy, out var entry))
            {
                entry = [];
                foreach (var actor in WorldState.Actors.Actors.Values)
                {
                    if (actor.OID == enemy)
                    {
                        entry.Add(actor);
                    }
                }
                RelevantEnemies[enemy] = entry;
            }
            relevantEnemies.AddRange(entry);
        }
        return relevantEnemies;
    }

    public virtual Actor? GetDefaultTarget(int slot)
    {
        if (!PrimaryActor.IsDeadOrDestroyed && PrimaryActor.IsTargetable)
        {
            return PrimaryActor;
        }

        return null;
    }

    // component management: at most one component of any given type can be active at any time
    public readonly List<BossComponent> Components = [];
    public HashSet<BossComponent>? HiddenComponents;

    public T? FindComponent<T>() where T : BossComponent
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Components[i] is T matchingComponent)
            {
                return matchingComponent;
            }
        }
        return null;
    }

    public void ActivateComponent<T>() where T : BossComponent
    {
        if (FindComponent<T>() != null)
        {
            ReportError(null, $"State {StateMachine.ActiveState?.ID:X}: Activating a component of type {typeof(T)} when another of the same type is already active; old one is deactivated automatically");
            DeactivateComponent<T>();
        }
        if (!GeneratedRegistries.TryCreateBossComponent<T>(this, out var comp))
        {
            throw new InvalidOperationException($"Boss component {typeof(T).FullName} was not registered by BossMod.SourceGen");
        }
        Components.Add(comp);

        // execute callbacks for existing state
        foreach (var actor in WorldState.Actors)
        {
            if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy)
            {
                comp.OnActorCreated(actor);
                var castinfo = actor.CastInfo;
                if (castinfo?.IsSpell() ?? false)
                {
                    comp.OnCastStarted(actor, castinfo);
                }
                if (actor.IsTargetable)
                {
                    comp.OnActorTargetable(actor);
                }
                else
                {
                    comp.OnActorUntargetable(actor);
                }
                if (actor.IsDead)
                {
                    comp.OnActorDeath(actor);
                }
                comp.OnActorRenderflagsChange(actor, actor.Renderflags);
                comp.OnActorEventStateChange(actor, actor.EventState);
            }
            ref readonly var tether = ref actor.Tether;
            if (tether.ID != default)
            {
                comp.OnTethered(actor, tether);
            }
            var len = actor.Statuses.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var status = ref actor.Statuses[i];
                if (status.ID != default)
                {
                    comp.OnStatusGain(actor, ref status);
                }
            }
        }
    }

    public void DeactivateComponent<T>() where T : BossComponent
    {
        var count = Components.Count;
        var removed = false;
        for (var i = 0; i < count; ++i)
        {
            var comp = Components[i];
            if (comp is T)
            {
                Components.Remove(comp);
                removed = true;
                break;
            }
        }
        if (!removed)
        {
            ReportError(null, $"State {StateMachine.ActiveState?.ID:X}: Could not find a component of type {typeof(T)} to deactivate");
        }
    }

    public void ClearComponents(Predicate<BossComponent> condition) => Components.RemoveAll(condition);

    protected BossModule(WorldState ws, Actor primary, WPos center, ArenaBounds bounds, bool onlyLoadIfTargetable = false)
    {
        Obstacles = new(ws);
        WorldState = ws;
        PrimaryActor = primary;
        Arena = new(center, bounds);
        OnlyLoadIfTargetable = onlyLoadIfTargetable;
        Info = BossModuleRegistry.FindByOID(primary.OID);
        StateMachine = Info?.StateMachineFactory(this) ?? new([]);

        _subscriptions = new
        (
            WorldState.Actors.Added.Subscribe(OnActorCreated),
            WorldState.Actors.Removed.Subscribe(OnActorDestroyed),
            WorldState.Actors.CastStarted.Subscribe(OnActorCastStarted),
            WorldState.Actors.CastFinished.Subscribe(OnActorCastFinished),
            WorldState.Actors.IsTargetableChanged.Subscribe(OnIsTargetableChange),
            WorldState.Actors.IsDeadChanged.Subscribe(OnActorIsDead),
            WorldState.Actors.RenderflagsChanged.Subscribe(OnActorRenderflagsChange),
            WorldState.Actors.EventStateChanged.Subscribe(OnActorEventStateChange),
            WorldState.Actors.Tethered.Subscribe(OnActorTethered),
            WorldState.Actors.Untethered.Subscribe(OnActorUntethered),
            WorldState.Actors.StatusGain.Subscribe(OnActorStatusGain),
            WorldState.Actors.StatusLose.Subscribe(OnActorStatusLose),
            WorldState.Actors.IconAppeared.Subscribe(OnActorIcon),
            WorldState.Actors.VFXAppeared.Subscribe(OnActorVFX),
            WorldState.Actors.CastEvent.Subscribe(OnActorCastEvent),
            WorldState.Actors.EventObjectStateChange.Subscribe(OnActorEState),
            WorldState.Actors.EventObjectAnimation.Subscribe(OnActorEAnim),
            WorldState.Actors.PlayActionTimelineEvent.Subscribe(OnActorPlayActionTimelineEvent),
            WorldState.Actors.PlayActionTimelineSync.Subscribe(OnActorPlayActionTimelineSync),
            WorldState.Actors.EventNpcYell.Subscribe(OnActorNpcYell),
            WorldState.Actors.ModelStateChanged.Subscribe(OnActorModelStateChange),
            WorldState.MapEffect.Subscribe(OnMapEffect),
            WorldState.LegacyMapEffect.Subscribe(OnLegacyMapEffect),
            WorldState.DirectorUpdate.Subscribe(OnDirectorUpdate)
        );

        foreach (var v in WorldState.Actors)
        {
            OnActorCreated(v);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        StateMachine.Reset();
        ClearComponents(_ => true);
        _subscriptions.Dispose();
        Obstacles.Dispose();
    }

    public void Update()
    {
        if (StateMachine.ActiveState == null)
        {
            UpdatePreModuleActivation();
        }

        if (StateMachine.ActivePhaseIndex < 0 && CheckPull())
        {
            StateMachine.Start(WorldState.CurrentTime);
        }

        if (StateMachine.ActiveState != null)
        {
            StateMachine.Update(WorldState.CurrentTime);

            UpdateModule();
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].Update();
            }
        }
    }

    public void Draw(Angle cameraAzimuth, int pcSlot, bool includeText, bool includeArena)
    {
        var pc = Raid[pcSlot];
        if (pc == null)
        {
            return;
        }

        var needPlayerHints = includeText && WindowConfig.ShowPlayerHints;
        var needBorderRisk = includeArena && WindowConfig.ShowBorderRisk && (WindowConfig.ShowBorder || WindowConfig.ProjectRadarInto3DWorld && WindowConfig.EnableArenaOutlineIn3DWorld && Arena.Bounds.AllowDrawing3DArenaBounds);
        var haveRisks = false;
        BossComponent.TextHints? pcHints = null;
        if (needPlayerHints || needBorderRisk)
        {
            pcHints = GetPlayerHintsCached(pcSlot, pc, out haveRisks);
        }

        if (includeText)
        {
            if (WindowConfig.ShowMechanicTimers)
            {
                StateMachine.Draw();
            }

            if (WindowConfig.ShowGlobalHints)
            {
                _cachedGlobalHints.Clear();
                var count = Components.Count;
                for (var i = 0; i < count; ++i)
                {
                    Components[i].AddGlobalHints(pc, _cachedGlobalHints);
                }
                DrawGlobalHints(_cachedGlobalHints);
            }

            if (needPlayerHints)
            {
                DrawPlayerHints(pcHints!);
            }
        }
        if (includeArena)
        {
            Arena.Begin(cameraAzimuth, PrimaryActor, pc);
            DrawArena(pcSlot, pc, haveRisks);
            Arena.End();
        }
    }

    public virtual void DrawArena(int pcSlot, Actor pc, bool haveRisks)
    {
        // draw background
        DrawArenaBackground(pcSlot, pc);

        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            if (HiddenComponents?.Contains(Components[i]) != true)
            {
                Components[i].DrawArenaBackground(pcSlot, pc);
            }
        }

        // draw borders
        var arenaBorderColor = haveRisks && WindowConfig.ShowBorderRisk ? Colors.Enemy : Colors.Border;
        if (WindowConfig.ShowBorder)
        {
            Arena.ArenaOutline(arenaBorderColor, 2f);
        }
        else if (WindowConfig.ProjectRadarInto3DWorld && WindowConfig.EnableArenaOutlineIn3DWorld && Arena.Bounds.AllowDrawing3DArenaBounds)
        {
            Arena.WorldArenaOutline(arenaBorderColor, 2f);
        }

        if (WindowConfig.ShowCardinals)
        {
            Arena.CardinalNames();
        }

        if (WindowConfig.ShowWaymarks && WorldState.Waymarks.AnyWaymarks)
        {
            DrawWaymarks();
        }

        if (WindowConfig.ShowSigns && WorldState.Waymarks.AnySigns)
        {
            DrawSigns();
        }

        // draw non-player alive party members
        DrawPartyMembers(pcSlot, pc);

        // draw foreground
        DrawArenaForeground(pcSlot, pc);
        for (var i = 0; i < count; ++i)
        {
            if (HiddenComponents?.Contains(Components[i]) != true)
            {
                Components[i].DrawArenaForeground(pcSlot, pc);
            }
        }

        if (WindowConfig.ShowMeleeRangeIndicator)
        {
            var t = WorldState.Actors.Find(pc.TargetID);
            var actor = t != null && !t.IsAlly && !t.IsDead && t.InCombat ? t : !PrimaryActor.IsDead && PrimaryActor.IsTargetable ? PrimaryActor : null;
            if (actor != null)
            {
                var radius = actor.HitboxRadius;
                Arena.ZoneDonut(actor.Position, radius + 2.8f, radius + 3f, Colors.MeleeRangeIndicator);
            }
        }
        // draw enemies & player
        DrawEnemies(pcSlot, pc);
        Arena.Actor(pc, Colors.PC, true, drawWorld: WindowConfig.ShowActorTrianglesIn3DWorld);
    }

    internal BossComponent.TextHints GetPlayerHintsCached(int slot, Actor actor, out bool haveRisks)
    {
        var frameIndex = WorldState.Frame.Index;
        var count = Components.Count;
        if (_cachedPlayerHintsFrame != frameIndex || _cachedPlayerHintsSlot != slot || !ReferenceEquals(_cachedPlayerHintsActor, actor) || _cachedPlayerHintsComponentCount != count)
        {
            _cachedPlayerHints.Clear();
            for (var i = 0; i < count; ++i)
            {
                Components[i].AddHints(slot, actor, _cachedPlayerHints);
            }
            var risks = false;
            var hcount = _cachedPlayerHints.Count;
            for (var i = 0; i < hcount; ++i)
            {
                if (_cachedPlayerHints[i].Item2)
                {
                    risks = true;
                    break;
                }
            }
            _cachedPlayerHintsHaveRisks = risks;
            _cachedPlayerHintsFrame = frameIndex;
            _cachedPlayerHintsSlot = slot;
            _cachedPlayerHintsActor = actor;
            _cachedPlayerHintsComponentCount = count;
        }
        haveRisks = _cachedPlayerHintsHaveRisks;
        return _cachedPlayerHints;
    }

    public bool HasRiskHintsForPlayer(int slot, Actor actor)
    {
        GetPlayerHintsCached(slot, actor, out var haveRisks);
        return haveRisks;
    }

    internal BossComponent.MovementHints GetMovementHintsCached(int slot, Actor actor)
    {
        _cachedMovementHints.Clear();
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].AddMovementHints(slot, actor, _cachedMovementHints);
        }
        return _cachedMovementHints;
    }

    public BossComponent.TextHints CalculateHintsForRaidMember(int slot, Actor actor)
    {
        BossComponent.TextHints hints = [];
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].AddHints(slot, actor, hints);
        }

        return hints;
    }

    // Resolves an actor's current authored arena floor independently of world-projection settings.
    // Disjoint layers select by X/Z containment; overlapping floors use Y plus per-actor hysteresis
    // to prevent jumps near a midpoint from flickering hints, AI restrictions and pathfinding maps.
    public virtual int? ResolveArenaProjectionLayer(Actor actor)
    {
        if (Bounds is not ArenaBoundsCustom { WorldProjectionLayers.Length: > 0 } custom)
        {
            _arenaProjectionLayerOwner = null;
            _actorArenaProjectionLayers.Clear();
            return null;
        }

        if (!ReferenceEquals(_arenaProjectionLayerOwner, custom) || _arenaProjectionLayerCenter != Center)
        {
            _arenaProjectionLayerOwner = custom;
            _arenaProjectionLayerCenter = Center;
            _actorArenaProjectionLayers.Clear();
        }

        var pos = actor.PosRot.XYZ();
        var hasCached = _actorArenaProjectionLayers.TryGetValue(actor.InstanceID, out var cached);
        if (hasCached && cached.Pos == pos)
        {
            return cached.Layer;
        }

        var current = hasCached ? cached.Layer : -1;
        var resolved = custom.ResolveProjectionLayer(actor.Position - Center, pos.Y, current);
        _actorArenaProjectionLayers[actor.InstanceID] = (pos, resolved);
        return resolved;
    }

    // Targeted mechanics follow their target's current floor unless an explicit floor overrides it.
    // A null restriction flag always wins and keeps all-layer mechanics independent of the target.
    public int? ResolveTargetArenaProjectionLayer(Actor? target, int? mechanicLayer = null, bool? restrictToLayer = true)
        => !restrictToLayer.HasValue ? null : mechanicLayer ?? (target != null ? ResolveArenaProjectionLayer(target) : null);

    // True restricts to a valid explicitly authored layer. False keeps unrestricted legacy
    // behavior; null explicitly applies the mechanic to all layers. Null/invalid IDs keep normal
    // behavior. Grouped physical floors form one 2D/AI visibility domain, allowing remote teleporter
    // destinations to remain visible and rasterized on their shared map.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool MechanicAppliesToArenaProjectionLayer(Actor actor, int? mechanicLayer, bool? restrictToLayer)
    {
        if (restrictToLayer != true || Bounds is not ArenaBoundsCustom custom || !custom.IsValidProjectionLayer(mechanicLayer))
        {
            return true;
        }
        return custom.ProjectionLayersShare2DGroup(ResolveArenaProjectionLayer(actor), mechanicLayer);
    }

    // With restriction enabled, participant selection/counting stays tied to the exact physical
    // floor. False/null allow participants on any floor, including other islands in a shared group.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ActorMatchesArenaProjectionLayer(Actor actor, int? mechanicLayer, bool? restrictToLayer)
    {
        if (restrictToLayer != true || Bounds is not ArenaBoundsCustom custom || !custom.IsValidProjectionLayer(mechanicLayer))
        {
            return true;
        }
        return ResolveArenaProjectionLayer(actor) == mechanicLayer;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ActorsMatchArenaProjectionLayer(Actor first, Actor second)
        => ResolveArenaProjectionLayer(first) == ResolveArenaProjectionLayer(second);

    public BossComponent.MovementHints CalculateMovementHintsForRaidMember(int slot, Actor actor)
    {
        BossComponent.MovementHints hints = [];
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].AddMovementHints(slot, actor, hints);
        }

        return hints;
    }

    public BossComponent.GlobalHints CalculateGlobalHints(Actor actor)
    {
        BossComponent.GlobalHints hints = [];
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].AddGlobalHints(actor, hints);
        }

        return hints;
    }

    public void CalculateAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        hints.PathfindMapCenter = Center;
        hints.PathfindMapBounds = Bounds;
        hints.PathfindMapArenaProjectionLayer = ResolveArenaProjectionLayer(actor);

        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].AddAIHints(slot, actor, assignment, hints);
        }

        CalculateModuleAIHints(slot, actor, assignment, hints);
        if (Arena.Bounds.AllowObstacleMap)
        {
            var center = hints.PathfindMapCenter;
            var bounds = hints.PathfindMapBounds;
            var (entry, bitmap) = Obstacles.Find(new Vector3(center.X, actor.PosRot.Y, center.Z));
            if (entry != null && bitmap != null && bitmap.PixelSize == bounds.MapResolution)
            {
                var originCell = (center - entry.Origin) / bitmap.PixelSize;
                var originX = (int)MathF.Round(originCell.X);
                var originZ = (int)MathF.Round(originCell.Z);
                var halfSize = (int)(bounds.Radius / bitmap.PixelSize);
                hints.PathfindMapObstacles = new(bitmap, new(originX - halfSize, originZ - halfSize, originX + halfSize, originZ + halfSize));
            }
        }
        if (!WindowConfig.AllowAutomaticActions && AI.AIManager.Instance?.Beh == null)
        {
            hints.ActionsToExecute.Clear();
        }
    }

    public void ReportError(BossComponent? comp, string message)
    {
        Service.Log($"[ModuleError] [{GetType().Name}] [{comp?.GetType().Name}] {message}");
        Error.Fire(this, comp, message);
    }

    // utility to calculate expected time when cast finishes (plus an optional delay); returns fallback value if argument is null
    // for whatever reason, npc spells have reported remaining cast time consistently 0.3s smaller than reality - this delta is added automatically, in addition to optional delay
    public DateTime CastFinishAt(ActorCastInfo? cast, double extraDelay = default, DateTime fallback = default) => cast != null ? WorldState.FutureTime(cast.NPCRemainingTime + extraDelay) : fallback;

    // called during update if module is not yet active, should return true if it is to be activated
    // default implementation activates if primary target is both targetable and in combat
    protected virtual bool CheckPull() => PrimaryActor.IsTargetable && PrimaryActor.InCombat;

    // called during update if module is active; should return true if module is to be reset (i.e. deleted and new instance recreated for same actor)
    // default implementation never resets, but it's useful for outdoor bosses that can be leashed
    public virtual bool CheckReset() => false;

    // return true if out-of-combat enemies should be set to priority 0 - useful for multi-phase encounters when player wants to use automatic targeting via cdplan
    public virtual bool ShouldPrioritizeAllEnemies => false;

    protected virtual void UpdateModule() { }
    protected virtual void UpdatePreModuleActivation() { }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Actor? GetActor(uint enemy)
    {
        var b = Enemies(enemy);
        return b.Count != 0 ? b[0] : null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool IsActorInCombat(uint enemy)
    {
        var b = Enemies(enemy);
        return b.Count != 0 && b[0].InCombat;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool IsAnyActorInCombat(uint enemy)
    {
        var enemies = Enemies(enemy);
        var count = enemies.Count;
        for (var j = 0; j < count; ++j)
        {
            var e = enemies[j];
            if (e.InCombat)
            {
                return true;
            }
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool IsAnyActorTargetable(uint enemy)
    {
        var enemies = Enemies(enemy);
        var count = enemies.Count;
        for (var j = 0; j < count; ++j)
        {
            var e = enemies[j];
            if (e.IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool IsAnyActorInCombat(uint[] enemies)
    {
        var allenemies = enemies;
        var len = allenemies.Length;
        for (var i = 0; i < len; ++i)
        {
            var enemies_ = Enemies(allenemies[i]);
            var count = enemies_.Count;
            for (var j = 0; j < count; ++j)
            {
                var enemy = enemies_[j];
                if (enemy.InCombat)
                {
                    return true;
                }
            }
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool IsAnyActorInBoundsInCombat(uint[] enemies)
    {
        var allenemies = enemies;
        var len = allenemies.Length;
        var center = Arena.Center;
        var radius = Bounds.Radius;
        for (var i = 0; i < len; ++i)
        {
            var enemies_ = Enemies(allenemies[i]);
            var count = enemies_.Count;
            for (var j = 0; j < count; ++j)
            {
                var enemy = enemies_[j];
                if (enemy.InCombat && enemy.Position.AlmostEqual(center, radius))
                {
                    return true;
                }
            }
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Actor? GetActiveActor(List<Actor> enemy)
    {
        var count = enemy.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = enemy[i];
            if (e.IsTargetable && !e.IsDead)
            {
                return e;
            }
        }
        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static List<Actor> GetActiveActors(List<Actor> enemy)
    {
        var count = enemy.Count;
        List<Actor> actors = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var e = enemy[i];
            if (e.IsTargetable && !e.IsDead)
            {
                actors.Add(e);
            }
        }
        return actors;
    }

    protected virtual void DrawArenaBackground(int pcSlot, Actor pc) { } // before modules background
    protected virtual void DrawArenaForeground(int pcSlot, Actor pc) { } // after border, before modules foreground
    protected virtual void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints) { }

    // called at the very end to draw important enemies, default implementation draws primary actor
    protected virtual void DrawEnemies(int pcSlot, Actor pc) => Arena.Actor(PrimaryActor);

    private void DrawGlobalHints(BossComponent.GlobalHints hints)
    {
        using var color = ImRaii.PushColor(ImGuiCol.Text, RebornUI.MaterialUI.TextColor(Colors.TextColor11));
        var count = hints.Count;
        for (var i = 0; i < count; ++i)
        {
            UIText.DrawHint(hints[i], WindowConfig, cachePlainText: false);
            ImGui.SameLine();
        }
        ImGui.NewLine();
    }

    private void DrawPlayerHints(BossComponent.TextHints hints)
    {
        var count = hints.Count;
        for (var i = 0; i < count; ++i)
        {
            var hint = hints[i];
            using var color = ImRaii.PushColor(ImGuiCol.Text, RebornUI.MaterialUI.TextColor(hint.Item2 ? Colors.Danger : Colors.Safe));
            UIText.DrawHint(hint.Item1, WindowConfig, cachePlainText: false);
            ImGui.SameLine();
        }
        ImGui.NewLine();
    }

    private void DrawWaymarks()
    {
        var fontsize = WindowConfig.WaymarkFontSize;
        var showOutlines = WindowConfig.ShowOutlinesAndShadows;
        var shadows = showOutlines ? Colors.Shadows : 0u;
        var outlinewidth = showOutlines ? 1.5f : 0f;
        DrawWaymark(WorldState.Waymarks[Waymark.A], "A", Colors.WaymarkA);
        DrawWaymark(WorldState.Waymarks[Waymark.B], "B", Colors.WaymarkB);
        DrawWaymark(WorldState.Waymarks[Waymark.C], "C", Colors.WaymarkC);
        DrawWaymark(WorldState.Waymarks[Waymark.D], "D", Colors.WaymarkD);
        DrawWaymark(WorldState.Waymarks[Waymark.N1], "1", Colors.Waymark1);
        DrawWaymark(WorldState.Waymarks[Waymark.N2], "2", Colors.Waymark2);
        DrawWaymark(WorldState.Waymarks[Waymark.N3], "3", Colors.Waymark3);
        DrawWaymark(WorldState.Waymarks[Waymark.N4], "4", Colors.Waymark4);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void DrawWaymark(Vector3? position, string text, uint color)
        {
            if (position?.XZ() is Vector2 vec2)
            {
                WPos pos = new(vec2);
                Arena.TextWorld(pos, text, color, fontsize, shadows, outlinewidth);
            }
        }
    }

    private void DrawSigns()
    {
        var bits = WorldState.Waymarks.SetSigns.Raw;
        while (bits != 0)
        {
            var idx = BitOperations.TrailingZeroCount(bits);
            bits &= bits - 1;
            var i = (Sign)idx;
            var actor = WorldState.Actors.Find(WorldState.Waymarks[i]);
            if (actor == null)
            {
                continue;
            }

            var iconId = i.IconId();
            if (Service.Texture.TryGetFromGameIcon(iconId, out var tex))
            {
                var wrap = tex.GetWrapOrEmpty();
                var pos = Arena.WorldPositionToScreenPosition(actor.Position);
                var scale = Arena.CurrentScale * 24f;

                Arena.SpriteScreen(pos - new Vector2(scale), pos, wrap);
            }
        }
    }

    private void DrawPartyMembers(int pcSlot, Actor pc)
    {
        var raid = Raid.WithSlot();
        var len = raid.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, player) = raid[i];
            if (slot == pcSlot)
            {
                continue;
            }

            var (prio, color) = CalculateHighestPriority(pcSlot, pc, slot, player);

            var isFocus = WorldState.Client.FocusTargetId == player.InstanceID;
            if (prio == BossComponent.PlayerPriority.Irrelevant && !WindowConfig.ShowIrrelevantPlayers && !(isFocus && WindowConfig.ShowFocusTargetPlayer))
            {
                continue;
            }

            if (color == 0)
            {
                color = prio switch
                {
                    BossComponent.PlayerPriority.Interesting => Colors.PlayerInteresting,
                    BossComponent.PlayerPriority.Danger => Colors.Danger,
                    BossComponent.PlayerPriority.Critical => Colors.Vulnerable,
                    _ => Colors.PlayerGeneric
                };

                if (color == Colors.PlayerGeneric)
                {
                    // optional focus/role-based overrides
                    if (isFocus)
                    {
                        color = Colors.Focus;
                    }
                    else if (WindowConfig.ColorPlayersBasedOnRole)
                    {
                        color = player.ClassCategory switch
                        {
                            ClassCategory.Tank => Colors.Tank,
                            ClassCategory.Healer => Colors.Healer,
                            ClassCategory.Melee => Colors.Melee,
                            ClassCategory.Caster => Colors.Caster,
                            ClassCategory.PhysRanged => Colors.PhysRanged,
                            _ => color
                        };
                    }
                }
            }

            Arena.Actor(player, color, drawWorld: WindowConfig.ShowActorTrianglesIn3DWorld);
        }
    }

    private (BossComponent.PlayerPriority, uint) CalculateHighestPriority(int pcSlot, Actor pc, int playerSlot, Actor player)
    {
        uint color = 0;
        var highestPrio = BossComponent.PlayerPriority.Irrelevant;
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            uint subColor = 0;
            var subPrio = Components[i].CalcPriority(pcSlot, pc, playerSlot, player, ref subColor);
            if (subPrio > highestPrio)
            {
                highestPrio = subPrio;
                color = subColor;
            }
        }
        return (highestPrio, color);
    }

    private void OnActorCreated(Actor actor)
    {
        RelevantEnemies.GetValueOrDefault(actor.OID)?.Add(actor);
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorCreated(actor);
            }
        }
    }

    private void OnActorDestroyed(Actor actor)
    {
        RelevantEnemies.GetValueOrDefault(actor.OID)?.Remove(actor);
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorDestroyed(actor);
            }
        }
    }

    private void OnActorCastStarted(Actor actor)
    {
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy && (actor.CastInfo?.IsSpell() ?? false))
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnCastStarted(actor, actor.CastInfo);
            }
        }
    }

    private void OnActorCastFinished(Actor actor)
    {
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy && (actor.CastInfo?.IsSpell() ?? false))
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnCastFinished(actor, actor.CastInfo);
            }
        }
    }

    private void OnIsTargetableChange(Actor actor)
    {
        if (actor.IsTargetable)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorTargetable(actor);
            }
        }
        else
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorUntargetable(actor);
            }
        }
    }

    private void OnActorIsDead(Actor actor)
    {
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorDeath(actor);
            }
        }
    }

    private void OnActorRenderflagsChange(Actor actor)
    {
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnActorRenderflagsChange(actor, actor.Renderflags);
            }
        }
    }

    private void OnActorTethered(Actor actor)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnTethered(actor, actor.Tether);
        }
    }

    private void OnActorUntethered(Actor actor)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnUntethered(actor, actor.Tether);
        }
    }

    private void OnActorStatusGain(Actor actor, int index)
    {
        if (actor.Type != ActorType.Pet)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnStatusGain(actor, ref actor.Statuses[index]);
            }
        }
    }

    private void OnActorStatusLose(Actor actor, int index)
    {
        if (actor.Type != ActorType.Pet)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnStatusLose(actor, ref actor.Statuses[index]);
            }
        }
    }

    private void OnActorIcon(Actor actor, uint iconID, ulong targetID)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnEventIcon(actor, iconID, targetID);
        }
    }

    private void OnActorVFX(Actor actor, uint vfxID, ulong targetID)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnEventVFX(actor, vfxID, targetID);
        }
    }

    private void OnActorCastEvent(Actor actor, ActorCastEvent cast)
    {
        if (actor.Type is not ActorType.Player and not ActorType.Pet and not ActorType.Chocobo and not ActorType.Buddy && cast.IsSpell())
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                Components[i].OnEventCast(actor, cast);
            }
        }
    }

    private void OnActorEState(Actor actor, ushort state)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorEState(actor, state);
        }
    }

    private void OnActorEAnim(Actor actor, ushort p1, ushort p2)
    {
        var state = ((uint)p1 << 16) | p2;
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorEAnim(actor, state);
        }
    }

    private void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorPlayActionTimelineEvent(actor, id);
        }
    }

    private void OnActorPlayActionTimelineSync(Actor actor, List<(ulong, ushort)> events)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorPlayActionTimelineSync(actor, events);
        }
    }

    private void OnActorNpcYell(Actor actor, ushort id)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorNpcYell(actor, id);
        }
    }

    private void OnActorModelStateChange(Actor actor)
    {
        if (actor.Type != ActorType.Pet)
        {
            var count = Components.Count;
            for (var i = 0; i < count; ++i)
            {
                ref readonly var state = ref actor.ModelState;
                Components[i].OnActorModelStateChange(actor, state.ModelState, state.AnimState1, state.AnimState2);
            }
        }
    }

    private void OnActorEventStateChange(Actor actor)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnActorEventStateChange(actor, actor.EventState);
        }
    }

    private void OnMapEffect(WorldState.OpMapEffect op)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnMapEffect(op.Index, op.State);
        }
    }

    private void OnLegacyMapEffect(WorldState.OpLegacyMapEffect op)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnLegacyMapEffect(op.Sequence, op.Param, op.Data);
        }
    }

    private void OnDirectorUpdate(WorldState.OpDirectorUpdate op)
    {
        var count = Components.Count;
        for (var i = 0; i < count; ++i)
        {
            Components[i].OnEventDirectorUpdate(op.UpdateID, op.Param1, op.Param2, op.Param3, op.Param4);
        }
    }

    public void DrawWorldProjection(Angle cameraAzimuth, int pcSlot)
    {
        var pc = Raid[pcSlot];
        if (pc == null)
        {
            return;
        }

        var haveRisks = WindowConfig.ShowBorderRisk && (WindowConfig.ShowBorder || WindowConfig.ProjectRadarInto3DWorld && WindowConfig.EnableArenaOutlineIn3DWorld && Arena.Bounds.AllowDrawing3DArenaBounds) && HasRiskHintsForPlayer(pcSlot, pc);

        Arena.Begin(cameraAzimuth, PrimaryActor, pc, draw2D: false);
        DrawArena(pcSlot, pc, haveRisks);
        Arena.End();
    }
}

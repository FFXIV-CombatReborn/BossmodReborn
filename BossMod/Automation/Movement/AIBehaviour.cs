using BossMod.Autorotation.MiscAI;
using BossMod.Pathfinding;

namespace BossMod.AI;

public struct Targeting(AIHints.Enemy target, float preferredRange = 3f, Positional preferredPosition = Positional.Any, bool preferTanking = false)
{
    public AIHints.Enemy Target = target;
    public readonly float PreferredRange = preferredRange;
    public Positional PreferredPosition = preferredPosition;
    public readonly bool PreferTanking = preferTanking;
}

// constantly follow master
sealed class AIBehaviour(AIController ctrl, WorldState ws, AIHints hints, BossModuleManager bmm) : IDisposable
{
    public WorldState WorldState => ws;
    public float ForceMovementIn = float.MaxValue; // TODO: reconsider
    public bool AfkMode => _afkMode;
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private bool _hasPreset;
    private PresetMovement _presetMovement;
    private NavigationDecision.Context _buildCtx = new();
    private NavigationDecision.Context _readyCtx = new();
    private readonly AIHints _buildHints = new();
    private readonly NavRebornTerrain _terrain = new();
    private Task<NavigationDecision>? _pathfind;
    private int _pathfindGeneration;
    private int _pathfindTaskGeneration;
    private NavigationDecision _naviDecision;
    private bool _afkMode;
    private bool _followMaster; // if true, our navigation target is master rather than primary target - this happens e.g. in outdoor or in dungeons during gathering trash
    private WPos _masterPrevPos;
    private WPos _masterMovementStart;
    private DateTime _masterLastMoved;
    private DateTime _navStartTime; // if current time is < this, navigation won't start

    public void Dispose()
    {
        ++_pathfindGeneration;
        _terrain.Dispose();
    }

    public void Execute(Actor player, Actor master, bool hasPreset, PresetMovement presetMovement)
    {
        if (WorldState.Client.Flying)
        {
            return;
        }

        _hasPreset = hasPreset;
        _presetMovement = presetMovement;
        ForceMovementIn = float.MaxValue;
        if (player.IsDead)
        {
            return;
        }

        // keep master in focus
        if (_config.FocusTargetMaster)
        {
            FocusMaster(master);
        }

        _afkMode = _config.AutoAFK && !master.InCombat && (WorldState.CurrentTime - _masterLastMoved).TotalSeconds > _config.AFKModeTimer;
        var gazeImminent = hints.ForbiddenDirections.Count != 0 && hints.ForbiddenDirections.Ref(0).activation <= WorldState.FutureTime(0.5d);
        var specialModes = !_presetMovement.IgnoreSpecialModes;
        var pyreticImminent = hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Pyretic && hints.ImminentSpecialMode.activation <= WorldState.FutureTime(1d);
        var pyreticHold = specialModes && pyreticImminent;
        var misdirectionMode = specialModes && hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Misdirection && hints.ImminentSpecialMode.activation <= WorldState.CurrentTime;
        var forbidTargeting = !_config.AllowActions || _afkMode || gazeImminent || pyreticImminent;
        var hadNavi = _naviDecision.Destination != null;
        var playerTarget = ws.Actors.Find(player.TargetID);
        Targeting target = default;
        if (!forbidTargeting && _hasPreset && (!_config.ForbidAIMovementMounted || _config.ForbidAIMovementMounted && player.MountId == default))
        {
            target = SelectPrimaryTarget(player, master);
            if (_config.ManualTarget2)
            {
                if (playerTarget != null)
                {
                    target.Target = new AIHints.Enemy(playerTarget, 100, false);
                }
                else
                {
                    target = default;
                }
            }
            if (target.Target != null || TargetIsForbidden(player.TargetID))
            {
                hints.SetForcedTarget(target.Target?.Actor, HintSource.Automovement);
            }

            AdjustTargetPositional(player, ref target);
        }

        var followTarget = _config.FollowTarget;
        _followMaster = master != player && _config.EffectiveMovementMode == AIMovementMode.Full;
        var primaryTarget = hints.ForcedTarget ?? playerTarget;

        // note: if there are pending knockbacks, don't update navigation decision to avoid fucking up positioning
        if (player.PendingKnockbacks.Count == 0 || !specialModes)
        {
            var immediate = followTarget && playerTarget != null
                ? PlanNavigation(player, playerTarget, playerTarget, target)
                : PlanNavigation(player, master, playerTarget, target);
            if (immediate is { } decision)
            {
                ++_pathfindGeneration;
                _terrain.Reset();
                ApplyDecision(decision, player, primaryTarget);
            }
            else
            {
                var previous = _terrain.Current;
                if (hints.AllowDynamicObstacles && hints.PathfindMapObstacles.Bitmap == null && _config.UseObstacleMaps && _config.UseNavReborn)
                    _terrain.Update(ws, hints, player.PosRot.XYZ());
                else
                    _terrain.Reset();
                if (!ReferenceEquals(previous, _terrain.Current))
                {
                    ++_pathfindGeneration;
                    if (_terrain.Current == null)
                        _naviDecision = new() { LeewaySeconds = float.MaxValue };
                }
                if (TakePathfindResult(out var result))
                {
                    ApplyDecision(result, player, primaryTarget);
                }
                else if (_terrain.Current != null && _naviDecision.Destination is { } waypoint && !_terrain.CanWalk(player.PosRot.XYZ(), waypoint, true))
                {
                    _naviDecision.Destination = null;
                    ++_pathfindGeneration;
                }
                StartPathfind(player);
            }
        }

        var masterIsMoving = TrackMasterMovement(master);
        var moveWithMaster = masterIsMoving && _followMaster;
        ForceMovementIn = moveWithMaster || gazeImminent || pyreticHold ? default : _naviDecision.LeewaySeconds;

        var moveDelay = _presetMovement.DodgeDelay is double dodgeDelay && _naviDecision.LeewaySeconds < float.MaxValue ? dodgeDelay : _presetMovement.MoveDelay ?? _config.MoveDelay;
        if (moveDelay != 0d && !hadNavi && _naviDecision.Destination != null)
        {
            _navStartTime = WorldState.FutureTime(moveDelay);
        }
        if (WorldState.CurrentCFCID == 844u && player.FindStatus(2973u) != null) // spinning in alzadaal, expand if needed for other content
        {
            if (hints.SpinDirection == null && _naviDecision.Destination is WPos dest)
            {
                hints.SpinDirection = player.DirectionTo(dest).ToAngle();
            }
        }
        UpdateMovement(player, master, gazeImminent || pyreticHold, misdirectionMode ? hints.MisdirectionThreshold : default, !forbidTargeting ? hints.ActionsToExecute : null);
    }

    private void ApplyDecision(NavigationDecision decision, Actor player, Actor? primaryTarget)
    {
        _naviDecision = decision;
        _naviDecision.LeewaySeconds = Math.Max(0f, _naviDecision.LeewaySeconds - 0.1f);
        var original = _naviDecision;
        AdjustForRange(player, primaryTarget);
        if (_terrain.Current != null && _naviDecision.Destination is { } waypoint)
        {
            var start = player.PosRot.XYZ();
            if (waypoint != original.Destination)
            {
                if (_terrain.CanWalk(start, waypoint, false))
                    return;
                _naviDecision = original;
            }
            if (_naviDecision.Destination is { } planned && !_terrain.CanWalk(start, planned, true))
                _naviDecision.Destination = null;
        }
    }

    private void StartPathfind(Actor player)
    {
        if (_pathfind != null)
        {
            return;
        }

        hints.CopyPathfindingStateTo(_buildHints);
        _buildHints.DynamicObstacles = _terrain.Current;
        if (_terrain.Blocked is { } obstacle)
            _buildHints.TemporaryObstacles.Add(obstacle);
        var ctx = _buildCtx;
        var snapshot = _buildHints;
        var now = ws.CurrentTime;
        var speed = ws.Client.MoveSpeed;
        var cushion = PreferredDistance;
        _pathfindTaskGeneration = _pathfindGeneration;
        _pathfind = Task.Run(() => NavigationDecision.Build(ctx, now, snapshot, player, speed, cushion));
    }

    private bool TakePathfindResult(out NavigationDecision decision)
    {
        decision = default;
        if (_pathfind is not { IsCompleted: true } task)
        {
            return false;
        }

        _pathfind = null;
        if (!task.IsCompletedSuccessfully)
        {
            Service.Log($"[AI] Pathfinding failed: {task.Exception}");
            return false;
        }

        if (_pathfindTaskGeneration != _pathfindGeneration)
        {
            return false;
        }

        (_buildCtx, _readyCtx) = (_readyCtx, _buildCtx);
        decision = task.Result;
        return true;
    }

    // returns null if we're to be idle, otherwise target to attack
    private Targeting SelectPrimaryTarget(Actor player, Actor master)
    {
        // we prefer not to switch targets unnecessarily, so start with current target - it could've been selected manually or by AI on previous frames
        // if current target is not among valid targets, clear it - this opens way for future target selection heuristics
        var targetId = hints.ForcedTarget?.InstanceID ?? player.TargetID;
        AIHints.Enemy? target = null;
        var priorityTargets = hints.PriorityTargetsSpan;
        var len = priorityTargets.Length;
        for (var i = 0; i < len; ++i)
        {
            var e = priorityTargets[i];
            if (e.Actor.InstanceID == targetId)
            {
                target = e;
                break;
            }
        }

        // if we don't have a valid target yet, use some heuristics to select some 'ok' target to attack
        // try assisting master, otherwise (if player is own master, or if master has no valid target) just select closest valid target
        if (target == null && master != player)
        {
            for (var i = 0; i < len; ++i)
            {
                var t = priorityTargets[i];
                {
                    if (master.TargetID == t.Actor.InstanceID)
                    {
                        target = t;
                        break;
                    }
                }
            }
        }

        if (target == null)
        {
            var bestDistSq = float.MaxValue;
            for (var i = 0; i < len; ++i)
            {
                var e = priorityTargets[i];
                var dsq = (e.Actor.Position - player.Position).LengthSq();
                if (dsq < bestDistSq)
                {
                    bestDistSq = dsq;
                    target = e;
                }
            }
        }

        // if the previous line returned no target, there aren't any priority targets at all - give up
        if (target == null)
        {
            return default;
        }

        // TODO: rethink all this... ai module should set forced target if it wants to switch... figure out positioning and stuff
        // now give class module a chance to improve targeting
        // typically it would switch targets for multidotting, or to hit more targets with AOE
        // in case of ties, it should prefer to return original target - this would prevent useless switches
        var targeting = new Targeting(target!, player.Role is Role.Melee or Role.Tank ? 3f : 24.5f);

        var pos = hints.RecommendedPositional;
        if (pos.Target != null && targeting.Target.Actor == pos.Target)
        {
            targeting.PreferredPosition = pos.Pos;
        }

        return /*autorot.SelectTargetForAI(targeting) ??*/ targeting;
    }

    private void AdjustTargetPositional(Actor player, ref Targeting targeting)
    {
        if (targeting.Target == null || targeting.PreferredPosition == Positional.Any)
        {
            return; // nothing to adjust
        }

        if (targeting.PreferredPosition == Positional.Front)
        {
            // 'front' is tank-specific positional; no point doing anything if we're not tanking target
            if (targeting.Target.Actor.TargetID != player.InstanceID)
            {
                targeting.PreferredPosition = Positional.Any;
            }

            return;
        }

        // if target-of-target is player, don't try flanking, it's probably impossible... - unless target is currently casting (TODO: reconsider?)
        // skip if targeting a dummy, they don't rotate
        if (targeting.Target.Actor.TargetID == player.InstanceID && targeting.Target.Actor.CastInfo == null && targeting.Target.Actor.NameID != 541u)
        {
            targeting.PreferredPosition = Positional.Any;
        }
    }

    private NavigationDecision? PlanNavigation(Actor player, Actor master, Actor? playerTarget, Targeting targeting)
    {
        var specialModes = !_presetMovement.IgnoreSpecialModes;
        if (_config.ForbidMovement || _presetMovement.ForbidMovement || _config.ForbidAIMovementMounted && player.MountId != default
            || specialModes && hints.ImminentSpecialMode.mode is AIHints.SpecialMode.NoMovement or AIHints.SpecialMode.Pyretic && hints.ImminentSpecialMode.activation <= WorldState.FutureTime(1d))
        {
            return new() { LeewaySeconds = float.MaxValue };
        }

        if (_config.EffectiveMovementMode == AIMovementMode.PositionalOnly)
        {
            return PlanPositional(player, playerTarget);
        }

        if (specialModes && hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Freezing && hints.ImminentSpecialMode.activation <= WorldState.FutureTime(0.5d) && player.PosRot == player.PrevPosRot)
        {
            hints.WantJump = true;
        }

        if (bmm.ActiveModule is { Info.Category: BossModuleInfo.Category.Dungeon or BossModuleInfo.Category.VariantCriterion, StateMachine.ActivePhase: not null } module && !module.Arena.InBounds(player.Position))
        {
            return new() { Destination = module.Arena.Center };
        }

        if (hints.ForcedDestination is { } forcedDestination)
        {
            return new() { Destination = forcedDestination };
        }

        if (_presetMovement.Destination == NormalMovement.DestinationStrategy.Explicit)
        {
            return new() { Destination = _presetMovement.ExplicitDestination, TimeToGoal = _presetMovement.DestinationExpireIn };
        }

        var primaryTarget = hints.ForcedTarget ?? playerTarget;

        Actor? forceDestination = null;
        var interactTarget = hints.InteractWithTarget;
        if (interactTarget != null)
        {
            forceDestination = interactTarget;
        }
        else if (_followMaster)
        {
            forceDestination = master;
        }

        _followMaster = interactTarget == null && (_config.FollowDuringCombat || !master.InCombat || (_masterPrevPos - _masterMovementStart).LengthSq() > 100f) && (_config.FollowDuringActiveBossModule || bmm.ActiveModule?.StateMachine.ActiveState == null) && (_config.FollowOutOfCombat || master.InCombat);
        if (forceDestination != null && forceDestination != master)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(forceDestination, 5f, 100f));
        }
        AddTargetControlGoals(player, primaryTarget);
        if (_followMaster)
        {
            var target = playerTarget;
            var (mindist, maxdist) = _config.TargetDistanceFor(player.Role);
            if ((!_config.FollowTarget || _config.FollowTarget && target == null) && master != player)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(master, Positional.Any, _config.FollowTarget && player.InCombat ? maxdist : _config.MaxDistanceToSlot));
            }
            else if (_config.FollowTarget && target != null && !_presetMovement.PositionsTarget)
            {
                var positional = _config.FollowRSRDesiredPositional && hints.RSRDesiredPositional != Positional.Any
                    ? hints.RSRDesiredPositional
                    : _config.DesiredPositional;
                if (positional is Positional.Rear or Positional.Flank && (target.CastInfo == null && target.NameID != 541u && target.TargetID == player.InstanceID || target.Omnidirectional)) // if player is target, rear/flank is usually impossible unless target is casting
                {
                    positional = Positional.Any;
                }

                hints.GoalZones.Add(AIHints.GoalSingleTarget(target, positional, positional != Positional.Any ? 2.6f : maxdist + player.HitboxRadius));

                if (mindist != default && target.InstanceID != player.InstanceID && interactTarget == null)
                {
                    var hitboxradius = target.HitboxRadius + player.HitboxRadius;
                    var maxAdj = hitboxradius + maxdist;
                    var min = hitboxradius + mindist;
                    var max = maxAdj > min ? maxAdj : min + 1f;
                    hints.GoalZones.Add(AIHints.GoalDonut(target.Position, min, max, 2f));
                }
            }
            AddRoleplayGoal(player, primaryTarget);
            return null;
        }

        // TODO: remove this once all rotation modules are fixed
        if (hints.GoalZones.Count == 0 && targeting.Target != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(targeting.Target.Actor, targeting.PreferredPosition, targeting.PreferredRange));
        }

        AddRoleplayGoal(player, primaryTarget);
        return null;
    }

    private NavigationDecision? PlanPositional(Actor player, Actor? target)
    {
        const float positionalRange = 2.6f;
        const float positionalCushion = 0.5f;
        var idle = new NavigationDecision() { LeewaySeconds = float.MaxValue };
        if (target == null || target.IsAlly || target.IsDead || target.Omnidirectional || !player.InCombat || player.FindStatus((uint)ClassShared.SID.TrueNorth) != null)
        {
            return idle;
        }

        var positional = AchievablePositional(player, target, WantedPositional(target));
        if (positional == Positional.Any)
        {
            return idle;
        }

        var pos = player.Position;
        var meleeRange = target.HitboxRadius + player.HitboxRadius + 3f;
        if ((pos - target.Position).LengthSq() > meleeRange * meleeRange || AIHints.InPositional(pos, target, positional, positionalRange))
        {
            return idle;
        }

        var forbidden = hints.ForbiddenZones;
        var count = forbidden.Count;
        for (var i = 0; i < count; ++i)
        {
            if (forbidden[i].shapeDistance.Contains(pos))
            {
                return idle;
            }
        }

        hints.GoalZones.Clear();
        hints.GoalZones.Add(AIHints.GoalSingleTarget(target, positional, positionalRange, positionalCushion));
        return null;
    }

    private float PreferredDistance => _presetMovement.Cushion ?? _config.PreferredDistance;

    private float GCD => WorldState.Client.Cooldowns[ActionDefinitions.GCDGroup].Remaining;

    private void AddTargetControlGoals(Actor player, Actor? primaryTarget)
    {
        if (hints.FindEnemy(primaryTarget) is not { } enemy || enemy.Actor.TargetID != player.InstanceID)
        {
            return;
        }

        if (enemy.CanMove && (enemy.DesiredPosition != null || _presetMovement.Range == NormalMovement.RangeStrategy.Drag))
        {
            var loaded = bmm.LoadedModules;
            var center = loaded.Count != 0 ? loaded[0].Arena.Center : new WPos(100f, 100f);
            hints.GoalZones.Add(hints.PullTargetToLocation(enemy.Actor, enemy.DesiredPosition ?? center, player, GCD, 0.5f));
        }

        if (enemy.DesiredRotation is { } rot)
        {
            var goal = enemy.Actor.Position + rot.ToDirection() * enemy.Actor.HitboxRadius;
            var sh = new SDPrecisePosition(goal, new(0f, 1f), hints.PathfindMapBounds.MapResolution, player.Position, 0.1f);
            hints.GoalZones.Add(p => sh.Distance(p) >= 0f ? 0.5f : 0f);
        }
    }

    private void AddRoleplayGoal(Actor player, Actor? primaryTarget)
    {
        if (hints.GoalZones.Count == 0 && primaryTarget is { IsAlly: false, IsDead: false } && Transformation.HasTransformationStatus(player))
        {
            hints.GoalZones.Add(hints.GoalSingleTarget(primaryTarget, player, WorldState.Actors, 3f));
        }
    }

    private void AdjustForRange(Actor player, Actor? primaryTarget)
    {
        var range = _presetMovement.Range;
        if (range is NormalMovement.RangeStrategy.Any or NormalMovement.RangeStrategy.Drag || !player.InCombat || _naviDecision.Destination is not WPos destination)
        {
            return;
        }

        var rangeReference = _presetMovement.RangeReference ?? primaryTarget;
        if (rangeReference == null)
        {
            return;
        }

        var effectiveRange = player.Role is Role.Tank or Role.Melee ? NormalMovement.MeleeRange : NormalMovement.CasterRange;
        var toDestination = destination - rangeReference.Position;
        var maxRange = player.HitboxRadius + rangeReference.HitboxRadius + effectiveRange - NormalMovement.GreedTolerance;
        var distance = toDestination.Length();
        if (distance <= maxRange)
        {
            return;
        }

        var uptimePosition = rangeReference.Position + maxRange / distance * toDestination;
        var uptimeToDestinationTime = (distance - maxRange) / WorldState.Client.MoveSpeed;
        switch (range)
        {
            case NormalMovement.RangeStrategy.MaxRange:
                _naviDecision.Destination = uptimePosition;
                _naviDecision.LeewaySeconds -= uptimeToDestinationTime;
                break;
            case NormalMovement.RangeStrategy.GreedGCDExplicit:
            case NormalMovement.RangeStrategy.GreedLastMomentExplicit:
                _naviDecision.LeewaySeconds = _presetMovement.DestinationExpireIn - uptimeToDestinationTime;
                if (_naviDecision.LeewaySeconds > (range == NormalMovement.RangeStrategy.GreedGCDExplicit ? GCD : 0f))
                {
                    _naviDecision.Destination = uptimePosition;
                }
                break;
            case NormalMovement.RangeStrategy.GreedAutomatic:
                var map = _readyCtx.Map;
                var uptimeCell = map.GridToIndex(map.WorldToGrid(uptimePosition));
                var curCell = _readyCtx.ThetaStar.StartNodeIndex;
                if (_naviDecision.LeewaySeconds > 0f)
                {
                    if (map.PixelMaxG.BoundSafeAt(uptimeCell) >= map.PixelMaxG.BoundSafeAt(curCell))
                    {
                        _naviDecision.Destination = uptimePosition;
                    }
                    else if (player.DistanceToHitbox(primaryTarget) <= maxRange)
                    {
                        _naviDecision.Destination = player.Position;
                    }
                }
                break;
        }
    }

    private Positional WantedPositional(Actor target)
    {
        if (_config.FollowRSRDesiredPositional && hints.RSRDesiredPositional != Positional.Any)
        {
            return hints.RSRDesiredPositional;
        }

        var recommended = hints.RecommendedPositional;
        return recommended.Target == target && recommended.Pos != Positional.Any ? recommended.Pos : _config.DesiredPositional;
    }

    private static Positional AchievablePositional(Actor player, Actor target, Positional positional)
    {
        var tanking = target.TargetID == player.InstanceID;
        return positional switch
        {
            Positional.Flank or Positional.Rear when tanking && target.CastInfo == null && target.NameID != 541u => Positional.Any,
            Positional.Front when !tanking => Positional.Any,
            _ => positional
        };
    }

    private void FocusMaster(Actor master)
    {
        var masterChanged = Service.TargetManager.FocusTarget?.EntityId != master.InstanceID;
        if (masterChanged)
        {
            ctrl.SetFocusTarget(master);
            _masterPrevPos = _masterMovementStart = master.Position;
            _masterLastMoved = WorldState.CurrentTime.AddSeconds(-1d);
        }
    }

    private bool TrackMasterMovement(Actor master)
    {
        // keep track of master movement
        // idea is that if master is moving forward (e.g. running in outdoor or pulling trashpacks in dungeon), we want to closely follow and not stop to cast
        var masterIsMoving = true;
        if (master.Position != _masterPrevPos)
        {
            _masterLastMoved = WorldState.CurrentTime;
            _masterPrevPos = master.Position;
        }
        else if ((WorldState.CurrentTime - _masterLastMoved).TotalSeconds > 0.5d)
        {
            // master has stopped, consider previous movement finished
            _masterMovementStart = _masterPrevPos;
            masterIsMoving = false;
        }
        // else: don't consider master to have stopped moving unless he's standing still for some small time

        return masterIsMoving;
    }

    private void UpdateMovement(Actor player, Actor master, bool gazeOrPyreticImminent, Angle misdirectionAngle, ActionQueue? queueForSprint)
    {
        if (gazeOrPyreticImminent)
        {
            // gaze or pyretic imminent, drop any movement - we should have moved to safe zone already...
            ctrl.NaviTargetPos = null;
            ctrl.NaviTargetVertical = null;
            ctrl.ForceCancelCastMechanicAI = true;
        }
        else if (misdirectionAngle != default && _naviDecision.Destination is WPos destination)
        {
            ctrl.AllowInterruptingCastByMovement = true;
            var dir = destination - player.Position;
            var distSq = dir.LengthSq();
            var threshold = 45f.Degrees();
            var forceddir = WorldState.Client.ForcedMovementDirection;
            var allowMovement = forceddir.AlmostEqual(Angle.FromDirection(dir), threshold.Rad);
            if (allowMovement)
            {
                allowMovement = CalculateUnobstructedPathLength(forceddir) >= Math.Min(3f, distSq);
            }

            ctrl.NaviTargetPos = allowMovement && distSq >= 0.01f ? destination : null;

            float CalculateUnobstructedPathLength(Angle dir)
            {
                var start = _readyCtx.Map.WorldToGrid(player.Position);
                var startx = start.x;
                var starty = start.y;
                if (!_readyCtx.Map.InBounds(startx, starty))
                {
                    return 0f;
                }

                var end = _readyCtx.Map.WorldToGrid(player.Position + 100f * dir.ToDirection());
                var startG = _readyCtx.Map.PixelMaxG[_readyCtx.Map.GridToIndex(startx, starty)];
                var pixels = _readyCtx.Map.EnumeratePixelsInLine(startx, starty, end.x, end.y);
                var len = pixels.Length;
                for (var i = 0; i < len; ++i)
                {
                    var p = pixels[i];
                    var px = p.x;
                    var py = p.y;
                    if (!_readyCtx.Map.InBounds(px, py) || _readyCtx.Map.PixelMaxG[_readyCtx.Map.GridToIndex(px, py)] < startG)
                    {
                        var dest = _readyCtx.Map.GridToWorld(px, py, 0.5f, 0.5f);
                        return (dest - player.Position).LengthSq();
                    }
                }
                return float.MaxValue;
            }

            // debug
            //void drawLine(WPos from, WPos to, uint color) => Camera.Instance!.DrawWorldLine(new(from.X, player.PosRot.Y, from.Z), new(to.X, player.PosRot.Y, to.Z), color);
            //var toDest = _naviDecision.Destination.Value - player.Position;
            //drawLine(player.Position, _naviDecision.Destination.Value, Colors.Safe);
            //drawLine(_naviDecision.Destination.Value, _naviDecision.Destination.Value + toDest.Normalized().OrthoL(), Colors.Safe);
            //drawLine(player.Position, ctrl.NaviTargetPos.Value, Colors.Danger);
        }
        else
        {
            var toDest = _naviDecision.Destination != null ? _naviDecision.Destination.Value - player.Position : default;
            var distSq = toDest.LengthSq();
            ctrl.NaviTargetPos = WorldState.CurrentTime >= _navStartTime ? _naviDecision.Destination : null;
            ctrl.NaviTargetVertical = master != player ? master.PosRot.Y : null;
            // note: don't decide whether movement may interrupt a cast here - this runs off the main thread on a stale player.CastInfo, which misses casts that were just started
            // the controller makes that decision each frame from the leeway and the live cast state
            ctrl.AllowInterruptingCastByMovement = false;
            ctrl.NaviLeewaySeconds = _naviDecision.LeewaySeconds;
            ctrl.ForceCancelCastMechanicAI = false;
            ctrl.ForceCancelCastOtherAI = false;

            //var cameraFacing = _ctrl.CameraFacing;
            //var dot = cameraFacing.Dot(_ctrl.TargetRot.Value);
            //if (dot < -0.707107f)
            //    _ctrl.TargetRot = -_ctrl.TargetRot.Value;
            //else if (dot < 0.707107f)
            //    _ctrl.TargetRot = cameraFacing.OrthoL().Dot(_ctrl.TargetRot.Value) > 0 ? _ctrl.TargetRot.Value.OrthoR() : _ctrl.TargetRot.Value.OrthoL();

            // sprint, if not in combat and far enough away from destination
            if (player.InCombat ? _naviDecision.LeewaySeconds <= 0f && distSq > 25f : player != master && distSq > 400f)
            {
                queueForSprint?.Push(ActionDefinitions.IDSprint, player, ActionQueue.Priority.Minimal + 100f);
            }
        }
    }

    private bool TargetIsForbidden(ulong actorId)
    {
        var forbiddenTargets = hints.ForbiddenTargetsSpan;
        var len = forbiddenTargets.Length;
        for (var i = 0; i < len; ++i)
        {
            var e = forbiddenTargets[i];
            if (e.Actor.InstanceID == actorId)
            {
                return true;
            }
        }
        return false;
    }
}

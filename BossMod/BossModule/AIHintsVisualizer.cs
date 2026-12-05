using BossMod.Autorotation;
using BossMod.Pathfinding;
using Dalamud.Bindings.ImGui;
using System.Diagnostics;

namespace BossMod;

public sealed class AIHintsVisualizer(AIHints hints, WorldState ws, Actor player, float preferredDistance, float cushionSize)
{
    private readonly MapVisualizer?[] _zoneVisualizers = new MapVisualizer?[hints.ForbiddenZones.Count + hints.GoalZones.Count];
    private MapVisualizer? _pathfindVisualizer;
    private readonly NavigationDecision.Context _naviCtx = new();
    private NavigationDecision _navi;
    private double _naviTimeTotal, _naviTimePathfinding, _naviTimeRaster;
    private readonly TrackPartyHealth _partyHealth = new(ws);

    // ---- Benchmark state ----
    private struct BenchmarkResult
    {
        public int Iterations;
        public double WallMs;
        public double AvgTotalMs;
        public double AvgPathMs;
        public double AvgRasterMs;
        public double MinTotalMs;
        public double MaxTotalMs;
    }
    private BenchmarkResult? _lastBenchmark;

    public void Draw(UITree tree)
    {
        _partyHealth.Update(hints);

        foreach (var _1 in tree.Node("Potential targets", hints.PotentialTargets.Count == 0))
        {
            tree.LeafNodes(hints.PotentialTargets, e => $"[{e.Priority}] {e.Actor} (str={e.AttackStrength:f2}), dist={e.Actor.DistanceToHitbox(player):f2}, tank={e.ShouldBeTanked}/{e.PreferProvoking}/{e.DesiredPosition}/{e.DesiredRotation}, forbid dots={e.ForbidDOTs}");
        }
        tree.LeafNode($"Forced target: {hints.ForcedTarget}{((hints.ForcedTarget?.IsTargetable ?? true) ? "" : " (untargetable)")}");
        tree.LeafNode($"Forced movement: {hints.ForcedMovement} (misdirection threshold={hints.MisdirectionThreshold})");
        tree.LeafNode($"Special movement: {hints.ImminentSpecialMode.mode} in {Math.Max(0, (hints.ImminentSpecialMode.activation - ws.CurrentTime).TotalSeconds):f3}s");
        var countF = hints.ForbiddenZones.Count;
        foreach (var _1 in tree.Node("Forbidden zones", countF == 0))
        {
            for (var i = 0; i < countF; ++i)
            {
                var zone = hints.ForbiddenZones[i];
                foreach (var _2 in tree.Node($"[{i}] activated at {Math.Max(0d, (zone.activation - ws.CurrentTime).TotalSeconds):f3}"))
                {
                    (_zoneVisualizers[i] ??= BuildZoneVisualizer(zone.shapeDistance)).Draw();
                }
            }
        }
        var off = countF;
        var countG = hints.GoalZones.Count;
        foreach (var _1 in tree.Node("Goal zones", countG == 0))
        {
            for (var i = 0; i < countG; ++i)
            {
                foreach (var _2 in tree.Node($"[{i}]"))
                {
                    (_zoneVisualizers[i + off] ??= BuildGoalVisualizer(hints.GoalZones[i])).Draw();
                }
            }
        }
        foreach (var _1 in tree.Node("Forbidden directions", hints.ForbiddenDirections.Count == 0))
        {
            tree.LeafNodes(hints.ForbiddenDirections, d => $"{d.center} +- {d.halfWidth}, at {Math.Max(0, (d.activation - ws.CurrentTime).TotalSeconds):f3}");
        }
        foreach (var _1 in tree.Node("Predicted damage", hints.PredictedDamage.Count == 0))
        {
            tree.LeafNodes(hints.PredictedDamage, d =>
            {
                var names = new StringBuilder();
                var first = true;
                foreach (var (_, p) in ws.Party.WithSlot().IncludedInMask(d.Players))
                {
                    if (!first)
                    {
                        names.Append(", ");
                    }

                    names.Append(p.Name);
                    first = false;
                }
                return $"[{names}] ({d.Type}), at {Math.Max(0, (d.Activation - ws.CurrentTime).TotalSeconds):f3}";
            });
        }
        foreach (var _1 in tree.Node("Party health"))
        {
            var ph = _partyHealth.PartyHealth;
            tree.LeafNode($"Total: {ph.Count}");
            tree.LeafNode($"Average (current): {ph.AvgCurrent * 100:f2} / stddev {ph.StdDevCurrent * 100:f2}");
            tree.LeafNode($"Lowest HP ally (current): {ws.Party[ph.LowestHPSlotCurrent]}");
            tree.LeafNode($"Average (predicted): {ph.AvgPredicted * 100:f2} / stddev {ph.StdDevPredicted * 100:f2}");
            tree.LeafNode($"Lowest HP ally (predicted): {ws.Party[ph.LowestHPSlotPredicted]}");
        }
        foreach (var _1 in tree.Node("Planned actions", hints.ActionsToExecute.Entries.Count == 0))
        {
            tree.LeafNodes(hints.ActionsToExecute.Entries, e => $"{e.Action} @ {e.Target} (priority {e.Priority})");
        }
        foreach (var _1 in tree.Node("Pathfinding"))
        {
            ImGui.TextUnformatted($"Center={hints.PathfindMapCenter}, Bounds={hints.PathfindMapBounds}");
            ImGui.TextUnformatted($"Obstacles={hints.PathfindMapObstacles}");
            _pathfindVisualizer ??= BuildPathfindingVisualizer();
            _pathfindVisualizer!.Draw();
            ImGui.TextUnformatted($"Time: Total: {_naviTimeTotal:f3}ms, Raster: {_naviTimeRaster:f3}ms, Pathfinding: {_naviTimePathfinding:f3}ms");
            ImGui.TextUnformatted($"Leeway={_navi.LeewaySeconds:f3}, ttg={_navi.TimeToGoal:f3}, dist={(_navi.Destination != null ? $"{(_navi.Destination.Value - player.Position).Length():f3}" : "---")}");
        }
        if (ImGui.Button("Run pathfinding benchmark (x10000)"))
        {
            RunBenchmark(10000);
        }
        if (_lastBenchmark is { } br)
        {
            ImGui.TextUnformatted(
                $"Benchmark {br.Iterations}x -> Wall: {br.WallMs:f2}ms | Avg/iter wall: {br.WallMs / br.Iterations:f3}ms");
            ImGui.TextUnformatted(
                $"Reported (avg): total {br.AvgTotalMs:f3}ms | path {br.AvgPathMs:f3}ms | raster {br.AvgRasterMs:f3}ms");
            ImGui.TextUnformatted(
                $"Reported (per-iter total): min {br.MinTotalMs:f3}ms | max {br.MaxTotalMs:f3}ms");
        }
    }

    private void RunBenchmark(int iterations)
    {
        // Avoid skew from an accidental retained added goal zone; restore after run.
        var originalGoalZones = new List<Func<WPos, float>>(hints.GoalZones);
        double sumPath = 0d, sumRaster = 0d, sumTotal = 0d;
        double minTotal = double.MaxValue, maxTotal = 0d;

        // GC here reduces noise in tiny runs
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var sw = Stopwatch.StartNew();
        try
        {
            for (var i = 0; i < iterations; ++i)
            {
                if (hints.GoalZones.Count == 0 && ws.Actors.Find(player.TargetID) is var target && target != null)
                {
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(target, preferredDistance));
                }

                _naviCtx.Invalidate();
                _navi = NavigationDecision.Build(_naviCtx, ws.CurrentTime, hints, player, forbiddenZoneCushion: cushionSize);

                _naviTimePathfinding = _navi.PathfindTime * 1000d / Stopwatch.Frequency;
                _naviTimeRaster = _navi.RasterizeTime * 1000d / Stopwatch.Frequency;
                _naviTimeTotal = _naviTimePathfinding + _naviTimeRaster;

                sumPath += _naviTimePathfinding;
                sumRaster += _naviTimeRaster;
                sumTotal += _naviTimeTotal;
                if (_naviTimeTotal < minTotal)
                {
                    minTotal = _naviTimeTotal;
                }
                if (_naviTimeTotal > maxTotal)
                {
                    maxTotal = _naviTimeTotal;
                }
            }
        }
        finally
        {
            hints.GoalZones.Clear();
            hints.GoalZones.AddRange(originalGoalZones);
            sw.Stop();
        }

        _lastBenchmark = new BenchmarkResult
        {
            Iterations = iterations,
            WallMs = sw.Elapsed.TotalMilliseconds,
            AvgPathMs = sumPath / iterations,
            AvgRasterMs = sumRaster / iterations,
            AvgTotalMs = sumTotal / iterations,
            MinTotalMs = minTotal,
            MaxTotalMs = maxTotal
        };
    }

    private MapVisualizer BuildZoneVisualizer(ShapeDistance shape)
    {
        var map = new Map();
        hints.InitPathfindMap(map);
        map.BlockPixelsInside(shape, 0, 0.5f * map.Resolution);
        return new MapVisualizer(map, player.Position);
    }

    private MapVisualizer BuildGoalVisualizer(Func<WPos, float> shape)
    {
        var map = new Map();
        hints.InitPathfindMap(map);
        NavigationDecision.RasterizeGoalZones(map, [shape]);
        return new MapVisualizer(map, player.Position);
    }

    private MapVisualizer BuildPathfindingVisualizer()
    {
        if (hints.GoalZones.Count == 0 && ws.Actors.Find(player.TargetID) is var target && target != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(target, preferredDistance));
        }

        _naviCtx.Invalidate();
        _navi = NavigationDecision.Build(_naviCtx, ws.CurrentTime, hints, player, forbiddenZoneCushion: cushionSize);

        _naviTimePathfinding = _navi.PathfindTime * 1000d / Stopwatch.Frequency;
        _naviTimeRaster = _navi.RasterizeTime * 1000d / Stopwatch.Frequency;
        _naviTimeTotal = _naviTimePathfinding + _naviTimeRaster;
        return new MapVisualizer(_naviCtx.Map, player.Position);
    }
}

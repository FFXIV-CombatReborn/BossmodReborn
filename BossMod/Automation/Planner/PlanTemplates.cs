namespace BossMod.Autorotation;

public static class PlanTemplates
{
    public const float LeadTime = 2f;

    private readonly record struct Candidate(int Module, int Track, int Option, float Cooldown, MitigationCatalog.Kind Kind);

    public static StateMachineTree? BuildTree(Plan plan)
    {
        var module = BossModuleRegistry.CreateModuleForConfigPlanning(plan.Encounter);
        if (module == null)
        {
            return null;
        }
        var tree = new StateMachineTree(module.StateMachine);
        for (var i = plan.PhaseDurations.Count; i < tree.Phases.Count; ++i)
        {
            plan.PhaseDurations.Add(tree.Phases[i].Duration);
        }
        tree.ApplyTimings(plan.PhaseDurations);
        return tree;
    }

    public static IEnumerable<(float Time, StateMachineTree.Node Node)> Mechanics(StateMachineTree tree, List<int> phaseBranches)
    {
        for (var pi = 0; pi < tree.Phases.Count && pi < phaseBranches.Count; ++pi)
        {
            var phase = tree.Phases[pi];
            foreach (var node in phase.BranchNodes(phaseBranches[pi]))
            {
                if (node.Time >= phase.Duration)
                {
                    break;
                }
                yield return (phase.StartTime + node.Time, node);
            }
        }
    }

    public static int AddStarterEntries(Plan plan, StateMachineTree tree)
    {
        List<Candidate> candidates = [];
        for (var mi = 0; mi < plan.Modules.Count; ++mi)
        {
            var m = plan.Modules[mi];
            for (var ti = 0; ti < m.Definition.Configs.Count; ++ti)
            {
                if (m.Definition.Configs[ti] is not StrategyConfigTrack config)
                {
                    continue;
                }
                for (var oi = 1; oi < config.Options.Count; ++oi)
                {
                    var opt = config.Options[oi];
                    var kind = MitigationCatalog.Classify(config, oi);
                    if (kind != MitigationCatalog.Kind.None && plan.Level >= opt.MinLevel && plan.Level <= opt.MaxLevel)
                    {
                        candidates.Add(new(mi, ti, oi, Math.Max(opt.Cooldown, 1f), kind));
                    }
                }
            }
        }
        candidates.Sort((a, b) => b.Cooldown.CompareTo(a.Cooldown));

        var branches = new List<int>(new int[tree.Phases.Count]);
        Dictionary<(int, int), List<float>> uses = [];
        List<(float Start, float End, MitigationCatalog.Kind Kind)> existing = [];
        for (var mi = 0; mi < plan.Modules.Count; ++mi)
        {
            var m = plan.Modules[mi];
            for (var ti = 0; ti < m.Tracks.Count; ++ti)
            {
                if (m.Definition.Configs[ti] is not StrategyConfigTrack config)
                {
                    continue;
                }
                foreach (var e in m.Tracks[ti])
                {
                    if (e.Disabled || e.Value is not StrategyValueTrack { Option: > 0 } value || tree.Nodes.GetValueOrDefault(e.StateID) is not { } node)
                    {
                        continue;
                    }
                    var start = tree.Phases[node.PhaseID].StartTime + (node.Predecessor?.Time ?? 0) + e.TimeSinceActivation;
                    uses.GetOrAdd((mi, ti)).Add(start);
                    var kind = MitigationCatalog.Classify(config, value.Option);
                    if (kind != MitigationCatalog.Kind.None)
                    {
                        existing.Add((start, start + Math.Max(e.WindowLength, config.Options[value.Option].Effect), kind));
                    }
                }
            }
        }
        var added = 0;
        foreach (var (time, node) in Mechanics(tree, branches))
        {
            var hint = node.State.EndHint;
            if (!MitigationCatalog.Relevant(hint, plan.Class))
            {
                continue;
            }

            var phaseStart = tree.Phases[node.PhaseID].StartTime;
            var press = Math.Max(time - LeadTime, phaseStart);
            var wantPersonal = (hint & StateMachine.StateHint.Tankbuster) != 0 && plan.Class.GetRole() == Role.Tank;
            if (existing.Exists(w => w.Start <= time && time <= w.End && (wantPersonal || w.Kind == MitigationCatalog.Kind.Party)))
            {
                continue;
            }
            foreach (var c in candidates)
            {
                var kindMatches = wantPersonal ? c.Kind == MitigationCatalog.Kind.Personal : c.Kind == MitigationCatalog.Kind.Party;
                if (!kindMatches || uses.TryGetValue((c.Module, c.Track), out var used) && used.Exists(u => Math.Abs(press - u) < c.Cooldown))
                {
                    continue;
                }

                var (attach, delay) = tree.AbsoluteTimeToNodeAndDelay(press, branches);
                plan.Modules[c.Module].Tracks[c.Track].Add(new(new StrategyValueTrack() { Option = c.Option })
                {
                    StateID = attach.State.ID,
                    TimeSinceActivation = delay,
                    WindowLength = Math.Max(time - press, 0.5f)
                });
                uses.GetOrAdd((c.Module, c.Track)).Add(press);
                existing.Add((press, press + Math.Max(time - press, plan.Modules[c.Module].Definition.Configs[c.Track] is StrategyConfigTrack cfg ? cfg.Options[c.Option].Effect : 0), c.Kind));
                ++added;
                break;
            }
        }
        return added;
    }
}

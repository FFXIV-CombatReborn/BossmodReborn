namespace BossMod.Autorotation;

public static class PlanMigration
{
    public const string FormerDSRKnights = "BossMod.Endwalker.Ultimate.DSW1.DSW1";
    public const string FormerDSRThordan = "BossMod.Endwalker.Ultimate.DSW2.DSW2";
    private const int DSRKnightsPhases = 2;

    public static void Upgrade(Plan plan, string encounter)
    {
        if (!encounter.StartsWith(FormerDSRThordan, StringComparison.Ordinal))
        {
            return;
        }

        if (plan.PhaseDurations.Count > 0)
        {
            plan.PhaseDurations[0] += 3.8f;
            plan.PhaseDurations.InsertRange(0, [126.8f, 41.6f]);
        }

        foreach (var module in plan.Modules)
        {
            foreach (var track in module.Tracks)
            {
                ShiftDSRStates(track);
            }
        }
        ShiftDSRStates(plan.Targeting);
    }

    public static Plan Combine(Plan first, Plan second)
    {
        var (knights, thordan) = first.PhaseDurations.Count <= second.PhaseDurations.Count ? (first, second) : (second, first);
        var res = thordan.MakeClone();
        res.Guid = Guid.NewGuid().ToString();
        res.Name = $"{knights.Name} + {thordan.Name}";
        res.Executor = knights.Executor == thordan.Executor ? thordan.Executor : PlanExecutor.Automatic;

        var phases = Math.Min(DSRKnightsPhases, Math.Min(knights.PhaseDurations.Count, res.PhaseDurations.Count));
        for (var i = 0; i < phases; ++i)
        {
            res.PhaseDurations[i] = knights.PhaseDurations[i];
        }

        foreach (var source in knights.MakeClone().Modules)
        {
            var index = res.Modules.FindIndex(m => m.Type == source.Type);
            if (index < 0)
            {
                index = res.AddModule(source.Type, source.Definition, source.Builder);
                res.Modules[index] = source;
                continue;
            }

            var tracks = res.Modules[index].Tracks;
            for (var i = 0; i < tracks.Count; ++i)
            {
                tracks[i].InsertRange(0, source.Tracks[i]);
            }
        }
        res.Targeting.InsertRange(0, knights.Targeting);
        return res;
    }

    private static void ShiftDSRStates(List<Plan.Entry> entries)
    {
        foreach (ref var entry in entries.AsSpan())
        {
            entry.StateID += entry.StateID >> 24 == 1u ? 0x01010000u : 0x01000000u;
        }
    }
}

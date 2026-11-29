using BossMod.Endwalker.Ultimate.DSW2;

// Run without Dalamud: dotnet run --project Tests/DSW2.NAUR
static class Program
{
    private static readonly Vector2 _center = new(100, 100);
    private static int _cases;
    private static int _checks;

    private static void Check(bool condition, string message)
    {
        ++_checks;
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static Vector2 Rotate(Vector2 p, int rotation) => rotation switch
    {
        1 => new(-p.Y, p.X),
        2 => -p,
        3 => new(p.Y, -p.X),
        _ => p
    };

    private static void Main()
    {
        for (var mask = 0; mask < 256; ++mask)
        {
            if (BitOperations.PopCount((uint)mask) != 4)
                continue;
            for (var rotation = 0; rotation < 4; ++rotation)
                for (var swap = 0; swap < 2; ++swap)
                    for (var triangle = 0; triangle < 4; ++triangle)
                        for (var square = 0; square < 4; ++square)
                            if (triangle != square)
                                NormalAssignments(mask, rotation, swap != 0, triangle, square);
        }
        BlockedCrossAxis();
        ChangedCircleBait();
        Console.WriteLine($"PASS: {_cases} NAUR configurations, {_checks} assertions.");
    }

    private static void NormalAssignments(int mask, int rotation, bool swap, int triangle, int square)
    {
        ++_cases;
        var doomed = Enumerable.Range(0, 8).Where(i => (mask & (1 << i)) != 0).ToArray();
        var clean = Enumerable.Range(0, 8).Except(doomed).ToArray();
        Vector2 World(Vector2 p) => _center + Rotate(p, rotation);
        Vector2[] anchors = [new(-6, 0), new(-2, 2), new(2, 2), new(6, 0)];
        Vector2[] puddles = [new(-19.8f, 0), new(-12, 16), new(12, 16), new(19.8f, 0)];
        puddles = puddles.Select(World).ToArray();
        var shapes = new int[8];
        shapes[doomed[0]] = shapes[doomed[3]] = 1;
        shapes[doomed[1]] = swap ? 2 : 3;
        shapes[doomed[2]] = swap ? 3 : 2;
        foreach (var i in clean)
            shapes[i] = 4;
        shapes[clean[triangle]] = 2;
        shapes[clean[square]] = 3;
        var players = Enumerable.Range(0, 8).Select(i =>
        {
            var rank = Array.IndexOf(doomed, i);
            var direction = rank >= 0 ? Rotate(anchors[rank], rotation) : Vector2.Zero;
            return new NaurHeavensflameRecovery.Player((ulong)i + 1, _center + direction, direction, rank >= 0, shapes[i]);
        }).ToArray();
        var north = Rotate(new(0, -1), rotation);
        var result = NaurHeavensflameRecovery.Solve(players, puddles, north);
        var reversed = NaurHeavensflameRecovery.Solve(players.Reverse().ToArray(), puddles.Reverse().ToArray(), north);
        for (var i = 0; i < 8; ++i)
        {
            var goal = result[players[i].ID].Position;
            var partner = Array.FindIndex(players, p => p.ID != players[i].ID && p.Shape == shapes[i]);
            var rank = Array.IndexOf(doomed, i);
            if (rank >= 0)
                Check(Vector2.Distance(goal, puddles[rank]) < .001f, "Doom must keep its planted cleanse");
            else if (players[partner].Doom)
            {
                var opposite = _center - Vector2.Normalize(puddles[Array.IndexOf(doomed, partner)] - _center) * 19.5f;
                Check(Vector2.Distance(goal, opposite) < .001f, "Clean partner must take the opposite end");
            }
            else
                Check(MathF.Abs(Vector2.Dot(goal - _center, new(-north.Y, north.X))) < .001f, "Cross pair must stay on the exact NAUR N/S axis");
            Check(result[players[i].ID].Warning.Length == 0, "Normal assignments must not warn about recovery");
            Check(Vector2.Distance(goal, reversed[players[i].ID].Position) < .001f, "Enumeration order must not change assignments");
            for (var j = i + 1; j < 8; ++j)
                Check(Vector2.Distance(goal, result[players[j].ID].Position) >= (shapes[i] == shapes[j] ? 32 : 10), "Chain or spread separation failed");
        }
        var landed = players.Select(p => p with { Position = result[p.ID].Position, Direction = Vector2.Zero, Doom = false }).ToArray();
        var locked = NaurHeavensflameRecovery.Solve(landed, puddles, north, result, true);
        foreach (var p in landed)
            Check(locked[p.ID].Position == result[p.ID].Position, "Cleansing must not reshuffle knockback destinations");
    }

    private static void BlockedCrossAxis()
    {
        NaurHeavensflameRecovery.Player[] players =
        [
            new(1, new(100, 97), new(0, -1), true, 1),
            new(2, _center, Vector2.Zero, false, 4),
            new(3, _center, Vector2.Zero, false, 4)
        ];
        var result = NaurHeavensflameRecovery.Solve(players, [new(100, 80)], new(0, -1));
        Check(Vector2.Distance(result[2].Position, result[3].Position) >= 32, "Recovery pair must still break its chain");
        foreach (var id in new ulong[] { 2, 3 })
            Check(Vector2.Distance(result[id].Position, result[1].Position) >= 10, "Displaced cleanse must trigger recovery instead of overlap");
    }

    private static void ChangedCircleBait()
    {
        // Anonymous regression: a different Doom baits circle than its original
        // conga rank predicts. The clean square must follow its actual partner.
        Vector2[] positions = [new(102.56f, 98.62f), new(101.48f, 105.21f), new(100.43f, 97.82f), new(98.19f, 99.2f),
            new(100.39f, 106.95f), new(98.1f, 97.89f), new(97.12f, 100.14f), new(98, 101.51f)];
        int[] shapes = [4, 3, 4, 3, 1, 1, 2, 2];
        Vector2[] puddles = [new(99.87f, 79.698f), new(101.732f, 120.073f), new(83.848f, 112.016f), new(83.36f, 88.914f)];
        var players = positions.Select((p, i) => new NaurHeavensflameRecovery.Player((ulong)i + 1, p, p - _center, i is 3 or 4 or 5 or 7, shapes[i])).ToArray();
        var result = NaurHeavensflameRecovery.Solve(players, puddles, new(1, 0));
        Check(result[4].Position == puddles[3], "Doom square keeps northwest cleanse");
        Check(result[6].Position == puddles[0], "Circle bait takes north cleanse");
        Check(result[5].Position == puddles[1], "Other circle keeps south cleanse");
        Check(Vector2.Distance(result[2].Position, _center - Vector2.Normalize(puddles[3] - _center) * 19.5f) < .001f, "Clean square takes southeast, not south");
        for (var i = 0; i < players.Length; ++i)
            for (var j = i + 1; j < players.Length; ++j)
                Check(Vector2.Distance(result[players[i].ID].Position, result[players[j].ID].Position) >= (shapes[i] == shapes[j] ? 32 : 10), "Changed circle bait must not overlap spreads or short chains");
    }
}

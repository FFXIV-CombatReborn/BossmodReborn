namespace BossMod.Endwalker.Ultimate.DSW2;

// Recovery uses the surviving pairs and real cleanses, including displaced or missing baits.
public static class NaurHeavensflameRecovery
{
    public readonly record struct Player(ulong ID, Vector2 Position, Vector2 Direction, bool Doom, int Shape, ulong Partner = 0);
    public readonly record struct Destination(Vector2 Position, bool Cleanse, string Warning);
    private static readonly Vector2 _center = new(100, 100);
    private const float _radius = 19.5f;

    public static Dictionary<ulong, Destination> Solve(Player[] players, Vector2[] puddles, Vector2 north,
        IReadOnlyDictionary<ulong, Destination>? previous = null, bool lockPositions = false)
    {
        var partyList = new List<Player>(players.Length);
        var seen = new HashSet<ulong>();
        for (var i = 0; i < players.Length; ++i)
        {
            var p = players[i];
            if (p.ID != 0 && seen.Add(p.ID))
            {
                partyList.Add(p);
            }
        }
        partyList.Sort(static (a, b) => a.ID.CompareTo(b.ID));
        if (partyList.Count > 8)
        {
            partyList.RemoveRange(8, partyList.Count - 8);
        }

        var party = partyList.ToArray();
        var count = party.Length;
        var result = new Dictionary<ulong, Destination>();
        if (count == 0)
        {
            return result;
        }

        north = Unit(north, new(0, -1));
        var east = new Vector2(-north.Y, north.X);
        var cleanses = new List<Vector2>();
        var sortedPuddles = new List<Vector2>(puddles.Length);
        for (var i = 0; i < puddles.Length; ++i)
        {
            if (Finite(puddles[i]))
            {
                sortedPuddles.Add(puddles[i]);
            }
        }
        sortedPuddles.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        foreach (var p in sortedPuddles)
        {
            if (Vector2.Distance(p, _center) is not (> 14 and < 21))
            {
                continue;
            }

            var farFromAll = true;
            for (var j = 0; j < cleanses.Count; ++j)
            {
                if (Vector2.Distance(cleanses[j], p) <= 0.75f)
                {
                    farFromAll = false;
                    break;
                }
            }
            if (farFromAll)
            {
                cleanses.Add(p);
            }
        }

        var goals = new Vector2?[count];
        var directions = new Vector2[count];
        var partners = new int[count];
        var hasCleanse = new bool[count];
        for (var i = 0; i < count; ++i)
        {
            // Once knockback starts, another player's cleanse or death must not move this landing spot.
            if (lockPositions && previous != null && previous.TryGetValue(party[i].ID, out var old))
            {
                goals[i] = old.Position;
                hasCleanse[i] = old.Cleanse;
            }
            directions[i] = Unit(party[i].Direction, Unit(party[i].Position - _center, Rotate(north, i * MathF.Tau / count)));
            var p = party[i];
            partners[i] = p.Partner != 0 && p.Partner != p.ID ? Array.FindIndex(party, other => other.ID == p.Partner) :
                p.Shape != 0 && CountShape(party, p.Shape) == 2 ? Array.FindIndex(party, other => other.ID != p.ID && other.Shape == p.Shape) : -1;
        }

        // Assign each available cleanse at most once before falling back to a shared cleanse.
        var doomList = new List<int>(count);
        for (var i = 0; i < count; ++i)
        {
            if (party[i].Doom && goals[i] == null)
            {
                doomList.Add(i);
            }
        }
        var dooms = doomList.ToArray();
        var chosen = new int[dooms.Length];
        Array.Fill(chosen, -1);
        var best = (int[])chosen.Clone();
        var used = new bool[cleanses.Count];
        var available = 0;
        for (var j = 0; j < cleanses.Count; ++j)
        {
            var c = cleanses[j];
            for (var i = 0; i < count; ++i)
            {
                if (hasCleanse[i] && goals[i] is { } goal && Vector2.Distance(c, goal) < 0.75f)
                {
                    used[j] = true;
                    break;
                }
            }
            if (!used[j])
            {
                ++available;
            }
        }
        var bestCost = float.MaxValue;
        void Match(int depth, int matched, float cost)
        {
            if (cost >= bestCost)
            {
                return;
            }

            if (depth == dooms.Length)
            {
                if (matched == Math.Min(dooms.Length, available))
                {
                    bestCost = cost;
                    chosen.CopyTo(best, 0);
                }
                return;
            }
            var slot = dooms[depth];
            for (var j = 0; j < cleanses.Count; ++j)
            {
                if (used[j])
                {
                    continue;
                }

                var extra = 20 * (1 - Vector2.Dot(directions[slot], Unit(cleanses[j] - _center, north)));
                for (var k = 0; k < depth; ++k)
                {
                    if (chosen[k] < 0)
                    {
                        continue;
                    }

                    var distance = Vector2.Distance(cleanses[j], cleanses[chosen[k]]);
                    extra += Shortfall(distance, 10) * 4;
                    if (partners[slot] == dooms[k])
                    {
                        extra += Shortfall(distance, 32) * 2;
                    }
                }
                used[j] = true;
                chosen[depth] = j;
                Match(depth + 1, matched + 1, cost + extra);
                used[j] = false;
            }
            if (dooms.Length - depth > Math.Min(dooms.Length, available) - matched)
            {
                chosen[depth] = -1;
                Match(depth + 1, matched, cost + 1000);
            }
        }
        Match(0, 0, 0);
        for (var i = 0; i < dooms.Length; ++i)
        {
            var slot = dooms[i];
            if (best[i] >= 0)
            {
                goals[slot] = cleanses[best[i]];
                hasCleanse[slot] = true;
            }
            else if (cleanses.Count > 0)
            {
                var target = _center + directions[slot] * _radius;
                var closest = cleanses[0];
                var closestDistSq = Vector2.DistanceSquared(closest, target);
                for (var j = 1; j < cleanses.Count; ++j)
                {
                    var distSq = Vector2.DistanceSquared(cleanses[j], target);
                    if (distSq < closestDistSq)
                    {
                        closestDistSq = distSq;
                        closest = cleanses[j];
                    }
                }
                goals[slot] = closest;
                hasCleanse[slot] = true;
            }
        }

        // A clean partner goes opposite the assigned Doom, not opposite a moving party member.
        for (var i = 0; i < count; ++i)
        {
            if (goals[i] == null && !party[i].Doom && partners[i] is var partner && partner >= 0 && party[partner].Doom && goals[partner] is { } anchor)
            {
                goals[i] = _center - Unit(anchor - _center, north) * _radius;
            }
        }

        float ClearanceCost(Vector2 p, int except)
        {
            var cost = 0f;
            for (var i = 0; i < count; ++i)
            {
                if (i != except && goals[i] is { } goal)
                {
                    cost += Shortfall(Vector2.Distance(p, goal), 10.5f) * 200;
                }
            }

            return cost;
        }
        // Choose both ends together. Two players on the same side must not both be told to cross.
        for (var i = 0; i < count; ++i)
        {
            var partner = partners[i];
            if (goals[i] != null || partner < 0 || goals[partner] != null)
            {
                continue;
            }

            var axis = party[i].Shape switch
            {
                1 => east,
                2 => Unit(east * 12 - north * 16, north),
                3 => Unit(-east * 12 - north * 16, north),
                _ => north
            };
            var direction = axis;
            var score = float.MaxValue;
            // Keep the NAUR axis whenever both ends are clear. Movement preferences
            // choose which player takes each end, not a different knockback angle.
            var keepAxis = ClearanceCost(_center + axis * _radius, i) == 0 && ClearanceCost(_center - axis * _radius, partner) == 0;
            for (var angle = 0; angle < (keepAxis ? 2 : 72); ++angle)
            {
                var candidate = keepAxis ? (angle == 0 ? axis : -axis) : Rotate(axis, angle * MathF.Tau / 72);
                var a = _center + candidate * _radius;
                var b = _center - candidate * _radius;
                var cost = ClearanceCost(a, i) + ClearanceCost(b, partner)
                    + 10 * (2 - Vector2.Dot(candidate, directions[i]) + Vector2.Dot(candidate, directions[partner]))
                    + 3 * (1 - MathF.Abs(Vector2.Dot(candidate, axis)));
                if (cost < score - 0.0001f)
                {
                    score = cost;
                    direction = candidate;
                }
            }
            goals[i] = _center + direction * _radius;
            goals[partner] = _center - direction * _radius;
        }
        // Unpaired survivors and unknown shapes still receive a spread sector.
        for (var i = 0; i < count; ++i)
        {
            if (goals[i] != null)
            {
                continue;
            }

            var target = _center + directions[i] * _radius;
            var score = float.MaxValue;
            for (var angle = 0; angle < 72; ++angle)
            {
                var direction = Rotate(directions[i], angle * MathF.Tau / 72);
                var candidate = _center + direction * _radius;
                var cost = ClearanceCost(candidate, i) + 10 * (1 - Vector2.Dot(direction, directions[i]));
                if (cost < score - 0.0001f)
                {
                    score = cost;
                    target = candidate;
                }
            }
            goals[i] = target;
        }
        for (var i = 0; i < count; ++i)
        {
            var goal = goals[i]!.Value;
            var warnings = new List<string>();
            if (party[i].Doom && !hasCleanse[i])
            {
                warnings.Add("No cleanse seen: Doom still needs a puddle");
            }

            if (party[i].Shape == 0)
            {
                warnings.Add("Shape unknown: use this spread sector");
            }
            else if (partners[i] < 0)
            {
                warnings.Add("No live partner: extra hits may occur");
            }

            for (var j = 0; j < count; ++j)
            {
                if (j != i && Vector2.Distance(goal, goals[j]!.Value) < 10)
                {
                    warnings.Add("Spread conflict: overlap may be unavoidable");
                    break;
                }
            }
            if (partners[i] >= 0 && Vector2.Distance(goal, goals[partners[i]]!.Value) < 32)
            {
                warnings.Add("Chain may not break: separate after cleansing");
            }

            result[party[i].ID] = new(goal, hasCleanse[i], string.Join(". ", warnings));
        }
        return result;
    }

    private static int CountShape(Player[] party, int shape)
    {
        var n = 0;
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].Shape == shape)
            {
                ++n;
            }
        }
        return n;
    }

    private static float Shortfall(float distance, float required) => MathF.Pow(MathF.Max(0, required - distance), 2);
    private static bool Finite(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y);
    private static Vector2 Unit(Vector2 value, Vector2 fallback) => Finite(value) && value.LengthSquared() > 0.0001f ? Vector2.Normalize(value) : fallback;
    private static Vector2 Rotate(Vector2 value, float angle) => new(value.X * MathF.Cos(angle) - value.Y * MathF.Sin(angle), value.X * MathF.Sin(angle) + value.Y * MathF.Cos(angle));
}

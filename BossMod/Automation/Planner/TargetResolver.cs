namespace BossMod.Autorotation;

public sealed class TargetResolver(WorldState ws, AIHints hints, BossModuleManager bmm, Func<int> playerSlot)
{
    private static readonly PartyRolesConfig _prc = Service.Config.Get<PartyRolesConfig>();

    private WorldState WorldState => ws;
    private AIHints Hints => hints;
    private BossModuleManager Bossmods => bmm;
    private int PlayerSlot => playerSlot();
    private Actor? Player => ws.Party[PlayerSlot];

    public Actor? ResolveTargetOverride(StrategyTarget strategy, int param) => strategy switch
    {
        StrategyTarget.Self => Player,
        StrategyTarget.PartyByAssignment => _prc.SlotsPerAssignment(WorldState.Party) is var spa && param < spa.Length ? WorldState.Party[spa[param]] : null,
        StrategyTarget.PartyWithLowestHP => ResolvePartyWithLowestHP((StrategyPartyFiltering)param),
        StrategyTarget.EnemyWithHighestPriority => ResolvePriorityEnemy((StrategyEnemySelection)param),
        StrategyTarget.EnemyByOID => ResolveEnemyByOID((uint)param),
        _ => null
    };

    public IEnumerable<Actor> ResolvePartyMembers(StrategyTarget strategy, int param) => strategy switch
    {
        StrategyTarget.Self or StrategyTarget.PartyByAssignment or StrategyTarget.PartyWithLowestHP => ResolveTargetOverride(strategy, param) is { } tar ? [tar] : [],
        StrategyTarget.PartyByFilter => FilteredPartyMembers((StrategyPartyFiltering)param),
        StrategyTarget.Automatic => WorldState.Party.WithoutSlot(),
        _ => []
    };

    public WPos ResolveTargetLocation(StrategyTarget strategy, int param, float off1, float off2) => strategy switch
    {
        StrategyTarget.PointAbsolute => new(off1, off2),
        StrategyTarget.PointWaymark => WorldState.Waymarks[(Waymark)param] is var wm && wm != null ? new WPos(wm.Value.XZ()) + off1 * off2.Degrees().ToDirection() : default,
        StrategyTarget.PointCenter or StrategyTarget.Automatic => (Bossmods.ActiveModule?.Center + off1 * off2.Degrees().ToDirection()) ?? Player?.Position ?? default,
        _ => (ResolveTargetOverride(strategy, param)?.Position + off1 * off2.Degrees().ToDirection()) ?? Player?.Position ?? default,
    };

    private Actor? ResolvePartyWithLowestHP(StrategyPartyFiltering filter)
    {
        var fullMask = new BitMask(~0ul);
        var allowedMask = fullMask;
        if ((filter & StrategyPartyFiltering.IncludeSelf) == 0)
        {
            allowedMask.Clear(PlayerSlot);
        }
        if ((filter & StrategyPartyFiltering.ExcludeNoPredictedDamage) != 0)
        {
            var predictedDamage = default(BitMask);
            var predicteddamage = Hints.PredictedDamage;
            var count = predicteddamage.Count;
            for (var i = 0; i < count; ++i)
            {
                var prediction = predicteddamage[i];
                predictedDamage |= prediction.Players;
            }
            allowedMask &= predictedDamage;
        }

        if (allowedMask.None())
        {
            return null;
        }

        Actor? best = null;
        var bestHP = uint.MaxValue;
        for (var slot = 0; slot < PartyState.MaxAllies; ++slot)
        {
            var player = allowedMask[slot] ? WorldState.Party[slot] : null;
            if (player == null || player.IsDead)
            {
                continue;
            }

            var excluded = player.Role switch
            {
                Role.Tank => (filter & StrategyPartyFiltering.ExcludeTanks) != 0,
                Role.Healer => (filter & StrategyPartyFiltering.ExcludeHealers) != 0,
                Role.Melee => (filter & StrategyPartyFiltering.ExcludeMelee) != 0,
                Role.Ranged => (filter & StrategyPartyFiltering.ExcludeRanged) != 0,
                _ => false,
            };
            if (excluded || best != null && player.HPMP.CurHP >= bestHP)
            {
                continue;
            }

            best = player;
            bestHP = player.HPMP.CurHP;
        }
        return best;
    }

    private Actor? ResolvePriorityEnemy(StrategyEnemySelection criterion)
    {
        var player = Player;
        AIHints.Enemy? best = null;
        var bestRating = default(float);
        var priorityTargets = Hints.PriorityTargetsSpan;
        var len = priorityTargets.Length;
        for (var i = 0; i < len; ++i)
        {
            var enemy = priorityTargets[i];
            var rating = criterion switch
            {
                StrategyEnemySelection.Closest => player != null ? -player.DistanceToHitbox(enemy.Actor) : 0f,
                StrategyEnemySelection.LowestCurHP => -enemy.Actor.HPMP.CurHP,
                StrategyEnemySelection.HighestCurHP => enemy.Actor.HPMP.CurHP,
                StrategyEnemySelection.LowestMaxHP => -enemy.Actor.HPMP.MaxHP,
                StrategyEnemySelection.HighestMaxHP => enemy.Actor.HPMP.MaxHP,
                _ => 0f
            };
            if (best == null || rating.CompareTo(bestRating) > 0)
            {
                best = enemy;
                bestRating = rating;
            }
        }
        return best?.Actor;
    }

    private Actor? ResolveEnemyByOID(uint oid)
    {
        var player = Player;
        if (player == null || oid == 0u)
        {
            return null;
        }

        Actor? best = null;
        var bestDistanceSq = float.MaxValue;
        var targets = Hints.PotentialTargets;
        var count = targets.Count;
        for (var i = 0; i < count; ++i)
        {
            var enemy = targets[i];
            if (enemy.Actor.OID != oid)
            {
                continue;
            }

            var distanceSq = (enemy.Actor.Position - player.Position).LengthSq();
            if (best == null || distanceSq.CompareTo(bestDistanceSq) < 0f)
            {
                best = enemy.Actor;
                bestDistanceSq = distanceSq;
            }
        }
        return best;
    }

    private IEnumerable<Actor> FilteredPartyMembers(StrategyPartyFiltering filter)
    {
        var fullMask = new BitMask(~0ul);
        var allowedMask = fullMask;
        if ((filter & StrategyPartyFiltering.IncludeSelf) == 0)
        {
            allowedMask.Clear(PlayerSlot);
        }

        if ((filter & StrategyPartyFiltering.ExcludeNoPredictedDamage) != 0)
        {
            var predictedDamage = default(BitMask);
            var predicted = Hints.PredictedDamage;
            var count = predicted.Count;
            for (var i = 0; i < count; ++i)
            {
                predictedDamage |= predicted[i].Players;
            }
            allowedMask &= predictedDamage;
        }

        if (allowedMask.None())
        {
            return [];
        }

        var party = WorldState.Party.WithSlot();
        var result = new List<Actor>(party.Length);
        for (var i = 0; i < party.Length; ++i)
        {
            var (slot, p) = party[i];
            if (!allowedMask[slot])
            {
                continue;
            }
            var allowed = p.Role switch
            {
                Role.Tank => (filter & StrategyPartyFiltering.ExcludeTanks) == 0,
                Role.Healer => (filter & StrategyPartyFiltering.ExcludeHealers) == 0,
                Role.Melee => (filter & StrategyPartyFiltering.ExcludeMelee) == 0,
                Role.Ranged => (filter & StrategyPartyFiltering.ExcludeRanged) == 0,
                _ => true,
            };
            if (allowed)
            {
                result.Add(p);
            }
        }
        return result;
    }
}

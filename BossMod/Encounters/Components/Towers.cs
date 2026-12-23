namespace BossMod.Components;

public class GenericTowers(BossModule module, uint aid = default, bool prioritizeInsufficient = false, AIHints.PredictedDamageType damageType = AIHints.PredictedDamageType.Raidwide) : CastCounter(module, aid)
{
    public struct Tower
    {
        public Tower(WPos position, float radius, int minSoakers = 1, int maxSoakers = 1, BitMask forbiddenSoakers = default, DateTime activation = default, ulong actorID = default,
        ShapeDistance? shapeDistance = null, ShapeDistance? invertedShapeDistance = null, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false)
        {
            var shape = new AOEShapeCircle(radius);
            this = new(position, shape, minSoakers, maxSoakers, forbiddenSoakers, activation, default, actorID,
                shapeDistance ?? shape.Distance(position, default), invertedShapeDistance ?? shape.InvertedDistance(position, default), arenaProjectionLayer, restrictToArenaProjectionLayer);
        }

        public Tower(WPos position, AOEShape shape, int minSoakers = 1, int maxSoakers = 1, BitMask forbiddenSoakers = default, DateTime activation = default, Angle rotation = default,
            ulong actorID = default, ShapeDistance? shapeDistance = null, ShapeDistance? invertedShapeDistance = null, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false)
        {
            Position = position;
            Rotation = rotation;
            Shape = shape;
            MinSoakers = minSoakers;
            MaxSoakers = maxSoakers;
            ForbiddenSoakers = forbiddenSoakers;
            Activation = activation;
            ActorID = actorID;
            ShapeDistance = shapeDistance;
            InvertedShapeDistance = invertedShapeDistance;
            ArenaProjectionLayer = arenaProjectionLayer;
            RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
        }

        public WPos Position;
        public Angle Rotation;
        public AOEShape Shape;
        public int MinSoakers;
        public int MaxSoakers;
        public BitMask ForbiddenSoakers;
        public DateTime Activation;
        public ulong ActorID;
        public ShapeDistance? ShapeDistance;
        public ShapeDistance? InvertedShapeDistance;
        public int? ArenaProjectionLayer;
        public bool? RestrictToArenaProjectionLayer;

        public readonly bool IsInside(WPos pos) => Shape.Check(pos, Position, Rotation);
        public readonly bool IsInside(Actor actor) => IsInside(actor.Position);

        public readonly int NumInside(BossModule module)
        {
            var count = 0;
            var raid = module.Raid;
            for (var i = 0; i < PartyState.MaxAllies; ++i)
            {
                var actor = raid[i];
                if (actor != null && !actor.IsDead
                    && !ForbiddenSoakers[i]
                    && module.ActorMatchesArenaProjectionLayer(actor, ArenaProjectionLayer, RestrictToArenaProjectionLayer)
                    && Shape.Check(actor.Position, Position, Rotation))
                {
                    ++count;
                }
            }
            return count;
        }

        public readonly bool CorrectAmountInside(BossModule module) => NumInside(module) is var count && count >= MinSoakers && count <= MaxSoakers;
        public readonly bool InsufficientAmountInside(BossModule module) => NumInside(module) is var count && count < MaxSoakers;
    }

    public List<Tower> Towers = [];
    public readonly bool PrioritizeInsufficient = prioritizeInsufficient; // give priority to towers with more than 0 but less than min soakers
    public readonly AIHints.PredictedDamageType DamageType = damageType;
    public bool EnableHints = true;

    public virtual ReadOnlySpan<Tower> ActiveTowers(int slot, Actor actor) => CollectionsMarshal.AsSpan(Towers);

    protected bool TowerAppliesToArenaProjectionLayer(Actor actor, in Tower tower)
        => ArenaProjectionLayerParticipantApplies(actor, tower.ArenaProjectionLayer, tower.RestrictToArenaProjectionLayer);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!EnableHints)
        {
            return;
        }
        var towers = ActiveTowers(slot, actor);
        var len = towers.Length;
        if (len == 0)
        {
            return;
        }
        var gtfoFromTower = false;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!TowerAppliesToArenaProjectionLayer(actor, t))
            {
                continue;
            }
            if (t.ForbiddenSoakers[slot] && t.IsInside(actor))
            {
                gtfoFromTower = true;
                break;
            }
        }

        if (gtfoFromTower)
        {
            hints.Add("GTFO from tower!");
        }
        else // Find index of a tower that is not forbidden and the actor is inside
        {
            var soakedIndex = -1;
            for (var i = 0; i < len; ++i)
            {

                ref readonly var t = ref towers[i];
                if (!TowerAppliesToArenaProjectionLayer(actor, t))
                {
                    continue;
                }
                if (!t.ForbiddenSoakers[slot] && t.IsInside(actor))
                {
                    soakedIndex = i;
                    break;
                }
            }

            if (soakedIndex >= 0) // If a suitable tower is found
            {
                ref readonly var t = ref towers[soakedIndex];
                var count2 = t.NumInside(Module);
                if (count2 < t.MinSoakers)
                {
                    hints.Add("Too few soakers in the tower!");
                }
                else if (count2 > t.MaxSoakers)
                {
                    hints.Add("Too many soakers in the tower!");
                }
                else
                {
                    hints.Add("Soak the tower!", false);
                }
            }
            else // Check if any tower has insufficient soakers
            {
                var insufficientSoakers = false;
                for (var i = 0; i < len; ++i)
                {
                    ref readonly var t = ref towers[i];
                    if (!TowerAppliesToArenaProjectionLayer(actor, t))
                    {
                        continue;
                    }
                    if (!t.ForbiddenSoakers[slot] && t.InsufficientAmountInside(Module))
                    {
                        insufficientSoakers = true;
                        break;
                    }
                }
                if (insufficientSoakers)
                {
                    hints.Add("Soak the tower!");
                }
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var towers = ActiveTowers(pcSlot, pc);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[pcSlot])
            {
                continue;
            }
            var isInside = t.IsInside(pc);
            var numInside = t.NumInside(Module);
            var safe = numInside < t.MaxSoakers || isInside && numInside <= t.MaxSoakers;
            if (safe)
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Outline(Arena, t.Position, t.Rotation, Colors.Safe, 2f);
                }
            }
            else if (isInside && numInside > t.MaxSoakers) // player is inside but tower has more players than needed
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Outline(Arena, t.Position, t.Rotation, default, 2f);
                }
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var towers = ActiveTowers(pcSlot, pc);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[pcSlot] || !t.IsInside(pc) && t.NumInside(Module) >= t.MaxSoakers)
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Draw(Arena, t.Position, t.Rotation);
                }
                continue;
            }
        }
    }

    // default tower styling
    public static void DrawTower(MiniArena arena, ref Tower tower, bool safe)
    {
        using (arena.WorldProjectionLayer(tower.ArenaProjectionLayer, tower.RestrictToArenaProjectionLayer))
        {
            tower.Shape.Outline(arena, tower.Position, tower.Rotation, safe ? Colors.Safe : default, 2f);
        }
    }
    public static void DrawTower(MiniArena arena, WPos pos, float radius, bool safe) => arena.ZoneCircleOutline(pos, radius, safe ? Colors.Safe : default, 2f);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!EnableHints)
        {
            return;
        }
        var towers = ActiveTowers(slot, actor);
        var len = towers.Length;
        if (len == 0)
        {
            return;
        }

        var firstActivation = DateTime.MaxValue;
        var haveApplicableTower = false;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var tower = ref towers[i];
            if (TowerAppliesToArenaProjectionLayer(actor, tower))
            {
                haveApplicableTower = true;
                firstActivation = firstActivation < tower.Activation ? firstActivation : tower.Activation;
            }
        }
        if (!haveApplicableTower)
        {
            return;
        }

        var towerNumInside = len <= 64 ? stackalloc int[len] : new int[len];
        var towerIsInside = len <= 64 ? stackalloc bool[len] : new bool[len];
        var towerApplicable = len <= 64 ? stackalloc bool[len] : new bool[len];
        for (var i = 0; i < len; ++i)
        {
            ref readonly var t = ref towers[i];
            if (TowerAppliesToArenaProjectionLayer(actor, t))
            {
                towerApplicable[i] = true;
                towerNumInside[i] = t.NumInside(Module);
                towerIsInside[i] = t.IsInside(actor);
            }
        }

        var forbiddenInverted = new List<ShapeDistance>(len);
        var forbiddenInvertedLayer = -2;
        var forbidden = new List<(ShapeDistance Shape, int? Layer)>(len);

        if (PrioritizeInsufficient)
        {
            Tower? mostRelevantTower = null;
            var mostRelevantNumInside = 0;
            var pos = actor.Position;
            for (var i = 0; i < len; ++i)
            {
                if (!towerApplicable[i])
                {
                    continue;
                }
                ref readonly var t = ref towers[i];
                if (t.ForbiddenSoakers[slot])
                {
                    continue;
                }
                var numInside = towerNumInside[i];
                var max = t.MaxSoakers;
                if (numInside == 0 || numInside > max || numInside == max && !towerIsInside[i] || numInside == 1 && towerIsInside[i])
                {
                    continue;
                }

                if (mostRelevantTower == null || numInside >= mostRelevantNumInside
                    && (t.Position - pos).LengthSq() < (mostRelevantTower.Value.Position - pos).LengthSq())
                {
                    mostRelevantTower = t;
                    mostRelevantNumInside = numInside;
                }
            }
            if (mostRelevantTower is Tower tow)
            {
                ref var to = ref tow;
                forbiddenInverted.Add(to.InvertedShapeDistance ?? to.Shape.InvertedDistance(to.Position, to.Rotation));
                forbiddenInvertedLayer = ArenaProjectionLayerForAI(to.ArenaProjectionLayer, to.RestrictToArenaProjectionLayer) ?? -1;
            }
        }
        var inTower = false;
        for (var i = 0; i < len; ++i)
        {
            if (!towerApplicable[i])
            {
                continue;
            }
            ref readonly var t = ref towers[i];
            var numInside = towerNumInside[i];
            if (towerIsInside[i] && !t.ForbiddenSoakers[slot] && numInside >= t.MinSoakers && numInside <= t.MaxSoakers)
            {
                inTower = true;
                break;
            }
        }

        var missingSoakers = !inTower;
        if (missingSoakers)
        {
            for (var i = 0; i < len; ++i)
            {
                if (!towerApplicable[i])
                {
                    continue;
                }
                if (towerNumInside[i] < towers[i].MaxSoakers)
                {
                    missingSoakers = true;
                    break;
                }
            }
        }
        if (forbiddenInverted.Count == 0)
        {
            for (var i = 0; i < len; ++i)
            {
                if (!towerApplicable[i])
                {
                    continue;
                }
                ref readonly var t = ref towers[i];
                var isInside = towerIsInside[i];
                var numInside = towerNumInside[i];
                var max = t.MaxSoakers;
                var correctAmount = numInside >= t.MinSoakers && numInside <= max;
                var forbiddenSlot = t.ForbiddenSoakers[slot];
                if (!forbiddenSlot && (numInside < max || isInside && correctAmount))
                {
                    forbiddenInverted.Add(t.InvertedShapeDistance ?? t.Shape.InvertedDistance(t.Position, t.Rotation));
                    var layer = ArenaProjectionLayerForAI(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer) ?? -1;
                    forbiddenInvertedLayer = forbiddenInvertedLayer == -2 || forbiddenInvertedLayer == layer ? layer : -1;
                }
                else if (forbiddenSlot || numInside > max || !isInside && correctAmount)
                {
                    forbidden.Add((t.ShapeDistance ?? t.Shape.Distance(t.Position, t.Rotation), ArenaProjectionLayerForAI(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer)));
                }
            }
        }
        var fcount = forbidden.Count;
        if ((fcount == 0 || inTower || missingSoakers) && forbiddenInverted.Count != 0)
        {
            hints.AddForbiddenZone(new SDIntersection([.. forbiddenInverted]), firstActivation,
                arenaProjectionLayer: forbiddenInvertedLayer >= 0 ? forbiddenInvertedLayer : null);
        }
        else if (fcount != 0 && !inTower)
        {
            for (var i = 0; i < fcount; ++i)
            {
                hints.AddForbiddenZone(forbidden[i].Shape, firstActivation, arenaProjectionLayer: forbidden[i].Layer);
            }
        }

        BitMask mask = default;
        var raid = Module.Raid;
        for (var i = 0; i < len; ++i)
        {
            if (!towerApplicable[i])
            {
                continue;
            }
            ref readonly var t = ref towers[i];
            for (var j = 0; j < PartyState.MaxAllies; ++j)
            {
                var p = raid[j];
                if (p != null && !p.IsDead
                    && !t.ForbiddenSoakers[j]
                    && Module.ActorMatchesArenaProjectionLayer(p, t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer)
                    && t.IsInside(p))
                {
                    mask.Set(j);
                }
            }
        }
        hints.AddPredictedDamage(mask, firstActivation, DamageType);
    }
}

public class CastTowers(BossModule module, uint aid, float radius, int minSoakers = 1, int maxSoakers = 1, AIHints.PredictedDamageType damageType = AIHints.PredictedDamageType.Raidwide, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : GenericTowers(module, aid, damageType: damageType)
{
    public int? ArenaProjectionLayer = arenaProjectionLayer;
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    public readonly float Radius = radius;
    public readonly int MinSoakers = minSoakers;
    public readonly int MaxSoakers = maxSoakers;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Towers.Add(new(spell.LocXZ, Radius, MinSoakers, MaxSoakers, activation: Module.CastFinishAt(spell), actorID: caster.InstanceID, arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var id = caster.InstanceID;
            var count = Towers.Count;
            var towers = CollectionsMarshal.AsSpan(Towers);
            for (var i = 0; i < count; ++i)
            {
                if (towers[i].ActorID == id)
                {
                    Towers.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

// for tower mechanics in open world since likely not everyone is in your party
public class GenericTowersOpenWorld(BossModule module, uint aid = default, bool prioritizeInsufficient = false, bool prioritizeEmpty = false, AIHints.PredictedDamageType damageType = AIHints.PredictedDamageType.Raidwide) : CastCounter(module, aid)
{
    public class Tower(WPos position, AOEShape shape, int minSoakers = 1, int maxSoakers = 1, HashSet<Actor>? allowedSoakers = null, DateTime activation = default, Angle rotation = default,
        ulong actorID = default, ShapeDistance? shapeDistance = null, ShapeDistance? invertedShapeDistance = null, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false)
    {
        public Tower(WPos position, float radius, int minSoakers = 1, int maxSoakers = 1, HashSet<Actor>? allowedSoakers = null,
            DateTime activation = default, ulong actorID = default, ShapeDistance? shapeDistance = null, ShapeDistance? invertedShapeDistance = null, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false)
            : this(position, new AOEShapeCircle(radius), minSoakers, maxSoakers, allowedSoakers, activation, default, actorID, shapeDistance, invertedShapeDistance, arenaProjectionLayer, restrictToArenaProjectionLayer) { }

        public WPos Position = position;
        public Angle Rotation = rotation;
        public AOEShape Shape = shape;
        public int MinSoakers = minSoakers;
        public int MaxSoakers = maxSoakers;
        public HashSet<Actor>? AllowedSoakers = allowedSoakers;
        public DateTime Activation = activation;
        public ulong ActorID = actorID;
        public ShapeDistance? ShapeDistance = shapeDistance;
        public ShapeDistance? InvertedShapeDistance = invertedShapeDistance;
        public int? ArenaProjectionLayer = arenaProjectionLayer;
        public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;

        public bool IsInside(WPos pos) => Shape.Check(pos, Position, Rotation);
        public bool IsInside(Actor actor) => IsInside(actor.Position);

        public int NumInside(BossModule module)
        {
            var count = 0;
            var allowedSoakers = AllowedSoakers ??= Soakers(module);
            foreach (var a in allowedSoakers)
            {
                if (module.ActorMatchesArenaProjectionLayer(a, ArenaProjectionLayer, RestrictToArenaProjectionLayer) && Shape.Check(a.Position, Position, Rotation))
                {
                    ++count;
                }
            }
            return count;
        }

        public bool CorrectAmountInside(BossModule module) => NumInside(module) is var count && count >= MinSoakers && count <= MaxSoakers;
        public bool InsufficientAmountInside(BossModule module) => NumInside(module) is var count && count < MaxSoakers;
        public void InitializeAllowedSoakers(BossModule module) => AllowedSoakers ??= Soakers(module);
    }

    protected static HashSet<Actor> Soakers(BossModule module)
    {
        HashSet<Actor> actors = [with(module.WorldState.Actors.Actors.Values.Count)];
        foreach (var a in module.WorldState.Actors.Actors.Values)
        {
            if (a.OID == default)
            {
                actors.Add(a);
            }
        }
        return actors;
    }

    protected static HashSet<Actor> TankSoakers(BossModule module)
    {
        HashSet<Actor> actors = [with(module.WorldState.Actors.Actors.Values.Count)];
        foreach (var a in module.WorldState.Actors.Actors.Values)
        {
            if (a.OID == default && a.Role == Role.Tank)
            {
                actors.Add(a);
            }
        }
        return actors;
    }

    public readonly List<Tower> Towers = [];
    public readonly bool PrioritizeInsufficient = prioritizeInsufficient; // give priority to towers with more than 0 but less than min soakers
    public readonly AIHints.PredictedDamageType DamageType = damageType;

    public virtual ReadOnlySpan<Tower> ActiveTowers(int slot, Actor actor) => CollectionsMarshal.AsSpan(Towers);

    protected bool TowerAppliesToArenaProjectionLayer(Actor actor, Tower tower)
        => ArenaProjectionLayerParticipantApplies(actor, tower.ArenaProjectionLayer, tower.RestrictToArenaProjectionLayer);

    public readonly bool PrioritizeEmpty = prioritizeEmpty; // give priority to towers with 0 soakers

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var towers = ActiveTowers(slot, actor);
        var len = towers.Length;
        if (len == 0)
        {
            return;
        }
        var gtfoFromTower = false;
        for (var i = 0; i < len; ++i)
        {
            var t = towers[i];
            if (!TowerAppliesToArenaProjectionLayer(actor, t))
            {
                continue;
            }
            t.InitializeAllowedSoakers(Module);
            if (!t.AllowedSoakers!.Contains(actor) && t.IsInside(actor))
            {
                gtfoFromTower = true;
                break;
            }
        }

        if (gtfoFromTower)
        {
            hints.Add("GTFO from tower!");
        }
        else // Find index of a tower that is not forbidden and the actor is inside
        {
            var soakedIndex = -1;
            for (var i = 0; i < len; ++i)
            {
                var t = towers[i];
                if (!TowerAppliesToArenaProjectionLayer(actor, t))
                {
                    continue;
                }
                if (t.AllowedSoakers!.Contains(actor) && t.IsInside(actor))
                {
                    soakedIndex = i;
                    break;
                }
            }

            if (soakedIndex >= 0) // If a suitable tower is found
            {
                var t = towers[soakedIndex];
                var count2 = t.NumInside(Module);
                if (count2 < t.MinSoakers)
                {
                    hints.Add("Too few soakers in the tower!");
                }
                else if (count2 > t.MaxSoakers)
                {
                    hints.Add("Too many soakers in the tower!");
                }
                else
                {
                    hints.Add("Soak the tower!", false);
                }
            }
            else // Check if any tower has insufficient soakers
            {
                var insufficientSoakers = false;
                for (var i = 0; i < len; ++i)
                {
                    var t = towers[i];
                    if (!TowerAppliesToArenaProjectionLayer(actor, t))
                    {
                        continue;
                    }
                    if (t.AllowedSoakers!.Contains(actor) && t.InsufficientAmountInside(Module))
                    {
                        insufficientSoakers = true;
                        break;
                    }
                }
                if (insufficientSoakers)
                {
                    hints.Add("Soak the tower!");
                }
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var towers = ActiveTowers(pcSlot, pc);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            var t = towers[i];
            t.InitializeAllowedSoakers(Module);
            if (!t.AllowedSoakers!.Contains(pc))
            {
                continue;
            }
            var isInside = t.IsInside(pc);
            var numInside = t.NumInside(Module);
            var safe = numInside < t.MaxSoakers || isInside && numInside <= t.MaxSoakers;
            if (safe)
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Outline(Arena, t.Position, t.Rotation, Colors.Safe, 2f);
                }
            }
            else if (isInside && numInside > t.MaxSoakers) // player is inside but tower has more players than needed
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Outline(Arena, t.Position, t.Rotation, default, 2f);
                }
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var towers = ActiveTowers(pcSlot, pc);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            var t = towers[i];
            t.InitializeAllowedSoakers(Module);
            if (!t.AllowedSoakers!.Contains(pc) || !t.IsInside(pc) && t.NumInside(Module) >= t.MaxSoakers)
            {
                using (Arena.WorldProjectionLayer(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer))
                {
                    t.Shape.Draw(Arena, t.Position, t.Rotation);
                }
                continue;
            }
        }
    }

    public static void DrawTower(MiniArena arena, ref Tower tower, bool safe)
    {
        using (arena.WorldProjectionLayer(tower.ArenaProjectionLayer, tower.RestrictToArenaProjectionLayer))
        {
            tower.Shape.Outline(arena, tower.Position, tower.Rotation, safe ? Colors.Safe : default, 2f);
        }
    }
    public static void DrawTower(MiniArena arena, WPos pos, float radius, bool safe) => arena.ZoneCircleOutline(pos, radius, safe ? Colors.Safe : default, 2f);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var towers = ActiveTowers(slot, actor);
        var len = towers.Length;
        if (len == 0)
        {
            return;
        }

        var firstActivation = DateTime.MaxValue;
        var haveApplicableTower = false;
        for (var i = 0; i < len; ++i)
        {
            var tower = towers[i];
            if (TowerAppliesToArenaProjectionLayer(actor, tower))
            {
                haveApplicableTower = true;
                firstActivation = firstActivation < tower.Activation ? firstActivation : tower.Activation;
            }
        }
        if (!haveApplicableTower)
        {
            return;
        }

        var forbiddenInverted = new List<ShapeDistance>(len);
        var forbiddenInvertedLayer = -2; // -2 = empty, -1 = unlayered/mixed
        var forbidden = new List<(ShapeDistance Shape, int? Layer)>(len);

        if (PrioritizeInsufficient)
        {
            Tower? mostRelevantTower = null;
            var pos = actor.Position;
            for (var i = 0; i < len; ++i)
            {
                var t = towers[i];
                if (!TowerAppliesToArenaProjectionLayer(actor, t))
                {
                    continue;
                }
                t.InitializeAllowedSoakers(Module);
                if (!t.AllowedSoakers!.Contains(actor))
                {
                    continue;
                }
                var numInside = t.NumInside(Module);
                var max = t.MaxSoakers;
                if (numInside == 0 || numInside > max || numInside == max && !t.IsInside(actor) || numInside == 1 && t.IsInside(actor))
                {
                    continue;
                }

                if (mostRelevantTower == null || mostRelevantTower is Tower towe && towe.NumInside(Module) is var num && numInside >= num
                && (t.Position - pos).LengthSq() < (towe.Position - pos).LengthSq())
                {
                    mostRelevantTower = t;
                }
            }
            if (mostRelevantTower is Tower tow)
            {
                var to = tow;
                forbiddenInverted.Add(to.InvertedShapeDistance ?? to.Shape.InvertedDistance(to.Position, to.Rotation));
                forbiddenInvertedLayer = ArenaProjectionLayerForAI(to.ArenaProjectionLayer, to.RestrictToArenaProjectionLayer) ?? -1;
            }
        }
        var inTower = false;
        for (var i = 0; i < len; ++i)
        {
            var t = towers[i];
            if (!TowerAppliesToArenaProjectionLayer(actor, t))
            {
                continue;
            }
            t.InitializeAllowedSoakers(Module);
            if (t.IsInside(actor) && t.AllowedSoakers!.Contains(actor) && t.CorrectAmountInside(Module))
            {
                inTower = true;
                break;
            }
        }

        var missingSoakers = !inTower;
        if (missingSoakers)
        {
            for (var i = 0; i < len; ++i)
            {
                var t = towers[i];
                if (!TowerAppliesToArenaProjectionLayer(actor, t))
                {
                    continue;
                }
                if (t.InsufficientAmountInside(Module))
                {
                    missingSoakers = true;
                    break;
                }
            }
        }
        if (forbiddenInverted.Count == 0)
        {
            for (var i = 0; i < len; ++i)
            {
                var t = towers[i];
                if (!TowerAppliesToArenaProjectionLayer(actor, t))
                {
                    continue;
                }
                var isInside = t.IsInside(actor);
                var numInside = t.NumInside(Module);
                var max = t.MaxSoakers;
                var correctAmount = numInside >= t.MinSoakers && numInside <= max;
                t.InitializeAllowedSoakers(Module);
                var forbiddenSlot = !t.AllowedSoakers!.Contains(actor);
                if (!forbiddenSlot && (numInside < max || isInside && correctAmount))
                {
                    forbiddenInverted.Add(t.InvertedShapeDistance ?? t.Shape.InvertedDistance(t.Position, t.Rotation));
                    var layer = ArenaProjectionLayerForAI(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer) ?? -1;
                    forbiddenInvertedLayer = forbiddenInvertedLayer == -2 || forbiddenInvertedLayer == layer ? layer : -1;
                }
                else if (forbiddenSlot || numInside > max || !isInside && correctAmount)
                {
                    forbidden.Add((t.ShapeDistance ?? t.Shape.Distance(t.Position, t.Rotation), ArenaProjectionLayerForAI(t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer)));
                }
            }
        }
        var fcount = forbidden.Count;
        if ((fcount == 0 || inTower || missingSoakers) && forbiddenInverted.Count != 0)
        {
            hints.AddForbiddenZone(new SDIntersection([.. forbiddenInverted]), firstActivation,
                arenaProjectionLayer: forbiddenInvertedLayer >= 0 ? forbiddenInvertedLayer : null);
        }
        else if (fcount != 0 && !inTower)
        {
            for (var i = 0; i < fcount; ++i)
            {
                hints.AddForbiddenZone(forbidden[i].Shape, firstActivation, arenaProjectionLayer: forbidden[i].Layer);
            }
        }

        BitMask mask = default;
        var actors = Module.Raid.WithSlot();
        var acount = actors.Length;
        for (var i = 0; i < len; ++i)
        {
            var t = towers[i];
            if (!TowerAppliesToArenaProjectionLayer(actor, t))
            {
                continue;
            }
            for (var j = 0; j < acount; ++j)
            {
                ref var indexActor = ref actors[j];
                t.InitializeAllowedSoakers(Module);
                if (t.AllowedSoakers!.Contains(indexActor.Item2)
                    && Module.ActorMatchesArenaProjectionLayer(indexActor.Item2, t.ArenaProjectionLayer, t.RestrictToArenaProjectionLayer)
                    && t.IsInside(indexActor.Item2))
                {
                    mask.Set(indexActor.Item1);
                }
            }
        }
        hints.AddPredictedDamage(mask, firstActivation, DamageType);
    }
}

public class CastTowersOpenWorld(BossModule module, uint aid, float radius, int minSoakers = 1, int maxSoakers = 1, bool prioritizeInsufficient = false, bool prioritizeEmpty = false, AIHints.PredictedDamageType damageType = AIHints.PredictedDamageType.Raidwide, int? arenaProjectionLayer = null, bool? restrictToArenaProjectionLayer = false) : GenericTowersOpenWorld(module, aid, prioritizeInsufficient, prioritizeEmpty, damageType)
{
    public int? ArenaProjectionLayer = arenaProjectionLayer;
    public bool? RestrictToArenaProjectionLayer = restrictToArenaProjectionLayer;
    public readonly float Radius = radius;
    public readonly int MinSoakers = minSoakers;
    public readonly int MaxSoakers = maxSoakers;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Towers.Add(new(spell.LocXZ, Radius, MinSoakers, MaxSoakers, activation: Module.CastFinishAt(spell), actorID: caster.InstanceID, arenaProjectionLayer: ArenaProjectionLayer, restrictToArenaProjectionLayer: RestrictToArenaProjectionLayer));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var id = caster.InstanceID;
            var count = Towers.Count;
            var towers = CollectionsMarshal.AsSpan(Towers);
            for (var i = 0; i < count; ++i)
            {
                if (towers[i].ActorID == id)
                {
                    Towers.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

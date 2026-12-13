namespace BossMod.Heavensward.Dungeon.D14HullbreakerIsleHard.D143Slafyrsyn;

public enum OID : uint
{
    Boss = 0x1646, // R=0.600
    Mistbeard = 0x1647, // R=0.600
    FiresandKeg = 0x1649, // R=0.650
    TreasureCoffer = 0x167A, // R=0.500
    PotionChest = 0x1EA0D9, // R=0.500
    BombChest = 0x1EA0DA // R=0.500
}

public enum AID : uint
{
    AutoAttackSlafyrsyn = 870, // Boss->player, no cast, single-target
    AutoAttackMistbeard = 873, // Mistbeard->player, no cast, single-target

    GaladionRam = 6129, // Boss->self, no cast, range 20+R ?-degree cone
    Maelstrike = 6130, // Boss->self, no cast, range 40 circle
    GhomoroSplitterVisual = 6131, // Boss->self, 3.0s cast, single-target
    GhomoroSplitter = 6132, // TreasureCoffer->self, 3.0s cast, range 4 circle
    SpreadShot = 6133, // Mistbeard->self, no cast, range 8+R ?-degree cone
    LegGraze = 6134, // Mistbeard->player, no cast, single-target
    GrenadoShot = 6135, // Mistbeard->location, 5.0s cast, range 5 circle
    PoisonMist = 6136, // Mistbeard->self, no cast, range 50 circle
    BulletHell = 6137, // Mistbeard->self, 13.0s cast, range 50 circle
    Theriac = 6138, // TreasureCoffer->player, no cast, single-target
    BlastTrap = 6139, // TreasureCoffer->player, no cast, single-target
    FiresandKegs = 6140, // Mistbeard->self, no cast, single-target
    Explosion = 6141, // FiresandKeg->self, no cast, range 10 circle
    LeadShot = 6142 // Mistbeard->FiresandKeg, no cast, single-target
}

public enum SID : uint
{
    DirtyVenom = 1067, // Dark poisons course through your veins, reducing damage dealt and maximum HP.
    Heavy = 1107 // Mistbeard->player, extra=0x5F
}

public enum IconID : uint
{
    Target = 1 // FiresandKeg/player->self
}

sealed class GaladionRam(BossModule module) : Components.Cleave(module, (uint)AID.GaladionRam, new AOEShapeCone(20.6f, 45f.Degrees()));
sealed class GhomoroSplitter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GhomoroSplitter, 4f);
sealed class SpreadShot(BossModule module) : Components.Cleave(module, (uint)AID.SpreadShot, new AOEShapeCone(8.6f, 45f.Degrees()), [(uint)OID.Mistbeard]);
sealed class BulletHell(BossModule module) : Components.RaidwideCast(module, (uint)AID.BulletHell);
sealed class GrenadoShot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrenadoShot, 5f);
sealed class Heavy(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Heavy, "Heavy", "made heavy");

sealed class GrenadoShotBait(BossModule module) : Components.BaitAwayIcon(module, 5f, (uint)IconID.Target, (uint)AID.GrenadoShot, 11d)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (actor.Type == ActorType.Player)
        {
            base.OnEventIcon(actor, iconID, targetID);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GrenadoShot)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class FiresandKegs(BossModule module) : Components.GenericAOEs(module, (uint)AID.Explosion)
{
    private readonly List<Actor> _kegs = module.Enemies((uint)OID.FiresandKeg);
    private readonly Dictionary<ulong, DateTime> _marked = [];
    private DateTime _bulletHell;
    private static readonly AOEShapeCircle circle = new(10f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _kegs.Count;
        if (count == 0)
        {
            return [];
        }
        var aoes = new List<AOEInstance>(count);
        for (var i = 0; i < count; ++i)
        {
            var k = _kegs[i];
            if (k.IsDead)
            {
                continue;
            }
            var activation = _marked.TryGetValue(k.InstanceID, out var t) ? t : _bulletHell;
            aoes.Add(new(circle, k.Position, default, activation, activation == default ? Colors.FutureVulnerable : default, activation != default, k.InstanceID));
        }
        return CollectionsMarshal.AsSpan(aoes);
    }

    public override void Update()
    {
        if (_bulletHell != default && WorldState.CurrentTime > _bulletHell.AddSeconds(2d))
        {
            _bulletHell = default;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Target && actor.OID == (uint)OID.FiresandKeg)
        {
            _marked[actor.InstanceID] = WorldState.FutureTime(7d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BulletHell)
        {
            _bulletHell = Module.CastFinishAt(spell, 1.8d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Explosion:
                ++NumCasts;
                _marked.Remove(caster.InstanceID);
                break;
            case (uint)AID.LeadShot:
                _marked[spell.MainTargetID] = WorldState.FutureTime(1.6d);
                break;
            case (uint)AID.SpreadShot:
                var targets = spell.Targets;
                var count = targets.Count;
                for (var i = 0; i < count; ++i)
                {
                    var id = targets[i].ID;
                    if (WorldState.Actors.Find(id) is { OID: (uint)OID.FiresandKeg })
                    {
                        _marked[id] = WorldState.FutureTime(1d);
                    }
                }
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor) => _marked.Remove(actor.InstanceID);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _kegs.Count;
        for (var i = 0; i < count; ++i)
        {
            var k = _kegs[i];
            if (!k.IsDead)
            {
                Arena.Actor(k, Colors.Object);
            }
        }
    }
}

sealed class TreasureChests(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _potions = module.Enemies((uint)OID.PotionChest);
    private readonly List<Actor> _bombs = module.Enemies((uint)OID.BombChest);
    private readonly HashSet<ulong> _used = [];
    private const float BombRadius = 2.5f;
    private const float PotionRadius = 1.5f;

    private List<Actor> Active(List<Actor> chests)
    {
        var count = chests.Count;
        var result = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var c = chests[i];
            if (!_used.Contains(c.InstanceID) && c.EventState != 7)
            {
                result.Add(c);
            }
        }
        return result;
    }

    private Actor? AssignedPotion(int slot)
    {
        var potions = Active(_potions);
        foreach (var (s, p) in Raid.WithSlot())
        {
            if (p.FindStatus((uint)SID.DirtyVenom) == null)
            {
                continue;
            }
            Actor? best = null;
            var bestDist = float.MaxValue;
            var count = potions.Count;
            for (var i = 0; i < count; ++i)
            {
                var d = (potions[i].Position - p.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = potions[i];
                }
            }
            if (s == slot)
            {
                return best;
            }
            if (best != null)
            {
                potions.Remove(best);
            }
        }
        return null;
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is (uint)OID.PotionChest or (uint)OID.BombChest && state is 0x01000200u or 0x04000800u)
        {
            _used.Add(actor.InstanceID);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.PotionChest or (uint)OID.BombChest)
        {
            _used.Remove(actor.InstanceID);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var bombs = Active(_bombs);
        var bombCount = bombs.Count;
        for (var i = 0; i < bombCount; ++i)
        {
            if (actor.Position.InCircle(bombs[i].Position, BombRadius))
            {
                hints.Add("Avoid bomb chest!");
                break;
            }
        }
        if (actor.FindStatus((uint)SID.DirtyVenom) != null && Active(_potions).Count != 0)
        {
            hints.Add("Touch a potion chest to cure the poison, avoid the bomb chests!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var bombs = Active(_bombs);
        var count = bombs.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(bombs[i].Position, BombRadius));
        }
        if (actor.FindStatus((uint)SID.DirtyVenom) != null && AssignedPotion(slot) is Actor potion)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(potion.Position, 1f, 10f));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var bombs = Active(_bombs);
        var bombCount = bombs.Count;
        for (var i = 0; i < bombCount; ++i)
        {
            Arena.ZoneCircle(bombs[i].Position, BombRadius, Colors.AOE);
        }
        if (pc.FindStatus((uint)SID.DirtyVenom) != null)
        {
            var potions = Active(_potions);
            var potionCount = potions.Count;
            for (var i = 0; i < potionCount; ++i)
            {
                Arena.ZoneCircle(potions[i].Position, PotionRadius, Colors.SafeFromAOE);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var potions = Active(_potions);
        var count = potions.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.AddCircleUnfilled(potions[i].Position, PotionRadius, Colors.Safe);
        }
        var bombs = Active(_bombs);
        var countB = bombs.Count;
        for (var i = 0; i < countB; ++i)
        {
            var pos = bombs[i].Position;
            Arena.AddCircleUnfilled(pos, BombRadius, Colors.Danger, 2f);
            Arena.AddLine(pos + new WDir(-1f, -1f), pos + new WDir(1f, 1f), Colors.Danger, 2f);
            Arena.AddLine(pos + new WDir(-1f, 1f), pos + new WDir(1f, -1f), Colors.Danger, 2f);
        }
    }
}

sealed class D143SlafyrsynStates : StateMachineBuilder
{
    public D143SlafyrsynStates(D143Slafyrsyn module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GaladionRam>()
            .ActivateOnEnter<GhomoroSplitter>()
            .ActivateOnEnter<SpreadShot>()
            .ActivateOnEnter<BulletHell>()
            .ActivateOnEnter<GrenadoShot>()
            .ActivateOnEnter<GrenadoShotBait>()
            .ActivateOnEnter<Heavy>()
            .ActivateOnEnter<FiresandKegs>()
            .ActivateOnEnter<TreasureChests>()
            .Raw.Update = module.Finished;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 172, NameID = 4913)]
public sealed class D143Slafyrsyn(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-354f, 76.5f), new(-350.4f, 76.2f), new(-346.9f, 75.4f), new(-343.7f, 73.9f), new(-340.7f, 71.8f), new(-338.2f, 69.2f),
        new(-335.4f, 64.7f), new(-334.2f, 61.3f), new(-333.6f, 57.8f), new(-333.7f, 54.2f), new(-334.5f, 50.8f), new(-336.6f, 46f), new(-338.7f, 43.2f), new(-340f, 42f),
        new(-348.9f, 37.1f), new(-354f, 36.6f), new(-360.6f, 37.9f), new(-363.7f, 39.3f), new(-367.6f, 42.4f), new(-371.6f, 47.8f), new(-372.7f, 51f), new(-373.5f, 56f),
        new(-373.3f, 59.4f), new(-372.5f, 61f), new(-365.6f, 72.5f), new(-362.6f, 74.4f), new(-359.3f, 75.6f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    public bool Finished()
    {
        var mistbeard = Enemies((uint)OID.Mistbeard);
        var count = mistbeard.Count;
        for (var i = 0; i < count; ++i)
        {
            var m = mistbeard[i];
            if (m.IsDeadOrDestroyed || m.HPMP.CurHP <= 1u)
            {
                return true;
            }
        }
        return false;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Mistbeard));
    }
}

namespace BossMod.RealmReborn.Trial.T12Nabriales;

public enum OID : uint
{
    Boss = 0xE41, // R=1.000
    Helper = 0x1B2, // R=0.500
    DarkAetherIsten = 0xE43, // R=1.000
    DarkAetherSina = 0xE44, // R=1.000
    DarkAetherSalas = 0xE45, // R=1.000
    ShadowSprite = 0xE46, // R=0.800
    Extension = 0xE47, // R=1.000
    AetherialTear = 0xE48, // R=1.500
    CometMarker = 0x1E98A7, // R0.500, x0 (spawn during fight), EventObj type
    OrbPhaseDial = 0x1E98A8 // R2.000, x1, EventObj type
}

public enum AID : uint
{
    DarkFire = 3431, // Boss->player, no cast, single-target

    DarkIV = 3420, // Boss->self, no cast, range 50 circle
    IstenBurst = 3421, // DarkAetherIsten->self, no cast, range 5+R circle
    SinaBurst = 3422, // DarkAetherSina->self, no cast, range 10+R circle
    SalasBurst = 3423, // DarkAetherSalas->self, no cast, range 8+R circle
    DarkII = 3424, // ShadowSprite->self, 2.5s cast, range 50+R 60.000-degree cone
    Extend = 3425, // Boss->self, no cast, single-target
    Blight = 3426, // Boss->self, no cast, range 55 circle
    AetherialPull = 3427, // Extension->self, no cast, range 50 circle, pull into the meteor room
    AetherialTideExtension = 3428, // Extension->self, no cast, range 50 circle
    Comet = 3429, // Helper->self, no cast, range 50 circle
    Meteor = 3430, // Meteor, 50y circle
    Spark = 3432, // Boss->player, 3.0s cast, single-target
    SparkRepeat = 3433, // Boss->player, no cast, single-target
    EndOfDays = 3434, // Boss->self, 2.5s cast, range 50+R width 8 rect
    QuakeIII = 3437, // Boss->self, 3.5s cast, range 55 circle
    Double = 3443, // Boss->self, 2.0s cast, single-target
    Triple = 3444, // Boss->self, 2.0s cast, single-target
    AetherialTide = 3502 // Helper->self, no cast, range 50 circle, end of the meteor room
}

public enum SID : uint
{
    PhysicalVulnerabilityUp = 657, // DarkAetherIsten->player, extra=stacks
    MagicVulnerabilityUp = 658, // DarkAetherSalas->player, extra=stacks
    Blight = 659, // Boss->player, extra=0x0
    Double = 661, // Boss->Boss, extra=0x0
    Triple = 662 // Boss->Boss, extra=0x0
}

sealed class Spark(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Spark);
sealed class EndOfDays(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EndOfDays, new AOEShapeRect(51f, 4f));
sealed class QuakeIII(BossModule module) : Components.RaidwideCast(module, (uint)AID.QuakeIII);
sealed class DarkII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkII, new AOEShapeCone(50.8f, 30f.Degrees()));

sealed class DarkIV(BossModule module) : Components.RaidwideInstant(module, (uint)AID.DarkIV, 11.8d)
{
    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x01000200u && actor.OID == (uint)OID.OrbPhaseDial)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

sealed class SparkRepeats(BossModule module) : BossComponent(module)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var boss = Module.PrimaryActor;
        if (boss.FindStatus((uint)SID.Triple) != null)
        {
            hints.Add("Next Spark hits 3 times: tank swap!");
        }
        else if (boss.FindStatus((uint)SID.Double) != null)
        {
            hints.Add("Next Spark hits 2 times: tank swap!");
        }
    }
}

sealed class DarkAether(BossModule module) : BossComponent(module)
{
    private const float IstenRadius = 6f, SalasRadius = 9f, SinaRadius = 11f;
    private const float OrbSpeed = 2f, PlayerSpeed = 6f, ContactRadius = 1.5f, AbsorbRadius = 3.5f;
    private readonly List<Actor> _isten = module.Enemies((uint)OID.DarkAetherIsten);
    private readonly List<Actor> _salas = module.Enemies((uint)OID.DarkAetherSalas);
    private readonly List<Actor> _sina = module.Enemies((uint)OID.DarkAetherSina);

    private static bool AnyAlive(List<Actor> orbs)
    {
        for (var i = 0; i < orbs.Count; ++i)
        {
            if (!orbs[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }

    private static (bool isten, bool salas, bool sina) Unsafe(Actor actor)
    {
        var physical = actor.FindStatus((uint)SID.PhysicalVulnerabilityUp) != null;
        var magic = actor.FindStatus((uint)SID.MagicVulnerabilityUp) != null;
        return (physical, magic, physical || magic);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (AnyAlive(_isten) || AnyAlive(_salas) || AnyAlive(_sina))
        {
            hints.Add("Intercept the orbs, alternating Isten (physical) and Salas (magic)!");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!AnyAlive(_isten) && !AnyAlive(_salas))
        {
            return;
        }
        var (isten, salas, _) = Unsafe(actor);
        if (isten && salas)
        {
            hints.Add("Avoid all orbs until a vulnerability expires!");
        }
        else if (isten)
        {
            hints.Add("Grab Salas orbs, avoid Isten!", false);
        }
        else if (salas)
        {
            hints.Add("Grab Isten orbs, avoid Salas!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var (isten, salas, sina) = Unsafe(actor);
        WPos center = default;
        AddForbidden(_isten, isten, IstenRadius, center, hints);
        AddForbidden(_salas, salas, SalasRadius, center, hints);
        AddForbidden(_sina, sina, SinaRadius, center, hints);

        var best = (dist: float.MaxValue, time: float.MaxValue, pos: default(WPos));
        FindBest(_isten, isten, actor, center, hints, ref best);
        FindBest(_salas, salas, actor, center, hints, ref best);
        FindBest(_sina, sina, actor, center, hints, ref best);
        if (best.dist < float.MaxValue)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(best.pos, 1f, 10f));
        }
    }

    private static void AddForbidden(List<Actor> orbs, bool avoid, float radius, WPos center, AIHints hints)
    {
        if (!avoid)
        {
            return;
        }
        for (var i = 0; i < orbs.Count; ++i)
        {
            var o = orbs[i];
            if (o.IsDead)
            {
                continue;
            }
            hints.AddForbiddenZone(new SDCircle(o.Position, radius));
            var toCenter = center - o.Position;
            var length = toCenter.Length() - AbsorbRadius;
            if (length > 0f)
            {
                hints.AddForbiddenZone(new SDCapsule(o.Position, toCenter.Normalized(), Math.Min(length, OrbSpeed * 3f), ContactRadius + 0.5f));
            }
        }
    }

    private static bool IsForbidden(AIHints hints, WPos pos)
    {
        var zones = hints.ForbiddenZones;
        for (var i = 0; i < zones.Count; ++i)
        {
            if (zones[i].shapeDistance.Distance(pos) <= 0f)
            {
                return true;
            }
        }
        return false;
    }

    private static void FindBest(List<Actor> orbs, bool avoid, Actor actor, WPos center, AIHints hints, ref (float dist, float time, WPos pos) best)
    {
        if (avoid)
        {
            return;
        }
        for (var i = 0; i < orbs.Count; ++i)
        {
            var o = orbs[i];
            if (o.IsDead)
            {
                continue;
            }
            var toCenter = center - o.Position;
            var dist = toCenter.Length();
            if (dist > best.dist + 1f)
            {
                continue;
            }
            var travel = dist - AbsorbRadius;
            if (travel <= 0f)
            {
                continue;
            }
            var dir = toCenter / dist;
            var maxTime = travel / OrbSpeed;
            for (var t = 0f; t <= maxTime; t += 0.1f)
            {
                var p = o.Position + dir * (OrbSpeed * t);
                if ((p - actor.Position).Length() - ContactRadius > PlayerSpeed * (t - 0.5f) || IsForbidden(hints, p))
                {
                    continue;
                }
                if (dist < best.dist - 1f || t < best.time)
                {
                    best = (dist, t, p);
                }
                break;
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var (isten, salas, sina) = Unsafe(pc);
        DrawZones(_isten, isten, IstenRadius);
        DrawZones(_salas, salas, SalasRadius);
        DrawZones(_sina, sina, SinaRadius);
    }

    private void DrawZones(List<Actor> orbs, bool avoid, float radius)
    {
        if (!avoid)
        {
            return;
        }
        for (var i = 0; i < orbs.Count; ++i)
        {
            var o = orbs[i];
            if (!o.IsDead)
            {
                Arena.ZoneCircle(o.Position, radius, Colors.AOE);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var (isten, salas, sina) = Unsafe(pc);
        DrawOrbs(_isten, isten);
        DrawOrbs(_salas, salas);
        DrawOrbs(_sina, sina);
    }

    private void DrawOrbs(List<Actor> orbs, bool avoid)
    {
        var color = avoid ? Colors.Danger : Colors.Safe;
        WPos target = default;
        for (var i = 0; i < orbs.Count; ++i)
        {
            var o = orbs[i];
            if (o.IsDead)
            {
                continue;
            }
            if (!avoid)
            {
                Arena.AddLine(o.Position, target, color);
            }
            Arena.Actor(o, color, true);
        }
    }
}

sealed class Comets(BossModule module) : BossComponent(module)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var tears = Module.Enemies((uint)OID.AetherialTear);
        for (var i = 0; i < tears.Count; ++i)
        {
            if (!tears[i].IsDead)
            {
                hints.Add("Tanks soak the comets, everyone else kill the tear!");
                return;
            }
        }
    }
}

sealed class CometTowers(BossModule module) : Components.GenericTowers(module, (uint)AID.Comet, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private readonly DateTime _start = module.WorldState.CurrentTime;

    public override ReadOnlySpan<Tower> ActiveTowers(int slot, Actor actor)
    {
        var count = Towers.Count;
        if (count == 0)
        {
            return [];
        }
        Towers.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        var towers = CollectionsMarshal.AsSpan(Towers);
        var limit = towers[0].Activation.AddSeconds(1d);
        var len = 1;
        while (len < count && towers[len].Activation <= limit)
        {
            ++len;
        }
        return towers[..len];
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID != (uint)OID.CometMarker)
        {
            return;
        }
        var pos = actor.Position;
        if (WorldState.CurrentTime != _start)
        {
            Towers.Add(new(pos, 2f, activation: WorldState.FutureTime(11.9d), actorID: actor.InstanceID));
        }
        else if (!pos.AlmostEqual(Module.PrimaryActor.Position, 1f))
        {
            Towers.Add(new(pos, 2f, actorID: actor.InstanceID));
            var towers = CollectionsMarshal.AsSpan(Towers);
            var newest = 0ul;
            for (var i = 0; i < towers.Length; ++i)
            {
                newest = Math.Max(newest, towers[i].ActorID);
            }
            for (var i = 0; i < towers.Length; ++i)
            {
                ref var t = ref towers[i];
                t.Activation = WorldState.FutureTime(towers.Length > 1 && t.ActorID == newest ? 11.9d : 6d);
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.CometMarker)
        {
            RemoveTower(actor.Position);
        }
    }

    private void RemoveTower(WPos pos)
    {
        var count = Towers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Towers[i].Position.AlmostEqual(pos, 1f))
            {
                Towers.RemoveAt(i);
                return;
            }
        }
    }

    public override void Update()
    {
        var count = Towers.Count;
        if (count == 0)
        {
            return;
        }
        BitMask forbidden = default;
        var party = Raid.WithSlot();
        var hasTank = false;
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].Item2.Role == Role.Tank)
            {
                hasTank = true;
                break;
            }
        }
        if (hasTank)
        {
            for (var i = 0; i < party.Length; ++i)
            {
                var p = party[i];
                if (p.Item2.Role != Role.Tank)
                {
                    forbidden.Set(p.Item1);
                }
            }
        }
        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < count; ++i)
        {
            towers[i].ForbiddenSoakers = forbidden;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            RemoveTower(caster.Position);
            var towers = CollectionsMarshal.AsSpan(Towers);
            var soon = WorldState.FutureTime(1d);
            for (var i = 0; i < towers.Length; ++i)
            {
                ref var t = ref towers[i];
                if (t.Activation <= soon)
                {
                    t.Activation = WorldState.FutureTime(6d);
                }
            }
        }
    }
}

sealed class T12NabrialesStates : StateMachineBuilder
{
    public T12NabrialesStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CometTowers>()
            .ActivateOnEnter<Spark>()
            .ActivateOnEnter<SparkRepeats>()
            .ActivateOnEnter<EndOfDays>()
            .ActivateOnEnter<QuakeIII>()
            .ActivateOnEnter<DarkIV>()
            .ActivateOnEnter<DarkII>()
            .ActivateOnEnter<DarkAether>()
            .ActivateOnEnter<Comets>();
    }
}

sealed class T12NabrialesRiftStates : StateMachineBuilder
{
    public T12NabrialesRiftStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Comets>()
            .ActivateOnEnter<CometTowers>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 84, NameID = 3287)]
public sealed class T12Nabriales(WorldState ws, Actor primary) : BossModule(ws, primary, default, MainBounds)
{
    public static readonly WPos RiftCenter = new(220f, default);
    public static readonly ArenaBoundsCircle MainBounds = new(27f);
    public static readonly ArenaBoundsCircle RiftBounds = new(27f);

    public static bool InRift(Actor? actor) => actor != null && actor.PosRot.X > 110f;

    public static void UpdateArena(BossModule module)
    {
        var rift = InRift(module.Raid.Player());
        var center = rift ? RiftCenter : default;
        var arena = module.Arena;
        if (arena.Center != center)
        {
            arena.Center = center;
            arena.Bounds = rift ? RiftBounds : MainBounds;
        }
    }

    protected override bool CheckPull() => base.CheckPull() || InRift(Raid.Player());

    protected override void UpdatePreModuleActivation() => UpdateArena(this);

    protected override void UpdateModule() => UpdateArena(this);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.ShadowSprite)
            {
                e.Priority = 1;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ShadowSprite));
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", PrimaryActorOID = (uint)OID.AetherialTear, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 84, NameID = 3293, SortOrder = 2)]
public sealed class T12NabrialesRift(WorldState ws, Actor primary) : BossModule(ws, primary, T12Nabriales.RiftCenter, T12Nabriales.RiftBounds)
{
    protected override bool CheckPull() => PrimaryActor.IsTargetable;

    protected override void UpdatePreModuleActivation() => T12Nabriales.UpdateArena(this);

    protected override void UpdateModule() => T12Nabriales.UpdateArena(this);
}

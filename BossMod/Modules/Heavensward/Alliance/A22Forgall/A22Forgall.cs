namespace BossMod.Heavensward.Alliance.A22Forgall;

class BrandOfTheFallen(BossModule module) : Components.StackTogether(module, (uint)IconID.DoritoStack, 6f);
class MegiddoFlame2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegiddoFlame2, new AOEShapeRect(52.6f, 4));
class DarkEruption2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkEruption2, 6);

class DarkEruptionBait(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon25, (uint)AID.DarkEruption2, 6f, 5.3f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DarkEruption2)
        {
            Spreads.Clear();
        }
    }
}

class MortalRay(BossModule module) : Components.CastGaze(module, (uint)AID.MortalRay);
class Mow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Mow, new AOEShapeCone(13.8f, 60.Degrees()));
class TailDrive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailDrive, new AOEShapeCone(30, 45.Degrees()));
class RottenBreath(BossModule module) : Components.Cleave(module, (uint)AID.RottenBreath, new AOEShapeCone(11.5f, 60f.Degrees()), [(uint)OID.SummonedDahak], activeWhileCasting: false);
class Necropurge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Necropurge, 10f);
class VoidCall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidCall, 15f);
class Voidblood(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Voidblood, 6f);
class SweetSteel(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SweetSteel, new AOEShapeCone(16.2f, 60f.Degrees()));
class BeguilingMist(BossModule module) : Components.CastInterruptHint(module, (uint)AID.BeguilingMist, canBeInterrupted: true, canBeStunned: true);
class VoidFireIV(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireIV, 10f);
class EvilMist(BossModule module) : Components.RaidwideCast(module, (uint)AID.EvilMist);
class HellWind(BossModule module) : Components.RaidwideCast(module, (uint)AID.HellWind, "Raidwide (set HP to critical!)");
class ManaExplosion(BossModule module) : Components.RaidwideCast(module, (uint)AID.ManaExplosion);
class MegaDeath(BossModule module) : Components.RaidwideCast(module, (uint)AID.MegaDeath);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.ShriveledTalon1, (uint)OID.ShriveledTalon2, (uint)OID.ShriveledTalon3, (uint)OID.ShriveledTalon4, (uint)OID.SummonedSuccubus, (uint)OID.SummonedHaagenti, (uint)OID.SummonedDahak]);

class ShriveledTalonTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, ulong targetId)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether37)
        {
            _tethers.Add((source, tether.Target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether37)
        {
            for (var i = _tethers.Count - 1; i >= 0; --i)
            {
                if (_tethers[i].source == source)
                {
                    _tethers.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            if (_tethers[i].source.IsDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_tethers.Count > 0)
        {
            hints.Add("Kill tethered Shriveled Talons!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (src, targetId) = _tethers[i];
            if (WorldState.Actors.Find(targetId) is Actor target)
            {
                Arena.AddLine(src.Position, target.Position);
            }
        }
    }
}

class MegaDeathPuddles(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<(ulong casterID, AOEShapeCircle shape, WPos pos, DateTime activation)> _puddles = [];
    private readonly List<AOEInstance> _aoes = [];
    private bool _megaDeathCasting;
    private static readonly AOEShapeCircle _shapeNecro2 = new(8f);
    private static readonly AOEShapeCircle _shapeNecro3 = new(10f);

    private bool ShouldStandInPuddle(Actor actor) => _megaDeathCasting && actor.FindStatus((uint)SID.GradualZombification) == null && actor.FindStatus((uint)SID.Zombification) == null;

    private bool HasPuddle(ulong id)
    {
        var count = _puddles.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_puddles[i].casterID == id)
            {
                return true;
            }
        }
        return false;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _puddles.Count;
        var safe = ShouldStandInPuddle(actor);
        var span = CollectionsMarshal.AsSpan(_puddles);
        for (var i = 0; i < count; ++i)
        {
            ref readonly var p = ref span[i];
            _aoes.Add(new(p.shape, p.pos, default, p.activation, safe ? Colors.SafeFromAOE : default, !safe));
        }
        if (_megaDeathCasting)
        {
            var mists = Module.Enemies((uint)OID.PoisonMist);
            var mistCount = mists.Count;
            var mistAct = WorldState.FutureTime(5d);
            for (var i = 0; i < mistCount; ++i)
            {
                var m = mists[i];
                if (!m.IsDead && !m.IsDestroyed && !HasPuddle(m.InstanceID))
                {
                    _aoes.Add(new(_shapeNecro3, m.Position.Quantized(), default, mistAct, safe ? Colors.SafeFromAOE : default, !safe));
                }
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _puddles.Count;
        var mists = _megaDeathCasting ? Module.Enemies((uint)OID.PoisonMist) : null;
        var mistCount = mists?.Count ?? 0;
        if (ShouldStandInPuddle(actor))
        {
            var any = false;
            var inside = false;
            var span = CollectionsMarshal.AsSpan(_puddles);
            for (var i = 0; i < count; ++i)
            {
                any = true;
                if (span[i].shape.Check(actor.Position, span[i].pos))
                {
                    inside = true;
                    break;
                }
            }
            if (!inside && mists != null)
            {
                for (var i = 0; i < mistCount; ++i)
                {
                    var m = mists[i];
                    if (!m.IsDead && !m.IsDestroyed && !HasPuddle(m.InstanceID))
                    {
                        any = true;
                        if (_shapeNecro3.Check(actor.Position, m.Position.Quantized()))
                        {
                            inside = true;
                            break;
                        }
                    }
                }
            }
            if (any)
            {
                hints.Add(inside ? "Stay in puddle" : "Stand in a puddle!", !inside);
                return;
            }
        }
        base.AddHints(slot, actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (ShouldStandInPuddle(actor))
        {
            var count = _puddles.Count;
            var mists = Module.Enemies((uint)OID.PoisonMist);
            var mistCount = mists.Count;
            var extraMists = 0;
            for (var i = 0; i < mistCount; ++i)
            {
                var m = mists[i];
                if (!m.IsDead && !m.IsDestroyed && !HasPuddle(m.InstanceID))
                {
                    ++extraMists;
                }
            }
            var total = count + extraMists;
            if (total > 0)
            {
                var shapes = new ShapeDistance[total];
                var idx = 0;
                var minAct = DateTime.MaxValue;
                var span = CollectionsMarshal.AsSpan(_puddles);
                for (var i = 0; i < count; ++i)
                {
                    ref readonly var p = ref span[i];
                    shapes[idx++] = new SDCircle(p.pos, p.shape.Radius);
                    if (p.activation < minAct)
                    {
                        minAct = p.activation;
                    }
                }
                if (extraMists > 0)
                {
                    var mistAct = WorldState.FutureTime(5d);
                    if (mistAct < minAct)
                    {
                        minAct = mistAct;
                    }

                    for (var i = 0; i < mistCount; ++i)
                    {
                        var m = mists[i];
                        if (!m.IsDead && !m.IsDestroyed && !HasPuddle(m.InstanceID))
                        {
                            shapes[idx++] = new SDCircle(m.Position.Quantized(), _shapeNecro3.Radius);
                        }
                    }
                }
                hints.AddForbiddenZone(new SDInvertedUnion(shapes), minAct);
                return;
            }
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Necropurge2:
                _puddles.Add((caster.InstanceID, _shapeNecro2, spell.LocXZ, Module.CastFinishAt(spell)));
                break;
            case (uint)AID.Necropurge3:
                _puddles.Add((caster.InstanceID, _shapeNecro3, spell.LocXZ, Module.CastFinishAt(spell)));
                break;
            case (uint)AID.MegaDeath:
                _megaDeathCasting = true;
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Necropurge2:
            case (uint)AID.Necropurge3:
                for (var i = _puddles.Count - 1; i >= 0; --i)
                {
                    if (_puddles[i].casterID == caster.InstanceID)
                    {
                        _puddles.RemoveAt(i);
                    }
                }
                break;
            case (uint)AID.MegaDeath:
                _megaDeathCasting = false;
                break;
        }
    }
}

class PunishingRay(BossModule module) : Components.GenericTowers(module)
{
    private readonly HashSet<ulong> _soaked = [];

    private bool IsSoaked(in Tower t) => _soaked.Contains(t.ActorID) || t.NumInside(Module) > 0;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.BloodPuddle)
        {
            Towers.Add(new(actor.Position, 2.8f, 1, 24, activation: WorldState.FutureTime(14.5d), actorID: actor.InstanceID));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.BloodPuddle)
        {
            return;
        }

        if (state == 0x00100020)
        {
            _soaked.Add(actor.InstanceID);
        }
        else if (state == 0x00400080)
        {
            _soaked.Remove(actor.InstanceID);
        }
        else if (state == 0x01000200)
        {
            _soaked.Remove(actor.InstanceID);
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].ActorID == actor.InstanceID)
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.PunishingRay)
        {
            Towers.Clear();
            _soaked.Clear();
        }
    }

    public override void Update()
    {
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            var id = Towers[i].ActorID;
            var a = WorldState.Actors.Find(id);
            if (a == null || a.IsDestroyed || a.IsDead || a.EventState == 7)
            {
                _soaked.Remove(id);
                Towers.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!EnableHints || Towers.Count == 0)
        {
            return;
        }

        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            if (towers[i].IsInside(actor))
            {
                hints.Add("Soak the puddle!", false);
                return;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            if (!IsSoaked(towers[i]))
            {
                hints.Add("Soak an empty puddle!");
                return;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var inTower = false;
        for (var i = 0; i < towers.Length; ++i)
        {
            if (towers[i].IsInside(pc))
            {
                inTower = true;
                break;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            var safe = t.IsInside(pc) || !inTower && !IsSoaked(t);
            t.Shape.Outline(Arena, t.Position, t.Rotation, safe ? Colors.Safe : Colors.Object, 2f);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc) { }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!EnableHints || Towers.Count == 0)
        {
            return;
        }

        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.IsInside(actor))
            {
                hints.AddForbiddenZone(t.InvertedShapeDistance ?? t.Shape.InvertedDistance(t.Position, t.Rotation), t.Activation);
                return;
            }
        }
        var emptyCount = 0;
        var firstActivation = DateTime.MaxValue;
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!IsSoaked(t))
            {
                ++emptyCount;
                if (t.Activation < firstActivation)
                {
                    firstActivation = t.Activation;
                }
            }
        }
        if (emptyCount > 0)
        {
            var shapes = new ShapeDistance[emptyCount];
            var idx = 0;
            for (var i = 0; i < towers.Length; ++i)
            {
                ref readonly var t = ref towers[i];
                if (!IsSoaked(t))
                {
                    shapes[idx++] = new SDCircle(t.Position, 2.8f);
                }
            }
            hints.AddForbiddenZone(new SDInvertedUnion(shapes), firstActivation);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 168, NameID = 4878, SortOrder = 2)]
public sealed class A22Forgall : BossModule
{
    public A22Forgall(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private A22Forgall(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(-300.00003f, -416.49481f), 29.5f, 96)],
        [new Rectangle(new(-300f, -386.82932f), 22.9f, 1.25f), new Rectangle(new(-300f, -446.47095f), 10.5f, 1f)]);
        return (arena.Center, arena);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.SummonedSuccubus => 3,
                (uint)OID.SummonedHaagenti or (uint)OID.SummonedDahak or (uint)OID.ShriveledTalon1 or (uint)OID.ShriveledTalon2 or (uint)OID.ShriveledTalon3 or (uint)OID.ShriveledTalon4 => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ShriveledTalon1));
        Arena.Actors(Enemies((uint)OID.ShriveledTalon2));
        Arena.Actors(Enemies((uint)OID.ShriveledTalon3));
        Arena.Actors(Enemies((uint)OID.ShriveledTalon4));
        Arena.Actors(Enemies((uint)OID.SummonedDahak));
        Arena.Actors(Enemies((uint)OID.SummonedSuccubus));
        Arena.Actors(Enemies((uint)OID.SummonedHaagenti));
    }
}

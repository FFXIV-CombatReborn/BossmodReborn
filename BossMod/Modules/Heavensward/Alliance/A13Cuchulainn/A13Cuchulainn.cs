namespace BossMod.Heavensward.Alliance.A13Cuchulainn;

class CorrosiveBile(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCone _shape = new(25f, 45f.Degrees());
    private int _ticks;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_aoes.Count > 0 && (WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(1f) || Module.PrimaryActor.IsDead))
        {
            _aoes.Clear();
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CorrosiveBile1)
        {
            _aoes.Clear();
            _aoes.Add(new(_shape, caster.Position.Quantized(), spell.Rotation, Module.CastFinishAt(spell, 5.5f)));
            _ticks = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.CorrosiveBile2)
        {
            ++NumCasts;
            if (++_ticks >= 5)
            {
                _aoes.Clear();
            }
        }
    }
}

class FlailingTentacles2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlailingTentacles2, new AOEShapeRect(32.5f, 3.5f));
class Beckon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Beckon, new AOEShapeCone(36.875f, 30f.Degrees()));
class Pestilence(BossModule module) : Components.RaidwideCast(module, (uint)AID.Pestilence);
class BlackLung(BossModule module) : Components.RaidwideCast(module, (uint)AID.BlackLung);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Gyrtower, (uint)OID.PlanarFissure, (uint)OID.Foobar]);

class Devour(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(10f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_aoes.Count > 0 && WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(1.5d))
        {
            _aoes.Clear();
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Beckon)
        {
            _aoes.Clear();
            _aoes.Add(new(_shape, caster.Position.Quantized(), default, WorldState.FutureTime(2.3d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Devour)
        {
            ++NumCasts;
            _aoes.Clear();
        }
    }
}

class BileBombardment(BossModule module) : Components.VoidzoneAtCastTarget(module, 8f, (uint)AID.BileBombardment, GetVoidzones, 1.0f)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.BilePuddle);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (e.EventState != 7)
            {
                active.Add(e);
            }
        }
        return active;
    }
}

class BileBelow(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BileBelow)
        {
            var center = Arena.Center;
            var shape = new AOEShapeCustom(center, [new Circle(new(288f, 138.75f), 29.5f)], [new Circle(new(273.85f, 124.59f), 3.5f), new Circle(new(273.85f, 152.88f), 3.5f), new Circle(new(302.11f, 124.59f), 3.5f), new Circle(new(302.11f, 152.88f), 3.5f)]);
            _aoes.Clear();
            _aoes.Add(new(shape, center, default, Module.CastFinishAt(spell), shapeDistance: shape.Distance(center, default)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BileBelow)
        {
            ++NumCasts;
            _aoes.Clear();
        }
    }
}

class BlackPhlegm(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.BlackPhlegm)
        {
            Towers.Add(new(actor.Position, 3.5f, 1, 24, activation: WorldState.FutureTime(10d), actorID: actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Corruption or (uint)AID.GrandCorruption)
        {
            var count = Towers.Count;
            for (var i = count - 1; i >= 0; --i)
            {
                if (Towers[i].ActorID == caster.InstanceID)
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        var count = Towers.Count;
        for (var i = count - 1; i >= 0; --i)
        {
            var a = WorldState.Actors.Find(Towers[i].ActorID);
            if (a == null || a.IsDead || a.IsDestroyed)
            {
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
                hints.Add("Soak the tower!", false);
                return;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            if (towers[i].NumInside(Module) == 0)
            {
                hints.Add("Soak an empty tower!");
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
            var safe = t.IsInside(pc) || !inTower && t.NumInside(Module) == 0;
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
            if (t.NumInside(Module) == 0)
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
                if (t.NumInside(Module) == 0)
                {
                    shapes[idx++] = new SDCircle(t.Position, 3.5f);
                }
            }
            hints.AddForbiddenZone(new SDInvertedUnion(shapes), firstActivation);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 120, NameID = 4626, SortOrder = 3)]
public class A13Cuchulainn(WorldState ws, Actor primary) : BossModule(ws, primary, new(288, 138.5f), new ArenaBoundsCircle(29.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Gyrtower));
        Arena.Actors(Enemies((uint)OID.PlanarFissure));
        Arena.Actors(Enemies((uint)OID.Foobar));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID is (uint)OID.Gyrtower or (uint)OID.PlanarFissure or (uint)OID.Foobar ? 1 : 0;
        }
    }
}

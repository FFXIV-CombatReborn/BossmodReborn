namespace BossMod.Heavensward.Dungeon.D16GreatGubalLibraryHard.D163Strix;

public enum OID : uint
{
    Boss = 0x176E, // R=2.340
    BehemothWard = 0x176F, // R=8.700
    Meteor = 0x1770, // R=2.400
    Helper = 0x1B2, // R=0.500
    LevitationCircle = 0x1E9582, // R=0.500
    WaterCircle = 0x1EA1D4, // R=0.500
    GravityCircle = 0x1EA1E2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    CheckOut = 6478, // Check Out, 3.0s base cast
    Levitation = 6479, // Helper->self, 3.0s cast, range 6 circle
    Gravity = 6480, // Helper->self, 3.0s cast, range 5 circle
    Darkness = 6484, // Boss->player, no cast, single-target
    DarknessII = 6485, // Boss->self, 3.0s cast, range 100 circle
    Quakes = 6486, // Boss->self, 7.0s cast, range 100 circle
    TornadosVisual = 6487, // On the Properties of Tornados, 7.0s base cast
    Tornados = 6488, // On the Properties of Tornados, 4y circle
    Imps = 6489, // Boss->self, 3.0s cast, range 100 circle
    ThunderIIIVisual = 6490, // On the Properties of Thunder III, 6.0s base cast
    ThunderIII = 6491, // Helper->player, no cast, range 3 circle
    EclipticMeteor = 6492, // Helper->self, no cast, range 100 circle
    EclipticMeteorVisual = 6493, // BehemothWard->self, 24.0s cast, range 100 circle
    MeteorImpact = 6494, // Helper->location, 5.0s cast, range 52 circle
    Comet = 6505 // Helper->location, 3.0s cast, range 4 circle
}

public enum SID : uint
{
    Levitation = 12, // none->player, extra=0x0
    Leaden = 67, // none->player, extra=0x1E
    LightningResistanceDownII = 1026, // Boss->player, extra=0x0
    Imp = 1134 // Boss->player, extra=0x30
}

public enum IconID : uint
{
    ThunderIII = 24 // player->self
}

sealed class DarknessII(BossModule module) : Components.RaidwideCast(module, (uint)AID.DarknessII);
sealed class Imps(BossModule module) : Components.CastHint(module, (uint)AID.Imps, "Turns players into imps");
sealed class ThunderIII(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.ThunderIII, (uint)AID.ThunderIII, 3f, 7d);
sealed class LevitationDrop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Levitation, 6f);
sealed class GravityDrop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Gravity, 5f);
sealed class MeteorImpact(BossModule module) : Components.ProximityAOEs(module, (uint)AID.MeteorImpact, 15f);
sealed class Comet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Comet, 4f);

abstract class PropertyCircles(BossModule module, uint circleOID, uint statusID, uint resolveCast, uint resolveEvent, float radius, string hint) : BossComponent(module)
{
    private readonly List<Actor> _circles = module.Enemies(circleOID);
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == resolveCast)
        {
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == resolveEvent)
        {
            _activation = default;
        }
    }

    private List<Actor> ActiveCircles()
    {
        List<Actor> active = [];
        var count = _circles.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _circles[i];
            if (c.EventState != 7)
            {
                active.Add(c);
            }
        }
        return active;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_activation != default && ActiveCircles().Count != 0)
        {
            hints.Add(hint, actor.FindStatus(statusID) == null);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation == default)
        {
            return;
        }
        var active = ActiveCircles();
        var count = active.Count;
        if (count == 0)
        {
            return;
        }
        var shapes = new ShapeDistance[count];
        for (var i = 0; i < count; ++i)
        {
            shapes[i] = new SDCircle(active[i].Position, radius - 0.5f);
        }
        hints.AddForbiddenZone(new SDInvertedUnion(shapes), _activation);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var active = ActiveCircles();
        var count = active.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_activation != default)
            {
                Arena.ZoneCircle(active[i].Position, radius, Colors.SafeFromAOE);
            }
            else
            {
                Arena.AddCircleUnfilled(active[i].Position, radius, Colors.Object);
            }
        }
    }
}

sealed class Quakes(BossModule module) : PropertyCircles(module, (uint)OID.LevitationCircle, (uint)SID.Levitation, (uint)AID.Quakes, (uint)AID.Quakes, 6f, "Stand in a levitation circle!");
sealed class Tornados(BossModule module) : PropertyCircles(module, (uint)OID.GravityCircle, (uint)SID.Leaden, (uint)AID.TornadosVisual, (uint)AID.Tornados, 5f, "Stand in a gravity circle!");

sealed class WaterCircles(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _circles = module.Enemies((uint)OID.WaterCircle);
    private const float Radius = 3.5f;

    private static bool IsImp(Actor actor) => actor.FindStatus((uint)SID.Imp) != null;

    private List<Actor> ActiveCircles()
    {
        List<Actor> active = [];
        var count = _circles.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _circles[i];
            if (c.EventState != 7)
            {
                active.Add(c);
            }
        }
        return active;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var active = ActiveCircles();
        var count = active.Count;
        if (count == 0)
        {
            return;
        }
        if (IsImp(actor))
        {
            hints.Add("Step in a green circle to cleanse Imp!");
            return;
        }
        for (var i = 0; i < count; ++i)
        {
            if (actor.Position.InCircle(active[i].Position, Radius))
            {
                hints.Add("GTFO from green circle!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var active = ActiveCircles();
        var count = active.Count;
        if (count == 0)
        {
            return;
        }
        if (IsImp(actor))
        {
            var shapes = new ShapeDistance[count];
            for (var i = 0; i < count; ++i)
            {
                shapes[i] = new SDCircle(active[i].Position, Radius - 0.5f);
            }
            hints.AddForbiddenZone(new SDInvertedUnion(shapes));
            return;
        }
        for (var i = 0; i < count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(active[i].Position, Radius));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var active = ActiveCircles();
        var count = active.Count;
        if (count == 0)
        {
            return;
        }
        var color = IsImp(pc) ? Colors.SafeFromAOE : Colors.AOE;
        for (var i = 0; i < count; ++i)
        {
            Arena.ZoneCircle(active[i].Position, Radius, color);
        }
    }
}

sealed class TornadosSpread(BossModule module) : Components.GenericStackSpread(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.TornadosVisual)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var len = party.Length;
        var activation = Module.CastFinishAt(spell, 0.9d);
        for (var i = 0; i < len; ++i)
        {
            Spreads.Add(new(party[i], 4f, activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Tornados)
        {
            Spreads.Clear();
        }
    }
}

sealed class EclipticMeteor(BossModule module) : Components.GenericLineOfSightAOE(module, (uint)AID.EclipticMeteor, 100f)
{
    private static readonly WPos MeteorOrigin = new(364f, -154f);
    private Actor? _caster;

    private void Refresh()
    {
        if (_caster?.CastInfo == null)
        {
            return;
        }

        var meteors = Module.Enemies((uint)OID.Meteor);
        List<(WPos, float)> blockers = [];
        var count = meteors.Count;
        for (var i = 0; i < count; ++i)
        {
            var m = meteors[i];
            if (!m.IsDeadOrDestroyed)
            {
                blockers.Add((m.Position, m.HitboxRadius));
            }
        }
        if (blockers.Count == 0)
        {
            return;
        }

        var activation = Module.CastFinishAt(_caster.CastInfo, 1d);
        Modify(MeteorOrigin, blockers, activation);
        Safezones.Clear();
        AddSafezone(activation);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EclipticMeteorVisual)
        {
            _caster = caster;
            Refresh();
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Meteor)
        {
            Refresh();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.EclipticMeteor)
        {
            _caster = null;
            Safezones.Clear();
            Modify(null, []);
        }
    }
}

sealed class D163StrixStates : StateMachineBuilder
{
    public D163StrixStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DarknessII>()
            .ActivateOnEnter<Imps>()
            .ActivateOnEnter<ThunderIII>()
            .ActivateOnEnter<LevitationDrop>()
            .ActivateOnEnter<GravityDrop>()
            .ActivateOnEnter<MeteorImpact>()
            .ActivateOnEnter<Comet>()
            .ActivateOnEnter<Quakes>()
            .ActivateOnEnter<Tornados>()
            .ActivateOnEnter<WaterCircles>()
            .ActivateOnEnter<TornadosSpread>()
            .ActivateOnEnter<EclipticMeteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 196, NameID = 5219)]
public sealed class D163Strix(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Circle(new(364f, -154f), 24.5f), new Rectangle(new(340.5f, -154f), 1.6f, 4.9f)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Meteor), Colors.Object, true);
    }
}

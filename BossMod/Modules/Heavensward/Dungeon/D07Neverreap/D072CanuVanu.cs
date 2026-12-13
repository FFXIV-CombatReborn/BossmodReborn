namespace BossMod.Heavensward.Dungeon.D07Neverreap.D072CanuVanu;

public enum OID : uint
{
    Boss = 0xF82, // R=1.600
    CanuVanusTotem = 0xEC8, // R=1.000
    Helper = 0x19A, // R=0.500
    Totem1 = 0x1E997D, // R=0.500
    Totem2 = 0x1E997E, // R=0.500
    Totem3 = 0x1E997F, // R=0.500
    Totem4 = 0x1E9980, // R=0.500
    Totem5 = 0x1E9981, // R=0.500
    Totem6 = 0x1E9982 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/CanuVanusTotem->player, no cast, single-target

    SacredTotemVisual = 4108, // Boss->self, 5.0s cast, single-target
    SacredTotem = 4109, // Helper->location, no cast, range 1 circle
    TotemChant = 4110, // Boss->location, 12.0s cast, range 12 circle
    VanuStripe = 4111, // Boss->self, 2.0s cast, range 9+R 90.000-degree cone
    Morrowcloud = 4112, // Boss->player, 2.0s cast, single-target
    Wriggle = 4985 // CanuVanusTotem->location, 1.0s cast, range 6 circle
}

public enum SID : uint
{
    Bleeding = 273, // Boss->player, extra=0x0
    Invincibility = 325, // none->Boss, extra=0x0
    DamageUp = 443 // Damage dealt is increased.
}

public enum IconID : uint
{
    SacredTotem = 23 // player->self
}

sealed class VanuStripe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VanuStripe, new AOEShapeCone(10.6f, 45f.Degrees()));
sealed class Morrowcloud(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Morrowcloud, "Bleed");
sealed class Wriggle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wriggle, 6f);
sealed class Bleeding(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Bleeding, "Bleeding", "made to bleed");

sealed class SacredTotem(BossModule module) : Components.GenericAOEs(module, (uint)AID.SacredTotem, "Drop totem away from existing totems!")
{
    private static readonly AOEShapeCircle _circle = new(24f);
    private Actor? _target;
    private DateTime _activation;
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (actor != _target)
        {
            return [];
        }
        _aoes.Clear();
        for (var i = 0; i < D072CanuVanu.TotemOIDs.Length; ++i)
        {
            var list = Module.Enemies(D072CanuVanu.TotemOIDs[i]);
            var count = list.Count;
            for (var j = 0; j < count; ++j)
            {
                var t = list[j];
                if (t.EventState != 7)
                {
                    _aoes.Add(new(_circle, t.Position, default, _activation));
                }
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.SacredTotem)
        {
            _target = actor;
            _activation = WorldState.FutureTime(5d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SacredTotemVisual)
        {
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SacredTotemVisual)
        {
            _target = null;
            _aoes.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.SacredTotem)
        {
            _target = null;
            _aoes.Clear();
        }
    }
}

sealed class CanuVanusTotem(BossModule module) : Components.Adds(module, (uint)OID.CanuVanusTotem, 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill Canu Vanu's Totem to remove the boss's invincibility!");
        }
    }
}

sealed class TotemChant(BossModule module) : Components.GenericAOEs(module, (uint)AID.TotemChant)
{
    private static readonly AOEShapeCircle circle = new(12f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    private List<Actor> Totems()
    {
        var result = new List<Actor>();
        for (var i = 0; i < D072CanuVanu.TotemOIDs.Length; ++i)
        {
            var list = Module.Enemies(D072CanuVanu.TotemOIDs[i]);
            var count = list.Count;
            for (var j = 0; j < count; ++j)
            {
                var t = list[j];
                if (t.EventState != 7)
                {
                    result.Add(t);
                }
            }
        }
        return result;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(circle, spell.LocXZ, default, Module.CastFinishAt(spell), Colors.FutureVulnerable, false)];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_aoe.Length == 0)
        {
            return;
        }
        var totems = Totems();
        var center = _aoe[0].Origin;
        var inside = 0;
        var count = totems.Count;
        for (var i = 0; i < count; ++i)
        {
            if (totems[i].Position.InCircle(center, 12f))
            {
                ++inside;
            }
        }
        if (inside != 0)
        {
            hints.Add($"Carry {inside} totem(s) out of the purple circle!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var totems = Totems();
        var count = totems.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = totems[i];
            var inside = _aoe.Length != 0 && t.Position.InCircle(_aoe[0].Origin, 12f);
            Arena.Actor(t, inside ? Colors.Danger : Colors.Object, true);
        }
    }
}

sealed class D072CanuVanuStates : StateMachineBuilder
{
    public D072CanuVanuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VanuStripe>()
            .ActivateOnEnter<Morrowcloud>()
            .ActivateOnEnter<Wriggle>()
            .ActivateOnEnter<Bleeding>()
            .ActivateOnEnter<SacredTotem>()
            .ActivateOnEnter<CanuVanusTotem>()
            .ActivateOnEnter<TotemChant>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 33, NameID = 3734)]
public sealed class D072CanuVanu(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public static readonly uint[] TotemOIDs = [(uint)OID.Totem1, (uint)OID.Totem2, (uint)OID.Totem3, (uint)OID.Totem4, (uint)OID.Totem5, (uint)OID.Totem6];
    private static readonly WPos[] vertices = [new(170f, 10.1f), new(177.4f, 8.2f), new(183.3f, 3.9f), new(187.4f, 0.2f), new(188.9f, -3.2f), new(190.1f, -10.2f), new(189.7f, -13.7f),
        new(187.9f, -18.5f), new(185.4f, -22.8f), new(175.8f, -28f), new(173f, -28.8f), new(170f, -28.7f), new(167f, -28.9f), new(165.7f, -27.9f), new(162.9f, -27.2f), new(158.9f, -25.3f),
        new(155.4f, -22.2f), new(152.9f, -18.2f), new(152.2f, -15.1f), new(151.3f, -13.6f), new(151.2f, -7f), new(151.3f, -5.2f), new(153.8f, -0.6f), new(154.8f, 3.2f), new(156f, 4.6f),
        new(159.1f, 6.9f), new(168.1f, 10.1f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

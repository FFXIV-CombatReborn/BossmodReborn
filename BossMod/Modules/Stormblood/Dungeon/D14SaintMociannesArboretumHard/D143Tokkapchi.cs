namespace BossMod.Stormblood.Dungeon.D14SaintMociannesArboretumHard.D143Tokkapchi;

public enum OID : uint
{
    Boss = 0x242B, // R=3.600
    MuddyDorpokkur = 0x242C, // R=1.200
    MudSlime = 0x242E, // R=1.000
    Helper = 0x233C, // R=0.500
    MudFloor = 0x1EA1A1, // R=2.000
    QuagmireVoidzone = 0x1EA9FA // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // attack, single-target
    MuddyPuddles = 12576, // MuddyDorpokkur->self, 5.0s cast, range 4 circle
    Mudsling = 12597, // Boss->player, 3.0s cast, single-target
    Quickmire = 12598,
    MudPie = 12599, // Boss->self, 3.0s cast, single-target
    QuagmireVisual = 12600, // Boss->self, 5.0s cast, single-target
    Quagmire1 = 12601, // spread marker
    RoyalFlush = 12602, // Boss->self, 5.0s cast, range 8 circle
    BogBequest = 12603, // Boss->self, 5.0s cast, range 10-20 donut
    FeculentFlood = 12604, // Boss->self, 8.0s cast, range 40 60.000-degree cone
    FromMud = 12605, // Boss->self, no cast, single-target
    Teleport = 12606,
    Quagmire2 = 12828, // Helper->players, no cast, range 6 circle
    Rapture = 13196, // MudSlime->self, 3.0s cast, range 6 circle
    Corrupture1 = 13197, // MudSlime->self, 3.0s cast, range 60 circle
    Corrupture2 = 13216 // MudSlime->self, 3.0s cast, range 60 circle
}

public enum IconID : uint
{
    Quagmire = 139 // player->self
}

sealed class Mudsling(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Mudsling);
sealed class RoyalFlush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RoyalFlush, 10f);
sealed class BogBequest(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BogBequest, new AOEShapeDonut(10f, 20f));
sealed class FeculentFlood(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FeculentFlood, new AOEShapeCone(40f, 30f.Degrees()));
sealed class MuddyPuddles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MuddyPuddles, 4f);
sealed class Rapture(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rapture, 6f);
sealed class Corrupture(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Corrupture1, (uint)AID.Corrupture2]);
sealed class MuddyDorpokkur(BossModule module) : Components.Adds(module, (uint)OID.MuddyDorpokkur, 1);

sealed class MudSlime(BossModule module) : Components.AddsPointless(module, (uint)OID.MudSlime)
{
    public override void DrawArenaForeground(int pcSlot, Actor pc) => Arena.Actors(Actors, Colors.Object);

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var active = ActiveActors;
        for (var i = 0; i < active.Count; ++i)
        {
            var slime = active[i];
            var onCleanPlatform = false;
            for (var p = 0; p < D143Tokkapchi.PlatformCenters.Length; ++p)
            {
                var platform = D143Tokkapchi.PlatformCenters[p];
                if (!D143Tokkapchi.IsPlatformDirty(Module, platform) && slime.Position.InCircle(platform, D143Tokkapchi.PlatformRadius))
                {
                    onCleanPlatform = true;
                    break;
                }
            }
            if (!onCleanPlatform)
            {
                hints.Add("Knock Mud Slime onto a clean platform!");
                return;
            }
        }
    }
}

sealed class Quagmire(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Quagmire, (uint)AID.Quagmire1, 6f, 5.2d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Quagmire1 or (uint)AID.Quagmire2)
        {
            Spreads.Clear();
        }
    }
}

sealed class QuagmirePlatforms(BossModule module) : Components.GenericAOEs(module, warningText: "Don't drop Quagmire on a platform!")
{
    private static readonly AOEShapeCircle _shape = new(D143Tokkapchi.PlatformRadius);
    private readonly Quagmire _quagmire = module.FindComponent<Quagmire>()!;
    private readonly List<AOEInstance> _aoes = [with(4)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (!_quagmire.IsSpreadTarget(actor))
        {
            return [];
        }

        var activation = _quagmire.Spreads.Count != 0 ? _quagmire.Spreads[0].Activation : default;
        for (var i = 0; i < D143Tokkapchi.PlatformCenters.Length; ++i)
        {
            var platform = D143Tokkapchi.PlatformCenters[i];
            if (!D143Tokkapchi.IsPlatformDirty(Module, platform))
            {
                _aoes.Add(new(_shape, platform, default, activation));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }
}

sealed class Quickmire(BossModule module) : Components.GenericAOEs(module, (uint)AID.Quickmire)
{
    private bool _active;
    private DateTime _activation;
    private int _cachedMask = -1;
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.MudFloor && actor.Position.AlmostEqual(D143Tokkapchi.ArenaCenter, 2f) && state == 0x00010002u)
        {
            var slimes = Module.Enemies((uint)OID.MudSlime);
            var hasSlime = false;
            for (var i = 0; i < slimes.Count; ++i)
            {
                if (!slimes[i].IsDead && slimes[i].IsTargetable)
                {
                    hasSlime = true;
                    break;
                }
            }
            _active = true;
            _activation = WorldState.FutureTime(hasSlime ? 10d : 8d);
            _cachedMask = -1;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Quickmire)
        {
            _active = false;
            _cachedMask = -1;
            _aoe = [];
        }
    }

    public override void Update()
    {
        if (!_active)
        {
            return;
        }

        var cleanMask = 0;
        for (var i = 0; i < D143Tokkapchi.PlatformCenters.Length; ++i)
        {
            if (!D143Tokkapchi.IsPlatformDirty(Module, D143Tokkapchi.PlatformCenters[i]))
            {
                cleanMask |= 1 << i;
            }
        }

        if (cleanMask != _cachedMask)
        {
            _cachedMask = cleanMask;
            List<Shape> shapes = [with(4)];
            for (var i = 0; i < D143Tokkapchi.PlatformCenters.Length; ++i)
            {
                if ((cleanMask & (1 << i)) != 0)
                {
                    shapes.Add(new Circle(D143Tokkapchi.PlatformCenters[i], D143Tokkapchi.PlatformRadius));
                }
            }
            if (shapes.Count == 0)
            {
                _aoe = [];
            }
            else
            {
                var shape = new AOEShapeCustom(Arena.Center, shapes, invertForbiddenZone: true);
                _aoe = [new(shape, Arena.Center, default, _activation, Colors.SafeFromAOE, shapeDistance: shape.Distance(Arena.Center, default))];
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_aoe.Length != 0 && !_aoe[0].Check(actor.Position))
        {
            hints.Add("Stand on a clean platform!");
        }
    }
}

sealed class QuagmireVoidzone(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.QuagmireVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class D143TokkapchiStates : StateMachineBuilder
{
    public D143TokkapchiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Mudsling>()
            .ActivateOnEnter<Quickmire>()
            .ActivateOnEnter<RoyalFlush>()
            .ActivateOnEnter<BogBequest>()
            .ActivateOnEnter<FeculentFlood>()
            .ActivateOnEnter<MuddyPuddles>()
            .ActivateOnEnter<Rapture>()
            .ActivateOnEnter<Corrupture>()
            .ActivateOnEnter<MuddyDorpokkur>()
            .ActivateOnEnter<MudSlime>()
            .ActivateOnEnter<Quagmire>()
            .ActivateOnEnter<QuagmirePlatforms>()
            .ActivateOnEnter<QuagmireVoidzone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 584, NameID = 7662)]
public sealed class D143Tokkapchi : BossModule
{
    public static readonly WPos ArenaCenter = new(352.63f, -350.73f);
    public static readonly WPos[] PlatformCenters = [new(352.63f, -362.04f), new(363.94f, -350.73f), new(352.63f, -339.41f), new(341.32f, -350.73f)];
    public const float PlatformRadius = 6f;

    public D143Tokkapchi(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private D143Tokkapchi(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom(
            [new Circle(ArenaCenter, 19.5f)],
            [new Rectangle(new(338.76f, -336.86f), 20f, 1.25f, -45f.Degrees())]
        );
        return (arena.Center, arena);
    }

    public static bool IsPlatformDirty(BossModule module, WPos platform)
    {
        var zones = module.Enemies((uint)OID.QuagmireVoidzone);
        for (var i = 0; i < zones.Count; ++i)
        {
            var z = zones[i];
            if (z.EventState != 7 && z.Position.InCircle(platform, 2f))
            {
                return true;
            }
        }
        return false;
    }
}

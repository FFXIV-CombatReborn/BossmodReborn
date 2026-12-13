namespace BossMod.Stormblood.Dungeon.D14SaintMociannesArboretumHard.D141Nullchu;

public enum OID : uint
{
    Boss = 0x242F, // R=6.000
    Raskovnik = 0x2430, // R=1.600
    Helper = 0x233C, // R=0.500
    SludgeVoidzone = 0x1EA9F9 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 6499, // Boss->player, no cast, single-target
    VineWhip = 11848, // Boss->player, 3.0s cast, single-target
    OdiousAir = 11849, // Boss->self, 3.3s cast, range 8+R 120.000-degree cone
    FaultWarren = 11850, // stack on cast target
    TaprootVisual = 11851, // Boss->self, 4.0s cast, single-target
    Taproot = 11852, // Helper->self, no cast, range 7 circle
    SludgeBombVisual = 11853, // Boss->self, no cast, single-target
    SludgeBomb = 11854, // Helper->self, 3.0s cast, range 6 circle
    Devour = 11855, // Boss->location, 4.0s cast, single-target
    OdiousAtmosphereVisual = 11856, // Boss->self, 1.5s cast, range 40+R 180.000-degree cone
    OdiousAtmosphere = 11857 // Helper->self, no cast, range 40+R ?-degree cone
}

public enum IconID : uint
{
    SludgeBomb = 1, // player->self
    FaultWarren = 62, // player->self
    Taproot = 141 // player->self
}

public enum SID : uint
{
    Poison = 559 // Helper->player, extra=0x0
}

sealed class VineWhip(BossModule module) : Components.SingleTargetCast(module, (uint)AID.VineWhip);
sealed class OdiousAir(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OdiousAir, new AOEShapeCone(14f, 60f.Degrees()));
sealed class FaultWarren(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FaultWarren, 6f, 4, 4);
sealed class SludgeBombBait(BossModule module) : Components.BaitAwayIcon(module, 6f, (uint)IconID.SludgeBomb, (uint)AID.SludgeBombVisual, 3.6d);

sealed class SludgeBomb(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.SludgeBomb, GetVoidzones, 2.4d)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.SludgeVoidzone);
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

sealed class Taproot(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Taproot, (uint)AID.Taproot, 7f, 5.5d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Taproot)
        {
            Spreads.Clear();
        }
    }
}

sealed class OdiousAtmosphere(BossModule module) : Components.GenericAOEs(module, (uint)AID.OdiousAtmosphere)
{
    private static readonly AOEShapeCone _shape = new(40.5f, 90f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Devour)
        {
            _aoe = [new(_shape, spell.LocXZ, Angle.FromDirection(D141Nullchu.ArenaCenter - spell.LocXZ), Module.CastFinishAt(spell, 5.7d))];
            NumCasts = 0;
        }
        else if (spell.Action.ID == (uint)AID.OdiousAtmosphereVisual)
        {
            _aoe = [new(_shape, caster.Position, spell.Rotation, Module.CastFinishAt(spell, 1.7d))];
            NumCasts = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.OdiousAtmosphere && ++NumCasts == 5)
        {
            _aoe = [];
        }
    }
}

sealed class Poison(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Poison, "Poison", "poisoned");

sealed class D141NullchuStates : StateMachineBuilder
{
    public D141NullchuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VineWhip>()
            .ActivateOnEnter<OdiousAir>()
            .ActivateOnEnter<FaultWarren>()
            .ActivateOnEnter<SludgeBombBait>()
            .ActivateOnEnter<SludgeBomb>()
            .ActivateOnEnter<Taproot>()
            .ActivateOnEnter<OdiousAtmosphere>()
            .ActivateOnEnter<Poison>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 584, NameID = 7659)]
public sealed class D141Nullchu : BossModule
{
    public static readonly WPos ArenaCenter = new(0f, -82.15f);

    public D141Nullchu(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private D141Nullchu(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom(
            [new Circle(ArenaCenter, 19.5f)],
            [new Rectangle(new(-0.05f, -62.07f), 20f, 1.26f), new Rectangle(new(17.97f, -90.68f), 20f, 1.25f, -64.5f.Degrees())]
        );
        return (arena.Center, arena);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Raskovnik), Colors.Object);
    }
}

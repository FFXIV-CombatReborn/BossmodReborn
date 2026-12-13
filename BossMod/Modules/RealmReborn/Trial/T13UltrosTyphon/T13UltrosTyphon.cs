namespace BossMod.RealmReborn.Trial.T13UltrosTyphon;

public enum OID : uint
{
    Boss = 0xD27, // R=5.100
    Typhon = 0xD26, // R=4.500
    TyphonHelper = 0xD28, // R=0.500
    UltrosHelper = 0xD29, // R=0.500
    Tentacle = 0xD2A, // R=7.200
    TyphonSpinA = 0xD2B, // R=1.000
    TyphonSpinB = 0xD2C, // R=1.500
    WeightHelper = 0xD2D, // R=1.000
    SummaRudis = 0xD2F // R=0.500
}

public enum AID : uint
{
    SevereSnort = 3117, // Typhon->self, 10.0s cast, range 40 circle, knocks everyone off the platform
    SnortInstant = 3118, // Snort, 40y circle + hitbox
    Snortsault = 3119, // Typhon->self, 5.0s cast, single-target
    SnortsaultCone = 3120, // TyphonHelper->self, no cast, range 20+R 60.000-degree cone
    SnortsaultCenter = 3121, // TyphonHelper->self, no cast, range 5 circle
    FUNGAH = 3122, // spread on cast targets
    FUNGAHKnockback = 3123, // FUNGAH, 8y circle
    Fungah = 3125, // Typhon->self, no cast, range 8+R 90.000-degree cone
    Fungahhh = 3126, // Typhon->self, 2.5s cast, range 8+R 90.000-degree cone
    Fireball = 3127, // Typhon->location, 3.5s cast, range 8 circle
    Grind = 3128, // Typhon->player, no cast, single-target
    BosomBuddiesTyphon = 3129, // Typhon->Boss, no cast, single-target
    FourTonzeWeightVisual = 3130, // Boss->self, 2.5s cast, single-target
    FourTonzeWeight = 3131, // WeightHelper->self, 2.5s cast, range 4 circle
    ImpSong = 3132, // Boss->self, no cast, range 40 circle
    AquaBreath = 3133, // Boss->self, no cast, range 8+R 90.000-degree cone
    Megavolt = 3134, // Boss->self, 3.5s cast, range 6+R circle
    Wallop = 3136, // Tentacle->self, 3.0s cast, range 19+R width 8 rect
    Clearout = 3137, // 20.2y 120° cone
    BosomBuddiesUltros = 3138, // Boss->Typhon, no cast, single-target
    ImpPunch = 3139, // player->Typhon/Boss, no cast, single-target, the only action imps have
    Snort = 3159 // Snort, 3.0s base cast, 40y circle + hitbox
}

public enum SID : uint
{
    Invigoration = 611, // none->Typhon/TyphonHelper, extra=0x8/0x7
    WetPlate = 612, // none->player, extra=0x1
    Imp = 613, // Boss->player, extra=0x6
    DownForTheCount = 625 // WeightHelper->player, extra=0x0
}

sealed class Megavolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Megavolt, 11.1f);
sealed class Fungahhh(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fungahhh, new AOEShapeCone(12.5f, 45f.Degrees()));
sealed class FungahhhKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Fungahhh, 20f, shape: new AOEShapeCone(12.5f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 8f);
sealed class FourTonzeWeight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FourTonzeWeight, 4f);
sealed class Wallop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wallop, new AOEShapeRect(26.2f, 4f));
sealed class Clearout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Clearout, new AOEShapeCone(20.2f, 60f.Degrees()));
abstract class EdgeKnockback(BossModule module, uint aid, float distance) : Components.SimpleKnockbacks(module, aid, distance)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        var c = Casters[0];
        if (IsImmune(slot, c.Activation))
        {
            return;
        }
        var typhons = Module.Enemies((uint)OID.Typhon);
        var origin = typhons.Count != 0 ? typhons[0].Position : c.Origin;
        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOrigin(Arena.Center, origin, Distance, T13UltrosTyphon.ArenaRadius), c.Activation);
    }
}

sealed class SevereSnort(BossModule module) : EdgeKnockback(module, (uint)AID.SevereSnort, 15f);
sealed class Snort(BossModule module) : EdgeKnockback(module, (uint)AID.Snort, 5f);

sealed class FungahEdge(BossModule module) : BossComponent(module)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var typhons = Module.Enemies((uint)OID.Typhon);
        if (typhons.Count == 0)
        {
            return;
        }
        var typhon = typhons[0];
        if (typhon.IsDead || typhon.TargetID != actor.InstanceID)
        {
            return;
        }
        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOrigin(Arena.Center, typhon.Position, 10f, T13UltrosTyphon.ArenaRadius), WorldState.FutureTime(3d));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var typhons = Module.Enemies((uint)OID.Typhon);
        if (typhons.Count == 0)
        {
            return;
        }
        var typhon = typhons[0];
        if (typhon.IsDead || typhon.TargetID != actor.InstanceID)
        {
            return;
        }
        if (!Arena.InBounds(Components.GenericKnockback.AwayFromSource(actor.Position, typhon.Position, 10f)))
        {
            hints.Add("Fungah would knock you off the platform!");
        }
    }
}
sealed class FUNGAH(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FUNGAH, 8f);
sealed class Fungah(BossModule module) : Components.Cleave(module, (uint)AID.Fungah, new AOEShapeCone(12.5f, 45f.Degrees()), [(uint)OID.Typhon]);

sealed class AquaBreath(BossModule module) : Components.Cleave(module, (uint)AID.AquaBreath, new AOEShapeCone(13.1f, 45f.Degrees()))
{
    private static bool IsImp(Actor actor) => actor.FindStatus((uint)SID.Imp) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!IsImp(actor))
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!IsImp(actor))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class Imps(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Imp) == null)
        {
            return;
        }

        if (actor.FindStatus((uint)SID.WetPlate) == null)
        {
            hints.Add("Get hit by Ultros' Aqua Breath!");
        }
        else
        {
            hints.Add("Imp Punch Typhon to remove Invigoration!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Imp) == null)
        {
            return;
        }

        if (actor.FindStatus((uint)SID.WetPlate) == null)
        {
            var ultros = Module.PrimaryActor;
            hints.GoalZones.Add(AIHints.GoalSingleTarget(ultros.Position + 8f * ultros.Rotation.ToDirection(), 3f, 5f));
        }
        else
        {
            var typhons = Module.Enemies((uint)OID.Typhon);
            if (typhons.Count != 0 && typhons[0] is var typhon && !typhon.IsDead)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(typhon, 3f, 5f));
            }
        }
    }
}

sealed class SnortsaultRotation(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _cone = new(20.5f, 30f.Degrees());
    private static readonly AOEShapeCircle _center = new(5f);
    private static readonly Angle _step = 6.45f.Degrees();
    private const double TickInterval = 0.64d;
    private const int Lookahead = 3;
    private const int MaxTicks = 56;
    private readonly List<AOEInstance> _aoes = [];
    private WPos _origin;
    private Angle _rotation;
    private DateTime _nextTick;
    private int _ticks;
    private bool _active;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (!_active)
        {
            return [];
        }

        _aoes.Clear();
        var remaining = Math.Min(Lookahead, MaxTicks - _ticks);
        for (var i = 0; i < remaining; ++i)
        {
            var rot = _rotation + i * _step;
            var activation = _nextTick.AddSeconds(i * TickInterval);
            _aoes.Add(new(_cone, _origin, rot, activation));
            _aoes.Add(new(_cone, _origin, rot + 180f.Degrees(), activation));
        }
        _aoes.Add(new(_center, _origin, default, _nextTick));
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void Update()
    {
        if (_active && WorldState.CurrentTime > _nextTick.AddSeconds(2d))
        {
            _active = false;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Snortsault)
        {
            _active = true;
            _ticks = 0;
            _origin = spell.LocXZ;
            _rotation = spell.Rotation + _step;
            _nextTick = Module.CastFinishAt(spell, 2.8d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.SnortsaultCenter)
        {
            return;
        }

        ++_ticks;
        _origin = caster.Position;
        _rotation = spell.Rotation + _step;
        _nextTick = WorldState.FutureTime(TickInterval);
        if (_ticks >= MaxTicks)
        {
            _active = false;
        }
    }
}

sealed class T13UltrosTyphonStates : StateMachineBuilder
{
    public T13UltrosTyphonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Megavolt>()
            .ActivateOnEnter<Fungahhh>()
            .ActivateOnEnter<FungahhhKnockback>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<FourTonzeWeight>()
            .ActivateOnEnter<Wallop>()
            .ActivateOnEnter<Clearout>()
            .ActivateOnEnter<SevereSnort>()
            .ActivateOnEnter<Snort>()
            .ActivateOnEnter<FUNGAH>()
            .ActivateOnEnter<Fungah>()
            .ActivateOnEnter<FungahEdge>()
            .ActivateOnEnter<AquaBreath>()
            .ActivateOnEnter<Imps>()
            .ActivateOnEnter<SnortsaultRotation>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && module.Enemies((uint)OID.Typhon) is var t && (t.Count == 0 || t[0].IsDeadOrDestroyed);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 81, NameID = 3047)]
public sealed class T13UltrosTyphon(WorldState ws, Actor primary) : BossModule(ws, primary, new(-258.08f, 18.11f), new ArenaBoundsCircle(ArenaRadius))
{
    public const float ArenaRadius = 19.5f;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Typhon));
        Arena.Actors(Enemies((uint)OID.Tentacle));
    }
}

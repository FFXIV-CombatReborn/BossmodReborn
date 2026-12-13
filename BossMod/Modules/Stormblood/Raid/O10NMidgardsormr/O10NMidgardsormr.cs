namespace BossMod.Stormblood.Raid.O10NMidgardsormr;

public enum OID : uint
{
    Boss = 0x2448, // R10.000
    BossSmall = 0x2449, // R4.550
    Helper = 0x233C, // R0.500
    Dragonfire = 0x244A, // R1.000
    AncientDragon = 0x244C, // R5.000
    ImmortalKey = 0x244D, // R1.000
}

public enum AID : uint
{
    AutoAttack = 12793, // Boss->player, no cast, single-target
    HorizontalSpin1 = 12743, // Boss->self, no cast, horizontal spin
    VerticalSpin1 = 12744, // Boss->self, no cast, vertical spin
    HorizontalSpin2 = 12745, // Boss->self, no cast, second horizontal spin
    VerticalSpin2 = 12747, // Boss->self, no cast, second vertical spin
    AzureWingsOut = 12749, // Helper->self, 1.0s cast, range 14 circle
    StygianMawIn = 12751, // Helper->self, 1.0s cast, range 10-40 donut
    BloodiedMaw = 12752, // Helper->self, 2.0s cast, range 30 width 18 cross
    EarthShaker = 12753, // Helper->self, no cast, cone on marked players
    AkhMorn = 12742, // Boss->player, 5.0s cast, range 6 circle
    AkhMornRepeat = 12795, // Boss->player, no cast, range 6 circle
    AkhMornInterval = 12873, // Boss->self, no cast, single-target
    Thunderstorm = 12754, // Helper->player, 5.0s cast, range 5 circle
    ThunderstormVisual = 12815, // Boss->self, 4.5s cast, single-target
    HorridRoar = 12755, // Helper->location, 3.5s cast, range 6 circle
    DryIce = 13874, // Helper->location, no cast, range 6 circle
    DryIceGrow = 13755, // Helper->self, 2.0s cast, range 9 circle
    DryIceGrowLarge = 13756, // Helper->self, 2.0s cast, range 12 circle
    Cauterize = 12865, // Boss->self, 4.5s cast, range 40+R width 20 rect
    ScarletThread = 13867, // Dragonfire->self, 2.0s cast, range 80+R width 4 rect
    AncientAuto = 870, // Ancient Dragon->player, no cast, single-target
    FrostBreath = 13294, // Ancient Dragon->self, no cast, range 15+R cone
    RimeWreath = 13295, // Ancient Dragon->self, 2.0s cast, range 100 circle
    Protostar = 12739, // BossSmall->self, no cast, single-target
    ProtostarRaidwide = 12757, // Helper->self, no cast, range 60 circle
    TailEnd = 12741, // Boss->player, 4.0s cast, single-target
    Exaflare = 13880, // Boss->self, 3.0s cast, single-target
    ExaflareFirst = 13871, // Helper->self, 4.0s cast, range 6 circle
    ExaflareMove = 13869, // Helper->location, no cast, range 6 circle
    NorthernCross = 13865, // Boss->self, 3.0s cast, range 60 circle
    AkhRhai = 13858, // Boss->self, 3.0s cast, single-target
    AkhRhaiFirst = 13872, // Helper->location, no cast, range 4 circle
    AkhRhaiPulse = 13860, // Helper->location, no cast, range 4 circle
}

public enum IconID : uint
{
    EarthShaker = 40, // player
    Stack = 62, // player
    DryIce = 67, // player
    Thunderstorm = 160, // player
}

public enum SID : uint
{
    ThinIce = 911, // extra/10 = slide distance
}

sealed class AmbientAether(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    private enum Spin { None, Horizontal, Vertical }

    private static readonly AOEShapeCircle Out = new(14);
    private static readonly AOEShapeDonut In = new(10, 40);
    private static readonly AOEShapeCross Cross = new(30, 9);

    private Spin _first;
    private AOEInstance? _aoe;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe is AOEInstance aoe ? _oneAOEInstance.Single(aoe) : [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.HorizontalSpin1:
                _first = Spin.Horizontal;
                break;
            case (uint)AID.VerticalSpin1:
                _first = Spin.Vertical;
                break;
            case (uint)AID.HorizontalSpin2:
                if (_first == Spin.Horizontal)
                {
                    _aoe = new(Out, Arena.Center, default, WorldState.FutureTime(3.4f));
                }

                break;
            case (uint)AID.VerticalSpin2:
                if (_first == Spin.Horizontal)
                {
                    _aoe = new(In, Arena.Center, default, WorldState.FutureTime(3.4f));
                }
                else if (_first == Spin.Vertical)
                {
                    _aoe = new(Cross, Arena.Center, caster.Rotation, WorldState.FutureTime(3.9f));
                }

                break;
            case (uint)AID.AzureWingsOut:
            case (uint)AID.StygianMawIn:
            case (uint)AID.BloodiedMaw:
                _aoe = null;
                _first = Spin.None;
                break;
        }
    }
}

sealed class EarthShaker(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCone(60, 15.Degrees()), (uint)IconID.EarthShaker, (uint)AID.EarthShaker, 4.2f);
sealed class AkhMorn(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.AkhMorn, 6)
{
    private int _left;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.AkhMorn:
                _left = 3;
                break;
            case (uint)AID.AkhMornRepeat:
                if (--_left > 0)
                {
                    break;
                }

                Stacks.Clear();
                return;
            default:
                base.OnEventCast(caster, spell);
                return;
        }

        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var next = WorldState.FutureTime(1.1d);
        for (var i = 0; i < stacks.Length; ++i)
        {
            stacks[i].Activation = next;
        }
    }
}
sealed class Thunderstorm(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Thunderstorm, 5);
sealed class HorridRoar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HorridRoar, 6);
sealed class Cauterize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cauterize, new AOEShapeRect(50, 10));
sealed class ScarletThread(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ScarletThread, new AOEShapeRect(81, 2));
sealed class FrostBreath(BossModule module) : Components.Cleave(module, (uint)AID.FrostBreath, new AOEShapeCone(20, 45.Degrees()), [(uint)OID.AncientDragon]);
sealed class RimeWreath(BossModule module) : Components.RaidwideCast(module, (uint)AID.RimeWreath);
sealed class TailEnd(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TailEnd);
sealed class NorthernCross(BossModule module) : Components.RaidwideCast(module, (uint)AID.NorthernCross);

sealed class DryIceBait(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(6), (uint)IconID.DryIce, (uint)AID.DryIce, 5.2f, true)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (ActiveBaitsOn(actor).Count != 0 && (actor.Position - Arena.Center).LengthSq() < 16 * 16)
        {
            hints.Add("Drop ice at the edge!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var baits = ActiveBaitsOn(actor);
        for (var i = 0; i < baits.Count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 16f), baits[i].Activation);
        }
    }
}

sealed class DryIce(BossModule module) : Components.GenericAOEs(module)
{
    // dry ice puddles grow 6 -> 9 -> 12 and persist for 40s or until Rime Wreath
    private static readonly AOEShapeCircle Small = new(6f), Medium = new(9f), Large = new(12f);
    private readonly List<(WPos Position, AOEShapeCircle Shape, DateTime Expire)> _puddles = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var now = WorldState.CurrentTime;
        for (var i = 0; i < _puddles.Count; ++i)
        {
            var puddle = _puddles[i];
            _aoes.Add(new(puddle.Shape, puddle.Position, default, now));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.DryIce:
                _puddles.Add((caster.Position, Small, WorldState.FutureTime(40d)));
                break;
            case (uint)AID.RimeWreath:
                _puddles.Clear();
                break;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var shape = spell.Action.ID switch
        {
            (uint)AID.DryIceGrow => Medium,
            (uint)AID.DryIceGrowLarge => Large,
            _ => null
        };
        if (shape == null)
        {
            return;
        }

        var puddles = CollectionsMarshal.AsSpan(_puddles);
        for (var i = 0; i < puddles.Length; ++i)
        {
            if (puddles[i].Position.AlmostEqual(caster.Position, 2f))
            {
                puddles[i].Shape = shape;
                return;
            }
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _puddles.Count - 1; i >= 0; --i)
        {
            if (now >= _puddles[i].Expire)
            {
                _puddles.RemoveAt(i);
            }
        }
    }
}

sealed class Exaflare(BossModule module) : Components.Exaflare(module, 6, (uint)AID.ExaflareFirst)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        Lines.Add(new(spell.LocXZ, 8f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 1.5d, 5, 5, spell.Rotation));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is not ((uint)AID.ExaflareFirst or (uint)AID.ExaflareMove))
        {
            return;
        }

        var pos = caster.Position;
        for (var i = 0; i < Lines.Count; ++i)
        {
            var line = Lines[i];
            if (line.Next.AlmostEqual(pos, 1f))
            {
                AdvanceLine(line, pos);
                if (line.ExplosionsLeft == 0)
                {
                    Lines.RemoveAt(i);
                }

                return;
            }
        }
    }
}

sealed class AkhRhai(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(4f);
    private readonly List<(WPos Position, DateTime Expire)> _circles = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var now = WorldState.CurrentTime;
        for (var i = 0; i < _circles.Count; ++i)
        {
            _aoes.Add(new(Shape, _circles[i].Position, default, now));
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AkhRhaiFirst)
        {
            _circles.Add((caster.Position, WorldState.FutureTime(5.2f)));
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _circles.Count - 1; i >= 0; --i)
        {
            if (now >= _circles[i].Expire)
            {
                _circles.RemoveAt(i);
            }
        }
    }
}

// thin ice: every move slides the player forward by the distance stored in the status extra (in tenths of a yalm)
sealed class ThinIce(BossModule module) : Components.GenericKnockback(module)
{
    private readonly Knockback[] _oneKnockback = new Knockback[1];
    private static float SlideDistance(Actor actor) => actor.FindStatus((uint)SID.ThinIce) is ActorStatus status ? status.Extra / 10f : 0f;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        var dist = SlideDistance(actor);
        return dist > 0f ? _oneKnockback.Single(new(actor.Position, dist, default, null, actor.Rotation, Kind.DirForward, ignoreImmunes: true)) : [];
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (SlideDistance(actor) <= 0)
        {
            return;
        }

        hints.Add("Slippery floor", false);
        base.AddHints(slot, actor, hints);
    }
}

sealed class O10NMidgardsormrStates : StateMachineBuilder
{
    public O10NMidgardsormrStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AmbientAether>()
            .ActivateOnEnter<EarthShaker>()
            .ActivateOnEnter<AkhMorn>()
            .ActivateOnEnter<Thunderstorm>()
            .ActivateOnEnter<HorridRoar>()
            .ActivateOnEnter<DryIceBait>()
            .ActivateOnEnter<DryIce>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<ScarletThread>()
            .ActivateOnEnter<FrostBreath>()
            .ActivateOnEnter<RimeWreath>()
            .ActivateOnEnter<TailEnd>()
            .ActivateOnEnter<Exaflare>()
            .ActivateOnEnter<NorthernCross>()
            .ActivateOnEnter<AkhRhai>()
            .ActivateOnEnter<ThinIce>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 588, NameID = 7641)]
public sealed class O10NMidgardsormr(WorldState ws, Actor primary) : BossModule(ws, primary, new(100, 100), new ArenaBoundsSquare(20));

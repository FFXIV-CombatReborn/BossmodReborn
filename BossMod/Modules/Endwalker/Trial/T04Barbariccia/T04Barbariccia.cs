namespace BossMod.Endwalker.Trial.T04Barbariccia;

public enum OID : uint
{
    Boss = 0x39D1, // R=6.000
    BarbaricciaShadow = 0x39D2, // source of Brutal Gust and Winding Gale charges
    StiffBreeze = 0x39D3, // moves outward from the centre at ~1.45y/s, stops once it has hit someone
    Tangle = 0x3973, // x4, 12y out on the cardinals
    Helper = 0x233C // R=0.500
}

public enum AID : uint
{
    AutoAttack = 30072, // Boss->player, no cast, single-target
    Teleport = 29569, // Boss->location, no cast, single-target
    TeleportP2 = 30082, // Boss->location, no cast, single-target
    VoidAeroIV = 30134, // Boss->self, 5.0s cast, range 40 circle, raidwide
    VoidAeroIII = 30135, // Boss->player, 5.0s cast, range 5 circle, shared tankbuster

    SavageBarberyLineVisual = 29838, // Boss->self, 7.0s cast, single-target
    SavageBarberyLine = 30144, // Helper->location, 8.0s cast, range 40 width 12 rect
    SavageBarberyLineSword = 30145, // Helper->self, 10.1s cast, range 20 circle
    SavageBarberyDonutVisual = 29801, // Boss->self, 7.0s cast, single-target
    SavageBarberyDonut = 30138, // Helper->self, 8.0s cast, range 6-20 donut
    SavageBarberyDonutSword = 30139, // Helper->self, 10.1s cast, range 20 circle
    HairRaid = 30146, // Boss->location, 6.0s cast, single-target
    HairRaidAOE = 30147, // Helper->self, 8.0s cast, range 40 120-degree cone
    HairSpray = 30171, // Helper->player, 8.0s cast, range 4 circle
    DeadlyTwist = 30172, // Helper->player, 5.0s cast, range 6 circle

    TeasingTangles1 = 30174, // Boss->self, 4.0s cast, single-target
    TeasingTangles2 = 30175, // Boss->self, no cast, single-target
    TangleAOE = 30176, // Helper->self, 4.6s cast, range 6 circle
    Fetters = 30128, // Helper->player, no cast, single-target
    TanglePull = 30124, // Helper->player, no cast, attract to the tethered tangle
    TangleFail = 29568, // Helper->player, no cast, attract + Sustained Damage for leaving the leash
    SecretBreeze1 = 30148, // Boss->self, 3.0s cast, single-target
    SecretBreeze2 = 30149, // Helper->self, 4.0s cast, range 40 30-degree cone
    BrushWithDeath1 = 30115, // Boss->self, no cast, single-target
    BrushWithDeath2 = 30116, // Boss->self, no cast, single-target
    BrushWithDeath3 = 30117, // Boss->self, no cast, single-target

    CurlingIron = 30130, // Boss->self, 5.0s cast, single-target
    Voidstrom = 30141, // Helper->self, no cast, range 6 circle, 3 pulses
    CurlingIronAOE = 30178, // Helper->self, no cast, range 40 circle, knockback 4 + stun
    CatabasisVisual1 = 30179, // Boss->self, no cast, single-target
    CatabasisVisual2 = 29832, // Boss->self, no cast, single-target
    Catabasis = 30140, // Helper->self, 8.0s cast, range 20 circle, raidwide

    BrutalRush = 30150, // Boss->player, no cast, single-target, rushes 1-3
    BrutalRushLast = 30151, // Boss->player, no cast, single-target, rush 4
    BrutalGust = 30152, // BarbaricciaShadow->self, 2.0s cast, range 40 width 4 rect

    WarningGaleVisual = 30086, // Boss->self, no cast, single-target
    WarningGale = 30153, // Helper->self, 5.0s cast, range 6 circle
    WindingGaleTeleport = 30154, // BarbaricciaShadow->location, no cast, single-target
    WindingGaleArc = 29831, // Helper->location, 5.0s cast, half donut around the location
    WindingGaleCharge = 30155, // Helper->location, 2.5s cast, width 4 rect charge
    WindingGaleChargeVisual = 30156, // BarbaricciaShadow->location, no cast, width 4 rect charge
    WindingGaleReturn = 30157, // BarbaricciaShadow->location, no cast, single-target

    BoulderVisual = 30108, // Boss->self, no cast, single-target
    Boulder = 30167, // Helper->location, 4.0s cast, range 10 circle
    BoulderBreakVisual = 29570, // Boss->self, no cast, single-target
    BoulderBreak = 29647, // Helper->player, 5.0s cast, range 5 circle, tankbuster on both tanks

    KnuckleDrumVisual = 30103, // Boss->self, no cast, single-target
    KnuckleDrum = 30164, // Helper->self, no cast, range 40 circle, 10 hits
    KnuckleDrumLast = 30165, // Helper->self, no cast, range 40 circle

    BoldBoulderVisual = 30106, // Boss->self, no cast, single-target
    BoldBoulder = 30166, // Helper->player, 8.0s cast, range 40 circle, damage falls off with distance
    Trample = 30170, // Boss->player, no cast, range 6 circle, stack
    BlusteryRuler = 30160, // Helper->self, 5.0s cast, range 6 circle
    BlusteryRulerVisual = 30097, // Boss->self, no cast, single-target
    Tousle = 30161, // StiffBreeze->self, no cast, range 2 circle
    TornadoChainVisual1 = 30094, // Boss->self, no cast, single-target
    TornadoChainVisual2 = 30095, // Boss->self, no cast, single-target
    TornadoChainInner = 30158, // Helper->self, 4.0s cast, range 11 circle
    TornadoChainOuter = 30159, // Helper->self, 6.5s cast, range 11-20 donut

    BlowAwayRaidwide = 30101, // Boss->self, no cast, range 20 circle
    BlowAwayPuddle = 30163, // Helper->self, 4.0s cast, range 6 circle, drops under two players every 2s
    Touchdown = 29805, // Helper->location, 6.2s cast, range 40 circle, knockback 7
    TouchdownVisual = 29804, // Boss->location, no cast, single-target

    VoidAero1 = 29802, // Boss->self, 3.0s cast, single-target
    VoidAero2 = 29803, // Helper->location, 4.0s cast, range 4 circle
    Impact = 30168, // Helper->self, 6.2s cast, range 6 circle
    ImpactKnockback = 30169, // Helper->self, 6.2s cast, range 20 circle
    DryBlows = 30099, // Boss->self, no cast, range 20 circle
    DryBlowsPuddle = 30162 // Helper->location, 3.0s cast, range 3 circle
}

public enum IconID : uint
{
    DeadlyTwist = 62, // player
    Trample = 100, // player
    BoulderBreak = 343, // player
    BoldBoulder = 346, // player
    Boulder = 352, // player
    HairSpray = 373 // player
}

public enum TetherID : uint
{
    Tangle = 199 // player->Tangle
}

sealed class VoidAeroIV(BossModule module) : Components.RaidwideCast(module, (uint)AID.VoidAeroIV);
sealed class VoidAeroIII(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.VoidAeroIII, 5f);
sealed class SavageBarberyLine(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SavageBarberyLine, new AOEShapeRect(40f, 6f));
sealed class SavageBarberySword(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SavageBarberyLineSword, (uint)AID.SavageBarberyDonutSword], 20f);
sealed class SavageBarberyDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SavageBarberyDonut, new AOEShapeDonut(6f, 20f));
sealed class HairRaid(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HairRaidAOE, new AOEShapeCone(40f, 60f.Degrees()));
sealed class HairSpray(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HairSpray, 4f);
sealed class DeadlyTwist(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.DeadlyTwist, 6f);
sealed class TangleAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TangleAOE, 6f);

sealed class TangleLeash(BossModule module) : BossComponent(module)
{
    public const float Radius = 8f;
    private readonly Actor?[] _tangles = new Actor?[PartyState.MaxPartySize];

    public Actor? TangleFor(int slot) => slot >= 0 && slot < _tangles.Length ? _tangles[slot] : null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (TangleFor(slot) is Actor tangle)
        {
            hints.Add("Stay near tangle!", !actor.Position.InCircle(tangle.Position, Radius));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (TangleFor(slot) is Actor tangle)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(tangle.Position, Radius - 0.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (TangleFor(pcSlot) is Actor tangle)
        {
            Arena.ZoneCircleOutline(tangle.Position, Radius, Colors.Safe);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tangle && Raid.FindSlot(source.InstanceID) is var slot && slot >= 0 && slot < _tangles.Length)
        {
            _tangles[slot] = WorldState.Actors.Find(tether.Target);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tangle && Raid.FindSlot(source.InstanceID) is var slot && slot >= 0 && slot < _tangles.Length)
        {
            _tangles[slot] = null;
        }
    }
}

sealed class SecretBreeze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SecretBreeze2, new AOEShapeCone(40f, 15f.Degrees()), 8);

sealed class Voidstrom(BossModule module) : Components.GenericAOEs(module, (uint)AID.Voidstrom)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => _activation != default ? new AOEInstance[1] { new(_shape, Arena.Center, default, _activation) } : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CurlingIron)
        {
            NumCasts = 0;
            _activation = Module.CastFinishAt(spell, 6.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && ++NumCasts >= 3)
        {
            _activation = default;
        }
    }
}

sealed class CurlingIronKnockback(BossModule module) : Components.GenericKnockback(module, (uint)AID.CurlingIronAOE)
{
    private DateTime _activation;
    private readonly Knockback[] _kb = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
        => _activation != default ? _kb.Single(new(Arena.Center, 4f, _activation, ignoreImmunes: true)) : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CurlingIron)
        {
            _activation = Module.CastFinishAt(spell, 8.5d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _activation = default;
        }
    }
}

sealed class Catabasis(BossModule module) : Components.RaidwideCast(module, (uint)AID.Catabasis, "Raidwide, mitigate!")
{
    private static readonly ArenaBoundsCircle _smallBounds = new(15f);

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Arena.Bounds = _smallBounds;
        }
    }
}

sealed class BrutalGust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BrutalGust, new AOEShapeRect(40f, 2f));
sealed class WarningGale(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WarningGale, 6f);
sealed class WindingGaleArc(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WindingGaleArc, new AOEShapeDonutSector(9f, 11f, 90f.Degrees()));
sealed class WindingGaleCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.WindingGaleCharge, 2f);
sealed class Boulder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Boulder, 10f);
sealed class BoulderBreak(BossModule module) : Components.BaitAwayCast(module, (uint)AID.BoulderBreak, new AOEShapeCircle(5f), true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

sealed class KnuckleDrum(BossModule module) : Components.CastCounter(module, (uint)AID.KnuckleDrumLast)
{
    private DateTime _firstHit;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_firstHit != default)
        {
            hints.Add("Raidwide x11");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_firstHit != default)
        {
            hints.AddPredictedDamage(Raid.WithSlot().Mask(), _firstHit);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.KnuckleDrumVisual)
        {
            _firstHit = WorldState.FutureTime(2.2d);
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _firstHit = default;
        }
    }
}

sealed class BoldBoulderTrample(BossModule module) : Components.UniformStackSpread(module, 6f, 14f, 4)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BoldBoulder && WorldState.Actors.Find(spell.TargetID) is Actor target)
        {
            AddSpread(target, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BoldBoulder)
        {
            for (var i = Spreads.Count - 1; i >= 0; --i)
            {
                if (Spreads[i].Target.InstanceID == spell.TargetID)
                {
                    Spreads.RemoveAt(i);
                }
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Trample)
        {
            AddStack(actor, WorldState.FutureTime(7d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Trample)
        {
            for (var i = Stacks.Count - 1; i >= 0; --i)
            {
                if (Stacks[i].Target.InstanceID == spell.MainTargetID)
                {
                    Stacks.RemoveAt(i);
                }
            }
        }
    }
}

sealed class BlusteryRuler(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlusteryRuler, 6f);

sealed class StiffBreeze(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(2f);
    private readonly HashSet<ulong> _spent = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var breezes = Module.Enemies((uint)OID.StiffBreeze);
        for (var i = 0; i < breezes.Count; ++i)
        {
            var b = breezes[i];
            if (!b.IsDead && !_spent.Contains(b.InstanceID))
            {
                _aoes.Add(new(_shape, b.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Tousle)
        {
            _spent.Add(caster.InstanceID);
        }
    }
}

sealed class TornadoChain(BossModule module) : Components.ConcentricAOEs(module, [new AOEShapeCircle(11f), new AOEShapeDonut(11f, 20f)])
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TornadoChainInner)
        {
            AddSequence(caster.Position, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var order = spell.Action.ID switch
        {
            (uint)AID.TornadoChainInner => 0,
            (uint)AID.TornadoChainOuter => 1,
            _ => -1
        };
        if (order >= 0)
        {
            AdvanceSequence(order, caster.Position, WorldState.FutureTime(2.5d));
        }
    }
}

sealed class BlowAwayPuddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlowAwayPuddle, 6f);

sealed class Touchdown(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Touchdown, 7f)
{
    private TangleLeash? _leash;

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        _leash ??= Module.FindComponent<TangleLeash>();
        if (_leash?.TangleFor(slot) is Actor tangle && !pos.InCircle(tangle.Position, TangleLeash.Radius))
        {
            return true;
        }

        return base.DestinationUnsafe(slot, actor, pos);
    }
}

sealed class VoidAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidAero2, 4f);
sealed class Impact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Impact, 6f);
sealed class ImpactKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.ImpactKnockback, 6f);
sealed class DryBlowsPuddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DryBlowsPuddle, 3f);

sealed class T04BarbaricciaStates : StateMachineBuilder
{
    public T04BarbaricciaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidAeroIV>()
            .ActivateOnEnter<VoidAeroIII>()
            .ActivateOnEnter<SavageBarberyLine>()
            .ActivateOnEnter<SavageBarberySword>()
            .ActivateOnEnter<SavageBarberyDonut>()
            .ActivateOnEnter<HairRaid>()
            .ActivateOnEnter<HairSpray>()
            .ActivateOnEnter<DeadlyTwist>()
            .ActivateOnEnter<TangleAOE>()
            .ActivateOnEnter<TangleLeash>()
            .ActivateOnEnter<SecretBreeze>()
            .ActivateOnEnter<Voidstrom>()
            .ActivateOnEnter<CurlingIronKnockback>()
            .ActivateOnEnter<Catabasis>()
            .ActivateOnEnter<BrutalGust>()
            .ActivateOnEnter<WarningGale>()
            .ActivateOnEnter<WindingGaleArc>()
            .ActivateOnEnter<WindingGaleCharge>()
            .ActivateOnEnter<Boulder>()
            .ActivateOnEnter<BoulderBreak>()
            .ActivateOnEnter<KnuckleDrum>()
            .ActivateOnEnter<BoldBoulderTrample>()
            .ActivateOnEnter<BlusteryRuler>()
            .ActivateOnEnter<StiffBreeze>()
            .ActivateOnEnter<TornadoChain>()
            .ActivateOnEnter<BlowAwayPuddle>()
            .ActivateOnEnter<Touchdown>()
            .ActivateOnEnter<VoidAero>()
            .ActivateOnEnter<Impact>()
            .ActivateOnEnter<ImpactKnockback>()
            .ActivateOnEnter<DryBlowsPuddle>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 870, NameID = 10298)]
public sealed class T04Barbariccia(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f));

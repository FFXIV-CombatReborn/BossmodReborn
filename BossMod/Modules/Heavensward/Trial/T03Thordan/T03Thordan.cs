namespace BossMod.Heavensward.Trial.T03Thordan;

public enum OID : uint
{
    Boss = 0x1073, // R3.800
    SerZephirin = 0x1074, // R2.200
    SerAdelphel = 0x1075, // R2.200
    SerJanlenoux = 0x1076, // R2.200
    SerVellguine = 0x1077, // R2.200
    SerPaulecrain = 0x1078, // R2.200
    SerIgnasse = 0x1079, // R2.200
    SerGrinnaux = 0x107A, // R2.200
    SerHermenost = 0x107B, // R2.200
    SerGuerrique = 0x107C, // R2.200
    SerCharibert = 0x107D, // R2.200
    SerHaumeric = 0x107E, // R2.200
    SerNoudenet = 0x107F, // R2.200
    Ascalon = 0x1080, // R3.800
    Brightsphere = 0x1081, // R1.000
    MeteorCircle = 0x1082, // R1.000
    CometCircle = 0x1083, // R1.000
    Helper = 0x1084, // R0.500
    IcePuddle = 0x1E9729 // R2.000, EventObj
}

public enum AID : uint
{
    AutoAttackKnight = 870, // SerAdelphel/Janlenoux->player, no cast, single-target
    KnightVisual1 = 4120, // Knights->self, no cast, single-target
    KnightVisual2 = 4121, // Knights->self, no cast, single-target
    KnightVisual3 = 4185, // Knights->self, no cast, single-target
    BossVisual1 = 4186, // Boss->self, no cast, single-target
    LightOfAscalonStart = 4187, // Boss->self, no cast, single-target
    Attack = 4190, // Boss->self, no cast, range 8+R 90-degree cone
    AscalonsMight = 4191, // Boss->self, no cast, range 8+R cone
    AscalonsMercyBoss = 4192, // Boss->self, 3.0s cast, range 31+R cone
    AscalonsMercy = 4193, // Helper->self, 3.0s cast, range 34+R cone
    LightningStormVisual = 4194, // Boss->self, 3.5s cast, single-target
    LightningStorm = 4195, // Helper->player, 4.0s cast, range 5 circle spread
    MeteorainVisual = 4196, // Boss->self, 2.7s cast, single-target
    Meteorain = 4197, // Helper->location, 3.0s cast, range 6 circle
    AncientQuaga = 4198, // Boss->self, 3.0s cast, range 80 circle
    KnightsOfTheRound = 4199, // Boss->self, 3.0s cast, single-target
    TheDragonsEye = 4200, // Boss->self, 4.0s cast, single-target
    TheDragonsGaze = 4201, // Boss->self, 5.0s cast, range 80+R circle gaze
    UltimateEnd = 4202, // Boss->self, no cast, range 80 circle
    TheLightOfAscalon = 4203, // Helper->self, no cast, range 80 circle
    BroadSwing = 4204, // Boss->location, no cast, width 10 rect
    SacredCross = 4205, // SerZephirin->self, 15.0s cast, range 80+R circle
    ShiningBlade = 4210, // SerAdelphel/SerJanlenoux->location, no cast, width 6 charge
    BrightFlare = 4211, // Brightsphere->self, no cast, range 5+R circle
    DimensionalCollapseVisual = 4212, // SerGrinnaux->self, 5.5s cast, single-target
    DimensionalCollapse = 4213, // Helper->location, 6.0s cast, range 3 circle
    ConvictionVisual = 4214, // SerHermenost->self, 5.2s cast, single-target
    Conviction = 4215, // Helper->location, 8.0s cast, range 2 circle tower
    EternalConviction = 4216, // Helper->self, no cast, range 80 circle, unsoaked tower
    HeavyImpactVisual = 4217, // SerGuerrique->self, no cast, single-target
    HeavyImpact1 = 4218, // Helper->self, 3.0s cast, range 6 270-degree cone, gap behind
    HeavyImpact2 = 4219, // Helper->self, 3.0s cast, range 6-12 270-degree ring
    HeavyImpact3 = 4220, // Helper->self, 3.0s cast, range 12-18 270-degree ring
    HeavyImpact4 = 4221, // Helper->self, 3.0s cast, range 18-27 270-degree ring
    SpiralThrust = 4222, // SerVellguine->self, 3.0s cast, range 52+R width 12 rect
    SpiralPierce = 4223, // SerPaulecrain->player, 4.0s cast, width 12 charge
    SkywardLeapVisual = 4225, // Helper->self, 6.0s cast, range 80 circle
    SkywardLeap = 4226, // SerIgnasse->self, no cast, range 80 circle
    HeavensflameVisual = 4227, // SerCharibert->self, 2.5s cast, single-target
    Heavensflame1 = 4228, // Helper->location, 3.0s cast, range 3 circle
    Heavensflame2 = 4229, // Helper->location, 3.0s cast, range 4 circle
    Heavensflame3 = 4230, // Helper->location, 3.0s cast, range 5 circle
    Heavensflame4 = 4231, // Helper->location, 3.0s cast, range 6 circle
    HolyChain = 4232, // Helper->self, no cast, single-target
    HiemalStormVisual = 4233, // SerHaumeric->self, 2.5s cast, single-target
    HiemalStorm = 4234, // Helper->location, no cast, range 6 circle, on icon targets
    HolyMeteor = 4235, // SerNoudenet->self, 3.0s cast, single-target
    CometImpact = 4236, // CometCircle->self, no cast, range 80 circle
    MeteorImpact = 4237 // MeteorCircle->self, no cast, range 80 circle
}

public enum IconID : uint
{
    LightningStorm = 21, // player
    HiemalStorm = 29 // player
}

public enum TetherID : uint
{
    HolyChain = 9 // player->player
}

sealed class Attack(BossModule module) : Components.Cleave(module, (uint)AID.Attack, new AOEShapeCone(11.8f, 45f.Degrees()));
sealed class AscalonsMercyBoss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AscalonsMercyBoss, new AOEShapeCone(34.8f, 10f.Degrees()));
sealed class AscalonsMercy(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AscalonsMercy, new AOEShapeCone(34.5f, 10f.Degrees()));
sealed class Meteorain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Meteorain, 6f);
sealed class AncientQuaga(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientQuaga);
sealed class TheDragonsGaze(BossModule module) : Components.CastGaze(module, (uint)AID.TheDragonsGaze);
sealed class SacredCross(BossModule module) : Components.RaidwideCast(module, (uint)AID.SacredCross);
sealed class DimensionalCollapse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DimensionalCollapse, 10f);
sealed class Conviction(BossModule module) : Components.CastTowers(module, (uint)AID.Conviction, 2f);

// four expanding 270-degree rings with a safe gap behind the knight
sealed class HeavyImpact(BossModule module) : Components.ConcentricAOEs(module, [new AOEShapeCone(6.5f, 135f.Degrees()), new AOEShapeDonutSector(6.5f, 12f, 135f.Degrees()),
new AOEShapeDonutSector(12f, 18f, 135f.Degrees()), new AOEShapeDonutSector(18f, 27f, 135f.Degrees())])
{
    public override void Update()
    {
        var cutoff = WorldState.CurrentTime.AddSeconds(-1d);
        for (var i = Sequences.Count - 1; i >= 0; --i)
        {
            var s = Sequences[i];
            if (s.NextActivation != default && s.NextActivation < cutoff)
            {
                Sequences.RemoveAt(i);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HeavyImpact1)
        {
            AddSequence(caster.Position, Module.CastFinishAt(spell), spell.Rotation);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var order = spell.Action.ID switch
        {
            (uint)AID.HeavyImpact1 => 0,
            (uint)AID.HeavyImpact2 => 1,
            (uint)AID.HeavyImpact3 => 2,
            (uint)AID.HeavyImpact4 => 3,
            _ => -1
        };
        if (order >= 0 && !AdvanceSequence(order, caster.Position, WorldState.FutureTime(1.9d), spell.Rotation))
        {
            ReportError($"Unexpected ring {order}");
        }
    }
}

sealed class SpiralThrust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpiralThrust, new AOEShapeRect(54.2f, 6f));
sealed class SpiralPierce(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.SpiralPierce, 6f);
sealed class SkywardLeap(BossModule module) : Components.ProximityAOEs(module, (uint)AID.SkywardLeapVisual, 38f);
sealed class Heavensflame1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heavensflame1, 3f);
sealed class Heavensflame2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heavensflame2, 4f);
sealed class Heavensflame3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heavensflame3, 5f);
sealed class Heavensflame4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heavensflame4, 6f);
sealed class HolyChain(BossModule module) : Components.Chains(module, (uint)TetherID.HolyChain, (uint)AID.HolyChain);
sealed class HiemalStorm(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.HiemalStorm, (uint)AID.HiemalStorm, 6f, 2.8d);
sealed class LightningStorm(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.LightningStorm, (uint)AID.LightningStorm, 5f, 4.1d);

sealed class IcePuddle(BossModule module) : Components.Voidzone(module, 6.5f, GetPuddles)
{
    private static List<Actor> GetPuddles(BossModule module) => module.Enemies((uint)OID.IcePuddle);
}

// brightspheres explode ~4.8s after spawning
sealed class BrightFlare(BossModule module) : Components.GenericAOEs(module, (uint)AID.BrightFlare)
{
    private readonly List<(Actor Sphere, DateTime Activation)> _spheres = [];
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCircle _shape = new(6f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        for (var i = 0; i < _spheres.Count; ++i)
        {
            var s = _spheres[i];
            _aoes.Add(new(_shape, s.Sphere.Position, default, s.Activation));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Brightsphere)
        {
            _spheres.Add((actor, WorldState.FutureTime(4.8d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            for (var i = _spheres.Count - 1; i >= 0; --i)
            {
                if (_spheres[i].Sphere == caster)
                {
                    _spheres.RemoveAt(i);
                }
            }
        }
    }
}

// six raidwide hits from Light of Ascalon, starting ~10.8s after the boss's start visual
sealed class LightOfAscalonHits(BossModule module) : Components.CastCounter(module, (uint)AID.TheLightOfAscalon)
{
    private int _remaining;
    private DateTime _next;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_remaining > 0)
        {
            hints.Add($"Raidwide x{_remaining}");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_remaining > 0)
        {
            hints.AddPredictedDamage(Raid.WithSlot().Mask(), _next);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.LightOfAscalonStart)
        {
            _remaining = 7;
            _next = WorldState.FutureTime(10.6d);
        }
        else if (spell.Action.ID == WatchedAction && _remaining > 0)
        {
            ++NumCasts;
            --_remaining;
            _next = WorldState.FutureTime(1.38d);
        }
    }
}

// each Light of Ascalon hit knocks back from Ascalon, by less every hit (3y per remaining hit)
sealed class LightOfAscalon(BossModule module) : Components.GenericKnockback(module, (uint)AID.TheLightOfAscalon)
{
    private const int NumHits = 7;
    private DateTime _next;
    private WPos? _origin;

    private readonly Knockback[] _oneKnockback = new Knockback[1];
    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_next == default || NumCasts >= NumHits)
        {
            return [];
        }

        var origin = _origin ?? AscalonPosition();
        {
            _oneKnockback[0] = new(origin, 3f * (NumHits - NumCasts), _next);
            return _oneKnockback;
        }
    }

    private WPos AscalonPosition()
    {
        var ascalon = Module.Enemies((uint)OID.Ascalon);
        return ascalon.Count != 0 ? ascalon[0].Position : new(0f, -19f);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.LightOfAscalonStart)
        {
            _next = WorldState.FutureTime(10.6d);
            NumCasts = 0;
            _origin = null;
        }
        else if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _origin = caster.Position;
            _next = WorldState.FutureTime(1.4d);
        }
    }
}

sealed class Knights(BossModule module) : Components.AddsMulti(module, [(uint)OID.SerZephirin, (uint)OID.SerAdelphel, (uint)OID.SerJanlenoux, (uint)OID.SerVellguine,
(uint)OID.SerPaulecrain, (uint)OID.SerIgnasse, (uint)OID.SerGrinnaux, (uint)OID.SerHermenost, (uint)OID.SerGuerrique, (uint)OID.SerCharibert, (uint)OID.SerHaumeric, (uint)OID.SerNoudenet], 1);
sealed class Meteors(BossModule module) : Components.AddsMulti(module, [(uint)OID.MeteorCircle, (uint)OID.CometCircle], 2);

sealed class T03ThordanStates : StateMachineBuilder
{
    public T03ThordanStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Attack>()
            .ActivateOnEnter<AscalonsMercyBoss>()
            .ActivateOnEnter<AscalonsMercy>()
            .ActivateOnEnter<Meteorain>()
            .ActivateOnEnter<AncientQuaga>()
            .ActivateOnEnter<TheDragonsGaze>()
            .ActivateOnEnter<SacredCross>()
            .ActivateOnEnter<DimensionalCollapse>()
            .ActivateOnEnter<Conviction>()
            .ActivateOnEnter<HeavyImpact>()
            .ActivateOnEnter<SpiralThrust>()
            .ActivateOnEnter<SpiralPierce>()
            .ActivateOnEnter<SkywardLeap>()
            .ActivateOnEnter<Heavensflame1>()
            .ActivateOnEnter<Heavensflame2>()
            .ActivateOnEnter<Heavensflame3>()
            .ActivateOnEnter<Heavensflame4>()
            .ActivateOnEnter<HolyChain>()
            .ActivateOnEnter<HiemalStorm>()
            .ActivateOnEnter<IcePuddle>()
            .ActivateOnEnter<LightningStorm>()
            .ActivateOnEnter<BrightFlare>()
            .ActivateOnEnter<LightOfAscalon>()
            .ActivateOnEnter<LightOfAscalonHits>()
            .ActivateOnEnter<Knights>()
            .ActivateOnEnter<Meteors>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 90, NameID = 3632)]
public sealed class T03Thordan(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(24f));

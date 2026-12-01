namespace BossMod.Heavensward.Trial.T04Sephirot;

public enum OID : uint
{
    Boss = 0x15B3, // R4.500, x1
    BossP3 = 0x15B4, // R15.000, x1
    Cochma = 0x15B5, // R2.550, x0 (spawn during fight)
    Binah = 0x15B6, // R1.275, x0 (spawn during fight)
    StormOfWords = 0x15B7, // R1.000, x0 (spawn during fight)
    CoronalWind = 0x15B8, // R1.000, x0 (spawn during fight)
    Helper = 0x15B9, // R0.500, x25, mixed types
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/Cochma/Binah->player, no cast, single-target
    Ratzon = 5482, // Boss->self, no cast, single-target
    RatzonAOE = 5854, // Helper->player, no cast, range 5 circle
    TripleTrial = 5850, // Boss->self, no cast, range 14+R ?-degree cone
    Chesed = 5851, // Boss->player, 4.0s cast, single-target
    Tiferet = 5852, // Boss->self, no cast, range 80+R circle
    Ein = 5853, // Boss->self, 5.0s cast, range 45+R width 45 rect
    FiendishRage = 5855, // Boss->players, no cast, range 6 circle
    EmptyHand = 5871, // Cochma->player, no cast, single-target

    EinSofOhrVisual = 5488, // BossP3->self, no cast, single-target
    EinSofOhr = 5856, // Helper->self, no cast, range 80+R circle
    PillarOfMercyVisual = 5503, // BossP3->self, no cast, single-target
    PillarOfMercy = 5866, // Helper->self, 4.5s cast, range 5 ???
    PillarOfMercyTelegraph = 5579, // Helper->self, 5.0s cast, range 5 circle
    PillarOfMercyKnockback = 5865, // Helper->self, no cast, range 80 ???
    EarthShakerVisual = 5500, // BossP3->self, no cast, single-target
    EarthShaker = 5863, // Helper->self, no cast, range 60+R ?-degree cone
    Malkuth = 5867, // BossP3->self, 6.0s cast, range 80+R circle
    Revelation = 5868, // StormOfWords->self, 15.0s cast, range 80+R circle
    Yesod = 5864, // Helper->self, 3.0s cast, range 4 circle
    PillarOfSeverityVisual = 5509, // BossP3->self, no cast, single-target
    ImpactOfHod = 5932, // Helper->self, no cast, range 90 circle
    Ascension = 5869, // CoronalWind->self, 6.0s cast, range 6 circle
    PillarOfSeverity = 5870, // Helper->self, no cast, range 90 ???
    DaatMT = 5857, // BossP3->players, 6.0s cast, range 5 circle
    DaatRandom = 5858, // BossP3->players, no cast, range 5 circle
    ChesedGevurah = 5497, // BossP3->self, 5.0s cast, single-target
    LifeForce = 5861, // Helper->self, no cast, range 80 ???
    Spirit = 5862, // Helper->self, no cast, range 80 ???
    FiendishWailVisual = 5493, // BossP3->self, no cast, single-target
    FiendishWail = 5859, // Helper->self, 4.0s cast, range 5 circle
}

public enum IconID : uint
{
    EarthShaker = 40, // player->self
    Ascension = 62, // CoronalWind->self
    Ratzon = 70, // player->self
    FiendishRage = 72, // player->self
}

public enum SID : uint
{
    VulnerabilityUp = 202, // Boss/Helper->player, extra=0x1/0x7
}

sealed class TripleTrial(BossModule module) : Components.Cleave(module, (uint)AID.TripleTrial, new AOEShapeCone(18.5f, 45f.Degrees()));
sealed class Chesed(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Chesed);
sealed class Ein(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ein, new AOEShapeRect(49.5f, 22.5f));
sealed class Ratzon(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Ratzon, (uint)AID.RatzonAOE, 5f, 5.2d);
sealed class FiendishRage(BossModule module) : Components.StackWithIcon(module, (uint)IconID.FiendishRage, (uint)AID.FiendishRage, 6f, 5.7d);

sealed class PillarOfMercy(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.PillarOfMercy, (uint)AID.PillarOfMercyTelegraph], 5f);
sealed class PillarOfMercyKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.PillarOfMercy, 10f);
sealed class Malkuth(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Malkuth, 15f);
sealed class Yesod(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Yesod, 4f);
sealed class ChesedGevurah(BossModule module) : Components.RaidwideCast(module, (uint)AID.ChesedGevurah);
sealed class FiendishWail(BossModule module) : Components.CastTowers(module, (uint)AID.FiendishWail, 5f);
sealed class DaatMT(BossModule module) : Components.BaitAwayCast(module, (uint)AID.DaatMT, new AOEShapeCircle(5f), true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class Revelation(BossModule module) : Components.CastHint(module, (uint)AID.Revelation, "Kill Storm of Words!", true);

sealed class EarthShaker(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCone(60.5f, 15f.Degrees()), (uint)IconID.EarthShaker, (uint)AID.EarthShaker, 4.9d)
{
    public override Actor? BaitSource(Actor target) => ((T04Sephirot)Module).BossP3();
}

sealed class DaatSpread(BossModule module) : Components.GenericStackSpread(module)
{
    private const float Radius = 5f;
    private int _randomHits;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.DaatMT)
        {
            return;
        }
        var activation = Module.CastFinishAt(spell, 1.1d);
        var party = Raid.WithoutSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            Spreads.Add(new(party[i], Radius, activation));
        }
        _randomHits = 0;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DaatRandom && ++_randomHits >= 3)
        {
            Spreads.Clear();
        }
    }
}

sealed class Ascension(BossModule module) : Components.GenericAOEs(module)
{
    private const float Radius = 6f;
    private static readonly AOEShapeCircle circle = new(Radius, true);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ascension)
        {
            _aoe = [new(circle, spell.LocXZ, default, Module.CastFinishAt(spell), Colors.SafeFromAOE)];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ascension)
        {
            _aoe = [];
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_aoe.Length != 0)
        {
            hints.Add("Stand in the Ascension circle before Pillar of Severity!", !actor.Position.InCircle(_aoe[0].Origin, Radius));
        }
    }
}

sealed class T04SephirotStates : StateMachineBuilder
{
    public T04SephirotStates(T04Sephirot module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TripleTrial>()
            .ActivateOnEnter<Chesed>()
            .ActivateOnEnter<Ein>()
            .ActivateOnEnter<Ratzon>()
            .ActivateOnEnter<FiendishRage>()
            .ActivateOnEnter<PillarOfMercy>()
            .ActivateOnEnter<PillarOfMercyKnockback>()
            .ActivateOnEnter<Malkuth>()
            .ActivateOnEnter<Yesod>()
            .ActivateOnEnter<ChesedGevurah>()
            .ActivateOnEnter<FiendishWail>()
            .ActivateOnEnter<DaatMT>()
            .ActivateOnEnter<DaatSpread>()
            .ActivateOnEnter<Revelation>()
            .ActivateOnEnter<EarthShaker>()
            .ActivateOnEnter<Ascension>()
            .Raw.Update = () => module.BossP3()?.IsDeadOrDestroyed ?? false;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 134u, NameID = 4776u)]
public sealed class T04Sephirot(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    private Actor? _bossP3;
    public Actor? BossP3() => _bossP3;

    protected override void UpdateModule()
    {
        _bossP3 ??= GetActor((uint)OID.BossP3);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.StormOfWords => 3,
                (uint)OID.Binah => 2,
                (uint)OID.Cochma => 1,
                _ => 0
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor.IsDestroyed ? _bossP3 : PrimaryActor);
        Arena.Actors(Enemies((uint)OID.StormOfWords));
        Arena.Actors(Enemies((uint)OID.Binah));
        Arena.Actors(Enemies((uint)OID.Cochma));
    }
}

namespace BossMod.Heavensward.Raid.A9NRefurbisher0;

public enum OID : uint
{
    Boss = 0x18CD, // R8.400, x1
    Helper = 0x17E2, // R0.500, x9
    PanzerDollScrap = 0x18CE, // R1.500, x6 (spawn during fight)
    Actor1ea1a1 = 0x1EA1A1, // R2.000, x11, EventObj type
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    GobtankScrap = 0x18CF, // R3.600, x0 (spawn during fight)
    PowerGenerator1 = 0x1EA1AD, // R0.500, x0 (spawn during fight), EventObj type
    PowerGenerator = 0x18D3, // R1.000, x0 (spawn during fight)
    Scrap = 0x18D1, // R1.800, x0 (spawn during fight)
    VangobScrap = 0x18D0, // R2.380, x0 (spawn during fight)
    FullMetalFaust = 0x18D2, // R2.500, x0 (spawn during fight)
}

public enum AID : uint
{
    Stockpile = 6924, // Boss->self, 5.0s cast, range 50 circle
    RightArmReassembly = 6702, // Boss->self, no cast, single-target
    AutoAttack = 6910, // Boss->player, no cast, single-target
    EnergyDischarge = 6922, // PowerGenerator->self, no cast, range 6 circle
    Scrap = 6925, // Boss->self, no cast, range 30+R width 8 rect
    ScrapBurst = 6926, // Boss->self, 3.0s cast, range 50 ???
    LeftArmReassembly = 6703, // Boss->self, no cast, single-target
    DoubleScrapline = 6929, // Boss->self, 5.0s cast, range 50 circle
    PanzerVor = 7173, // FullMetalFaust->self, 5.0s cast, range 50+R circle
    AutoAttackAdd = 871, // FullMetalFaust/PanzerDollScrap/VangobScrap->player, no cast, single-target
    Kaltstrahl = 7174, // FullMetalFaust->self, no cast, range 6+R ?-degree cone
    Panzerschreck = 7175, // FullMetalFaust->self, no cast, range 100 circle
    Ability1 = 6837, // PanzerDollScrap->self, no cast, single-target
    Ability2 = 6839, // GobtankScrap->self, no cast, single-target
    Snapcannon = 4055, // GobtankScrap->player, no cast, single-target
    Ability3 = 6838, // VangobScrap->self, no cast, single-target
    Scrapline = 6928, // Boss->self, 5.0s cast, range 30+R 270.000-degree cone
    ScorchedEarth = 6923, // FullMetalFaust/GobtankScrap->self, no cast, range 100 circle
    ScrapBomb = 6930, // Boss->self, no cast, single-target
    ScrapBomb1 = 6931, // Helper->location, no cast, range 6 circle
}
public enum SID : uint
{
    RightArmOperational = 1130, // none->Boss, extra=0x0
    Transporting = 404, // none->player, extra=0x11
    DamageUp = 443, // none->Boss, extra=0x1/0x2/0x10
    Concussion = 266, // Boss->player, extra=0x0
    Burns = 503, // none->player, extra=0x0
    LeftArmOperational = 1131, // none->Boss, extra=0x0
    VulnerabilityDown = 350, // none->Boss, extra=0x0
    BluntResistanceDown = 931, // FullMetalFaust->player, extra=0x1/0x2/0x3
    MainHullReassembly = 1126, // none->Boss, extra=0x1
    DamageDown = 1016, // GobtankScrap->player, extra=0x2
}

public enum IconID : uint
{
    Scrap = 23, // player->self
    Icon_com_share0c = 62, // player->self
}

public enum TetherID : uint
{
    Tether_chn_d1007_01f = 41, // PanzerDollScrap/GobtankScrap/VangobScrap/FullMetalFaust->Boss
    Tether_chn_nomal01f = 12, // FullMetalFaust->Boss
    Tether_chn_tergetfix1f = 17, // PanzerDollScrap/GobtankScrap/VangobScrap->player
}

sealed class Scrap(BossModule module) : Components.Cleave(module, (uint)AID.Scrap, new AOEShapeRect(38.4f, 4f));
sealed class Scrapline(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Scrapline, new AOEShapeCone(38.4f, 135f.Degrees()));
sealed class DoubleScrapline(BossModule module) : Components.RaidwideCast(module, (uint)AID.DoubleScrapline);
sealed class PanzerVor(BossModule module) : Components.ProximityAOEs(module, (uint)AID.PanzerVor, 15f);
sealed class Kaltstrahl(BossModule module) : Components.Cleave(module, (uint)AID.Kaltstrahl, new AOEShapeCone(8.5f, 45f.Degrees()), [(uint)OID.FullMetalFaust]);
sealed class Stockpile(BossModule module) : Components.CastHint(module, (uint)AID.Stockpile, "Boss absorbs scraps");

sealed class ScrapBurst(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.ScrapBurst, 50f)
{
    public override ReadOnlySpan<Actor> BlockerActors() => CollectionsMarshal.AsSpan(Module.Enemies((uint)OID.Scrap));
}

sealed class EnergyDischarge(BossModule module) : Components.GenericAOEs(module, (uint)AID.EnergyDischarge)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.PowerGenerator)
        {
            _aoes.Add(new(_shape, actor.Position, default, WorldState.FutureTime(2.9d), actorID: actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.EnergyDischarge)
        {
            return;
        }

        ++NumCasts;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == caster.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class A9NRefurbisher0States : StateMachineBuilder
{
    public A9NRefurbisher0States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Scrap>()
            .ActivateOnEnter<Scrapline>()
            .ActivateOnEnter<DoubleScrapline>()
            .ActivateOnEnter<PanzerVor>()
            .ActivateOnEnter<Kaltstrahl>()
            .ActivateOnEnter<Stockpile>()
            .ActivateOnEnter<ScrapBurst>()
            .ActivateOnEnter<EnergyDischarge>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 186, NameID = 5170, SortOrder = 9)]
public sealed class A9NRefurbisher0(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Square(new(0f, -250f), 19.5f)], [new Circle(new(0f, -250f), 7f)]);
    private static readonly uint[] _adds = [(uint)OID.GobtankScrap, (uint)OID.VangobScrap, (uint)OID.FullMetalFaust];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.FullMetalFaust => 2,
                (uint)OID.GobtankScrap or (uint)OID.VangobScrap => 1,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_adds));
        Arena.Actors(Enemies((uint)OID.Scrap), Colors.Object, true);
    }
}

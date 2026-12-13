namespace BossMod.Stormblood.Trial.T01Susano;

public enum OID : uint
{
    Susano = 0x1AF7, // R=3.500
    Helper = 0x233C,
    AmaNoIwato = 0x1BA1, // R0.500, x?, mixed types
    SusanoBig = 0x1AF8, // R0.000, x?
    _Gen_Actor1e8536 = 0x1E8536, // R2.000, x?, EventObj type
    _Gen_Actor1ea478 = 0x1EA478, // R2.000, x?, EventObj type
    BladesShadow = 0x1EA479, // R2.000, x?, EventObj type
    _Gen_Exit = 0x1E850B, // R0.500, x?, EventObj type
    DarkCloud = 0x1F53, // R3.000, x?
    _Gen_2 = 0x1BA2, // R1.000, x? : Crystal flower item that starts the clash possibly.
    AmeNoMurakumo = 0x1C84, // R8.000, x?, Part type
    DarkLevin = 0x1B9B, // R1.000, x? : Lightning orbs
    AmaNoIwato1 = 0x1C20, // R1.800, x? Stones
}

public enum AID : uint
{
    _AutoAttack_Attack = 870, // 1AF7->player, no cast, single-target
    Assail = 8220, // 1AF7->player, no cast, single-target
    RasenKaikyo = 8222, // 1BA1->self, 3.0s cast, range 6 circle
    RasenKaikyoVisual = 8221, // 1AF7->self, 3.0s cast, single-target
    YataNoKagami = 8223, // 1AF7->player, no cast, single-target
    Brightstorm = 8224, // 1AF7->players, no cast, range 6 circle
    YasakaniNoMagatamaVisual = 9633, // 1AF7->self, no cast, single-target : Summons the giant Susano
    ThePartingClouds = 9631, // 1F53->self, 3.5s cast, range 50+R width 10 rect
    SeasplitterVisual = 9661, // 1BA1->self, 2.9s cast, single-target
    Seasplitter = 8232, // 1BA1->self, 3.0s cast, range 21+R width 40 rect
    Seasplitter1 = 8233, // 1BA1->self, no cast, range 7+R width 40 rect
    Seasplitter2 = 8234, // 1BA1->self, no cast, range 7+R width 40 rect
    Seasplitter3 = 8235, // 1BA1->self, no cast, range 7+R width 40 rect
    _Weaponskill_ = 8646, // 1AF8->self, no cast, single-target
    SheerForce = 8225, // 1BA1->self, no cast, range 40+R circle
    Shock = 8259, // 1B9B->self, no cast, range 6 circle
    AmeNoMurakumoRaidwide = 8226, // 1AF8->self, no cast, range 40+R circle
    AmeNoMurakumoRectAOE = 8588, // 1BA1->self, 4.0s cast, range 40+R width 6 rect
    // Rectangle tank buster with icon
    Stormsplitter = 8227, // 1AF7->self/player, 5.0s cast, range 20+R width 4 rect
    // The gates are the rock game.
    _Ability_TheHiddenGate = 8228, // 1AF7->self, no cast, single-target
    _Ability_TheAlteredGate = 8333, // 1BA1->1C20, no cast, ???
    TheSealedGate = 8229, // 1C20->self, 15.0s cast, single-target
    Ukehi = 8230, // 1AF7->self, 4.0s cast, range 40+R circle
    _Weaponskill_Ukehi1 = 8231, // 1AF7->self, no cast, range 40+R circle
    AmeNoMurakumoWipe = 9506, // 1C84->self, 24.0s cast, single-target - Enrage cast for not beating big sword
}

public enum SID : uint
{
    _Gen_LightningResistanceDown = 898, // AmaNoIwato->player, extra=0x1
    _Gen_Paralysis = 216, // DarkCloud->player, extra=0x0
    _Gen_Clashing = 1271, // Susano->player, extra=0x17E3
    _Gen_FleshWound = 624, // Susano->player, extra=0x0
    _Gen_Fetters = 292, // Susano->player, extra=0x0

}

public enum IconID : uint
{
    YataNoKagami = 23, // player->self, Yata no Kagami knockback target
    _Gen_Icon_com_share0c = 62, // player->self
    StormsplitterIcon = 230, // player->self : Caution Tankbuster: After icon is cast it is followed up with Spell 8227 'Stormsplitter'
    _Gen_Icon_m0372trg_t2j = 112, // AmaNoIwato1->self : 1C20/Ama-no-iwato
}

public enum TetherID : uint
{
    _Gen_Tether_chn_m0372_01j = 66, // AmaNoIwato1->Susano
}

sealed class RasenKaikyo(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RasenKaikyo, 6f);

sealed class YataNoKagami(BossModule module) : Components.GenericKnockback(module, (uint)AID.YataNoKagami, stopAtWall: true)
{
    private readonly Knockback[] _oneKnockback = new Knockback[1];
    private Actor? _target;
    private DateTime _activation;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
        => actor == _target ? _oneKnockback.Single(new(Module.PrimaryActor.Position, 20f, _activation)) : [];

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.YataNoKagami)
        {
            _target = actor;
            _activation = WorldState.FutureTime(5.3d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _target = null;
        }
    }
}

sealed class Ukehi(BossModule module) : Components.RaidwideCast(module, (uint)AID.Ukehi);

sealed class Brightstorm(BossModule module) : Components.StackWithIcon(module, (uint)IconID._Gen_Icon_com_share0c, (uint)AID.Brightstorm, 6f, 5.1d, 4);

sealed class ThePartingClouds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThePartingClouds, new AOEShapeRect(53f, 5f));

sealed class AmeNoMurakumoRaidwide(BossModule module) : Components.RaidwideInstant(module, (uint)AID.AmeNoMurakumoRaidwide)
{
    private int _swordsDestroyed;

    public override void OnActorDeath(Actor actor)
    {
        if (actor.OID == (uint)OID.AmeNoMurakumo && ++_swordsDestroyed == 2)
        {
            Activation = WorldState.FutureTime(2.8d);
        }
    }
}

sealed class AmeNoMurakumoRectAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AmeNoMurakumoRectAOE, new AOEShapeRect(40.5f, 3f));

sealed class AmeNoMurakumoWipe(BossModule module) : Components.CastHint(module, (uint)AID.AmeNoMurakumoWipe, "Destroy Ame-no-Murakumo!", true);

sealed class AmeNoMurakumoOrbs(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (actor.Role == Role.Tank && actor.FindStatus((uint)SID._Gen_Clashing) == null)
        {
            return [];
        }
        var orbs = Module.Enemies((uint)OID.DarkLevin);
        var count = orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!orbs[i].IsDead)
            {
                _aoes.Add(new(_shape, orbs[i].Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var orbs = Module.Enemies((uint)OID.DarkLevin);
        var count = orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!orbs[i].IsDead)
            {
                hints.Add("OT soaks orbs!");
                return;
            }
        }
    }
}

sealed class SeaSplitter(BossModule module) : Components.GenericAOEs(module, (uint)AID.Seasplitter)
{
    private static readonly AOEShapeRect _shape = new(21.5f, 20f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.Add(new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Seasplitter3)
        {
            ++NumCasts;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].Rotation.AlmostEqual(spell.Rotation, 0.1f))
                {
                    _aoes.RemoveAt(i);
                }
            }
        }
    }
}

sealed class StormSplitter(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Stormsplitter, new AOEShapeRect(23.5f, 2f), tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

sealed class SheerForce(BossModule module) : Components.RaidwideInstant(module, (uint)AID.SheerForce, 4d)
{
    private bool _active;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AmeNoMurakumoWipe)
        {
            _active = true;
            Activation = WorldState.FutureTime(Delay);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AmeNoMurakumoWipe)
        {
            _active = false;
            Activation = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction && _active)
        {
            Activation = WorldState.FutureTime(5d);
        }
    }
}

sealed class TheSealedGate(BossModule module) : BossComponent(module)
{
    private Actor? _gaol;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID._Gen_Icon_m0372trg_t2j)
        {
            _gaol = actor;
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (actor == _gaol)
        {
            _gaol = null;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor == _gaol)
        {
            _gaol = null;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_gaol is { IsTargetable: true, IsDead: false })
        {
            hints.Add("Break the marked Ama-no-iwato!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_gaol is { IsTargetable: true, IsDead: false })
        {
            var rocks = Module.Enemies((uint)OID.AmaNoIwato1);
            var count = rocks.Count;
            for (var i = 0; i < count; ++i)
            {
                var e = rocks[i];
                hints.SetPriority(e, e == _gaol ? 2 : AIHints.Enemy.PriorityPointless);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_gaol is { IsDead: false })
        {
            Arena.AddCircleUnfilled(_gaol.Position, 2.5f, Colors.Danger);
        }
    }
}

sealed class SusanoStates : StateMachineBuilder
{
    public SusanoStates(BossModule module) : base(module)
    {
        DeathPhase(default, SinglePhase);
    }

    private void SinglePhase(uint id)
    {
        SimpleState(id + 0xFF0000u, 10000f, "???")
            .ActivateOnEnter<RasenKaikyo>()
            .ActivateOnEnter<YataNoKagami>()
            .ActivateOnEnter<Ukehi>()
            .ActivateOnEnter<Brightstorm>()
            .ActivateOnEnter<ThePartingClouds>()
            .ActivateOnEnter<AmeNoMurakumoRaidwide>()
            .ActivateOnEnter<AmeNoMurakumoRectAOE>()
            .ActivateOnEnter<AmeNoMurakumoWipe>()
            .ActivateOnEnter<AmeNoMurakumoOrbs>()
            .ActivateOnEnter<SeaSplitter>()
            .ActivateOnEnter<StormSplitter>()
            .ActivateOnEnter<SheerForce>()
            .ActivateOnEnter<TheSealedGate>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed,
    StatesType = typeof(SusanoStates),
    ConfigType = null,
    ObjectIDType = typeof(OID),
    ActionIDType = typeof(AID),
    StatusIDType = typeof(SID),
    TetherIDType = typeof(TetherID),
    IconIDType = typeof(IconID),
    PrimaryActorOID = (uint)OID.Susano,
    Contributors = "wen",
    Expansion = BossModuleInfo.Expansion.Stormblood,
    Category = BossModuleInfo.Category.Trial,
    GroupType = BossModuleInfo.GroupType.CFC,
    GroupID = 243u,
    NameID = 6221u,
    SortOrder = 1,
    PlanLevel = 0)]
public class Susano(WorldState ws, Actor primary)
    : BossModule(ws, primary, new(0, 0), new ArenaBoundsCircle(20f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.AmeNoMurakumo)
            {
                e.Priority = 2;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.AmeNoMurakumo));
        Arena.Actors(Enemies((uint)OID.AmaNoIwato1));
        Arena.Actors(Enemies((uint)OID.DarkLevin), Colors.Object);
    }
}

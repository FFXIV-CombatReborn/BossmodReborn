namespace BossMod.Stormblood.Dungeon.D11FractalContinuumHard.D112TheUltimaWarrior;

public enum OID : uint
{
    Boss = 0x20C4, // R=3.000
    Helper = 0x18D6, // R=0.500
    EinSofOrb = 0x1EA8C4, // R=0.500
    SouthernStar = 0x1EA8C5, // R=0.500
    NorthernStar = 0x1EA8C6 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    CitadelBuster = 10130, // Boss->self, 4.0s cast, range 40+R width 6 rect
    Aetheroplasm = 10131, // Boss->player, 3.0s cast, single-target
    CeruleumVent = 10132, // Boss->self, 3.0s cast, range 40+R circle
    MassAetheroplasm = 10133, // Boss->player, 5.0s cast, range 6 circle
    PrimordialAether = 10134, // Boss->self, 6.0s cast, single-target
    Ratzon = 10135, // Helper->player, no cast, range 5 circle
    EinSof = 10136, // Helper->self, no cast, range 1 circle
    DischordantCleansingBleed = 10138, // Dischordant Cleansing, single-target
    DischordantCleansingImmunity = 10140, // Helper->player, no cast, single-target
    InfiniteFire = 10141, // Helper->player, no cast, single-target
    InfiniteIce = 10142, // Helper->player, no cast, single-target
    SouthernStarSoak = 10143, // Southern Star, 2y circle
    NorthernStarSoak = 10144, // Northern Star, 2y circle
    SouthernStarFail = 10145, // Helper->self, no cast, range 100 circle
    NorthernStarFail = 10146 // Helper->self, no cast, range 100 circle
}

public enum SID : uint
{
    VulnerabilityUp = 202, // Helper->player, extra=0x2/0x1/0x3/0x4/0x6
    Bleeding = 273, // Sustaining damage over time.
    ReducedImmunity = 323, // Helper->player, extra=0x0
    InfiniteFire = 1143, // Helper->player, extra=0x0
    InfiniteIce = 1144 // Helper->player, extra=0x0
}

public enum IconID : uint
{
    MassAetheroplasm = 62, // player->self
    Ratzon = 70, // player->self
    SophiaBlack = 77,
    SophiaWhite = 78 // player->self
}

public enum TetherID : uint
{
    PrimordialAether = 74 // Boss->Helper
}

sealed class CitadelBuster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CitadelBuster, new AOEShapeRect(43f, 3f));
sealed class Aetheroplasm(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Aetheroplasm);
sealed class CeruleumVent(BossModule module) : Components.RaidwideCast(module, (uint)AID.CeruleumVent);
sealed class CeruleumVentKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.CeruleumVent, 20f, stopAtWall: true);
sealed class MassAetheroplasm(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.MassAetheroplasm, 6f, 4, 4);
sealed class Ratzon(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Ratzon, (uint)AID.Ratzon, 5f, 5.1d);

sealed class EinSof(BossModule module) : Components.GenericAOEs(module, (uint)AID.EinSof)
{
    private static readonly AOEShapeCircle _shape = new(10f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.EinSofOrb)
        {
            _aoes.Add(new(_shape, actor.Position, default, WorldState.FutureTime(8.3d), actorID: actor.InstanceID));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.EinSofOrb && state == 0x00400080u)
        {
            var span = CollectionsMarshal.AsSpan(_aoes);
            for (var i = 0; i < span.Length; ++i)
            {
                if (span[i].ActorID == actor.InstanceID)
                {
                    span[i].Activation = default;
                    return;
                }
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.EinSofOrb)
        {
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].ActorID == actor.InstanceID)
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

sealed class Sophia(BossModule module) : BossComponent(module)
{
    private BitMask _black, _white;
    private DateTime _activation;

    private BitMask OppositeMask(int slot) => _black[slot] ? _white : _white[slot] ? _black : default;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.SophiaBlack)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                _black.Set(slot);
            }

            _activation = WorldState.FutureTime(5.2d);
        }
        else if (iconID == (uint)IconID.SophiaWhite)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                _white.Set(slot);
            }

            _activation = WorldState.FutureTime(5.2d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DischordantCleansingBleed or (uint)AID.DischordantCleansingImmunity)
        {
            _black = _white = default;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var mask = OppositeMask(slot);
        if (mask.None())
        {
            return;
        }

        var label = _black[slot] ? "white" : "black";
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (mask[i] && Raid[i] is Actor partner && actor.Position.InCircle(partner.Position, 1f))
            {
                hints.Add($"Stack with {label}!", false);
                return;
            }
        }
        hints.Add($"Stack with {label}!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var mask = OppositeMask(slot);
        if (mask.None())
        {
            return;
        }

        Actor? closest = null;
        var closestDistSq = float.MaxValue;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (mask[i] && Raid[i] is Actor partner && !partner.IsDead)
            {
                var distSq = (partner.Position - actor.Position).LengthSq();
                if (distSq < closestDistSq)
                {
                    closestDistSq = distSq;
                    closest = partner;
                }
            }
        }
        if (closest != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(closest.Position, 1f), _activation);
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => OppositeMask(pcSlot)[playerSlot] ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var mask = OppositeMask(pcSlot);
        if (mask.None())
        {
            return;
        }

        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (mask[i] && Raid[i] is Actor partner)
            {
                Arena.AddLine(pc.Position, partner.Position, Colors.Safe);
                Arena.AddCircleUnfilled(partner.Position, 1f, Colors.Safe);
            }
        }
    }
}

sealed class InfiniteElements(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor Actor, DateTime Activation)> _fireTowers = [];
    private readonly List<(Actor Actor, DateTime Activation)> _iceTowers = [];

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.SouthernStar)
        {
            _fireTowers.Add((actor, WorldState.FutureTime(7.8d)));
        }
        else if (actor.OID == (uint)OID.NorthernStar)
        {
            _iceTowers.Add((actor, WorldState.FutureTime(7.8d)));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.SouthernStar)
        {
            for (var i = _fireTowers.Count - 1; i >= 0; --i)
            {
                if (_fireTowers[i].Actor == actor)
                {
                    _fireTowers.RemoveAt(i);
                }
            }
        }
        else if (actor.OID == (uint)OID.NorthernStar)
        {
            for (var i = _iceTowers.Count - 1; i >= 0; --i)
            {
                if (_iceTowers[i].Actor == actor)
                {
                    _iceTowers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.SouthernStarSoak or (uint)AID.SouthernStarFail)
        {
            _fireTowers.Clear();
        }
        else if (spell.Action.ID is (uint)AID.NorthernStarSoak or (uint)AID.NorthernStarFail)
        {
            _iceTowers.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var isFire = actor.FindStatus((uint)SID.InfiniteFire) != null;
        var isIce = !isFire && actor.FindStatus((uint)SID.InfiniteIce) != null;
        if (!isFire && !isIce)
        {
            return;
        }

        var wrong = isFire ? _iceTowers : _fireTowers;
        for (var i = 0; i < wrong.Count; ++i)
        {
            if (actor.Position.InCircle(wrong[i].Actor.Position, 2f))
            {
                hints.Add("Wrong star!");
                return;
            }
        }
        var own = isFire ? _fireTowers : _iceTowers;
        if (own.Count == 0)
        {
            return;
        }

        for (var i = 0; i < own.Count; ++i)
        {
            if (actor.Position.InCircle(own[i].Actor.Position, 2f))
            {
                return;
            }
        }

        hints.Add(isFire ? "Soak fire star!" : "Soak ice star!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var isFire = actor.FindStatus((uint)SID.InfiniteFire) != null;
        var isIce = !isFire && actor.FindStatus((uint)SID.InfiniteIce) != null;
        if (!isFire && !isIce)
        {
            return;
        }

        var own = isFire ? _fireTowers : _iceTowers;
        if (own.Count > 0)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(own[0].Actor.Position, 2f), own[0].Activation);
        }

        var wrong = isFire ? _iceTowers : _fireTowers;
        for (var i = 0; i < wrong.Count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(wrong[i].Actor.Position, 2.5f), wrong[i].Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var isFire = pc.FindStatus((uint)SID.InfiniteFire) != null;
        var isIce = !isFire && pc.FindStatus((uint)SID.InfiniteIce) != null;
        for (var i = 0; i < _fireTowers.Count; ++i)
        {
            Arena.AddCircleUnfilled(_fireTowers[i].Actor.Position, 2f, isFire ? Colors.Safe : Colors.Danger, 2f);
        }

        for (var i = 0; i < _iceTowers.Count; ++i)
        {
            Arena.AddCircleUnfilled(_iceTowers[i].Actor.Position, 2f, isIce ? Colors.Safe : Colors.Danger, 2f);
        }
    }
}

sealed class D112TheUltimaWarriorStates : StateMachineBuilder
{
    public D112TheUltimaWarriorStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CitadelBuster>()
            .ActivateOnEnter<Aetheroplasm>()
            .ActivateOnEnter<CeruleumVent>()
            .ActivateOnEnter<CeruleumVentKnockback>()
            .ActivateOnEnter<MassAetheroplasm>()
            .ActivateOnEnter<Ratzon>()
            .ActivateOnEnter<EinSof>()
            .ActivateOnEnter<Sophia>()
            .ActivateOnEnter<InfiniteElements>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 285, NameID = 7055)]
public sealed class D112TheUltimaWarrior(WorldState ws, Actor primary) : BossModule(ws, primary, new(-340f, 250f), new ArenaBoundsCircle(19.5f));

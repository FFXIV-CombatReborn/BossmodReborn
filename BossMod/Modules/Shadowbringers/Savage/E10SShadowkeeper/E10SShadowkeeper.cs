namespace BossMod.Shadowbringers.Savage.E10SShadowkeeper;

sealed class DeepshadowNova(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.DeepshadowNovaAOE1, (uint)AID.DeepshadowNovaAOE2]);
sealed class UmbraSmash(BossModule module) : Components.SingleTargetCast(module, (uint)AID.UmbraSmash);
sealed class ThroneOfShadow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThroneOfShadow, 16f);
sealed class ShadowyEruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ShadowyEruption, 6f);
sealed class SwathOfSilenceTeleport(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SwathOfSilenceTeleport, new AOEShapeCone(8f, 90f.Degrees()));
sealed class DoomArc(BossModule module) : Components.CastHint(module, (uint)AID.DoomArc, "Enrage!", true);

sealed class Cones(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.GigaSlash1, (uint)AID.GigaSlash2, (uint)AID.GigaSlash3,
(uint)AID.GigaSlash4, (uint)AID.GigaSlash5, (uint)AID.GigaSlash6, (uint)AID.Implosion1, (uint)AID.Implosion2, (uint)AID.Implosion3, (uint)AID.Implosion4,
(uint)AID.Implosion5, (uint)AID.Implosion6, (uint)AID.GigaSlashServant1, (uint)AID.GigaSlashServant2, (uint)AID.ImplosionServant1,
(uint)AID.ImplosionServant2, (uint)AID.BarbsOfAgony1], new AOEShapeCone(70f, 90f.Degrees()));

sealed class BarbsOfAgony(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BarbsOfAgony2, (uint)AID.BarbsOfAgony3], new AOEShapeCone(60f, 90f.Degrees()));

sealed class CloakOfShadowsFirst(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.CloakOfShadows1, (uint)AID.CloakOfShadows3], 20f);
sealed class CloakOfShadowsSecond(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.CloakOfShadows2, (uint)AID.CloakOfShadows4], 20f, riskyWithSecondsLeft: 5d);

sealed class DistantScream(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.DistantScream, 16f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref readonly var c = ref Casters.Ref(0);
        if (!IsImmune(slot, c.Activation))
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBSquareAwayFromOrigin(Arena.Center, c.Origin, c.Distance, 19f), c.Activation);
        }
    }
}

sealed class ShadowsEdge(BossModule module) : Components.GenericBaitAway(module, (uint)AID.ShadowsEdge, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeRect rect = new(50f, 4f);
    private Actor? _target;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.EdgeOrUnleashed)
        {
            _target = actor;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ShadowsEdgeVisual && _target != null)
        {
            CurrentBaits.Add(new(caster, _target, rect, Module.CastFinishAt(spell, 0.2d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            CurrentBaits.Clear();
            _target = null;
        }
    }
}

sealed class DarknessUnleashed(BossModule module) : Components.GenericStackSpread(module)
{
    private Actor? _target;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.EdgeOrUnleashed)
        {
            _target = actor;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DarknessUnleashedVisual && _target != null)
        {
            Stacks.Add(new(_target, 8f, activation: Module.CastFinishAt(spell, 0.3d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DarknessUnleashed)
        {
            Stacks.Clear();
            _target = null;
        }
    }
}

sealed class ShadowCleave(BossModule module) : Components.GenericBaitAway(module, (uint)AID.ShadowCleaveAOE)
{
    private static readonly AOEShapeCone cone = new(100f, 15f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ShadowCleave)
        {
            var party = Raid.WithoutSlot(false, true, true);
            var activation = Module.CastFinishAt(spell, 0.9d);
            for (var i = 0; i < party.Length; ++i)
            {
                CurrentBaits.Add(new(caster, party[i], cone, activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class ShadowOfAHero(BossModule module) : Components.GenericAOEs(module, (uint)AID.SwathOfSilence)
{
    private static readonly AOEShapeCircle circle = new(8.5f);
    private readonly List<(Actor shadow, ulong player)> _pairs = [];
    private readonly AOEInstance[][] _aoes = new AOEInstance[PartyState.MaxPartySize][];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => slot is >= 0 and < PartyState.MaxPartySize && _aoes[slot] is { } aoes ? aoes : [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ShadowOfAHero)
        {
            _pairs.Add((source, tether.Target));
            Rebuild();
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ShadowOfAHero)
        {
            _pairs.RemoveAll(p => p.shadow == source);
            Rebuild();
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.ShadowOfAHero && _pairs.RemoveAll(p => p.shadow == actor) != 0)
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        Array.Clear(_aoes);
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (shadow, player) = _pairs[i];
            var slot = Raid.FindSlot(player);
            if (slot is >= 0 and < PartyState.MaxPartySize)
            {
                _aoes[slot] = [.. _aoes[slot] ?? [], new(circle, shadow.Position.Quantized())];
            }
        }
    }
}

sealed class BlightingBurst(BossModule module) : Components.GenericStackSpread(module)
{
    private readonly Dictionary<ulong, int> _shadowNumbers = [];
    private readonly Dictionary<ulong, ulong> _shadowOwners = [];
    private Actor? _target;
    private int _hits;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        switch (iconID)
        {
            case (uint)IconID.Dualspell:
                _target = actor;
                break;
            case >= (uint)IconID.ShadowNumber1 and <= (uint)IconID.ShadowNumber3:
                _shadowNumbers[actor.InstanceID] = (_shadowNumbers.TryGetValue(actor.InstanceID, out var bits) ? bits : 0) | (1 << (int)(iconID - (uint)IconID.ShadowNumber1));
                break;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ShadowOfAHero)
        {
            _shadowOwners[source.InstanceID] = tether.Target;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BlightingBurstFirst && WorldState.Actors.Find(spell.TargetID) is Actor target)
        {
            _target = target;
            _hits = 0;
            Stacks.Clear();
            Stacks.Add(new(target, 6f, activation: Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.BlightingBurstFirst or (uint)AID.BlightingBurstRepeat && Stacks.Count != 0)
        {
            if (++_hits >= 3)
            {
                Stacks.Clear();
                _shadowNumbers.Clear();
                _target = null;
            }
            else
            {
                Stacks.Ref(0).Activation = WorldState.FutureTime(3.1d);
            }
        }
    }

    public override void Update()
    {
        if (Stacks.Count == 0)
        {
            return;
        }
        BitMask forbidden = default;
        foreach (var (shadow, numbers) in _shadowNumbers)
        {
            if ((numbers & (1 << _hits)) != 0 && _shadowOwners.TryGetValue(shadow, out var owner) && Raid.FindSlot(owner) is var slot && slot >= 0)
            {
                forbidden.Set(slot);
            }
        }
        Stacks.Ref(0).ForbiddenPlayers = forbidden;
    }
}

sealed class Shadefire(BossModule module) : Components.GenericBaitAway(module, (uint)AID.Shadefire, centerAtTarget: true, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeCircle circle = new(6f);
    private readonly List<(Actor orb, DateTime activation)> _orbs = [];

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Flameshadow)
        {
            _orbs.Add((actor, WorldState.FutureTime(7.9d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _orbs.RemoveAll(o => o.orb == caster);
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        _orbs.RemoveAll(o => o.orb.IsDestroyed);
        var party = Raid.WithoutSlot(false, true, true);
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (orb, activation) = _orbs[i];
            if (party.ClosestTo(orb.Position) is Actor target)
            {
                CurrentBaits.Add(new(orb, target, circle, activation));
            }
        }
    }
}

sealed class Flameshadow(BossModule module) : Components.GenericStackSpread(module)
{
    private readonly List<(Actor orb, DateTime activation)> _orbs = [];

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Shadefire)
        {
            _orbs.Add((actor, WorldState.FutureTime(7.9d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Flameshadow)
        {
            _orbs.RemoveAll(o => o.orb == caster);
        }
    }

    public override void Update()
    {
        Stacks.Clear();
        _orbs.RemoveAll(o => o.orb.IsDestroyed);
        var party = Raid.WithoutSlot(false, true, true);
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (orb, activation) = _orbs[i];
            if (party.ClosestTo(orb.Position) is Actor target)
            {
                Stacks.Add(new(target, 6f, 3, 3, activation));
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 748u, NameID = 9769u, PlanLevel = 80)]
public sealed class E10SShadowkeeper(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(20f))
{
    private static readonly uint[] shadows = [(uint)OID.ShadowClone, (uint)OID.ShadowOfAHero, (uint)OID.Flameshadow, (uint)OID.Shadefire];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, shadows, Colors.Object);
    }
}

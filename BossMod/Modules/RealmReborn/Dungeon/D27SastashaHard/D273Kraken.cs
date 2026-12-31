namespace BossMod.RealmReborn.Dungeon.D27SastashaHard.D273Kraken;

public enum OID : uint
{
    Boss = 0xCC0, // R18.000, x1
    Tentacle = 0xCC1, // R7.500, x0 (spawn during fight)
    KrakensArm = 0xCC2, // R7.200, x0 (spawn during fight)
    Waterspout = 0xE10 // R1.000, x0 (spawn during fight)
}

public enum AID : uint
{
    InkJet = 3069, // Boss->self, 3.0s cast, range 16+R 120-degree cone
    InkBlot = 3070, // Boss->location, 2.5s cast, range 5 circle
    WaterCannon = 3075, // Tentacle->player, no cast, single-target
    Wallop = 3076, // KrakensArm->self, no cast, range 20+R width 8 rect
    Clearout = 3077, // KrakensArm->self, no cast, range 13+R ?-degree cone, knockback 10, away from source
    WallopTentacle = 3071, // Tentacle->player, no cast, single-target, stun
    Strangle = 3072, // Tentacle->player, no cast, single-target, pull 26 between hitboxes
    Seize = 3073, // Tentacle->player, no cast, single-target
    Hurl = 3074, // Tentacle->self, no cast, ???
    StrangerTides = 3266, // Boss->self, 3.0s cast, single-target, visual (spawns a waterspout under every player)
    WorldsEnd = 3267 // Waterspout->self, no cast, range 23+R circle
}

public enum SID : uint
{
    Blind = 571, // Boss->player, extra=0x0
    DamageUp = 290 // none->KrakensArm/Boss, extra=0x0
}

sealed class InkJet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InkJet, new AOEShapeCone(34f, 60f.Degrees()));
sealed class InkBlot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InkBlot, 5f);
sealed class Wallop(BossModule module) : Components.Cleave(module, (uint)AID.Wallop, new AOEShapeRect(27.2f, 4f), [(uint)OID.KrakensArm]);
sealed class Blind(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Blind, "Blind", "blinded");

sealed class Clearout(BossModule module) : Components.Cleave(module, (uint)AID.Clearout, new AOEShapeCone(20.2f, 60f.Degrees()), [(uint)OID.KrakensArm])
{
    public override List<(Actor origin, Actor target, Angle angle)> OriginsAndTargets()
    {
        var origins = base.OriginsAndTargets();
        origins.RemoveAll(static o => o.origin.FindStatus((uint)SID.DamageUp) == null);
        return origins;
    }
}

sealed class StrangerTides(BossModule module) : Components.UniformStackSpread(module, default, 24f, raidwideOnResolve: false)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StrangerTides)
        {
            AddSpreads(Raid.WithoutSlot(false, true), Module.CastFinishAt(spell, 0.9d));
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Waterspout)
        {
            Spreads.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.WorldsEnd)
        {
            Spreads.Clear();
        }
    }
}

sealed class WorldsEnd(BossModule module) : Components.GenericAOEs(module, (uint)AID.WorldsEnd)
{
    private const float Radius = 24f;
    private const float WalkSpeed = 6f;
    private static readonly AOEShapeCircle circle = new(Radius);
    private readonly List<AOEInstance> _aoes = [with(4)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var aoe = ref aoes[i];
            var walkable = WalkSpeed * (float)(aoe.Activation - WorldState.CurrentTime).TotalSeconds;
            aoe.Risky = (actor.Position - aoe.Origin).Length() + walkable >= Radius;
        }
        return aoes;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var aoe = ref aoes[i];
            BitMask targets = default;
            foreach (var (s, p) in Raid.WithSlot(false, true))
            {
                if (p.Position.InCircle(aoe.Origin, Radius))
                {
                    targets.Set(s);
                }
            }
            if (targets != default)
            {
                hints.AddPredictedDamage(targets, aoe.Activation);
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Waterspout)
        {
            _aoes.Add(new(circle, actor.Position.Quantized(), default, WorldState.FutureTime(1.9d), actorID: actor.InstanceID));
        }
    }

    public override void OnActorDeath(Actor actor) => Remove(actor);

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Remove(caster);
        }
    }

    private void Remove(Actor actor)
    {
        var id = actor.InstanceID;
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_aoes[i].ActorID == id)
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
    }
}

sealed class KrakenAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Tentacle, (uint)OID.KrakensArm], 1);

sealed class D273KrakenStates : StateMachineBuilder
{
    public D273KrakenStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<InkJet>()
            .ActivateOnEnter<InkBlot>()
            .ActivateOnEnter<Wallop>()
            .ActivateOnEnter<Clearout>()
            .ActivateOnEnter<StrangerTides>()
            .ActivateOnEnter<WorldsEnd>()
            .ActivateOnEnter<Blind>()
            .ActivateOnEnter<KrakenAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 28u, NameID = 2904u)]
public sealed class D273Kraken(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [
        new(-325.5f, 279.0f), new(-321.0f, 279.0f), new(-318.5f, 280.0f), new(-317.0f, 279.0f), new(-314.0f, 279.0f), new(-312.0f, 280.5f),
        new(-305.5f, 280.5f), new(-303.5f, 279.0f), new(-297.0f, 279.0f), new(-291.5f, 285.0f), new(-291.5f, 307.0f), new(-294.5f, 308.0f),
        new(-298.0f, 312.0f), new(-298.0f, 317.0f), new(-295.5f, 320.5f), new(-293.0f, 322.0f), new(-291.0f, 322.0f), new(-290.5f, 358.5f),
        new(-327.0f, 358.0f), new(-327.5f, 351.0f), new(-328.5f, 349.0f), new(-327.5f, 347.0f), new(-327.5f, 342.5f), new(-328.0f, 341.0f),
        new(-333.0f, 337.0f), new(-338.5f, 338.0f), new(-340.0f, 335.5f), new(-345.0f, 336.0f), new(-346.0f, 337.0f), new(-350.5f, 335.5f),
        new(-350.5f, 334.0f), new(-348.0f, 334.0f), new(-345.0f, 332.5f), new(-336.0f, 332.5f), new(-331.5f, 330.0f), new(-328.5f, 327.0f),
        new(-327.0f, 320.0f), new(-328.5f, 310.5f), new(-330.5f, 307.5f), new(-336.0f, 304.0f), new(-347.0f, 303.5f), new(-349.5f, 304.0f),
        new(-352.0f, 304.0f), new(-352.5f, 302.0f), new(-351.5f, 299.5f), new(-346.5f, 299.8f), new(-342.0f, 299.6f), new(-332.5f, 299.5f),
        new(-330.5f, 299.0f), new(-327.5f, 294.5f), new(-329.0f, 286.5f), new(-328.0f, 285.5f), new(-328.5f, 283.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)], [new Polygon(new(-311.5f, 319.3f), 6.8f, 20), new Polygon(new(-304.3f, 349.3f), 6.8f, 20)], AdjustForHitboxOutwards: true);
}

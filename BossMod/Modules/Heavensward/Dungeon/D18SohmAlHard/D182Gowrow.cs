namespace BossMod.Heavensward.Dungeon.D18SohmAlHard.D182Gowrow;

public enum OID : uint
{
    Boss = 0x1916, // R=4.600
    SlashingWind = 0x1917, // R=1.000
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    VolcanicHowl = 7220, // Boss->self, no cast, range 50 circle
    TailSmash = 7221, // Boss->self, 3.0s cast, range 12+R ?-degree cone
    TailSwing = 7222, // Boss->self, 3.0s cast, range 10 circle
    RipperClaw = 7223, // Boss->self, 3.0s cast, range 5+R ?-degree cone
    WindSlash = 7224, // SlashingWind->self, 3.0s cast, range 6 circle
    WildCharge = 7225, // Boss->Helper, 3.5s cast, width 8 rect charge
    HotCharge = 7226, // Boss->Helper, 3.5s cast, width 12 rect charge
    Fireball = 7227, // Boss->location, 3.5s cast, range 6 circle
    LavaFlowVisual = 7228, // Boss->self, 4.0s cast, range 24+R ?-degree cone
    LavaFlow = 7229 // Helper->self, no cast, range 24+R ?-degree cone
}

public enum SID : uint
{
    Infirmity = 172, // HP recovery via healing magic is reduced.
    DamageUp = 290 // none->Boss, extra=0x0
}

sealed class TailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSmash, new AOEShapeCone(16.6f, 45f.Degrees()));
sealed class TailSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSwing, 10f);
sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(9.6f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);
sealed class WildCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.WildCharge, 4f);
sealed class HotCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.HotCharge, 6f);

sealed class SlashingWind(BossModule module) : Components.GenericAOEs(module, (uint)AID.WindSlash)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCircle circle = new(6f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.SlashingWind)
        {
            _aoes.Add(new(circle, actor.Position.Quantized(), default, WorldState.FutureTime(5.9d), actorID: actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var count = _aoes.Count;
            var aoes = CollectionsMarshal.AsSpan(_aoes);
            for (var i = 0; i < count; ++i)
            {
                ref var aoe = ref aoes[i];
                if (aoe.ActorID == caster.InstanceID)
                {
                    aoe.Activation = Module.CastFinishAt(spell);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == actor.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class LavaFlow(BossModule module) : Components.GenericAOEs(module, (uint)AID.LavaFlow)
{
    private AOEInstance[] _aoe = [];
    private static readonly AOEShapeCone cone = new(28.6f, 45f.Degrees());
    private DateTime _end;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.LavaFlowVisual)
        {
            NumCasts = 0;
            _aoe = [new(cone, caster.Position.Quantized(), spell.Rotation, Module.CastFinishAt(spell))];
            _end = Module.CastFinishAt(spell, 5.5d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && ++NumCasts >= 4)
        {
            _aoe = [];
        }
    }

    public override void Update()
    {
        if (_aoe.Length != 0 && WorldState.CurrentTime > _end)
        {
            _aoe = [];
        }
    }
}

sealed class D182GowrowStates : StateMachineBuilder
{
    public D182GowrowStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<TailSwing>()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<WildCharge>()
            .ActivateOnEnter<HotCharge>()
            .ActivateOnEnter<SlashingWind>()
            .ActivateOnEnter<LavaFlow>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 221, NameID = 5530)]
public sealed class D182Gowrow(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(290f, 144.7f), new(294.7f, 144.4f), new(308f, 136f), new(310.6f, 129.9f), new(310.8f, 125.6f), new(310.6f, 121.6f), new(309.2f, 116.3f),
        new(306.5f, 112f), new(301.9f, 108f), new(297.1f, 105.6f), new(290f, 104.3f), new(276.5f, 110.2f), new(272f, 118f), new(270.7f, 125f), new(272.3f, 132.9f), new(275.6f, 138.5f),
        new(277.7f, 139.3f), new(279.3f, 140.9f), new(283.2f, 143.2f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

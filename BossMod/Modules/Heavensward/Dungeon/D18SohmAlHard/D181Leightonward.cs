namespace BossMod.Heavensward.Dungeon.D18SohmAlHard.D181Leightonward;

public enum OID : uint
{
    Boss = 0x1913, // R=6.960
    SporeSac = 0x1914, // R=2.000
    SmallSporeSac = 0x1915, // R=1.200
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 1461, // Boss->player, no cast, single-target

    WildHorn = 7213, // Boss->player, no cast, range 10+R ?-degree cone
    Excretion = 7214, // Boss->player, 3.0s cast, single-target
    SporeSac = 7215, // Boss->self, 3.0s cast, range 50 circle
    InflammableFumesVisual = 7216, // Boss->self, 3.0s cast, range 50 circle
    InflammableFumes = 7217, // Helper->self, no cast, range 50 circle
    GloriousBlazeBig = 7218, // SporeSac->self, 3.0s cast, range 50 circle
    GloriousBlazeSmall = 7219 // SmallSporeSac->self, 3.0s cast, range 8 circle
}

public enum SID : uint
{
    Heavy = 14 // Boss->player, extra=0x32
}

sealed class WildHorn(BossModule module) : Components.Cleave(module, (uint)AID.WildHorn, new AOEShapeCone(16.96f, 60f.Degrees()));
sealed class Excretion(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Excretion);
sealed class Heavy(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Heavy, "Heavy", "made heavy");
sealed class InflammableFumes(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.InflammableFumesVisual, (uint)AID.InflammableFumes, 4d);

sealed class SporeSacs(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCircle small = new(8f), big = new(18f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        var shape = actor.OID switch
        {
            (uint)OID.SmallSporeSac => small,
            (uint)OID.SporeSac => big,
            _ => null
        };
        if (shape != null)
        {
            _aoes.Add(new(shape, actor.Position.Quantized(), default, WorldState.FutureTime(10.1d), actorID: actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.GloriousBlazeSmall or (uint)AID.GloriousBlazeBig)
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
        if (spell.Action.ID is (uint)AID.GloriousBlazeSmall or (uint)AID.GloriousBlazeBig)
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

sealed class D181LeightonwardStates : StateMachineBuilder
{
    public D181LeightonwardStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WildHorn>()
            .ActivateOnEnter<Excretion>()
            .ActivateOnEnter<Heavy>()
            .ActivateOnEnter<InflammableFumes>()
            .ActivateOnEnter<SporeSacs>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 221, NameID = 5529)]
public sealed class D181Leightonward(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(154.4f, 280.3f), new(172.2f, 276.5f), new(174f, 275.1f), new(178.6f, 270f), new(180.9f, 265.8f), new(182.4f, 261.1f), new(182.9f, 256.2f),
        new(182.5f, 251.2f), new(181f, 246.3f), new(180.9f, 243.4f), new(167f, 231.7f), new(159.3f, 231.1f), new(154.4f, 231.4f), new(149.8f, 232.5f), new(145.6f, 234.4f), new(141.9f, 237f),
        new(138.7f, 240f), new(134.6f, 247.3f), new(133.5f, 251.1f), new(133f, 256.8f), new(133.4f, 260.5f), new(135f, 265.8f), new(137.7f, 270.4f), new(139.9f, 273.2f), new(147.1f, 278.6f),
        new(152.5f, 280.3f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

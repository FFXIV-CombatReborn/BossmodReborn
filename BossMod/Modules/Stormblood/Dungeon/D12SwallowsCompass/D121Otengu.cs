namespace BossMod.Stormblood.Dungeon.D12SwallowsCompass.D121Otengu;

public enum OID : uint
{
    Boss = 0x21D6,
    TenguBi = 0x21D7
}

public enum AID : uint
{
    AutoAttack = 872,
    MightOfTheTengu = 11156,
    CloutOfTheTengu = 11157,
    YamaKagura = 11158,
    WileOfTheTengu = 11159,
    FlamesOfHate = 11160,
    Conflagrate = 11161
}

sealed class MightOfTheTengu(BossModule module) : Components.SingleTargetCast(module, (uint)AID.MightOfTheTengu);
sealed class CloutOfTheTengu(BossModule module) : Components.RaidwideCast(module, (uint)AID.CloutOfTheTengu);
sealed class YamaKagura(BossModule module) : Components.SimpleAOEs(module, (uint)AID.YamaKagura, new AOEShapeRect(62.7f, 3f));
sealed class WileOfTheTengu(BossModule module) : Components.CastGaze(module, (uint)AID.WileOfTheTengu);
sealed class FlamesOfHate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlamesOfHate, 6f);

sealed class TenguBi(BossModule module) : Components.Voidzone(module, 1.5f, GetOrbs, 2f)
{
    private readonly HashSet<ulong> _detonated = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlamesOfHate)
            _detonated.Add(caster.InstanceID);
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlamesOfHate)
            _detonated.Add(caster.InstanceID);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.TenguBi)
            _detonated.Remove(actor.InstanceID);
    }

    private static List<Actor> GetOrbs(BossModule module)
    {
        var comp = module.FindComponent<TenguBi>();
        var orbs = module.Enemies((uint)OID.TenguBi);
        var count = orbs.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            var o = orbs[i];
            if (!o.IsDeadOrDestroyed && o.CastInfo == null && (comp == null || !comp._detonated.Contains(o.InstanceID)))
                res.Add(o);
        }
        return res;
    }
}

sealed class D121OtenguStates : StateMachineBuilder
{
    public D121OtenguStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MightOfTheTengu>()
            .ActivateOnEnter<CloutOfTheTengu>()
            .ActivateOnEnter<YamaKagura>()
            .ActivateOnEnter<WileOfTheTengu>()
            .ActivateOnEnter<FlamesOfHate>()
            .ActivateOnEnter<TenguBi>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 536, NameID = 7200)]
public sealed class D121Otengu(WorldState ws, Actor primary) : BossModule(ws, primary, new(-240f, 0f), new ArenaBoundsCircle(19.5f));

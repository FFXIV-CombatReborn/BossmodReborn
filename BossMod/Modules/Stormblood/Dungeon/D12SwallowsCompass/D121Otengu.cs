namespace BossMod.Stormblood.Dungeon.D12SwallowsCompass.D121Otengu;

public enum OID : uint
{
    Boss = 0x21D6, // R=2.700
    TenguBi = 0x21D7 // R=1.000
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    MightOfTheTengu = 11156, // Boss->player, 3.5s cast, single-target
    CloutOfTheTengu = 11157, // Boss->self, 3.0s cast, range 40+R circle
    YamaKagura = 11158, // Boss->self, 3.0s cast, range 60+R width 6 rect
    WileOfTheTengu = 11159, // Boss->self, 3.0s cast, range 40+R circle
    FlamesOfHate = 11160, // TenguBi->self, 6.0s cast, range 6 circle
    Conflagrate = 11161 // TenguBi->player, no cast, single-target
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
        {
            _detonated.Add(caster.InstanceID);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlamesOfHate)
        {
            _detonated.Add(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.TenguBi)
        {
            _detonated.Remove(actor.InstanceID);
        }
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
            {
                res.Add(o);
            }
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

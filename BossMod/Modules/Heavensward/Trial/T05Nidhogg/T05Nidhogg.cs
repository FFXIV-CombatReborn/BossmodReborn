namespace BossMod.Heavensward.Trial.T05Nidhogg;

public enum OID : uint
{
    Boss = 0x16DF, // R=2.700
    NidhoggClone = 0x16E0, // R=2.700
    TheScarletPrice = 0x16E3, // R=1.500
    ShadowBrobinyak = 0x16E4, // R=3.960
    ShadowFalak = 0x16E5, // R=4.900
    ShadowDragon = 0x16E6, // R=3.400
    Helper = 0x16E7, // R=0.500
    HighJumpVoidzone = 0x1EA05C // R=0.500
}

public enum AID : uint
{
    AutoAttackHuman = 870, // Boss->player, no cast, single-target
    AutoAttackDragon = 871, // Boss->player, no cast, single-target
    AutoAttackAdd = 872, // ShadowBrobinyak/ShadowFalak->player, no cast, single-target
    HotWingVisual = 6044, // Boss->self, 4.0s cast, single-target
    HotTailVisual = 6046, // Boss->self, 4.0s cast, single-target
    FinalChorusVisual = 6057, // Boss->self, no cast, single-target
    SuperJumpVisual = 6105, // Boss->self, no cast, single-target
    TheScarletWhisper = 6298, // Boss->self, no cast, range 10+R ?-degree cone
    DeafeningBellow = 6299, // Boss->self, no cast, range 80 circle
    Cauterize = 6300, // Boss->self, 3.5s cast, range 80+R width 22 rect
    Touchdown = 6301, // Boss->self, no cast, range 80 circle
    HorridRoar = 6302, // Helper->location, 3.5s cast, range 6 circle
    HotWing = 6303, // Helper->self, 4.0s cast, range 28+R width 62 rect
    HotTail = 6304, // Helper->self, 4.0s cast, range 62+R width 16 rect
    ElectricPredation = 6305, // ShadowFalak->self, no cast, range 8+R ?-degree cone
    TheSerpentsApple = 6306, // ShadowBrobinyak->self, no cast, range 8+R ?-degree cone
    RipperClaw = 6307, // ShadowDragon->self, 3.5s cast, range 5+R ?-degree cone
    FinalChorus = 6308, // Helper->self, no cast, range 80+R circle
    HighJump = 6311, // NidhoggClone->self, no cast, range 8 circle
    Geirskogul = 6312, // Boss/NidhoggClone->self, 3.0s cast, range 62+R width 8 rect
    AlaMorn = 6313, // Boss->player, 4.0s cast, single-target
    Drachenlance = 6314, // Boss->self, no cast, range 10+R ?-degree cone
    AkhMornFirst = 6315, // Boss->players, 5.0s cast, range 6 circle
    AkhMornRest = 6316, // Boss->players, no cast, range 6 circle
    FlameBlast = 6317, // Helper->self, 10.5s cast, range 50+R width 17 rect
    SuperJump = 6318, // Helper->self, 9.0s cast, range 64 circle
    MortalChorus = 6320, // Boss->self, no cast, range 60+R circle
    Bloodrage = 6507 // Helper->self, no cast, range 100 circle
}

public enum IconID : uint
{
    HighJump = 76, // player->self
    AlaMorn = 198, // player->self
    AkhMorn = 305 // player->self
}

sealed class TheScarletWhisper(BossModule module) : Components.Cleave(module, (uint)AID.TheScarletWhisper, new AOEShapeCone(22f, 60f.Degrees()));
sealed class Cauterize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cauterize, new AOEShapeRect(92f, 11f));
sealed class HorridRoar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HorridRoar, 6f);
sealed class HotWing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HotWing, new AOEShapeRect(28.5f, 31f));
sealed class HotTail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HotTail, new AOEShapeRect(62.5f, 8f));
sealed class ElectricPredation(BossModule module) : Components.Cleave(module, (uint)AID.ElectricPredation, new AOEShapeCone(12.9f, 60f.Degrees()), [(uint)OID.ShadowFalak]);
sealed class TheSerpentsApple(BossModule module) : Components.Cleave(module, (uint)AID.TheSerpentsApple, new AOEShapeCone(12f, 45f.Degrees()), [(uint)OID.ShadowBrobinyak]);
sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(8.4f, 45f.Degrees()));
sealed class Geirskogul(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Geirskogul, new AOEShapeRect(64.7f, 4f));
sealed class AlaMorn(BossModule module) : Components.SingleTargetCast(module, (uint)AID.AlaMorn);
sealed class Drachenlance(BossModule module) : Components.Cleave(module, (uint)AID.Drachenlance, new AOEShapeCone(12.7f, 45f.Degrees()));
sealed class FlameBlast(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlameBlast, new AOEShapeRect(50.5f, 8.5f));
sealed class SuperJump(BossModule module) : Components.ProximityAOEs(module, (uint)AID.SuperJump, 15f);
sealed class NidhoggAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.ShadowDragon, (uint)OID.ShadowFalak, (uint)OID.ShadowBrobinyak], 1);

sealed class HighJump(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.HighJump, (uint)AID.HighJump, 8f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HighJump)
        {
            Spreads.Clear();
        }
    }
}

sealed class AkhMorn(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.AkhMornFirst, 6f, 6)
{
    private readonly HashSet<ulong> _inProgress = [];

    public override void OnCastFinished(Actor caster, ActorCastInfo spell) { }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        switch (spell.Action.ID)
        {
            case (uint)AID.AkhMornFirst:
                var idx = -1;
                for (var i = 0; i < len; ++i)
                {
                    var s = stacks[i];
                    if (s.Target.InstanceID == spell.MainTargetID)
                    {
                        idx = i;
                        break;
                    }
                    if (!_inProgress.Contains(s.Target.InstanceID) && (idx < 0 || s.Activation < stacks[idx].Activation))
                    {
                        idx = i;
                    }
                }
                if (idx >= 0)
                {
                    stacks[idx].Activation = WorldState.FutureTime(2.2d);
                    _inProgress.Add(stacks[idx].Target.InstanceID);
                }
                break;
            case (uint)AID.AkhMornRest:
                var next = WorldState.FutureTime(1.1d);
                for (var i = 0; i < len; ++i)
                {
                    if (_inProgress.Contains(stacks[i].Target.InstanceID))
                    {
                        stacks[i].Activation = next;
                    }
                }
                break;
        }
    }

    public override void Update()
    {
        base.Update();
        var cutoff = WorldState.CurrentTime.AddSeconds(-0.8d);
        for (var i = Stacks.Count - 1; i >= 0; --i)
        {
            var s = Stacks[i];
            if (s.Activation < cutoff)
            {
                _inProgress.Remove(s.Target.InstanceID);
                Stacks.RemoveAt(i);
                ++NumFinishedStacks;
            }
        }
    }
}

sealed class HighJumpVoidzone(BossModule module) : Components.Voidzone(module, 8f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.HighJumpVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class T05NidhoggStates : StateMachineBuilder
{
    public T05NidhoggStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TheScarletWhisper>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<HorridRoar>()
            .ActivateOnEnter<HotWing>()
            .ActivateOnEnter<HotTail>()
            .ActivateOnEnter<ElectricPredation>()
            .ActivateOnEnter<TheSerpentsApple>()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<Geirskogul>()
            .ActivateOnEnter<AlaMorn>()
            .ActivateOnEnter<Drachenlance>()
            .ActivateOnEnter<FlameBlast>()
            .ActivateOnEnter<SuperJump>()
            .ActivateOnEnter<NidhoggAdds>()
            .ActivateOnEnter<HighJump>()
            .ActivateOnEnter<AkhMorn>()
            .ActivateOnEnter<HighJumpVoidzone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 169, NameID = 3458)]
public sealed class T05Nidhogg(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(21f));

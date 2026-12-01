namespace BossMod.Heavensward.Trial.T05Nidhogg;

public enum OID : uint
{
    Boss = 0x16DF,
    NidhoggClone = 0x16E0,
    TheScarletPrice = 0x16E3,
    ShadowBrobinyak = 0x16E4,
    ShadowFalak = 0x16E5,
    ShadowDragon = 0x16E6,
    Helper = 0x16E7,
    HighJumpVoidzone = 0x1EA05C
}

public enum AID : uint
{
    AutoAttackHuman = 870,
    AutoAttackDragon = 871,
    AutoAttackAdd = 872,
    HotWingVisual = 6044,
    HotTailVisual = 6046,
    FinalChorusVisual = 6057,
    SuperJumpVisual = 6105,
    TheScarletWhisper = 6298,
    DeafeningBellow = 6299,
    Cauterize = 6300,
    Touchdown = 6301,
    HorridRoar = 6302,
    HotWing = 6303,
    HotTail = 6304,
    ElectricPredation = 6305,
    TheSerpentsApple = 6306,
    RipperClaw = 6307,
    FinalChorus = 6308,
    HighJump = 6311,
    Geirskogul = 6312,
    AlaMorn = 6313,
    Drachenlance = 6314,
    AkhMornFirst = 6315,
    AkhMornRest = 6316,
    FlameBlast = 6317,
    SuperJump = 6318,
    MortalChorus = 6320,
    Bloodrage = 6507
}

public enum IconID : uint
{
    HighJump = 76,
    AlaMorn = 198,
    AkhMorn = 305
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
            Spreads.Clear();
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
                        idx = i;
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
                        stacks[i].Activation = next;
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
            if (zones[i].EventState != 7)
                res.Add(zones[i]);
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

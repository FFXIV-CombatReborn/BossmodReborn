namespace BossMod.Stormblood.Foray.Hydatos.Stegodon;

public enum OID : uint
{
    Boss = 0x2742 // R8.000, x1
}

public enum AID : uint
{
    AutoAttack = 15491, // Boss->player, no cast, single-target

    TrunkTawse = 14938, // Boss->self, 2.0s cast, range 10 ?-degree cone
    TuskCharge1 = 14939, // Boss->location, 3.0s cast, width 10 rect charge
    TuskCharge2 = 14940, // Boss->location, 4.0s cast, width 10 rect charge
    TuskCharge3 = 14945, // Boss->location, 3.0s cast, width 10 rect charge
    Siphon = 14941, // Boss->self, 4.0s cast, range 40 ?-degree cone, pull
    TuskButt = 14942, // Boss->self, no cast, range 10 120-degree cone
    Rear = 14953, // Boss->self, 3.0s cast, range 6+R circle
    RockOfAges = 14954 // Boss->location, 3.0s cast, range 5 circle
}

sealed class TrunkTawse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TrunkTawse, new AOEShapeCone(10f, 60f.Degrees()));
sealed class TuskCharge1(BossModule module) : Components.ChargeAOEs(module, (uint)AID.TuskCharge1, 5f);
sealed class TuskCharge2(BossModule module) : Components.ChargeAOEs(module, (uint)AID.TuskCharge2, 5f);
sealed class TuskCharge3(BossModule module) : Components.ChargeAOEs(module, (uint)AID.TuskCharge3, 5f);
sealed class Siphon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Siphon, new AOEShapeCone(40f, 30f.Degrees()));
sealed class Rear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rear, 14f);
sealed class RockOfAges(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockOfAges, 5f);

sealed class TuskButt(BossModule module) : Components.GenericAOEs(module, (uint)AID.TuskButt)
{
    private static readonly AOEShapeCone cone = new(10f, 60f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Siphon)
        {
            _aoe = [new(cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 2.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}

sealed class StegodonStates : StateMachineBuilder
{
    public StegodonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TrunkTawse>()
            .ActivateOnEnter<TuskCharge1>()
            .ActivateOnEnter<TuskCharge2>()
            .ActivateOnEnter<TuskCharge3>()
            .ActivateOnEnter<Siphon>()
            .ActivateOnEnter<TuskButt>()
            .ActivateOnEnter<Rear>()
            .ActivateOnEnter<RockOfAges>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639u, NameID = 1413u, SortOrder = 2)]
public sealed class Stegodon(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor == PrimaryActor ? 1 : e.Actor.InCombat ? 0 : AIHints.Enemy.PriorityUndesirable;
        }
    }
}

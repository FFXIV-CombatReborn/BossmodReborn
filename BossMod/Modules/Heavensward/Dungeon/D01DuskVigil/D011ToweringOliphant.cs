namespace BossMod.Heavensward.Dungeon.D01DuskVigil.D011ToweringOliphant;

public enum OID : uint
{
    Boss = 0xE89 // R=8.000
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    TrunkTawse = 3670, // Boss->player, 5.0s cast, single-target
    RockOfAges = 3671, // spread marker
    WoolyInspiration = 3672, // Boss->self, 2.5s cast, range 60+R 60.000-degree cone
    TuskButt = 3673, // Boss->self, no cast, range 6+R ?-degree cone
    Rout = 3674, // Boss->player, 5.0s cast, width 10 rect charge
    Rear = 3675, // Boss->self, 4.0s cast, range 6+R circle
    PrehistoricTrumpet = 3676 // Boss->self, 5.0s cast, range 60+R circle
}

public enum IconID : uint
{
    RockOfAges = 1, // player->self
    TrunkTawse = 218 // player->self
}

sealed class TrunkTawse(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TrunkTawse);
sealed class RockOfAges(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.RockOfAges, (uint)AID.RockOfAges, 5f, 3.4d);
sealed class Rout(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.Rout, 5f);
sealed class Rear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rear, 14f);
sealed class PrehistoricTrumpet(BossModule module) : Components.RaidwideCast(module, (uint)AID.PrehistoricTrumpet);

sealed class WoolyInspiration(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WoolyInspiration, new AOEShapeCone(68f, 30f.Degrees()));

sealed class TuskButt(BossModule module) : Components.GenericAOEs(module, (uint)AID.TuskButt)
{
    private static readonly AOEShapeCone _shape = new(14f, 60f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.WoolyInspiration:
                _aoe = [new(_shape, caster.Position, spell.Rotation, WorldState.FutureTime(2.7d))];
                break;
            case (uint)AID.TuskButt:
                _aoe = [];
                break;
        }
    }
}

sealed class D011ToweringOliphantStates : StateMachineBuilder
{
    public D011ToweringOliphantStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TrunkTawse>()
            .ActivateOnEnter<RockOfAges>()
            .ActivateOnEnter<Rout>()
            .ActivateOnEnter<Rear>()
            .ActivateOnEnter<PrehistoricTrumpet>()
            .ActivateOnEnter<WoolyInspiration>()
            .ActivateOnEnter<TuskButt>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 36, NameID = 3405)]
public sealed class D011ToweringOliphant(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(20.5f));

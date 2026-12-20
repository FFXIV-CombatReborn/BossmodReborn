namespace BossMod.Shadowbringers.Foray.Skirmish.WhenMagesRage;

public enum OID : uint
{
    Boss = 0x3334, // R4.320, x1
    FourthLegionAquilifer = 0x3336, // R0.500, x3
    StoneFamiliar = 0x33E3 // R0.800, x4
}

public enum AID : uint
{
    AutoAttack = 21264, // Boss->player, no cast, single-target
    Stone = 21164, // StoneFamiliar->player, no cast, single-target
    MagickedMark = 24952, // FourthLegionAquilifer->player, 3.0s cast, single-target

    CrustalDynamics = 21168, // Boss->self, 10.0s cast, range 40 circle, interruptible
    RockFall = 21169, // Boss->location, 4.0s cast, range 10 circle
    Inhale = 21170, // Boss->self, 5.0s cast, range 30 circle, pull
    DeepCrust = 21171, // Boss->location, 2.0s cast, range 6 circle
    PlainPound = 21172, // Boss->self, no cast, range 10 circle
    Tankbuster = 21173, // Boss->player, 5.0s cast, single-target
    DoubleSmash = 24764 // Boss->self, 3.0s cast, range 7 120-degree cone
}

sealed class CrustalDynamics(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CrustalDynamics);
sealed class RockFall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockFall, 10f);
sealed class DeepCrust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeepCrust, 6f);
sealed class DoubleSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DoubleSmash, new AOEShapeCone(7f, 60f.Degrees()));
sealed class Tankbuster(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Tankbuster);

sealed class PlainPound(BossModule module) : Components.GenericAOEs(module, (uint)AID.PlainPound)
{
    private static readonly AOEShapeCircle circle = new(10f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Inhale)
        {
            _aoe = [new(circle, spell.LocXZ, default, Module.CastFinishAt(spell, 1.2d))];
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

sealed class WhenMagesRageStates : StateMachineBuilder
{
    public WhenMagesRageStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrustalDynamics>()
            .ActivateOnEnter<RockFall>()
            .ActivateOnEnter<DeepCrust>()
            .ActivateOnEnter<DoubleSmash>()
            .ActivateOnEnter<Tankbuster>()
            .ActivateOnEnter<PlainPound>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1738u)]
public sealed class WhenMagesRage(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.FourthLegionAquilifer, (uint)OID.StoneFamiliar];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.FourthLegionAquilifer => 2,
                (uint)OID.Boss or (uint)OID.StoneFamiliar => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

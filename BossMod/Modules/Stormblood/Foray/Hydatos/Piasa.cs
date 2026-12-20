namespace BossMod.Stormblood.Foray.Hydatos.Piasa;

public enum OID : uint
{
    Boss = 0x2762, // R3.360, x1
    PlumeFatale = 0x2763, // R0.500, x1
    PlumePortentious = 0x2764 // R0.500, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 15494, // Boss->player, no cast, single-target

    Molt = 15334, // Boss->self, 3.0s cast, single-target
    Feathercut = 15335, // Boss->self, 2.5s cast, range 10 width 4 rect
    ThermalTumult = 15274, // PlumePortentious->self, no cast, range 20 circle, sleep
    Wingbeat = 15271 // Boss->self, 3.0s cast, range 12 60-degree cone
}

sealed class Feathercut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Feathercut, new AOEShapeRect(10f, 2f));
sealed class Wingbeat(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wingbeat, new AOEShapeCone(12f, 30f.Degrees()));

sealed class ThermalTumult(BossModule module) : Components.GenericAOEs(module, (uint)AID.ThermalTumult)
{
    private static readonly AOEShapeCircle circle = new(20f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Feathercut)
        {
            return;
        }

        var dir = spell.Rotation.ToDirection();
        var plumes = Module.Enemies((uint)OID.PlumePortentious);
        var count = plumes.Count;
        Actor? target = null;
        var best = 0f;
        for (var i = 0; i < count; ++i)
        {
            var p = plumes[i];
            if (p.IsDeadOrDestroyed)
            {
                continue;
            }
            var dot = dir.Dot((p.Position - caster.Position).Normalized());
            if (dot > best)
            {
                best = dot;
                target = p;
            }
        }
        if (target != null)
        {
            _aoe = [new(circle, target.Position.Quantized(), default, Module.CastFinishAt(spell, 2.3d), actorID: target.InstanceID)];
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

sealed class PiasaStates : StateMachineBuilder
{
    public PiasaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Feathercut>()
            .ActivateOnEnter<Wingbeat>()
            .ActivateOnEnter<ThermalTumult>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639u, NameID = 1415u, SortOrder = 4)]
public sealed class Piasa(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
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

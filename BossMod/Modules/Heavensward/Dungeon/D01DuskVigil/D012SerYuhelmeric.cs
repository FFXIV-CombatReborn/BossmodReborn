namespace BossMod.Heavensward.Dungeon.D01DuskVigil.D012SerYuhelmeric;

public enum OID : uint
{
    Boss = 0xE8A, // R=0.900
    FrozenKnight = 0xE8B, // R=0.700
    FrozenChirurgeon = 0xE8C, // R=0.700
    Helper = 0xD25 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target
    Skullsplinter = 3677, // single-target cast
    Tumulus = 3678, // 6y circle
    LifelessWail = 3679, // 10y circle
    DeathSpiral = 3680, // 10–30y donut
    Widowmaker = 3681, // 6.7y 120° cone
    Overturn = 3682, // 20.9y 90° cone
    DeadAlive = 3683, // Dead Alive, 3.0s base cast, single-target
    Rictus = 3684, // FrozenKnight->self, 5.0s cast, range 10 circle
    IronTempest = 3685, // 10y circle
    Blizzard = 3686, // Blizzard, 3.0s base cast, single-target
    BlackEruption = 3688, // 5y circle
    LifelessWind = 3689, // FrozenChirurgeon->self, 5.0s cast, range 10 circle
    BrainDrain = 3691, // raidwide cast
    DarkBlizzardIII = 4833 // 5y circle
}

public enum IconID : uint
{
    Skullsplinter = 218 // player->self
}

sealed class Skullsplinter(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Skullsplinter);
sealed class Tumulus(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tumulus, 6f);
sealed class LifelessWail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LifelessWail, 10f);
sealed class DeathSpiral(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeathSpiral, new AOEShapeDonut(10f, 30f));
sealed class Widowmaker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Widowmaker, new AOEShapeCone(6.7f, 60f.Degrees()));
sealed class Overturn(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overturn, new AOEShapeCone(20.9f, 45f.Degrees()));
sealed class IronTempest(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronTempest, 10f);
sealed class BlackEruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlackEruption, 5f);
sealed class DarkBlizzardIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkBlizzardIII, 5f);
sealed class BrainDrain(BossModule module) : Components.RaidwideCast(module, (uint)AID.BrainDrain);
sealed class FrozenAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.FrozenKnight, (uint)OID.FrozenChirurgeon], 1);

sealed class BuffCircles(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _casters = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Rictus or (uint)AID.LifelessWind)
        {
            _casters.Add(caster);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Rictus or (uint)AID.LifelessWind)
        {
            _casters.Remove(caster);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var count = _casters.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Module.PrimaryActor.Position.InCircle(_casters[i].Position, 10f))
            {
                hints.Add("Move the boss out of the circles!");
                return;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _casters.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.AddCircleUnfilled(_casters[i].Position, 10f, Colors.Danger);
        }
    }
}

sealed class D012SerYuhelmericStates : StateMachineBuilder
{
    public D012SerYuhelmericStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Skullsplinter>()
            .ActivateOnEnter<Tumulus>()
            .ActivateOnEnter<LifelessWail>()
            .ActivateOnEnter<DeathSpiral>()
            .ActivateOnEnter<Widowmaker>()
            .ActivateOnEnter<Overturn>()
            .ActivateOnEnter<IronTempest>()
            .ActivateOnEnter<BlackEruption>()
            .ActivateOnEnter<DarkBlizzardIII>()
            .ActivateOnEnter<BrainDrain>()
            .ActivateOnEnter<FrozenAdds>()
            .ActivateOnEnter<BuffCircles>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 36, NameID = 3406)]
public sealed class D012SerYuhelmeric(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    public static readonly ArenaBoundsCustom ArenaBounds = new([new Rectangle(new(192f, -120f), 20.5f, 20.5f), new Rectangle(new(192f, -120.07f), 6.5f, 20.95f)]);
}

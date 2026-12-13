namespace BossMod.Endwalker.Unreal.Un1Ultima;

// TODO: consider how phase changes could be detected and create different states for them?..
sealed class Phases(BossModule module) : BossComponent(module)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var hint = ((float)Module.PrimaryActor.HPMP.CurHP / Module.PrimaryActor.HPMP.MaxHP) switch
        {
            > 0.8f => "Garuda -> 80% Titan",
            > 0.65f => "Titan -> 65% Ifrit",
            > 0.5f => "Ifrit -> 50% Boom1",
            > 0.4f => "Boom1 -> 40% Bits1",
            > 0.3f => "Bits1 -> 30% Boom2",
            > 0.25f => "Boom2 -> 25% Bits2",
            > 0.15f => "Bits2 -> 15% Boom3",
            _ => "Boom3 -> Enrage"
        };
        hints.Add(hint);
    }
}

public sealed class Un1UltimaStates : StateMachineBuilder
{
    public Un1UltimaStates(BossModule module) : base(module)
    {
        // TODO: reconsider
        TrivialPhase(0u, 600f)
            .ActivateOnEnter<Phases>()
            .ActivateOnEnter<Mechanics>()
            .ActivateOnEnter<Garuda>()
            .ActivateOnEnter<TitanIfrit>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.RemovedUnreal, GroupID = 825u, NameID = 2137u)]
public class Un1Ultima(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f));

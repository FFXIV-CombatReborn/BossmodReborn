using BossMod.Autorotation;

namespace BossMod.AI;

sealed class AutomovementHost : IRotationModuleHost, IDisposable
{
    private readonly TargetResolver _targets;
    private readonly LineOfSightFixer _los;
    private readonly EventSubscription _combat;

    public WorldState WorldState { get; }
    public BossModuleManager Bossmods { get; }
    public AIHints Hints { get; }
    public int PlayerSlot => PartyState.PlayerSlot;
    public Actor? Player => WorldState.Party[PlayerSlot];
    public DateTime CombatStart { get; private set; }
    public LineOfSightFix? LoSFix => _los.Fix;

    public AutomovementHost(WorldState ws, AIHints hints, BossModuleManager bmm, Func<bool> wantsLoSFix)
    {
        WorldState = ws;
        Bossmods = bmm;
        Hints = hints;
        _targets = new(ws, hints, bmm, () => PlayerSlot);
        _los = new(ws, hints, () => PlayerSlot, wantsLoSFix);
        _combat = ws.Actors.InCombatChanged.Subscribe(OnCombatChanged);
    }

    public void Dispose()
    {
        _combat.Dispose();
        _los.Dispose();
    }

    public Actor? ResolveTargetOverride(StrategyTarget strategy, int param) => _targets.ResolveTargetOverride(strategy, param);

    public IEnumerable<Actor> ResolvePartyMembers(StrategyTarget strategy, int param) => _targets.ResolvePartyMembers(strategy, param);

    public WPos ResolveTargetLocation(StrategyTarget strategy, int param, float off1, float off2) => _targets.ResolveTargetLocation(strategy, param, off1, off2);

    private void OnCombatChanged(Actor actor)
    {
        if (actor.InstanceID == WorldState.Party.Members[PlayerSlot].InstanceId)
        {
            CombatStart = actor.InCombat ? WorldState.CurrentTime : default;
        }
    }
}

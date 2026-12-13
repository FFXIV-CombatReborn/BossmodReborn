namespace BossMod.Autorotation;

public interface IRotationModuleData
{
    public Type Type { get; }
    public RotationModuleDefinition Definition { get; }
    public Func<IRotationModuleHost, Actor, StrategyModule> Builder { get; }
}

public readonly record struct LineOfSightFix(ulong TargetID, WPos Origin, WPos Destination);

public interface IRotationModuleHost
{
    public WorldState WorldState { get; }
    public BossModuleManager Bossmods { get; }
    public AIHints Hints { get; }
    public int PlayerSlot { get; }
    public Actor? Player { get; }
    public DateTime CombatStart { get; }
    public LineOfSightFix? LoSFix { get; }
    public Actor? ResolveTargetOverride(StrategyTarget strategy, int param);
    public IEnumerable<Actor> ResolvePartyMembers(StrategyTarget strategy, int param);
    public WPos ResolveTargetLocation(StrategyTarget strategy, int param, float off1, float off2);
}

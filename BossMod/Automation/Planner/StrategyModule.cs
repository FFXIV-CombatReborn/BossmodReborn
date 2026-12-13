namespace BossMod.Autorotation;

public abstract class StrategyModule(IRotationModuleHost manager, Actor player) : IDisposable
{
    public readonly IRotationModuleHost Manager = manager;
    public readonly Actor Player = player;
    public BossModuleManager Bossmods => Manager.Bossmods;
    public WorldState World => Manager.Bossmods.WorldState;
    public AIHints Hints => Manager.Hints;

    public virtual void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public abstract void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving);

    public virtual bool WantsLoSFix => false;

    public virtual string DescribeState() => "";

    protected Actor? ResolveTarget(in StrategyValueTrack strategy) => Manager.ResolveTargetOverride(strategy.Target, strategy.TargetParam);
    protected Actor? ResolveTarget<T>(in Track<T> track) where T : struct => ResolveTarget(track.TrackRaw);
    protected AIHints.Enemy? ResolveEnemy<T>(in Track<T> track) where T : struct => Hints.FindEnemy(ResolveTarget(track.TrackRaw));
    protected WPos ResolveTargetLocation(in StrategyValueTrack strategy) => Manager.ResolveTargetLocation(strategy.Target, strategy.TargetParam, strategy.Offset1, strategy.Offset2);
}

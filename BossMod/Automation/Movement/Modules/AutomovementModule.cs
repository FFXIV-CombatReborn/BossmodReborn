namespace BossMod.Autorotation;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AutomovementModuleAttribute : Attribute;

public abstract class AutomovementModule(IRotationModuleHost manager, Actor player) : StrategyModule(manager, player);

public abstract class TypedAutomovementModule<TValues>(IRotationModuleHost manager, Actor player) : AutomovementModule(manager, player) where TValues : struct
{
    public abstract void Execute(in TValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving);

    public sealed override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) => Execute(ValueConverter.FromValues<TValues>(strategy), primaryTarget, estimatedAnimLockDelay, isMoving);
}

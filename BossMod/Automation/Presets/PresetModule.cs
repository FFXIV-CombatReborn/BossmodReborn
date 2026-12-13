namespace BossMod.Autorotation;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PresetModuleAttribute : Attribute;

public abstract class PresetModule(IRotationModuleHost manager, Actor player) : StrategyModule(manager, player);

public abstract class TypedPresetModule<TValues>(IRotationModuleHost manager, Actor player) : PresetModule(manager, player) where TValues : struct
{
    public abstract void Execute(in TValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving);

    public sealed override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) => Execute(ValueConverter.FromValues<TValues>(strategy), primaryTarget, estimatedAnimLockDelay, isMoving);
}

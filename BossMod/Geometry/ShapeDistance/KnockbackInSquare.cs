namespace BossMod;

public sealed class SDKnockbackInSquareFixedDirection(WPos Center, WDir Direction, float HalfWidth, Angle Rotation) : BinaryShapeDistance
{
    private readonly WPos center = Center;
    private readonly WDir direction = Direction; // direction includes distance, not normalized
    private readonly float halfWidth = HalfWidth;
    private readonly WDir directionSquare = Rotation.ToDirection();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p) => !(p + direction).InSquare(center, halfWidth, directionSquare);
}
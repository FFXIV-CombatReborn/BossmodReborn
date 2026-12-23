namespace BossMod;

public sealed class SDKnockbackInComplexPolygonAwayFromOrigin : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonAwayFromOrigin(WPos Center, WPos Origin, float Distance, RelSimplifiedComplexPolygon Polygon)
    {
        center = Center;
        origin = Origin;
        distance = Distance;
        polygon = Polygon;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WPos origin;
    private readonly float distance;
    private readonly RelSimplifiedComplexPolygon polygon;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p) => !polygon.Contains(p - center + distance * (p - origin).Normalized());
}

public sealed class SDKnockbackInComplexPolygonFixedDirection : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonFixedDirection(WPos Center, WDir Direction, RelSimplifiedComplexPolygon Polygon)
    {
        center = Center;
        direction = Direction;
        polygon = Polygon;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WDir direction;
    private readonly RelSimplifiedComplexPolygon polygon;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p) => !polygon.Contains(p - center + direction);
}

public sealed class SDKnockbackInComplexPolygonAwayFromOriginPlusAOEAABBSquares : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonAwayFromOriginPlusAOEAABBSquares(WPos Center, WPos Origin, float Distance, RelSimplifiedComplexPolygon Polygon, WPos[] AOEs, float HalfWidth, int Length)
    {
        center = Center;
        origin = Origin;
        polygon = Polygon;
        distance = Distance;
        aoes = AOEs;
        halfWidth = HalfWidth;
        len = Length;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WPos origin;
    private readonly RelSimplifiedComplexPolygon polygon;
    private readonly float distance;
    private readonly WPos[] aoes;
    private readonly float halfWidth;
    private readonly int len;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dir = distance * (p - origin).Normalized();
        if (!polygon.Contains(p - center + dir))
        {
            return true;
        }

        var projected = p + dir;
        for (var i = 0; i < len; ++i)
        {
            if (projected.InSquare(aoes[i], halfWidth))
            {
                return true;
            }
        }
        return false;
    }
}

public sealed class SDKnockbackInComplexPolygonAwayFromOriginPlusAOECircles : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonAwayFromOriginPlusAOECircles(WPos Center, WPos Origin, float Distance, RelSimplifiedComplexPolygon Polygon, WPos[] AOEs, float Radius, int Length)
    {
        center = Center;
        origin = Origin;
        polygon = Polygon;
        distance = Distance;
        aoes = AOEs;
        radius = Radius;
        len = Length;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WPos origin;
    private readonly RelSimplifiedComplexPolygon polygon;
    private readonly float distance;
    private readonly WPos[] aoes;
    private readonly float radius;
    private readonly int len;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dir = distance * (p - origin).Normalized();
        if (!polygon.Contains(p - center + dir))
        {
            return true;
        }

        var projected = p + dir;
        for (var i = 0; i < len; ++i)
        {
            if (projected.InCircle(aoes[i], radius))
            {
                return true;
            }
        }
        return false;
    }
}

public sealed class SDKnockbackInComplexPolygonAwayFromOriginMixedAOEs : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonAwayFromOriginMixedAOEs(WPos Center, WPos Origin, float Distance, RelSimplifiedComplexPolygon Polygon, Components.GenericAOEs.AOEInstance[] AOEs, int Length)
    {
        center = Center;
        origin = Origin;
        polygon = Polygon;
        distance = Distance;
        aoes = AOEs;
        len = Length;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WPos origin;
    private readonly RelSimplifiedComplexPolygon polygon;
    private readonly float distance;
    private readonly Components.GenericAOEs.AOEInstance[] aoes;
    private readonly int len;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dir = distance * (p - origin).Normalized();
        if (!polygon.Contains(p - center + dir))
        {
            return true;
        }

        var projected = p + dir;
        for (var i = 0; i < len; ++i)
        {
            ref var aoe = ref aoes[i];
            if (aoe.Check(projected))
            {
                return true;
            }
        }
        return false;
    }
}

public sealed class SDKnockbackInComplexPolygonAwayFromOriginPlusIntersectionTest : BinaryShapeDistance
{
    public SDKnockbackInComplexPolygonAwayFromOriginPlusIntersectionTest(WPos Center, WPos Origin, float Distance, RelSimplifiedComplexPolygon Polygon)
    {
        center = Center;
        origin = Origin;
        distance = Distance;
        polygon = Polygon;
        polygon.VerifyPolygonIndexExistance();
    }

    private readonly WPos center;
    private readonly WPos origin;
    private readonly float distance;
    private readonly RelSimplifiedComplexPolygon polygon;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var offset = p - center;
        var dir = (p - origin).Normalized();
        return !polygon.Contains(offset + distance * dir) || polygon.Raycast(offset, dir) < distance;
    }
}

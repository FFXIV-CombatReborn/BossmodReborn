namespace BossMod;

// shapes can be defined by distance from point to shape's border; distance is positive for points outside shape and negative for points inside shape
// union is min, intersection is max
// NOTE: some of these are not returning the true distance, for example knockback related SDs and return only 0 for forbidden and 1 for allowed. best to add 1y safety margin to cover all points in a cell

public abstract class ShapeDistance
{
    public const float Epsilon = 1e-5f;

    public abstract float Distance(in WPos p);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default) => true;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual bool Contains(in WPos p) => Distance(p) <= 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual bool WithinDistance(in WPos p, float distance) => Distance(p) <= distance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool NearlyZero(float v) => Math.Abs(v) <= Epsilon;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool ClipUpper(float start, float delta, float upper, ref float tmin, ref float tmax)
    {
        if (NearlyZero(delta))
        {
            return start <= upper + Epsilon;
        }
        var bound = (upper - start) / delta;
        if (delta > 0f)
        {
            tmax = Math.Min(tmax, bound);
        }
        else
        {
            tmin = Math.Max(tmin, bound);
        }
        return tmax > tmin + Epsilon;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool ClipLower(float start, float delta, float lower, ref float tmin, ref float tmax) => ClipUpper(-start, -delta, -lower, ref tmin, ref tmax);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool ClipLE(float nX, float nZ, float ax, float az, float dx, float dz, float value, ref float tmin, ref float tmax)
        => ClipUpper(nX * ax + nZ * az, nX * dx + nZ * dz, value, ref tmin, ref tmax);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool ClipGE(float nX, float nZ, float ax, float az, float dx, float dz, float value, ref float tmin, ref float tmax)
        => ClipLower(nX * ax + nZ * az, nX * dx + nZ * dz, value, ref tmin, ref tmax);

    protected static float SegmentDistanceSq(float ax, float az, float dx, float dz)
    {
        var lenSq = dx * dx + dz * dz;
        var t = lenSq > Epsilon ? Math.Clamp(-(ax * dx + az * dz) / lenSq, 0f, 1f) : 0f;
        var x = ax + t * dx;
        var z = az + t * dz;
        return x * x + z * z;
    }

    protected static bool SegmentIntersectsRect(float ax, float az, float dx, float dz, WDir dir, WDir normal, float front, float back, float halfWidth)
    {
        float tmin = 0f, tmax = 1f;
        return ClipLE(dir.X, dir.Z, ax, az, dx, dz, front, ref tmin, ref tmax)
            && ClipGE(dir.X, dir.Z, ax, az, dx, dz, -back, ref tmin, ref tmax)
            && ClipLE(normal.X, normal.Z, ax, az, dx, dz, halfWidth, ref tmin, ref tmax)
            && ClipGE(normal.X, normal.Z, ax, az, dx, dz, -halfWidth, ref tmin, ref tmax);
    }

    protected static bool SegmentIntersectsSector(float ax, float az, float dx, float dz, float innerRadius, float outerRadius, bool wide, float nlX, float nlZ, float nrX, float nrZ, float cushion)
    {
        if (!SegmentCircleWindow(ax, az, dx, dz, outerRadius, out var outer0, out var outer1))
        {
            return false;
        }
        if (innerRadius <= 0f || !SegmentCircleWindow(ax, az, dx, dz, innerRadius, out var inner0, out var inner1))
        {
            return WindowIntersectsWedge(outer0, outer1);
        }
        return WindowIntersectsWedge(outer0, Math.Min(outer1, inner0)) || WindowIntersectsWedge(Math.Max(outer0, inner1), outer1);

        bool WindowIntersectsWedge(float t0, float t1)
        {
            if (t1 <= t0 + Epsilon)
            {
                return false;
            }
            if (!wide)
            {
                return ClipLE(nlX, nlZ, ax, az, dx, dz, cushion, ref t0, ref t1) && ClipLE(nrX, nrZ, ax, az, dx, dz, cushion, ref t0, ref t1);
            }
            var r0 = t0;
            var r1 = t1;
            return ClipGE(nlX, nlZ, ax, az, dx, dz, -cushion, ref t0, ref t1) || ClipGE(nrX, nrZ, ax, az, dx, dz, -cushion, ref r0, ref r1);
        }
    }

    private static bool SegmentCircleWindow(float ax, float az, float dx, float dz, float radius, out float t0, out float t1)
    {
        var a = dx * dx + dz * dz;
        var b = 2f * (ax * dx + az * dz);
        var disc = b * b - 4f * a * (ax * ax + az * az - radius * radius);
        if (disc < -Epsilon)
        {
            t0 = t1 = 0f;
            return false;
        }
        var sqrtDisc = MathF.Sqrt(Math.Max(0f, disc));
        var inv2A = 0.5f / a;
        t0 = Math.Max(0f, (-b - sqrtDisc) * inv2A);
        t1 = Math.Min(1f, (-b + sqrtDisc) * inv2A);
        return t1 > t0 + Epsilon;
    }
}

public abstract class BinaryShapeDistance : ShapeDistance
{
    public sealed override float Distance(in WPos p) => Contains(p) ? 0f : 1f;
}

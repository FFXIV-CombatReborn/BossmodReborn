namespace BossMod;

public sealed class SDHalfPlane : ShapeDistance
{
    private readonly float normalX, normalZ, bias;

    public SDHalfPlane(WPos Point, WDir Normal)
    {
        var normal = Normal;
        normalX = normal.X;
        normalZ = normal.Z;
        var point = Point;
        bias = normalX * point.X + normalZ * point.Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p) => normalX * p.X + normalZ * p.Z - bias;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p) => (normalX * p.X + normalZ * p.Z) <= bias;

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var rowstart = rowStart;
        var dx_ = dx;
        // s(p) = n·p − bias. Only need values at endpoints.
        var s0 = normalX * rowstart.X + normalZ * rowstart.Z - bias;
        var delta = width * (normalX * dx_.X + normalZ * dx_.Z);
        var s1 = s0 + delta;
        var min = s0 < s1 ? s0 : s1;
        return min <= cushion + Epsilon; // include tangency
    }
}

public sealed class SDCircle : ShapeDistance
{
    private readonly float originX, originZ, radius, radiusSq;

    public SDCircle(WPos Origin, float Radius)
    {
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        radius = Radius;
        radiusSq = radius * radius;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        return MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ) - radius;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;
        return (dx * dx + dz * dz) <= radiusSq;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var radiusInflated = radius + cushion;
        return SegmentDistanceSq(rowStart.X - originX, rowStart.Z - originZ, width * dx.X, width * dx.Z) <= radiusInflated * radiusInflated + Epsilon;
    }
}

public sealed class SDInvertedCircle : ShapeDistance
{
    private readonly float originX, originZ, radius, radiusSq;

    public SDInvertedCircle(WPos Origin, float Radius)
    {
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        radius = Radius;
        radiusSq = radius * radius;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        return radius - MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;
        return (dx * dx + dz * dz) >= radiusSq;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        // Outside of disk: segment intersects unless fully inside the (deflated) disk.
        var aX = rowStart.X - originX;
        var aZ = rowStart.Z - originZ;
        var b = rowStart + width * dx;
        var bX = b.X - originX;
        var bZ = b.Z - originZ;
        var R = Math.Max(0f, radius - cushion);
        var R2 = R * R;
        var aIn = (aX * aX + aZ * aZ) < R2 - Epsilon;
        var bIn = (bX * bX + bZ * bZ) < R2 - Epsilon;
        return !(aIn && bIn);
    }
}

public sealed class SDDonut : ShapeDistance
{
    private readonly float originX, originZ, innerRadius, outerRadius, innerRadiusSq, outerRadiusSq;

    public SDDonut(WPos Origin, float InnerRadius, float OuterRadius)
    {
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        innerRadius = InnerRadius;
        outerRadius = OuterRadius;
        innerRadiusSq = innerRadius * innerRadius;
        outerRadiusSq = outerRadius * outerRadius;
    }

    public override float Distance(in WPos p)
    {
        // intersection of outer circle and inverted inner circle
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - outerRadius;
        var distInner = innerRadius - distOrigin;
        return distOuter > distInner ? distOuter : distInner;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dxVec, float width, float cushion = default)
    {
        // Segment vs annulus [Rin, Rout] with cushion ⇒ [max(0,Rin-c), Rout+c]
        var aX = rowStart.X - originX;
        var aZ = rowStart.Z - originZ;
        var dX = width * dxVec.X;
        var dZ = width * dxVec.Z;
        var Rout = outerRadius + cushion;
        if (SegmentDistanceSq(aX, aZ, dX, dZ) > Rout * Rout + Epsilon)
        {
            return false;
        }

        // fully inside inner disk? (convex ⇒ endpoints suffice)
        var Rin = Math.Max(0f, innerRadius - cushion);
        var Rin2 = Rin * Rin;
        var bX = aX + dX;
        var bZ = aZ + dZ;
        return aX * aX + aZ * aZ > Rin2 + Epsilon || bX * bX + bZ * bZ > Rin2 + Epsilon;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;
        var r2 = dx * dx + dz * dz;
        return r2 >= innerRadiusSq && r2 <= outerRadiusSq;
    }
}

public sealed class SDInvertedDonut : ShapeDistance
{
    private readonly float originX, originZ, innerRadius, outerRadius, innerRadiusSq, outerRadiusSq;

    public SDInvertedDonut(WPos Origin, float InnerRadius, float OuterRadius)
    {
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        innerRadius = InnerRadius;
        outerRadius = OuterRadius;
        innerRadiusSq = innerRadius * innerRadius;
        outerRadiusSq = outerRadius * outerRadius;
    }

    public override float Distance(in WPos p)
    {
        // intersection of outer circle and inverted inner circle
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - outerRadius;
        var distInner = innerRadius - distOrigin;
        return distOuter > distInner ? -distOuter : -distInner;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dxVec, float width, float cushion = default)
    {
        // Inverted annulus = outside outer disk ∪ inside inner disk.
        // Segment hits inverted region unless it is fully inside the deflated annulus.
        var aX = rowStart.X - originX;
        var aZ = rowStart.Z - originZ;
        var dX = width * dxVec.X;
        var dZ = width * dxVec.Z;
        var bX = aX + dX;
        var bZ = aZ + dZ;
        var Rout = Math.Max(0f, outerRadius - cushion);
        var Rout2 = Rout * Rout;
        if (aX * aX + aZ * aZ >= Rout2 - Epsilon || bX * bX + bZ * bZ >= Rout2 - Epsilon)
        {
            return true;
        }
        var Rin = innerRadius + cushion;
        return SegmentDistanceSq(aX, aZ, dX, dZ) <= Rin * Rin + Epsilon;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;
        var r2 = dx * dx + dz * dz;
        return r2 <= innerRadiusSq || r2 >= outerRadiusSq;
    }
}

public sealed class SDCone : ShapeDistance
{
    private readonly float originX, originZ, coneFactor, radius, radiusSq, nlX, nlZ, nrX, nrZ;

    public SDCone(WPos Origin, float Radius, Angle CenterDir, Angle HalfAngle)
    {
        originX = Origin.X;
        originZ = Origin.Z;
        radius = Radius;
        radiusSq = radius * radius;
        var halfAngle = HalfAngle;
        coneFactor = halfAngle.Rad > Angle.HalfPi ? -1f : 1f;
        var centerDir = CenterDir;
        var nl = coneFactor * (centerDir + halfAngle).ToDirection().OrthoL();
        var nr = coneFactor * (centerDir - halfAngle).ToDirection().OrthoR();
        nlX = nl.X;
        nlZ = nl.Z;
        nrX = nr.X;
        nrZ = nr.Z;
    }

    // for <= 180-degree cone: result = intersection of circle and two half-planes with normals pointing outside cone sides
    // for > 180-degree cone: result = intersection of circle and negated intersection of two half-planes with inverted normals
    // both normals point outside
    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - radius;
        var distLeft = pXoriginX * nlX + pZoriginZ * nlZ;
        var distRight = pXoriginX * nrX + pZoriginZ * nrZ;

        var maxSideDist = distLeft > distRight ? distLeft : distRight;
        var conef = coneFactor * maxSideDist;
        return distOuter > conef ? distOuter : conef;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var dX = width * dx.X;
        var dZ = width * dx.Z;
        return dX * dX + dZ * dZ <= Epsilon
            ? Distance(rowStart) <= cushion + Epsilon
            : SegmentIntersectsSector(rowStart.X - originX, rowStart.Z - originZ, dX, dZ, 0f, radius + cushion, coneFactor < 0f, nlX, nlZ, nrX, nrZ, cushion);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;

        // cone is always bounded by the circle
        var r2 = dx * dx + dz * dz;
        if (r2 > radiusSq)
        {
            return false;
        }

        var sL = dx * nlX + dz * nlZ;
        var sR = dx * nrX + dz * nrZ;

        if (coneFactor > 0f)
        {
            // ≤ 180°: must be inside both sides
            return sL <= 0f && sR <= 0f;
        }
        else
        {
            // > 180°: inside if not outside both sides
            return sL >= 0f || sR >= 0f;
        }
    }
}

public sealed class SDInvertedCone : ShapeDistance
{
    private readonly float originX, originZ, coneFactor, radius, radiusSq, nlX, nlZ, nrX, nrZ;

    public SDInvertedCone(WPos Origin, float Radius, Angle CenterDir, Angle HalfAngle)
    {
        originX = Origin.X;
        originZ = Origin.Z;
        radius = Radius;
        radiusSq = radius * radius;
        var halfAngle = HalfAngle;
        coneFactor = halfAngle.Rad > Angle.HalfPi ? -1f : 1f;
        var centerDir = CenterDir;
        var nl = coneFactor * (centerDir + halfAngle).ToDirection().OrthoL();
        var nr = coneFactor * (centerDir - halfAngle).ToDirection().OrthoR();
        nlX = nl.X;
        nlZ = nl.Z;
        nrX = nr.X;
        nrZ = nr.Z;
    }

    // for <= 180-degree cone: result = intersection of circle and two half-planes with normals pointing outside cone sides
    // for > 180-degree cone: result = intersection of circle and negated intersection of two half-planes with inverted normals
    // both normals point outside
    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - radius;
        var distLeft = pXoriginX * nlX + pZoriginZ * nlZ;
        var distRight = pXoriginX * nrX + pZoriginZ * nrZ;

        var maxSideDist = distLeft > distRight ? distLeft : distRight;
        var conef = coneFactor * maxSideDist;
        return distOuter > conef ? -distOuter : -conef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var dx = p.X - originX;
        var dz = p.Z - originZ;

        var r2 = dx * dx + dz * dz;
        if (r2 > radiusSq)
        {
            return true;
        }

        // Angular complement
        var sL = dx * nlX + dz * nlZ;
        var sR = dx * nrX + dz * nrZ;

        if (coneFactor > 0f)
        {
            // ≤ 180°: outside if either side is violated
            return sL > 0f || sR > 0f;
        }
        else
        {
            // > 180°: outside if both sides are strictly inside
            return sL < 0f && sR < 0f;
        }
    }
}

public sealed class SDDonutSector : ShapeDistance
{
    private readonly float originX, originZ, coneFactor, innerRadius, outerRadius, innerRadiusSq, outerRadiusSq, nlX, nlZ, nrX, nrZ;

    public SDDonutSector(WPos Origin, float InnerRadius, float OuterRadius, Angle CenterDir, Angle HalfAngle)
    {
        originX = Origin.X;
        originZ = Origin.Z;
        innerRadius = InnerRadius;
        outerRadius = OuterRadius;
        var halfAngle = HalfAngle;
        coneFactor = halfAngle.Rad > Angle.HalfPi ? -1f : 1f;
        var centerDir = CenterDir;
        var a90 = 90f.Degrees();
        var nl = coneFactor * (centerDir + halfAngle + a90).ToDirection();
        var nr = coneFactor * (centerDir - halfAngle - a90).ToDirection();
        nlX = nl.X;
        nlZ = nl.Z;
        nrX = nr.X;
        nrZ = nr.Z;
        innerRadiusSq = innerRadius * innerRadius;
        outerRadiusSq = outerRadius * outerRadius;
    }

    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - outerRadius;
        var distInner = innerRadius - distOrigin;
        var distLeft = pXoriginX * nlX + pZoriginZ * nlZ;
        var distRight = pXoriginX * nrX + pZoriginZ * nrZ;

        var maxRadial = distOuter > distInner ? distOuter : distInner;
        var maxCone = distLeft > distRight ? distLeft : distRight;
        var conef = coneFactor * maxCone;
        return maxRadial > conef ? maxRadial : conef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var px = p.X - originX;
        var pz = p.Z - originZ;
        var r2 = px * px + pz * pz;

        if (r2 > outerRadiusSq || r2 < innerRadiusSq)
        {
            return false;
        }

        var dl = px * nlX + pz * nlZ;
        var dr = px * nrX + pz * nrZ;

        if (coneFactor > 0f)
        {
            return dl <= 0f && dr <= 0f; // ≤ 180°: intersection
        }
        else
        {
            return dl >= 0f || dr >= 0f; // > 180°: union
        }
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var dX = width * dx.X;
        var dZ = width * dx.Z;
        return dX * dX + dZ * dZ <= Epsilon
            ? Distance(rowStart) <= cushion + Epsilon
            : SegmentIntersectsSector(rowStart.X - originX, rowStart.Z - originZ, dX, dZ, innerRadius - cushion, outerRadius + cushion, coneFactor < 0f, nlX, nlZ, nrX, nrZ, cushion);
    }
}

public sealed class SDInvertedDonutSector : ShapeDistance
{
    private readonly float originX, originZ, coneFactor, innerRadius, outerRadius, innerRadiusSq, outerRadiusSq, nlX, nlZ, nrX, nrZ;

    public SDInvertedDonutSector(WPos Origin, float InnerRadius, float OuterRadius, Angle CenterDir, Angle HalfAngle)
    {
        originX = Origin.X;
        originZ = Origin.Z;
        innerRadius = InnerRadius;
        outerRadius = OuterRadius;
        var halfAngle = HalfAngle;
        coneFactor = halfAngle.Rad > Angle.HalfPi ? -1f : 1f;
        var centerDir = CenterDir;
        var a90 = 90f.Degrees();
        var nl = coneFactor * (centerDir + halfAngle + a90).ToDirection();
        var nr = coneFactor * (centerDir - halfAngle - a90).ToDirection();
        nlX = nl.X;
        nlZ = nl.Z;
        nrX = nr.X;
        nrZ = nr.Z;
        innerRadiusSq = innerRadius * innerRadius;
        outerRadiusSq = outerRadius * outerRadius;
    }

    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distOrigin = MathF.Sqrt(pXoriginX * pXoriginX + pZoriginZ * pZoriginZ);
        var distOuter = distOrigin - outerRadius;
        var distInner = innerRadius - distOrigin;
        var distLeft = pXoriginX * nlX + pZoriginZ * nlZ;
        var distRight = pXoriginX * nrX + pZoriginZ * nrZ;

        var maxRadial = distOuter > distInner ? distOuter : distInner;
        var maxCone = distLeft > distRight ? distLeft : distRight;
        var conef = coneFactor * maxCone;
        return maxRadial > conef ? -maxRadial : -conef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var px = p.X - originX;
        var pz = p.Z - originZ;
        var r2 = px * px + pz * pz;

        // radial complement first
        if (r2 >= outerRadiusSq || r2 <= innerRadiusSq)
        {
            return true;
        }

        var dl = px * nlX + pz * nlZ;
        var dr = px * nrX + pz * nrZ;

        if (coneFactor > 0f)
        {
            return dl > 0f || dr > 0f;       // outside ≤180° wedge
        }
        else
        {
            return dl < 0f && dr < 0f;     // outside >180° wedge
        }
    }
}

public sealed class SDTri : ShapeDistance
{
    private readonly float n1X, n1Z, n2X, n2Z, n3X, n3Z, aX, aZ, bX, bZ, cX, cZ;

    public SDTri(WPos Origin, RelTriangle Triangle)
    {
        var tri = Triangle;
        var ab = tri.B - tri.A;
        var bc = tri.C - tri.B;
        var ca = tri.A - tri.C;
        var n1 = ab.OrthoL().Normalized();
        var n2 = bc.OrthoL().Normalized();
        var n3 = ca.OrthoL().Normalized();
        if (ab.Cross(bc) < 0f)
        {
            n1 = -n1;
            n2 = -n2;
            n3 = -n3;
        }
        var origin = Origin;
        var a = origin + tri.A;
        var b = origin + tri.B;
        var c = origin + tri.C;

        n1X = n1.X;
        n1Z = n1.Z;
        n2X = n2.X;
        n2Z = n2.Z;
        n3X = n3.X;
        n3Z = n3.Z;
        aX = a.X;
        aZ = a.Z;
        bX = b.X;
        bZ = b.Z;
        cX = c.X;
        cZ = c.Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var d1 = n1X * (pX - aX) + n1Z * (pZ - aZ);
        var d2 = n2X * (pX - bX) + n2Z * (pZ - bZ);
        var d3 = n3X * (pX - cX) + n3Z * (pZ - cZ);
        var max1 = d1 > d2 ? d1 : d2;
        return max1 > d3 ? max1 : d3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;

        var d1 = n1X * (pX - aX) + n1Z * (pZ - aZ);
        if (d1 > 0f)
        {
            return false;
        }

        var d2 = n2X * (pX - bX) + n2Z * (pZ - bZ);
        if (d2 > 0f)
        {
            return false;
        }

        var d3 = n3X * (pX - cX) + n3Z * (pZ - cZ);
        return d3 <= 0f;
    }

    // Row-cull: clip segment by 3 half-planes (convex triangle inflated by cushion)
    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var rowstart = rowStart;
        var a0x = rowstart.X;
        var a0z = rowstart.Z;
        var b = rowstart + width * dx;
        var dX = b.X - a0x;
        var dZ = b.Z - a0z;
        float tmin = 0f, tmax = 1f;

        return ClipLE(n1X, n1Z, a0x - aX, a0z - aZ, dX, dZ, cushion, ref tmin, ref tmax)
        && ClipLE(n2X, n2Z, a0x - bX, a0z - bZ, dX, dZ, cushion, ref tmin, ref tmax)
        && ClipLE(n3X, n3Z, a0x - cX, a0z - cZ, dX, dZ, cushion, ref tmin, ref tmax)
        && tmax > tmin + Epsilon;
    }
}

public sealed class SDInvertedTri : ShapeDistance
{
    private readonly float n1X, n1Z, n2X, n2Z, n3X, n3Z, aX, aZ, bX, bZ, cX, cZ;

    public SDInvertedTri(WPos Origin, RelTriangle Triangle)
    {
        var tri = Triangle;
        var ab = tri.B - tri.A;
        var bc = tri.C - tri.B;
        var ca = tri.A - tri.C;
        var n1 = ab.OrthoL().Normalized();
        var n2 = bc.OrthoL().Normalized();
        var n3 = ca.OrthoL().Normalized();
        if (ab.Cross(bc) < 0f)
        {
            n1 = -n1;
            n2 = -n2;
            n3 = -n3;
        }
        var origin = Origin;
        var a = origin + tri.A;
        var b = origin + tri.B;
        var c = origin + tri.C;

        n1X = n1.X;
        n1Z = n1.Z;
        n2X = n2.X;
        n2Z = n2.Z;
        n3X = n3.X;
        n3Z = n3.Z;
        aX = a.X;
        aZ = a.Z;
        bX = b.X;
        bZ = b.Z;
        cX = c.X;
        cZ = c.Z;
    }

    public override float Distance(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var d1 = n1X * (pX - aX) + n1Z * (pZ - aZ);
        var d2 = n2X * (pX - bX) + n2Z * (pZ - bZ);
        var d3 = n3X * (pX - cX) + n3Z * (pZ - cZ);
        var max1 = d1 > d2 ? d1 : d2;
        return max1 > d3 ? -max1 : -d3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var d1 = n1X * (pX - aX) + n1Z * (pZ - aZ);
        var d2 = n2X * (pX - bX) + n2Z * (pZ - bZ);
        var d3 = n3X * (pX - cX) + n3Z * (pZ - cZ);
        var m = d1 > d2 ? d1 : d2;
        m = m > d3 ? m : d3;
        return m >= 0f;
    }
}

public sealed class SDRect : ShapeDistance
{
    private readonly float originX, originZ, dirX, dirZ, normalX, normalZ, lenFront, lenBack, halfWidth;

    public SDRect(WPos Origin, Angle Direction, float LenFront, float LenBack, float HalfWidth) : this(Origin, Direction.ToDirection(), LenFront, LenBack, HalfWidth) { }

    public SDRect(WPos From, WPos To, float HalfWidth)
    {
        var from = From;
        var dir = To - from;
        var l = dir.Length();
        var normalizedDir = l > 0f ? dir / l : new(0f, 1f);
        var normal = normalizedDir.OrthoL();

        originX = from.X;
        originZ = from.Z;
        dirX = normalizedDir.X;
        dirZ = normalizedDir.Z;
        normalX = normal.X;
        normalZ = normal.Z;
        lenFront = l;
        lenBack = default;
        halfWidth = HalfWidth;
    }

    public SDRect(WPos Origin, WDir Dir, float LenFront, float LenBack, float HalfWidth)
    {
        // dir points outside far side
        var dir = Dir;
        var normal = dir.OrthoL(); // points outside left side
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        dirX = dir.X;
        dirZ = dir.Z;
        normalX = normal.X;
        normalZ = normal.Z;
        lenFront = LenFront;
        lenBack = LenBack;
        halfWidth = HalfWidth;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distParr = pXoriginX * dirX + pZoriginZ * dirZ;
        var distOrtho = pXoriginX * normalX + pZoriginZ * normalZ;
        var distFront = distParr - lenFront;
        var distBack = -distParr - lenBack;
        var distLeft = distOrtho - halfWidth;
        var distRight = -distOrtho - halfWidth;

        var maxParr = distFront > distBack ? distFront : distBack;
        var maxOrtho = distLeft > distRight ? distLeft : distRight;

        return maxParr > maxOrtho ? maxParr : maxOrtho;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
        => SegmentIntersectsRect(rowStart.X - originX, rowStart.Z - originZ, width * dx.X, width * dx.Z, new(dirX, dirZ), new(normalX, normalZ), lenFront + cushion, lenBack + cushion, halfWidth + cushion);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var px = p.X - originX;
        var pz = p.Z - originZ;

        var parr = px * dirX + pz * dirZ;
        if (parr < -lenBack || parr > lenFront)
        {
            return false;
        }

        var ortho = px * normalX + pz * normalZ;
        return ortho >= -halfWidth && ortho <= halfWidth;
    }
}

public sealed class SDInvertedRect : ShapeDistance
{
    private readonly float originX, originZ, dirX, dirZ, normalX, normalZ, lenFront, lenBack, halfWidth;

    public SDInvertedRect(WPos Origin, Angle Direction, float LenFront, float LenBack, float HalfWidth) : this(Origin, Direction.ToDirection(), LenFront, LenBack, HalfWidth) { }

    public SDInvertedRect(WPos From, WPos To, float HalfWidth)
    {
        var from = From;
        var dir = To - from;
        var l = dir.Length();
        var normalizedDir = l > 0f ? dir / l : new(0f, 1f);
        var normal = normalizedDir.OrthoL();

        originX = from.X;
        originZ = from.Z;
        dirX = normalizedDir.X;
        dirZ = normalizedDir.Z;
        normalX = normal.X;
        normalZ = normal.Z;
        lenFront = l;
        lenBack = default;
        halfWidth = HalfWidth;
    }

    public SDInvertedRect(WPos Origin, WDir Dir, float LenFront, float LenBack, float HalfWidth)
    {
        // dir points outside far side
        var dir = Dir;
        var normal = dir.OrthoL(); // points outside left side
        var origin = Origin;
        originX = origin.X;
        originZ = origin.Z;
        dirX = dir.X;
        dirZ = dir.Z;
        normalX = normal.X;
        normalZ = normal.Z;
        lenFront = LenFront;
        lenBack = LenBack;
        halfWidth = HalfWidth;
    }

    public override float Distance(in WPos p)
    {
        var pXoriginX = p.X - originX;
        var pZoriginZ = p.Z - originZ;
        var distParr = pXoriginX * dirX + pZoriginZ * dirZ;
        var distOrtho = pXoriginX * normalX + pZoriginZ * normalZ;
        var distFront = distParr - lenFront;
        var distBack = -distParr - lenBack;
        var distLeft = distOrtho - halfWidth;
        var distRight = -distOrtho - halfWidth;

        var maxParr = distFront > distBack ? distFront : distBack;
        var maxOrtho = distLeft > distRight ? distLeft : distRight;

        return maxParr > maxOrtho ? -maxParr : -maxOrtho;
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default) => !SegmentFullyInsideOriginalRect(rowStart, rowStart + width * dx, cushion);

    private bool SegmentFullyInsideOriginalRect(WPos a, WPos b, float cushion)
    {
        bool Inside(WPos p)
        {
            var px = p.X - originX;
            var pz = p.Z - originZ;
            var parr = px * dirX + pz * dirZ;
            var ortho = px * normalX + pz * normalZ;
            var width = halfWidth - cushion - Epsilon;
            return parr < lenFront - cushion - Epsilon && parr > -(lenBack - cushion - Epsilon) && ortho < width && ortho > -width;
        }
        return Inside(a) && Inside(b);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var px = p.X - originX;
        var pz = p.Z - originZ;

        var parr = px * dirX + pz * dirZ;

        if (parr > lenFront || parr < -lenBack)
        {
            return true;
        }
        var ortho = px * normalX + pz * normalZ;
        return ortho > halfWidth || ortho < -halfWidth;
    }
}

public sealed class SDCapsule : ShapeDistance
{
    private readonly float originX, originZ, dirX, dirZ, length, radius, radiusSq;
    private readonly WDir direction;
    private readonly WPos origin;

    public SDCapsule(WPos Origin, Angle Direction, float Length, float Radius) : this(Origin, Direction.ToDirection(), Length, Radius) { }

    public SDCapsule(WPos Origin, WDir Direction, float Length, float Radius)
    {
        origin = Origin;
        direction = Direction;
        originX = origin.X;
        originZ = origin.Z;
        dirX = direction.X;
        dirZ = direction.Z;
        length = Length;
        radius = Radius;
        radiusSq = radius * radius;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var pXoriginX = pX - originX;
        var pZoriginZ = pZ - originZ;
        var t = pXoriginX * dirX + pZoriginZ * dirZ;
        t = (t < 0f) ? default : (t > length ? length : t);
        var proj = origin + t * direction;
        var pXprojX = pX - proj.X;
        var pZprojZ = pZ - proj.Z;
        return MathF.Sqrt(pXprojX * pXprojX + pZprojZ * pZprojZ) - radius;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var px = pX - originX;
        var pz = pZ - originZ;

        var t = px * dirX + pz * dirZ;
        if (t < 0f)
        {
            t = 0f;
        }
        else if (t > length)
        {
            t = length;
        }

        var cx = originX + t * dirX;
        var cz = originZ + t * dirZ;

        var dx = pX - cx;
        var dz = pZ - cz;

        return dx * dx + dz * dz <= radiusSq;
    }

    // Row-cull: segment vs capsule (segment swept disk)
    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var aX = rowStart.X;
        var aZ = rowStart.Z;
        var b = rowStart + width * dx;
        var bX = b.X;
        var bZ = b.Z;

        var q0X = originX;
        var q0Z = originZ;
        var q1X = originX + length * dirX;
        var q1Z = originZ + length * dirZ;

        var r = radius + cushion;

        return SegmentSegmentDistanceSquared(aX, aZ, bX, bZ, q0X, q0Z, q1X, q1Z) <= r * r + Epsilon;
    }

    private static float SegmentSegmentDistanceSquared(float p0x, float p0z, float p1x, float p1z, float q0x, float q0z, float q1x, float q1z)
    {
        var ux = p1x - p0x;
        var uz = p1z - p0z;
        var vx = q1x - q0x;
        var vz = q1z - q0z;

        var sideQ0 = ux * (q0z - p0z) - uz * (q0x - p0x);
        var sideQ1 = ux * (q1z - p0z) - uz * (q1x - p0x);
        var sideP0 = vx * (p0z - q0z) - vz * (p0x - q0x);
        var sideP1 = vx * (p1z - q0z) - vz * (p1x - q0x);
        if ((sideQ0 < 0f && sideQ1 > 0f || sideQ0 > 0f && sideQ1 < 0f) && (sideP0 < 0f && sideP1 > 0f || sideP0 > 0f && sideP1 < 0f))
        {
            return 0f;
        }

        return Math.Min(
            Math.Min(PointSegmentDistanceSquared(p0x, p0z, q0x, q0z, vx, vz), PointSegmentDistanceSquared(p1x, p1z, q0x, q0z, vx, vz)),
            Math.Min(PointSegmentDistanceSquared(q0x, q0z, p0x, p0z, ux, uz), PointSegmentDistanceSquared(q1x, q1z, p0x, p0z, ux, uz)));

        static float PointSegmentDistanceSquared(float px, float pz, float ax, float az, float dx, float dz)
        {
            var offX = px - ax;
            var offZ = pz - az;
            var lenSq = dx * dx + dz * dz;
            var t = lenSq > 0f ? Math.Clamp((offX * dx + offZ * dz) / lenSq, 0f, 1f) : 0f;
            var distX = offX - t * dx;
            var distZ = offZ - t * dz;
            return distX * distX + distZ * distZ;
        }
    }
}

public sealed class SDInvertedCapsule : ShapeDistance
{
    private readonly float originX, originZ, dirX, dirZ, length, radius, radiusSq;
    private readonly WDir direction;
    private readonly WPos origin;

    public SDInvertedCapsule(WPos Origin, Angle Direction, float Length, float Radius) : this(Origin, Direction.ToDirection(), Length, Radius) { }

    public SDInvertedCapsule(WPos Origin, WDir Direction, float Length, float Radius)
    {
        origin = Origin;
        direction = Direction;
        originX = origin.X;
        originZ = origin.Z;
        dirX = direction.X;
        dirZ = direction.Z;
        length = Length;
        radius = Radius;
        radiusSq = radius * radius;
    }

    public override float Distance(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var pXoriginX = pX - originX;
        var pZoriginZ = pZ - originZ;
        var t = pXoriginX * dirX + pZoriginZ * dirZ;
        t = (t < 0f) ? default : (t > length ? length : t);
        var proj = origin + t * direction;
        var pXprojX = pX - proj.X;
        var pZprojZ = pZ - proj.Z;
        return radius - MathF.Sqrt(pXprojX * pXprojX + pZprojZ * pZprojZ);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var pX = p.X;
        var pZ = p.Z;
        var px = pX - originX;
        var pz = pZ - originZ;

        var t = px * dirX + pz * dirZ;
        if (t < 0f)
        {
            t = 0f;
        }
        else if (t > length)
        {
            t = length;
        }

        var cx = originX + t * dirX;
        var cz = originZ + t * dirZ;

        var dx = pX - cx;
        var dz = pZ - cz;

        return dx * dx + dz * dz >= radiusSq;
    }
}

public sealed class SDCross : ShapeDistance
{
    private readonly float length, halfWidth;
    private readonly WDir direction, normal;
    private readonly WPos origin;

    public SDCross(WPos Origin, Angle Direction, float Length, float HalfWidth)
    {
        origin = Origin;
        direction = Direction.ToDirection();
        length = Length;
        halfWidth = HalfWidth;
        normal = direction.OrthoL();
    }

    public override float Distance(in WPos p)
    {
        var offset = p - origin;
        var distParr = offset.Dot(direction);
        var distOrtho = offset.Dot(normal);
        var distPFront = distParr - length;
        var distPBack = -distParr - length;
        var distPLeft = distOrtho - halfWidth;
        var distPRight = -distOrtho - halfWidth;
        var distOFront = distOrtho - length;
        var distOBack = -distOrtho - length;
        var distOLeft = distParr - halfWidth;
        var distORight = -distParr - halfWidth;

        var distPMax1 = distPFront > distPBack ? distPFront : distPBack;
        var distPMax2 = distPLeft > distPRight ? distPLeft : distPRight;
        var distP = distPMax1 > distPMax2 ? distPMax1 : distPMax2;

        var distOMax1 = distOFront > distOBack ? distOFront : distOBack;
        var distOMax2 = distOLeft > distORight ? distOLeft : distORight;
        var distO = distOMax1 > distOMax2 ? distOMax1 : distOMax2;

        return distP < distO ? distP : distO;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var off = p - origin;
        var parr = off.Dot(direction);
        var ortho = off.Dot(normal);

        var inP = Math.Abs(parr) <= length && Math.Abs(ortho) <= halfWidth;
        if (inP)
        {
            return true;
        }
        var inO = Math.Abs(ortho) <= length && Math.Abs(parr) <= halfWidth;
        return inO;
    }

    // Row intersects union of two rectangles (axis-aligned in {direction,normal} frame)
    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var aX = rowStart.X - origin.X;
        var aZ = rowStart.Z - origin.Z;
        var dX = width * dx.X;
        var dZ = width * dx.Z;
        var len = length + cushion;
        var half = halfWidth + cushion;
        return SegmentIntersectsRect(aX, aZ, dX, dZ, direction, normal, len, len, half) || SegmentIntersectsRect(aX, aZ, dX, dZ, normal, direction, len, len, half);
    }
}

public sealed class SDInvertedCross : ShapeDistance
{
    private readonly float length, halfWidth;
    private readonly WDir direction, normal;
    private readonly WPos origin;

    public SDInvertedCross(WPos Origin, Angle Direction, float Length, float HalfWidth)
    {
        origin = Origin;
        direction = Direction.ToDirection();
        length = Length;
        halfWidth = HalfWidth;
        normal = direction.OrthoL();
    }

    public override float Distance(in WPos p)
    {
        var offset = p - origin;
        var distParr = offset.Dot(direction);
        var distOrtho = offset.Dot(normal);
        var distPFront = distParr - length;
        var distPBack = -distParr - length;
        var distPLeft = distOrtho - halfWidth;
        var distPRight = -distOrtho - halfWidth;
        var distOFront = distOrtho - length;
        var distOBack = -distOrtho - length;
        var distOLeft = distParr - halfWidth;
        var distORight = -distParr - halfWidth;

        var distPMax1 = distPFront > distPBack ? distPFront : distPBack;
        var distPMax2 = distPLeft > distPRight ? distPLeft : distPRight;
        var distP = distPMax1 > distPMax2 ? distPMax1 : distPMax2;

        var distOMax1 = distOFront > distOBack ? distOFront : distOBack;
        var distOMax2 = distOLeft > distORight ? distOLeft : distORight;
        var distO = distOMax1 > distOMax2 ? distOMax1 : distOMax2;

        return distP < distO ? -distP : -distO;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var off = p - origin;
        var parr = off.Dot(direction);
        var ortho = off.Dot(normal);

        var inP = Math.Abs(parr) <= length && Math.Abs(ortho) <= halfWidth;
        if (inP)
        {
            return false;
        }

        var inO = Math.Abs(ortho) <= length && Math.Abs(parr) <= halfWidth;
        return !inO;
    }

    // inverted: row intersects unless fully inside the union (i.e., fully in arm P or fully in arm O)
    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        // conservative: may over-include, never miss
        var a = rowStart;
        var b = rowStart + width * dx;
        return !SegmentFullyInsideRect(a, b, direction, normal, length, halfWidth, origin, cushion)
        && !SegmentFullyInsideRect(a, b, normal, direction, length, halfWidth, origin, cushion);
    }

    private static bool SegmentFullyInsideRect(WPos a, WPos b, WDir dir, WDir nrm, float len, float halfW, WPos origin, float cushion)
    {
        bool Inside(WPos p)
        {
            var rx = p.X - origin.X;
            var rz = p.Z - origin.Z;
            var dirX = dir.X;
            var dirZ = dir.Z;
            var nX = nrm.X;
            var nZ = nrm.Z;
            var parr = dirX * rx + dirZ * rz;
            var ortho = nX * rx + nZ * rz;
            return Math.Abs(parr) < len - cushion - Epsilon && Math.Abs(ortho) < halfW - cushion - Epsilon;
        }
        return Inside(a) && Inside(b); // convex ⇒ endpoints suffice
    }
}

public sealed class SDConvexPolygon : ShapeDistance
{
    private readonly struct EdgeData
    {
        public readonly float AX;
        public readonly float AZ;
        public readonly float EX;
        public readonly float EZ;
        public readonly float Len;
        public readonly float InvLen;

        public EdgeData(WPos a, WPos b)
        {
            AX = a.X;
            AZ = a.Z;
            EX = b.X - AX;
            EZ = b.Z - AZ;
            Len = MathF.Sqrt(EX * EX + EZ * EZ);
            InvLen = Len > Epsilon ? 1f / Len : 0f;
        }
    }

    private readonly bool cw;
    private readonly EdgeData[] edges;

    public SDConvexPolygon((WPos, WPos)[] Edges, bool Cw)
    {
        var len = Edges.Length;
        var data = new EdgeData[len];
        for (var i = 0; i < len; ++i)
        {
            data[i] = new(Edges[i].Item1, Edges[i].Item2);
        }
        edges = data;
        cw = Cw;
    }

    public SDConvexPolygon(ReadOnlySpan<WPos> Vertices, bool Cw)
    {
        var vertices = Vertices;
        var len = vertices.Length;
        var data = new EdgeData[len];
        for (var i = 0; i < len; ++i)
        {
            data[i] = new(vertices[i], vertices[(i + 1) % len]);
        }
        edges = data;
        cw = Cw;
    }

    public override float Distance(in WPos p)
    {
        var minLineDistance = float.MaxValue;
        var minSegmentDistanceSq = float.MaxValue;
        var inside = true;
        var len = edges.Length;
        var px = p.X;
        var pz = p.Z;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var edge = ref edges[i];
            if (edge.InvLen == 0f)
            {
                continue;
            }
            var offX = px - edge.AX;
            var offZ = pz - edge.AZ;
            var distance = (edge.EX * offZ - edge.EZ * offX) * edge.InvLen;

            if (cw && distance > 0f || !cw && distance < 0f)
            {
                inside = false;
            }
            minLineDistance = Math.Min(minLineDistance, Math.Abs(distance));

            var t = Math.Clamp((offX * edge.EX + offZ * edge.EZ) * edge.InvLen * edge.InvLen, 0f, 1f);
            var distX = offX - t * edge.EX;
            var distZ = offZ - t * edge.EZ;
            minSegmentDistanceSq = Math.Min(minSegmentDistanceSq, distX * distX + distZ * distZ);
        }
        return inside ? -minLineDistance : MathF.Sqrt(minSegmentDistanceSq);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        var lenEdges = edges.Length;
        var px = p.X;
        var pz = p.Z;
        for (var i = 0; i < lenEdges; ++i)
        {
            ref readonly var edge = ref edges[i];
            var s = edge.EX * (pz - edge.AZ) - edge.EZ * (px - edge.AX);

            if (cw)
            {
                if (s > 0f)
                {
                    return false;
                }
            }
            else
            {
                if (s < 0f)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // Segment vs convex polygon (inflated by cushion). Rotation-agnostic.
    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default)
    {
        var a = rowStart;
        var b = rowStart + width * dx;
        var tmin = 0f;
        var tmax = 1f;

        var dirx = b.X - a.X;
        var dirz = b.Z - a.Z;
        var lenEdges = edges.Length;

        if (Math.Abs(dirx) + Math.Abs(dirz) <= Epsilon)
        {
            for (var i = 0; i < lenEdges; ++i)
            {
                ref readonly var edge = ref edges[i];
                if (edge.Len <= Epsilon)
                {
                    continue;
                }
                var off = cushion * edge.Len;
                var s0 = edge.EX * (a.Z - edge.AZ) - edge.EZ * (a.X - edge.AX);
                if (cw)
                {
                    if (s0 > off + Epsilon)
                    {
                        return false;
                    }
                }
                else
                {
                    if (s0 < -off - Epsilon)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        for (var i = 0; i < lenEdges; ++i)
        {
            ref readonly var edge = ref edges[i];
            if (edge.Len <= Epsilon)
            {
                continue;
            }
            var off = cushion * edge.Len;

            var s0 = edge.EX * (a.Z - edge.AZ) - edge.EZ * (a.X - edge.AX);
            var s1 = edge.EX * dirz - edge.EZ * dirx;

            if (cw)
            {
                if (!ClipUpper(s0, s1, off, ref tmin, ref tmax))
                {
                    return false;
                }
            }
            else
            {
                if (!ClipLower(s0, s1, -off, ref tmin, ref tmax))
                {
                    return false;
                }
            }
        }
        return tmax > tmin + Epsilon;
    }
}

public sealed class SDArcCapsule : ShapeDistance
{
    // orbit center
    private readonly float ox, oz;
    // start & end circle centers
    private readonly float p0x, p0z, p1x, p1z;
    // centerline radius and tube
    private readonly float R, tube, tubeSq, Rin, Rout, RinSq, RoutSq;
    // wedge side normals
    private readonly float coneFactor, nlX, nlZ, nrX, nrZ;

    public SDArcCapsule(WPos Start, WDir ToOrbitCenter, Angle AngularLength, float TubeRadius) : this(Start, Start + ToOrbitCenter, AngularLength, TubeRadius) { }

    public SDArcCapsule(WPos Start, WPos OrbitCenter, Angle AngularLength, float TubeRadius)
    {
        // centers
        p0x = Start.X;
        p0z = Start.Z;
        ox = OrbitCenter.X;
        oz = OrbitCenter.Z;

        // centerline radius
        var r0x = p0x - ox; // vector orbit->start
        var r0z = p0z - oz;
        R = MathF.Sqrt(r0x * r0x + r0z * r0z);

        // end center
        var theta0 = Angle.FromDirection(new WDir(r0x, r0z));
        var theta1 = theta0 + AngularLength;
        var r1 = R * theta1.ToDirection();
        p1x = ox + r1.X;
        p1z = oz + r1.Z;

        // tube & annulus
        tube = TubeRadius;
        tubeSq = tube * tube;
        Rin = Math.Max(0f, R - tube);
        Rout = R + tube;
        RinSq = Rin * Rin;
        RoutSq = Rout * Rout;

        // wedge normals via center direction (mid-angle) and half-angle
        var half = AngularLength.Abs() * 0.5f;
        coneFactor = half.Rad > Angle.HalfPi ? -1f : 1f;
        var mid = theta0 + AngularLength * 0.5f;
        var a90 = 90f.Degrees();
        var nl = coneFactor * (mid + half + a90).ToDirection();
        var nr = coneFactor * (mid - half - a90).ToDirection();
        nlX = nl.X;
        nlZ = nl.Z;
        nrX = nr.X;
        nrZ = nr.Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p)
    {
        // cap disks
        var d0x = p.X - p0x;
        var d0z = p.Z - p0z;
        var d0 = MathF.Sqrt(d0x * d0x + d0z * d0z) - tube;

        var d1x = p.X - p1x;
        var d1z = p.Z - p1z;
        var d1 = MathF.Sqrt(d1x * d1x + d1z * d1z) - tube;

        // annulus band within wedge
        var vx = p.X - ox;
        var vz = p.Z - oz;
        var sL = vx * nlX + vz * nlZ;
        var sR = vx * nrX + vz * nrZ;
        var inWedge = coneFactor > 0f ? (sL <= 0f && sR <= 0f) : (sL >= 0f || sR >= 0f);

        var dBand = float.MaxValue;
        if (inWedge)
        {
            var r = MathF.Sqrt(vx * vx + vz * vz);
            dBand = Math.Abs(r - R) - tube;
        }

        // union: min of (band, start-cap, end-cap)
        var m = d0 < d1 ? d0 : d1;
        return dBand < m ? dBand : m;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p)
    {
        // caps
        var dx0 = p.X - p0x;
        var dz0 = p.Z - p0z;
        if (dx0 * dx0 + dz0 * dz0 <= tubeSq)
        {
            return true;
        }

        var dx1 = p.X - p1x;
        var dz1 = p.Z - p1z;
        if (dx1 * dx1 + dz1 * dz1 <= tubeSq)
        {
            return true;
        }

        // band ∩ wedge
        var vx = p.X - ox;
        var vz = p.Z - oz;
        var r2 = vx * vx + vz * vz;
        if (r2 < RinSq || r2 > RoutSq)
        {
            return false;
        }
        var sL = vx * nlX + vz * nlZ;
        var sR = vx * nrX + vz * nrZ;
        return coneFactor > 0f ? (sL <= 0f && sR <= 0f) : (sL >= 0f || sR >= 0f);
    }

    public override bool RowIntersectsShape(WPos rowStart, WDir dxVec, float width, float cushion = default)
    {
        var dX = width * dxVec.X;
        var dZ = width * dxVec.Z;
        var capRadius = tube + cushion;
        var capLimit = capRadius * capRadius + Epsilon;
        if (SegmentDistanceSq(rowStart.X - p0x, rowStart.Z - p0z, dX, dZ) <= capLimit || SegmentDistanceSq(rowStart.X - p1x, rowStart.Z - p1z, dX, dZ) <= capLimit)
        {
            return true;
        }
        return dX * dX + dZ * dZ <= Epsilon
            ? Distance(rowStart) <= cushion + Epsilon
            : SegmentIntersectsSector(rowStart.X - ox, rowStart.Z - oz, dX, dZ, Rin - cushion, Rout + cushion, coneFactor < 0f, nlX, nlZ, nrX, nrZ, cushion);
    }
}

public sealed class SDInvertedArcCapsule : ShapeDistance
{
    private readonly SDArcCapsule _core;

    public SDInvertedArcCapsule(WPos Start, WDir ToOrbitCenter, Angle AngularLength, float TubeRadius)
        => _core = new SDArcCapsule(Start, ToOrbitCenter, AngularLength, TubeRadius);

    public SDInvertedArcCapsule(WPos Start, WPos OrbitCenter, Angle AngularLength, float TubeRadius)
        => _core = new SDArcCapsule(Start, OrbitCenter, AngularLength, TubeRadius);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override float Distance(in WPos p) => -_core.Distance(p);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Contains(in WPos p) => !_core.Contains(p);
}

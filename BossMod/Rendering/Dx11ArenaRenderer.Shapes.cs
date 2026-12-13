using System.Buffers;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    public static void AppendArenaBackground(uint color)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        // Build the SDF stencil once, then render the visible background through the normal mesh pipeline as a fixed two-triangle rectangle covering the SDF bounds
        EnsureStencilMaskBuilt();

        var sdf = _buildArenaSdf!;
        var minX = sdf.MinX;
        var minZ = sdf.MinZ;
        var maxX = minX + sdf.SpanX;
        var maxZ = minZ + sdf.SpanZ;

        EnsureMeshBuildCapacity(_buildMeshVertexCount + 6);
        var start = _buildMeshVertexCount;
        var dst = start;
        var vertices = _buildMeshVertices!;
        var a = new WDir(minX, minZ);
        var b = new WDir(maxX, minZ);
        var c = new WDir(maxX, maxZ);
        var d = new WDir(minX, maxZ);
        WriteMeshVertex(a, color, 0u, vertices, ref dst);
        WriteMeshVertex(b, color, 0u, vertices, ref dst);
        WriteMeshVertex(c, color, 0u, vertices, ref dst);
        WriteMeshVertex(a, color, 0u, vertices, ref dst);
        WriteMeshVertex(c, color, 0u, vertices, ref dst);
        WriteMeshVertex(d, color, 0u, vertices, ref dst);
        _buildMeshVertexCount = dst;

        AppendSegment(SegmentKind.Mesh, start, 6);
    }

    // Appends a relative complex polygon through the cached custom-SDF mesh-quad path. Polygons use PolygonBoundaryIndex2D's exact SIMD bulk builder
    public static void AppendRelPoly(RelSimplifiedComplexPolygon polygon, uint color)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        AppendCustomSdfFill(polygon, color);
    }

    private static void AppendCustomSdfFill(RelSimplifiedComplexPolygon polygon, uint color)
    {
        EnsureBuildRunStarted();
        EnsureStencilMaskBuilt();

        var custom = GetOrCreateCustomSdf(polygon);
        if (custom == null)
        {
            return;
        }
        var binding = GetOrAddBuildCustomSdfBinding(custom);

        // Use the mesh vertex/color path for the visible quad. The custom SDF is only responsible for rejecting pixels outside the polygon
        EnsureMeshBuildCapacity(_buildMeshVertexCount + 6);
        var start = _buildMeshVertexCount;
        var dst = start;
        var vertices = _buildMeshVertices!;
        var minX = custom.MinX;
        var minZ = custom.MinZ;
        var spanX = custom.SpanX;
        var spanZ = custom.SpanZ;
        var a = new WDir(minX, minZ);
        var b = new WDir(minX + spanX, minZ);
        var c = new WDir(minX + spanX, minZ + spanZ);
        var d = new WDir(minX, minZ + spanZ);
        WriteMeshVertex(a, color, 0u, vertices, ref dst);
        WriteMeshVertex(b, color, 0u, vertices, ref dst);
        WriteMeshVertex(c, color, 0u, vertices, ref dst);
        WriteMeshVertex(a, color, 0u, vertices, ref dst);
        WriteMeshVertex(c, color, 0u, vertices, ref dst);
        WriteMeshVertex(d, color, 0u, vertices, ref dst);
        _buildMeshVertexCount = dst;
        AppendSegment(SegmentKind.CustomSdfFill, start, 6, binding);
    }

    // Appends one raw arena-local triangle, the private stencil mask clips it to ArenaBounds
    public static void AppendTriangle(in WDir a, in WDir b, in WDir c, uint color)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureStencilMaskBuilt();
        EnsureMeshBuildCapacity(_buildMeshVertexCount + 3);

        var start = _buildMeshVertexCount;
        var vertices = _buildMeshVertices!;
        var dst = start;
        const uint boundaryMask = 0b111;
        WriteMeshVertex(a, color, boundaryMask, vertices, ref dst);
        WriteMeshVertex(b, color, boundaryMask, vertices, ref dst);
        WriteMeshVertex(c, color, boundaryMask, vertices, ref dst);

        _buildMeshVertexCount = dst;
        _buildNeedsStencil = true;
        AppendSegment(SegmentKind.Mesh, start, 3);
    }

    // Appends one unclipped general-purpose triangle. Unlike ZoneTri this does not use the arena
    // stencil; it is intended for actor markers and other primitives that may legitimately extend
    // onto the arena margins. True triangle edges get the mesh shader's derivative AA.
    public static void AppendPrimitiveTriangle(in WDir a, in WDir b, in WDir c, uint color)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureMeshBuildCapacity(_buildMeshVertexCount + 3);

        var start = _buildMeshVertexCount;
        var vertices = _buildMeshVertices!;
        var dst = start;
        const uint boundaryMask = 0b111u;
        WriteMeshVertex(a, color, boundaryMask, vertices, ref dst);
        WriteMeshVertex(b, color, boundaryMask, vertices, ref dst);
        WriteMeshVertex(c, color, boundaryMask, vertices, ref dst);
        _buildMeshVertexCount = dst;

        AppendSegment(SegmentKind.PrimitiveMesh, start, 3);
    }

    // Specialized closed-triangle stroke for the very hot actor-shadow/triangle-outline path.
    // It transforms the three points once, normalizes each edge once, computes the three joins
    // once, then emits the same six AA mesh triangles as the generic closed polyline
    public static void AppendPrimitiveTriangleStroke(in WDir a, in WDir b, in WDir c, uint color, float thickness)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();

        var pa = LocalToScreen(a);
        var pb = LocalToScreen(b);
        var pc = LocalToScreen(c);

        var d0 = NormalizeEdge(pb - pa);
        var d1 = NormalizeEdge(pc - pb);
        var d2 = NormalizeEdge(pa - pc);

        var n0 = new Vector2(-d0.Y, d0.X);
        var n1 = new Vector2(-d1.Y, d1.X);
        var n2 = new Vector2(-d2.Y, d2.X);
        var halfWidth = 0.5f * thickness;

        var oa = JoinOffset(n2, n0, halfWidth);
        var ob = JoinOffset(n0, n1, halfWidth);
        var oc = JoinOffset(n1, n2, halfWidth);

        // Six unique stroked corner positions feed all 18 mesh-AA triangle vertices.
        var aL = ScreenToNdc(pa + oa);
        var aR = ScreenToNdc(pa - oa);
        var bL = ScreenToNdc(pb + ob);
        var bR = ScreenToNdc(pb - ob);
        var cL = ScreenToNdc(pc + oc);
        var cR = ScreenToNdc(pc - oc);

        EnsurePrimitiveTriangleStrokeBuildCapacity(_buildPrimitiveTriangleStrokeCount + 1);
        var start = _buildPrimitiveTriangleStrokeCount;
        _buildPrimitiveTriangleStrokes![_buildPrimitiveTriangleStrokeCount++] = new PrimitiveTriangleStrokeInstance
        {
            AL = aL,
            AR = aR,
            BL = bL,
            BR = bR,
            CLR = new Vector4(cL.X, cL.Y, cR.X, cR.Y),
            Col = color,
        };
        AppendSegment(SegmentKind.PrimitiveTriangleStroke, start, 1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Vector2 NormalizeEdge(Vector2 d)
        {
            var lenSq = d.LengthSquared();
            return lenSq > 1e-8f ? d * (1f / MathF.Sqrt(lenSq)) : default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Vector2 JoinOffset(Vector2 previousNormal, Vector2 nextNormal, float halfWidth)
        {
            var sum = previousNormal + nextNormal;
            var sumLenSq = sum.LengthSquared();
            if (sumLenSq <= 1e-8f)
            {
                return nextNormal * halfWidth;
            }

            var miter = sum * (1f / MathF.Sqrt(sumLenSq));
            var denom = Vector2.Dot(miter, nextNormal);
            if (Math.Abs(denom) < 0.2f)
            {
                denom = MathF.CopySign(0.2f, denom == 0f ? 1f : denom);
            }

            var result = miter * (halfWidth / denom);
            var maxLength = halfWidth * 4f;
            var resultLenSq = result.LengthSquared();
            if (resultLenSq > maxLength * maxLength)
            {
                result *= maxLength / MathF.Sqrt(resultLenSq);
            }
            return result;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 LocalToScreen(in WDir p)
    {
        var pX = p.X;
        var pZ = p.Z;
        return new(_buildCenterX + pX * _buildScaledCos - pZ * _buildScaledSin, _buildCenterY + pZ * _buildScaledCos + pX * _buildScaledSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 LocalToNdc(in WDir p)
    {
        var pX = p.X;
        var pZ = p.Z;
        return new(_buildCenterNdc.X + pX * _buildLocalToNdc.X + pZ * _buildLocalToNdc.Y, _buildCenterNdc.Y + pX * _buildLocalToNdc.Z + pZ * _buildLocalToNdc.W);
    }

    // Adds one arena-local point to the current MiniArena path, merging exact/near duplicates
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void PathLineTo(in WDir point)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        AppendPathPoint(point);
    }

    // Adds an arena-local circular arc to the current path. Angles use MiniArena world convention:
    // 0 points south (+Z), positive angles rotate counterclockwise toward +X. Tessellation is chosen
    // from screen-space sagitta error so zoom/arena scale changes do not make curves visibly polygonal.
    public static void PathArcTo(in WDir center, float radius, float minAngleRadians, float maxAngleRadians)
    {
        if (!_isInitialized || !_arenaActive || !(radius > 0f))
        {
            return;
        }

        var span = maxAngleRadians - minAngleRadians;
        var absSpan = Math.Abs(span);
        if (absSpan <= 1e-7f)
        {
            var (sin, cos) = MathF.SinCos(minAngleRadians);
            AppendPathPoint(new WDir(center.X + radius * sin, center.Z + radius * cos));
            return;
        }

        // For a circle, sagitta = r * (1 - cos(step/2)). Keep that below a quarter logical pixel.
        var radiusPx = Math.Abs(radius * _buildScreenScale);
        float maxStep;
        if (!(radiusPx > PathArcMaxErrorPx))
        {
            maxStep = absSpan;
        }
        else
        {
            var cosHalfStep = Math.Clamp(1f - PathArcMaxErrorPx / radiusPx, -1f, 1f);
            maxStep = 2f * MathF.Acos(cosHalfStep);
            if (maxStep <= 1e-5f)
            {
                maxStep = absSpan;
            }
        }

        var segmentCount = Math.Clamp((int)MathF.Ceiling(absSpan / maxStep), 1, PathArcMaxSegments);
        var step = span / segmentCount;
        for (var i = 0; i <= segmentCount; ++i)
        {
            var angle = i == segmentCount ? maxAngleRadians : minAngleRadians + step * i;
            var (sin, cos) = MathF.SinCos(angle);
            AppendPathPoint(new WDir(center.X + radius * sin, center.Z + radius * cos));
        }
    }

    // Strokes and clears the current path through the distance-based DX11 polyline pipeline. Keep the
    // existing void API intact; MiniArena uses the result-bearing sibling to mirror only paths that
    // the 2D renderer actually accepted.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void PathStroke(bool closed, uint color, float thickness)
        => PathStrokeWithResult(closed, color, thickness);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool PathStrokeWithResult(bool closed, uint color, float thickness)
    {
        if (!_isInitialized || !_arenaActive || BuildPath.Count < (closed ? 3 : 2))
        {
            BuildPath.Clear();
            return false;
        }

        // A very common AddLine-style is exactly two points. Keep it out of the generic polyline scratch/dedup/segment loop and write the single stroke instance directly
        if (!closed && BuildPath.Count == 2)
        {
            AppendArenaLineFast(BuildPath[0], BuildPath[1], color, thickness);
        }
        else
        {
            AppendPolyline(CollectionsMarshal.AsSpan(BuildPath), closed, color, thickness);
        }
        // Matches ImDrawList::PathStroke semantics: consuming a path always clears it
        BuildPath.Clear();
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendPathPoint(in WDir point)
    {
        if (BuildPath.Count != 0)
        {
            var previous = BuildPath[^1];
            var dx = previous.X - point.X;
            var dz = previous.Z - point.Z;
            if (dx * dx + dz * dz <= 1e-12f)
            {
                return;
            }
        }
        BuildPath.Add(point);
    }

    // Fast path for the common two-point arena line
    // Consecutive calls coalesce into one Stroke draw segment in AppendSegment
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendArenaLineFast(in WDir from, in WDir to, uint color, float thickness, uint shadowColor = 0u, float shadowThickness = 0f)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        // Preserve AppendPolyline's screen-space near-duplicate threshold, but do it before arena preparation so a degenerate line remains essentially free
        var dx = to.X - from.X;
        var dz = to.Z - from.Z;
        var screenDx = dx * _buildScaledCos - dz * _buildScaledSin;
        var screenDy = dz * _buildScaledCos + dx * _buildScaledSin;
        if (screenDx * screenDx + screenDy * screenDy <= 1e-8f)
        {
            return;
        }

        EnsureBuildRunStarted();
        AppendStrokeLineNdc(LocalToNdc(from), LocalToNdc(to), color, thickness, shadowColor, shadowThickness);
    }

    // Appends a screen-thickness polyline as compact segment instances. CPU work is limited to
    // local->screen/NDC conversion and adjacent-point deduplication; the stroke VS reconstructs
    // segment directions, miter joins, caps, and the six raster vertices. Shadow + foreground are
    // composed in one pixel-shader pass so a shadowed line uploads only one instance/segment
    public static void AppendPolyline(ReadOnlySpan<WDir> points, bool closed, uint color, float thickness, uint shadowColor = 0u, float shadowThickness = 0f)
    {
        var len = points.Length;
        if (!_isInitialized || !_arenaActive || len < 2)
        {
            return;
        }

        // Avoid the generic scratch/dedup/neighbor loop for AddLine-style submissions
        if (!closed && len == 2)
        {
            AppendArenaLineFast(points[0], points[1], color, thickness, shadowColor, shadowThickness);
            return;
        }
        if (closed && len == 4)
        {
            AppendQuadStroke(points[0], points[1], points[2], points[3], color, thickness, shadowColor, shadowThickness);
            return;
        }
        Vector2[]? rented = null;
        try
        {
            EnsureBuildRunStarted();

            var pointStorage = len <= 256 ? stackalloc Vector2[len] : (rented = ArrayPool<Vector2>.Shared.Rent(len)).AsSpan(0, len);

            // Once the point count is final, reuse the same scratch span for NDC coordinates so each surviving point is converted once
            var count = 0;
            for (var i = 0; i < len; ++i)
            {
                var p = points[i];
                var pX = p.X;
                var pZ = p.Z;
                var screen = new Vector2(
                    _buildCenterX + pX * _buildScaledCos - pZ * _buildScaledSin,
                    _buildCenterY + pZ * _buildScaledCos + pX * _buildScaledSin);
                if (count == 0 || Vector2.DistanceSquared(pointStorage[count - 1], screen) > 1e-8f)
                {
                    pointStorage[count++] = screen;
                }
            }

            if (closed && count > 1 && Vector2.DistanceSquared(pointStorage[0], pointStorage[count - 1]) <= 1e-8f)
            {
                --count;
            }

            if (count < 2 || closed && count < 3)
            {
                return;
            }

            for (var i = 0; i < count; ++i)
            {
                pointStorage[i] = ScreenToNdc(pointStorage[i]);
            }
            var ndcPoints = pointStorage[..count];
            var segmentCount = closed ? count : count - 1;
            EnsureStrokeInstanceBuildCapacity(_buildStrokeInstanceCount + segmentCount);

            var start = _buildStrokeInstanceCount;
            var instances = _buildStrokeInstances!;
            var pixelScale = Math.Max(_buildPixelScale, 1e-5f);
            var ndcToPx = _buildNdcToPx;
            var colorHalfWidthPx = 0.5f * thickness * pixelScale;
            var hasShadow = shadowColor != 0u && shadowThickness > 0f;
            var shadowHalfWidthPx = hasShadow ? 0.5f * shadowThickness * pixelScale : 0f;
            if (!hasShadow)
            {
                shadowColor = 0u;
            }

            const uint startCap = 0x1u;
            const uint endCap = 0x2u;

            for (var i = 0; i < segmentCount; ++i)
            {
                var j = i + 1;
                if (j == count)
                {
                    j = 0;
                }

                var a = ndcPoints[i];
                var b = ndcPoints[j];
                var prev = i != 0 ? ndcPoints[i - 1] : (closed ? ndcPoints[count - 1] : a);
                var nextIndex = j + 1;
                var next = nextIndex < count ? ndcPoints[nextIndex] : (closed ? ndcPoints[0] : b);

                var flags = 0u;
                if (!closed && i == 0)
                {
                    flags |= startCap;
                }
                if (!closed && i + 1 == segmentCount)
                {
                    flags |= endCap;
                }

                instances[_buildStrokeInstanceCount++] = new StrokeInstance
                {
                    PrevNdc = prev,
                    ANdc = a,
                    BNdc = b,
                    NextNdc = next,
                    NdcToPx = ndcToPx,
                    WidthsPx = new Vector2(colorHalfWidthPx, shadowHalfWidthPx),
                    Col = color,
                    ShadowCol = shadowColor,
                    Flags = flags,
                };
            }

            AppendSegment(SegmentKind.Stroke, start, segmentCount);
        }
        finally
        {
            if (rented != null)
            {
                ArrayPool<Vector2>.Shared.Return(rented);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendQuadStroke(in WDir p0, in WDir p1, in WDir p2, in WDir p3, uint color, float thickness, uint shadowColor = 0u, float shadowThickness = 0f)
    {
        EnsureBuildRunStarted();

        var a = LocalToNdc(p0);
        var b = LocalToNdc(p1);
        var c = LocalToNdc(p2);
        var d = LocalToNdc(p3);

        var pixelScale = Math.Max(_buildPixelScale, 1e-5f);

        var hasShadow = shadowColor != 0u && shadowThickness > 0f;
        if (!hasShadow)
        {
            shadowColor = 0u;
        }

        var widths = new Vector2(0.5f * thickness * pixelScale, hasShadow ? 0.5f * shadowThickness * pixelScale : 0f);

        EnsureStrokeInstanceBuildCapacity(_buildStrokeInstanceCount + 4);

        var start = _buildStrokeInstanceCount;
        var instances = _buildStrokeInstances!;

        instances[_buildStrokeInstanceCount++] = new StrokeInstance
        {
            PrevNdc = d,
            ANdc = a,
            BNdc = b,
            NextNdc = c,
            NdcToPx = _buildNdcToPx,
            WidthsPx = widths,
            Col = color,
            ShadowCol = shadowColor,
            Flags = 0u
        };

        instances[_buildStrokeInstanceCount++] = new StrokeInstance
        {
            PrevNdc = a,
            ANdc = b,
            BNdc = c,
            NextNdc = d,
            NdcToPx = _buildNdcToPx,
            WidthsPx = widths,
            Col = color,
            ShadowCol = shadowColor,
            Flags = 0u
        };

        instances[_buildStrokeInstanceCount++] = new StrokeInstance
        {
            PrevNdc = b,
            ANdc = c,
            BNdc = d,
            NextNdc = a,
            NdcToPx = _buildNdcToPx,
            WidthsPx = widths,
            Col = color,
            ShadowCol = shadowColor,
            Flags = 0u
        };

        instances[_buildStrokeInstanceCount++] = new StrokeInstance
        {
            PrevNdc = c,
            ANdc = d,
            BNdc = a,
            NextNdc = b,
            NdcToPx = _buildNdcToPx,
            WidthsPx = widths,
            Col = color,
            ShadowCol = shadowColor,
            Flags = 0u
        };

        AppendSegment(SegmentKind.Stroke, start, 4);
    }

    private static void AppendScreenLine(Vector2 from, Vector2 to, uint color, float thickness, uint shadowColor = 0u, float shadowThickness = 0f)
    {
        if (!_isInitialized || !_arenaActive || Vector2.DistanceSquared(from, to) <= 1e-12f)
        {
            return;
        }

        EnsureBuildRunStarted();
        AppendStrokeLineNdc(ScreenToNdc(from), ScreenToNdc(to), color, thickness, shadowColor, shadowThickness);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendStrokeLineNdc(Vector2 a, Vector2 b, uint color, float thickness, uint shadowColor, float shadowThickness)
    {
        var pixelScale = Math.Max(_buildPixelScale, 1e-5f);
        var hasShadow = shadowColor != 0u && shadowThickness > 0f;
        if (!hasShadow)
        {
            shadowColor = 0u;
        }

        EnsureStrokeInstanceBuildCapacity(_buildStrokeInstanceCount + 1);
        var start = _buildStrokeInstanceCount;
        _buildStrokeInstances![_buildStrokeInstanceCount++] = new StrokeInstance
        {
            PrevNdc = a,
            ANdc = a,
            BNdc = b,
            NextNdc = b,
            NdcToPx = _buildNdcToPx,
            WidthsPx = new Vector2(0.5f * thickness * pixelScale, hasShadow ? 0.5f * shadowThickness * pixelScale : 0f),
            Col = color,
            ShadowCol = shadowColor,
            Flags = 0x3u,
        };
        AppendSegment(SegmentKind.Stroke, start, 1);
    }

    // Adds one unclipped, fixed-size screen circle whose center is anchored in arena-local world space
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendArenaScreenCircle(in WDir centerOffset, float radius, uint color)
        => AppendArenaScreenCircle(centerOffset, default, radius, color);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendArenaScreenCircle(in WDir centerOffset, Vector2 screenOffset, float radius, uint color)
    {
        if (!_isInitialized || !_arenaActive || !(radius > 0f))
        {
            return;
        }

        EnsureBuildRunStarted();
        var pixelScale = Math.Max(_buildPixelScale, 1e-5f);
        var aaPadScreen = 1.5f / pixelScale;
        AppendArenaScreenAnalytic(centerOffset, screenOffset, new Vector2(radius + aaPadScreen), default, new Vector4(radius * pixelScale, 0f, 0f, 0f), color);
    }

    // Adds one unclipped, analytic almond/eye lens whose center is anchored in arena-local world space, the shape is the exact intersection of two equal circles
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendArenaScreenEye(in WDir centerOffset, float halfWidth, float halfHeight, uint color)
        => AppendArenaScreenEye(centerOffset, default, halfWidth, halfHeight, color);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendArenaScreenEye(in WDir centerOffset, Vector2 screenOffset, float halfWidth, float halfHeight, uint color)
    {
        if (!_isInitialized || !_arenaActive || !(halfWidth > 0f) || !(halfHeight > 0f))
        {
            return;
        }

        EnsureBuildRunStarted();
        var pixelScale = Math.Max(_buildPixelScale, 1e-5f);
        var radius = (halfWidth * halfWidth + halfHeight * halfHeight) / (2f * halfHeight);
        var offset = radius - halfHeight;
        var aaPadScreen = 1.5f / pixelScale;
        AppendArenaScreenAnalytic(centerOffset, screenOffset, new Vector2(halfWidth + aaPadScreen, halfHeight + aaPadScreen), default, new Vector4(radius * pixelScale, offset * pixelScale, 0f, 6f), color);
    }

    private static void AppendArenaScreenAnalytic(in WDir centerOffset, Vector2 screenOffset, Vector2 extentScreen, Vector2 directionScreen, Vector4 parameters, uint color)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        // Keep ScreenAnalytic so indicators outside ArenaBounds are not stencil-clipped
        EnsureArenaPrepared();
        EnsureAnalyticBuildCapacity(_buildAnalyticCount + 1);

        var start = _buildAnalyticCount;
        _buildAnalytics![_buildAnalyticCount++] = new AnalyticInstance
        {
            CenterNdc = LocalToNdc(centerOffset) + screenOffset * _buildNdcScale,
            ExtentNdc = extentScreen * _buildExtentNdcScale,
            ExtentPx = extentScreen * _buildPixelScale,
            DirectionScreen = directionScreen,
            Params = parameters,
            Col = color,
        };

        AppendSegment(SegmentKind.ScreenAnalytic, start, 1);
    }

    // Adds one analytic circle
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendCircle(in WDir centerOffset, float radius, uint color) => AppendCircleDonut(centerOffset, 0f, radius, color, isDonut: false);

    // Adds one analytic donut
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendDonut(in WDir centerOffset, float innerRadius, float outerRadius, uint color) => AppendCircleDonut(centerOffset, innerRadius, outerRadius, color, isDonut: true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendCircleDonut(in WDir centerOffset, float innerRadius, float outerRadius, uint color, bool isDonut)
    {
        if (!_isInitialized || !_arenaActive || outerRadius <= 0f || innerRadius >= outerRadius)
        {
            return;
        }

        innerRadius = Math.Max(0f, innerRadius);
        var outerScreen = outerRadius * _buildScreenScale;
        EnsureArenaPrepared();
        var outerPx = outerRadius * _buildWorldPixelScale;
        var innerPx = innerRadius * _buildWorldPixelScale;
        AppendAnalytic(centerOffset, new Vector2(outerScreen), default, new Vector4(outerPx, innerPx, 0f, 0f), color);
    }

    // Adds an analytic directional rectangle
    public static void AppendRect(in WDir originOffset, in WDir direction, float lenFront, float lenBack, float halfWidth, uint color)
    {
        if (!_isInitialized || !_arenaActive || halfWidth <= 0f || lenFront + lenBack <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out var dirWorldX, out var dirWorldZ))
        {
            return;
        }

        var halfLengthWorld = 0.5f * (lenFront + lenBack);
        var centerShiftWorld = 0.5f * (lenFront - lenBack);
        var centerOffset = new WDir(originOffset.X + dirWorldX * centerShiftWorld, originOffset.Z + dirWorldZ * centerShiftWorld);

        var halfLengthScreen = halfLengthWorld * _buildScreenScale;
        var halfWidthScreen = halfWidth * _buildScreenScale;
        var perp = new Vector2(-dirScreen.Y, dirScreen.X);
        var extentScreen = new Vector2(Math.Abs(dirScreen.X) * halfLengthScreen + Math.Abs(perp.X) * halfWidthScreen, Math.Abs(dirScreen.Y) * halfLengthScreen + Math.Abs(perp.Y) * halfWidthScreen);

        AppendAnalytic(centerOffset, extentScreen, dirScreen, new Vector4(halfLengthWorld * _buildWorldPixelScale, halfWidth * _buildWorldPixelScale, 0f, 1f), color);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 PadAnalyticFillExtent(Vector2 tightExtentScreen, Vector2 previousExtentScreen)
    {
        // Analytic fill SDFs have an AA fringe outside the geometric zero contour. Keep up to two
        // framebuffer pixels around a tightened bound, but never rasterize beyond the previous
        // conservative quad
        var padScreen = 2f / Math.Max(_buildPixelScale, 1e-5f);
        return new(Math.Min(previousExtentScreen.X, tightExtentScreen.X + padScreen), Math.Min(previousExtentScreen.Y, tightExtentScreen.Y + padScreen));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 CrossExtentScreen(Vector2 directionScreen, float rangeScreen, float halfWidthScreen)
    {
        var ax = Math.Abs(directionScreen.X);
        var ay = Math.Abs(directionScreen.Y);
        return new(Math.Max(ax * rangeScreen + ay * halfWidthScreen, ax * halfWidthScreen + ay * rangeScreen),
            Math.Max(ay * rangeScreen + ax * halfWidthScreen, ay * halfWidthScreen + ax * rangeScreen));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 ConeExtentScreen(Vector2 directionScreen, float outerRadiusScreen, float sinHalfAngle, float cosHalfAngle)
    {
        // The radial extrema are the two sector endpoints plus any axis direction contained by the
        // angular interval. Because AppendAnalytic uses a center-symmetric quad, test both signs of
        // each axis via abs(direction.component) >= cos(halfAngle).
        var sideA = new Vector2(
            directionScreen.X * cosHalfAngle + directionScreen.Y * sinHalfAngle,
            directionScreen.Y * cosHalfAngle - directionScreen.X * sinHalfAngle);
        var sideB = new Vector2(
            directionScreen.X * cosHalfAngle - directionScreen.Y * sinHalfAngle,
            directionScreen.Y * cosHalfAngle + directionScreen.X * sinHalfAngle);
        var maxAbsX = Math.Abs(directionScreen.X) >= cosHalfAngle
            ? 1f
            : Math.Max(Math.Abs(sideA.X), Math.Abs(sideB.X));
        var maxAbsY = Math.Abs(directionScreen.Y) >= cosHalfAngle
            ? 1f
            : Math.Max(Math.Abs(sideA.Y), Math.Abs(sideB.Y));
        return new Vector2(maxAbsX * outerRadiusScreen, maxAbsY * outerRadiusScreen);
    }

    private static Vector2 ArcCapsuleExtentScreen(Vector2 startDirectionScreen, Vector2 endDirectionScreen, float angularLengthRadians, float orbitRadiusScreen, float radiusScreen)
    {
        var maxAbsX = Math.Max(Math.Abs(startDirectionScreen.X), Math.Abs(endDirectionScreen.X));
        var maxAbsY = Math.Max(Math.Abs(startDirectionScreen.Y), Math.Abs(endDirectionScreen.Y));
        var absSweep = Math.Abs(angularLengthRadians);
        const float twoPi = 2f * MathF.PI;
        if (absSweep >= twoPi - 1e-5f)
        {
            maxAbsX = maxAbsY = 1f;
        }
        else
        {
            // Positive BossMod sweep rotates clockwise in screen coordinates. Convert the start
            // direction to the ordinary screen-space polar angle once, then test the four cardinal
            // extrema against the directed interval. The small epsilon keeps the bound conservative at cardinal/end-point coincidences
            var startAngle = MathF.Atan2(startDirectionScreen.Y, startDirectionScreen.X);
            if (ArcSweepContainsAngle(startAngle, angularLengthRadians, 0f) || ArcSweepContainsAngle(startAngle, angularLengthRadians, MathF.PI))
            {
                maxAbsX = 1f;
            }
            if (ArcSweepContainsAngle(startAngle, angularLengthRadians, 0.5f * MathF.PI) || ArcSweepContainsAngle(startAngle, angularLengthRadians, -0.5f * MathF.PI))
            {
                maxAbsY = 1f;
            }
        }

        // Radius expands the centerline AABB in both axes. Add a tiny logical-screen pad solely to
        // guard floating-point interval tests; this is far below the AA footprint
        const float conservativePad = 1e-4f;
        return new Vector2(maxAbsX * orbitRadiusScreen + radiusScreen + conservativePad, maxAbsY * orbitRadiusScreen + radiusScreen + conservativePad);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool ArcSweepContainsAngle(float startAngle, float sweep, float candidateAngle)
    {
        const float twoPi = 2f * MathF.PI;
        var rel = sweep >= 0f ? startAngle - candidateAngle : candidateAngle - startAngle;
        rel %= twoPi;
        if (rel < 0f)
        {
            rel += twoPi;
        }
        return rel <= Math.Abs(sweep) + 1e-5f;
    }

    // Adds an analytic cross: the union of two centered orthogonal rectangles.
    // One instance is used so translucent colors are blended only once in the overlapping center.
    public static void AppendCross(in WDir centerOffset, in WDir direction, float range, float halfWidth, uint color)
    {
        if (!_isInitialized || !_arenaActive || range <= 0f || halfWidth <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out _, out _))
        {
            return;
        }

        var rangeScreen = range * _buildScreenScale;
        var halfWidthScreen = halfWidth * _buildScreenScale;

        var tightExtentScreen = CrossExtentScreen(dirScreen, rangeScreen, halfWidthScreen);
        var previousLocalExtent = Math.Max(rangeScreen, halfWidthScreen);
        var previousExtent = (Math.Abs(dirScreen.X) + Math.Abs(dirScreen.Y)) * previousLocalExtent;
        var extentScreen = PadAnalyticFillExtent(tightExtentScreen, new Vector2(previousExtent));

        AppendAnalytic(centerOffset, extentScreen, dirScreen, new Vector4(range * _buildWorldPixelScale, halfWidth * _buildWorldPixelScale, 0f, 5f), color);
    }

    // Adds an analytic annular sector/cone
    public static void AppendCone(in WDir centerOffset, float innerRadius, float outerRadius, in WDir direction, float halfAngleRadians, uint color)
    {
        if (!_isInitialized || !_arenaActive || outerRadius <= 0f || innerRadius >= outerRadius || halfAngleRadians <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out _, out _))
        {
            return;
        }

        innerRadius = Math.Max(0f, innerRadius);
        halfAngleRadians = Math.Min(MathF.PI, halfAngleRadians);
        var (sinHalfAngle, cosHalfAngle) = MathF.SinCos(halfAngleRadians);
        var outerScreen = outerRadius * _buildScreenScale;
        var outerPx = outerRadius * _buildWorldPixelScale;
        var innerPx = innerRadius * _buildWorldPixelScale;
        var tightExtentScreen = ConeExtentScreen(dirScreen, outerScreen, sinHalfAngle, cosHalfAngle);
        var extentScreen = PadAnalyticFillExtent(tightExtentScreen, new Vector2(outerScreen));

        AppendAnalytic(centerOffset, extentScreen, dirScreen, new Vector4(outerPx, innerPx, cosHalfAngle, 2f), color);
    }

    // Adds an analytic straight capsule around [start, start + direction * length]
    public static void AppendCapsule(in WDir startOffset, in WDir direction, float radius, float length, uint color)
    {
        if (!_isInitialized || !_arenaActive || radius <= 0f || length < 0f)
        {
            return;
        }
        if (!TryNormalizeScreenDirection(direction, out var dirScreen, out var dirWorldX, out var dirWorldZ))
        {
            // A zero-length capsule is just a circle
            AppendCircle(startOffset, radius, color);
            return;
        }

        var halfSegmentWorld = 0.5f * length;
        var centerOffset = new WDir(startOffset.X + dirWorldX * halfSegmentWorld, startOffset.Z + dirWorldZ * halfSegmentWorld);
        var halfSegmentScreen = halfSegmentWorld * _buildScreenScale;
        var radiusScreen = radius * _buildScreenScale;
        var extentScreen = new Vector2(Math.Abs(dirScreen.X) * halfSegmentScreen + radiusScreen, Math.Abs(dirScreen.Y) * halfSegmentScreen + radiusScreen);

        AppendAnalytic(centerOffset, extentScreen, dirScreen, new Vector4(halfSegmentWorld * _buildWorldPixelScale, radius * _buildWorldPixelScale, 0f, 3f), color);
    }

    // Adds an analytic curved capsule: the radius-neighborhood of the circular arc that starts at startOffset and rotates around orbitCenter by angularLengthRadians
    public static void AppendArcCapsule(in WDir startOffset, in WDir toOrbitCenter, float angularLengthRadians, float radius, uint color)
    {
        if (!_isInitialized || !_arenaActive || radius <= 0f)
        {
            return;
        }

        var orbitCenterX = toOrbitCenter.X;
        var orbitCenterZ = toOrbitCenter.Z;
        var orbitRadiusSq = orbitCenterX * orbitCenterX + orbitCenterZ * orbitCenterZ;
        if (!(orbitRadiusSq > 1e-12f) || Math.Abs(angularLengthRadians) < 1e-6f)
        {
            AppendCircle(startOffset, radius, color);
            return;
        }

        var orbitRadius = MathF.Sqrt(orbitRadiusSq);
        var invOrbitRadius = 1f / orbitRadius;
        var orbitCenterOffset = new WDir(startOffset.X + orbitCenterX, startOffset.Z + orbitCenterZ);

        // We already normalized the radial vector while computing orbitRadius, so do not feed it
        // through the generic direction normalizer (which would calculate another length/sqrt).
        EnsureArenaPrepared();
        var startDirectionScreen = UnitWorldDirectionToScreen(-orbitCenterX * invOrbitRadius, -orbitCenterZ * invOrbitRadius);

        var twoPi = 2f * MathF.PI;
        if (Math.Abs(angularLengthRadians) >= twoPi - 1e-5f)
        {
            // A full revolution is simply the radius-neighborhood of a circle. Reuse the donut shader;
            // when radius >= orbitRadius the inner radius naturally collapses to zero.
            var inner = Math.Max(0f, orbitRadius - radius);
            var outer = orbitRadius + radius;
            AppendDonut(orbitCenterOffset, inner, outer, color);
            return;
        }

        var orbitRadiusScreen = orbitRadius * _buildScreenScale;
        var radiusScreen = radius * _buildScreenScale;
        var (sinSweep, cosSweep) = MathF.SinCos(angularLengthRadians);
        var endDirectionScreen = new Vector2(
            startDirectionScreen.X * cosSweep + startDirectionScreen.Y * sinSweep,
            startDirectionScreen.Y * cosSweep - startDirectionScreen.X * sinSweep);
        var tightExtentScreen = ArcCapsuleExtentScreen(startDirectionScreen, endDirectionScreen, angularLengthRadians, orbitRadiusScreen, radiusScreen);
        var extentScreen = PadAnalyticFillExtent(tightExtentScreen, new Vector2(orbitRadiusScreen + radiusScreen));

        AppendAnalytic(orbitCenterOffset, extentScreen, startDirectionScreen, new Vector4(orbitRadius * _buildWorldPixelScale, radius * _buildWorldPixelScale, angularLengthRadians, 4f), color);
    }

    private static void AppendAnalytic(in WDir centerOffset, Vector2 extentScreen, Vector2 directionScreen, Vector4 parameters, uint color)
    {
        EnsureBuildRunStarted();
        EnsureStencilMaskBuilt();
        EnsureAnalyticBuildCapacity(_buildAnalyticCount + 1);

        var centerNdc = LocalToNdc(centerOffset);
        var extentNdc = extentScreen * _buildExtentNdcScale;
        var extentPx = extentScreen * _buildPixelScale;

        var start = _buildAnalyticCount;
        _buildAnalytics![_buildAnalyticCount++] = new AnalyticInstance
        {
            CenterNdc = centerNdc,
            ExtentNdc = extentNdc,
            ExtentPx = extentPx,
            DirectionScreen = directionScreen,
            Params = parameters,
            Col = color,
        };

        _buildNeedsStencil = true;
        AppendSegment(SegmentKind.Analytic, start, 1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendCircleOutline(in WDir centerOffset, float radius, uint color, float lineThickness, uint shadowColor, float shadowThickness)
        => AppendCircleDonutOutline(centerOffset, 0f, radius, color, lineThickness, shadowColor, shadowThickness, clipToArena: true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendCircleOutlineUnclipped(in WDir centerOffset, float radius, uint color, float lineThickness, uint shadowColor, float shadowThickness)
        => AppendCircleDonutOutline(centerOffset, 0f, radius, color, lineThickness, shadowColor, shadowThickness, clipToArena: false);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendDonutOutline(in WDir centerOffset, float innerRadius, float outerRadius, uint color, float lineThickness, uint shadowColor, float shadowThickness)
        => AppendCircleDonutOutline(centerOffset, innerRadius, outerRadius, color, lineThickness, shadowColor, shadowThickness, clipToArena: true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendCircleDonutOutline(in WDir centerOffset, float innerRadius, float outerRadius, uint color, float lineThickness, uint shadowColor, float shadowThickness, bool clipToArena)
    {
        if (!_isInitialized || !_arenaActive || outerRadius <= 0f || innerRadius >= outerRadius)
        {
            return;
        }

        innerRadius = Math.Max(0f, innerRadius);
        EnsureArenaPrepared();
        var outerScreen = outerRadius * _buildScreenScale;
        AppendAnalyticOutline(centerOffset, new Vector2(outerScreen), default, new Vector4(outerRadius * _buildWorldPixelScale, innerRadius * _buildWorldPixelScale, 0f, 0f),
            color, lineThickness, shadowColor, shadowThickness, clipToArena: clipToArena);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendRectOutline(in WDir originOffset, in WDir direction, float lenFront, float lenBack, float halfWidth, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive || halfWidth <= 0f || lenFront + lenBack <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out var dirWorldX, out var dirWorldZ))
        {
            return;
        }
        var halfLengthWorld = 0.5f * (lenFront + lenBack);
        var centerShiftWorld = 0.5f * (lenFront - lenBack);
        var centerOffset = new WDir(originOffset.X + dirWorldX * centerShiftWorld, originOffset.Z + dirWorldZ * centerShiftWorld);
        var halfLengthScreen = halfLengthWorld * _buildScreenScale;
        var halfWidthScreen = halfWidth * _buildScreenScale;
        var perp = new Vector2(-dirScreen.Y, dirScreen.X);
        var extentScreen = new Vector2(Math.Abs(dirScreen.X) * halfLengthScreen + Math.Abs(perp.X) * halfWidthScreen, Math.Abs(dirScreen.Y) * halfLengthScreen + Math.Abs(perp.Y) * halfWidthScreen);
        AppendAnalyticOutline(centerOffset, extentScreen, dirScreen, new Vector4(halfLengthWorld * _buildWorldPixelScale, halfWidth * _buildWorldPixelScale, 0f, 1f),
            color, lineThickness, shadowColor, shadowThickness);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendCrossOutline(in WDir centerOffset, in WDir direction, float range, float halfWidth, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive || range <= 0f || halfWidth <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out _, out _))
        {
            return;
        }

        var rangeScreen = range * _buildScreenScale;
        var halfWidthScreen = halfWidth * _buildScreenScale;
        var extentScreen = CrossExtentScreen(dirScreen, rangeScreen, halfWidthScreen);
        AppendAnalyticOutline(centerOffset, extentScreen, dirScreen, new Vector4(range * _buildWorldPixelScale, halfWidth * _buildWorldPixelScale, 0f, 5f),
            color, lineThickness, shadowColor, shadowThickness);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AppendConeOutline(in WDir centerOffset, float innerRadius, float outerRadius, in WDir direction, float halfAngleRadians, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive || outerRadius <= 0f || innerRadius >= outerRadius || halfAngleRadians <= 0f || !TryNormalizeScreenDirection(direction, out var dirScreen, out _, out _))
        {
            return;
        }

        innerRadius = Math.Max(0f, innerRadius);
        halfAngleRadians = Math.Min(MathF.PI, Math.Abs(halfAngleRadians));
        var (sinHalfAngle, cosHalfAngle) = MathF.SinCos(halfAngleRadians);
        var outerScreen = outerRadius * _buildScreenScale;
        var extentScreen = ConeExtentScreen(dirScreen, outerScreen, sinHalfAngle, cosHalfAngle);
        // Params.z/Extra carry precomputed angle terms so the outline PS does no uniform sin/cos.
        AppendAnalyticOutline(centerOffset, extentScreen, dirScreen, new Vector4(outerRadius * _buildWorldPixelScale, innerRadius * _buildWorldPixelScale, cosHalfAngle, 2f),
            color, lineThickness, shadowColor, shadowThickness, new Vector2(sinHalfAngle, halfAngleRadians));
    }

    public static void AppendCapsuleOutline(in WDir startOffset, in WDir direction, float radius, float length, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive || radius <= 0f || length < 0f)
        {
            return;
        }
        if (!TryNormalizeScreenDirection(direction, out var dirScreen, out var dirWorldX, out var dirWorldZ))
        {
            AppendCircleOutline(startOffset, radius, color, lineThickness, shadowColor, shadowThickness);
            return;
        }

        var halfSegmentWorld = 0.5f * length;
        var centerOffset = new WDir(startOffset.X + dirWorldX * halfSegmentWorld, startOffset.Z + dirWorldZ * halfSegmentWorld);
        var halfSegmentScreen = halfSegmentWorld * _buildScreenScale;
        var radiusScreen = radius * _buildScreenScale;
        var extentScreen = new Vector2(Math.Abs(dirScreen.X) * halfSegmentScreen + radiusScreen, Math.Abs(dirScreen.Y) * halfSegmentScreen + radiusScreen);
        AppendAnalyticOutline(centerOffset, extentScreen, dirScreen, new Vector4(halfSegmentWorld * _buildWorldPixelScale, radius * _buildWorldPixelScale, 0f, 3f),
            color, lineThickness, shadowColor, shadowThickness);
    }

    public static void AppendArcCapsuleOutline(in WDir startOffset, in WDir toOrbitCenter, float angularLengthRadians, float radius, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive || radius <= 0f)
        {
            return;
        }

        var orbitcenterX = toOrbitCenter.X;
        var orbitcenterZ = toOrbitCenter.Z;
        var orbitRadiusSq = orbitcenterX * orbitcenterX + orbitcenterZ * orbitcenterZ;
        if (!(orbitRadiusSq > 1e-12f) || Math.Abs(angularLengthRadians) < 1e-6f)
        {
            AppendCircleOutline(startOffset, radius, color, lineThickness, shadowColor, shadowThickness);
            return;
        }

        var orbitRadius = MathF.Sqrt(orbitRadiusSq);
        var invOrbitRadius = 1f / orbitRadius;
        var orbitCenterOffset = new WDir(startOffset.X + orbitcenterX, startOffset.Z + orbitcenterZ);
        EnsureArenaPrepared();
        var startDirectionScreen = UnitWorldDirectionToScreen(-orbitcenterX * invOrbitRadius, -orbitcenterZ * invOrbitRadius);

        var twoPi = 2f * MathF.PI;
        if (Math.Abs(angularLengthRadians) >= twoPi - 1e-5f)
        {
            var inner = Math.Max(0f, orbitRadius - radius);
            var outer = orbitRadius + radius;
            AppendDonutOutline(orbitCenterOffset, inner, outer, color, lineThickness, shadowColor, shadowThickness);
            return;
        }

        var orbitRadiusScreen = orbitRadius * _buildScreenScale;
        var radiusScreen = radius * _buildScreenScale;
        var (sinSweep, cosSweep) = MathF.SinCos(angularLengthRadians);
        var startX = startDirectionScreen.X;
        var startY = startDirectionScreen.Y;
        var endDirectionScreen = new Vector2(startX * cosSweep + startY * sinSweep, startY * cosSweep - startX * sinSweep);
        var extentScreen = ArcCapsuleExtentScreen(startDirectionScreen, endDirectionScreen, angularLengthRadians, orbitRadiusScreen, radiusScreen);
        AppendAnalyticOutline(orbitCenterOffset, extentScreen, startDirectionScreen,
            new Vector4(orbitRadius * _buildWorldPixelScale, radius * _buildWorldPixelScale, angularLengthRadians, 4f),
            color, lineThickness, shadowColor, shadowThickness, endDirectionScreen);
    }

    // Appends an arbitrary triangle outline analytically. The triangle itself is represented by its
    // three screen-local vertices and intersected with the cached arena SDF in the pixel shader
    public static void AppendTriangleOutline(in WDir a, in WDir b, in WDir c, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        var abX = b.X - a.X;
        var abZ = b.Z - a.Z;
        var acX = c.X - a.X;
        var acZ = c.Z - a.Z;
        if (Math.Abs(abX * acZ - abZ * acX) < 1e-8f)
        {
            return;
        }

        var centerOffset = new WDir((a.X + b.X + c.X) * OneThird, (a.Z + b.Z + c.Z) * OneThird);

        var pixelScale = LocalPixelScale();
        var centerOffsetX = centerOffset.X;
        var centerOffsetZ = centerOffset.Z;
        var laLogical = LocalDeltaToScreen(new WDir(a.X - centerOffsetX, a.Z - centerOffsetZ));
        var lbLogical = LocalDeltaToScreen(new WDir(b.X - centerOffsetX, b.Z - centerOffsetZ));
        var lcLogical = LocalDeltaToScreen(new WDir(c.X - centerOffsetX, c.Z - centerOffsetZ));
        var extentScreen = new Vector2(
            Math.Max(Math.Abs(laLogical.X), Math.Max(Math.Abs(lbLogical.X), Math.Abs(lcLogical.X))),
            Math.Max(Math.Abs(laLogical.Y), Math.Max(Math.Abs(lbLogical.Y), Math.Abs(lcLogical.Y))));

        var la = laLogical * pixelScale;
        var lb = lbLogical * pixelScale;
        var lc = lcLogical * pixelScale;

        AppendAnalyticOutline(centerOffset, extentScreen, la, new Vector4(lb.X, lb.Y, lc.X, 6f), color, lineThickness, shadowColor, shadowThickness, new Vector2(lc.Y, 0f));
    }

    // Appends the visible arena border directly from the same cached arena SDF used by clipped
    // outlines. This keeps polygonal/approximated-circle borders geometrically identical to the
    // clipping boundary and avoids mitered-polyline joins protruding over clipped outlines.
    public static void AppendArenaOutline(uint color, float lineThickness, uint shadowColor = 0u, float shadowThickness = 0u)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        if (!EnsureArenaSdfForBuild())
        {
            return;
        }

        EnsureOutlineBuildCapacity(_buildOutlineCount + 1);

        var pixelScale = _buildPixelScale;
        lineThickness = Math.Max(0f, lineThickness);
        shadowThickness = Math.Max(lineThickness, shadowThickness);
        if ((shadowColor >> 24) == 0u)
        {
            shadowThickness = lineThickness;
        }

        var arena = _buildArenaSdf!;
        var spanX = arena.SpanX;
        var spanZ = arena.SpanZ;
        var centerOffset = new WDir(arena.MinX + 0.5f * spanX, arena.MinZ + 0.5f * spanZ);
        var halfX = 0.5f * spanX;
        var halfZ = 0.5f * spanZ;
        var extentScreen = new Vector2(
            _buildAbsScaledCos * halfX + _buildAbsScaledSin * halfZ,
            _buildAbsScaledSin * halfX + _buildAbsScaledCos * halfZ);

        var padScreen = 0.5f * shadowThickness + _buildOutlineAaPadScreen;
        var expandedExtentScreen = extentScreen + new Vector2(padScreen);
        var centerNdc = LocalToNdc(centerOffset);
        var extentNdc = expandedExtentScreen * _buildExtentNdcScale;

        var start = _buildOutlineCount;
        _buildOutlines![_buildOutlineCount++] = new OutlineInstance
        {
            CenterNdc = centerNdc,
            ExtentNdc = extentNdc,
            ExtentPx = expandedExtentScreen * pixelScale,
            DirectionScreen = default,
            Params = default,
            Extra = default,
            WidthsPx = new Vector2(0.5f * lineThickness * pixelScale, 0.5f * shadowThickness * pixelScale),
            Col = color,
            ShadowCol = shadowColor,
        };

        AppendSegment(SegmentKind.ArenaSdfOutline, start, 1);
    }

    // Appends a clipped custom polygon outline through a cached local-space SDF. Build packets retain
    // every distinct custom SDF they reference; the callback switches t2/b2 per segment as needed
    public static void AppendCustomOutline(RelSimplifiedComplexPolygon polygon, uint color, float lineThickness, uint shadowColor, float shadowThickness)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        if (!EnsureArenaSdfForBuild())
        {
            return;
        }

        var custom = GetOrCreateCustomSdf(polygon);
        if (custom == null)
        {
            return;
        }
        var binding = GetOrAddBuildCustomSdfBinding(custom);

        EnsureOutlineBuildCapacity(_buildOutlineCount + 1);

        var pixelScale = _buildPixelScale;
        lineThickness = Math.Max(0f, lineThickness);
        shadowThickness = Math.Max(lineThickness, shadowThickness);
        if ((shadowColor >> 24) == 0u)
        {
            shadowThickness = lineThickness;
        }

        // The final clipped outline is entirely contained by the arena SDF domain (plus stroke
        // width), so rasterizing one arena-sized quad is sufficient regardless of custom bounds.
        var arena = _buildArenaSdf!;
        var spanX = arena.SpanX;
        var spanZ = arena.SpanZ;
        var centerOffset = new WDir(arena.MinX + 0.5f * spanX, arena.MinZ + 0.5f * spanZ);
        var halfX = 0.5f * spanX;
        var halfZ = 0.5f * spanZ;
        var extentScreen = new Vector2(_buildAbsScaledCos * halfX + _buildAbsScaledSin * halfZ, _buildAbsScaledSin * halfX + _buildAbsScaledCos * halfZ);

        var padScreen = 0.5f * shadowThickness + _buildOutlineAaPadScreen;
        var expandedExtentScreen = extentScreen + new Vector2(padScreen);
        var centerNdc = LocalToNdc(centerOffset);
        var extentNdc = expandedExtentScreen * _buildExtentNdcScale;

        var start = _buildOutlineCount;
        var instance = new OutlineInstance
        {
            CenterNdc = centerNdc,
            ExtentNdc = extentNdc,
            ExtentPx = expandedExtentScreen * pixelScale,
            DirectionScreen = default,
            Params = default,
            Extra = default,
            WidthsPx = new Vector2(0.5f * lineThickness * pixelScale, 0.5f * shadowThickness * pixelScale),
            Col = color,
            ShadowCol = shadowColor,
        };
        _buildOutlines![_buildOutlineCount++] = instance;

        AppendSegment(SegmentKind.CustomSdfOutline, start, 1, binding);
        DeferClippedOutlineOverlay(ref instance, SegmentKind.CustomClipEdgeOverlay, _buildArenaSdf!, custom);
    }

    private static void AppendAnalyticOutline(in WDir centerOffset, Vector2 extentScreen, Vector2 directionScreen, Vector4 parameters, uint color, float lineThickness, uint shadowColor, float shadowThickness, Vector2 extra = default, bool clipToArena = true)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureOutlineBuildCapacity(_buildOutlineCount + 1);
        if (clipToArena && !EnsureArenaSdfForBuild())
        {
            return;
        }

        var pixelScale = _buildPixelScale;
        lineThickness = Math.Max(0f, lineThickness);
        shadowThickness = Math.Max(lineThickness, shadowThickness);
        if ((shadowColor >> 24) == 0u)
        {
            shadowThickness = lineThickness;
        }

        var padScreen = 0.5f * shadowThickness + _buildOutlineAaPadScreen;
        var expandedExtentScreen = extentScreen + new Vector2(padScreen);
        var centerNdc = LocalToNdc(centerOffset);
        var extentNdc = expandedExtentScreen * _buildExtentNdcScale;

        var start = _buildOutlineCount;
        var instance = new OutlineInstance
        {
            CenterNdc = centerNdc,
            ExtentNdc = extentNdc,
            ExtentPx = expandedExtentScreen * pixelScale,
            DirectionScreen = directionScreen,
            Params = parameters,
            Extra = extra,
            WidthsPx = new Vector2(0.5f * lineThickness * pixelScale, 0.5f * shadowThickness * pixelScale),
            Col = color,
            ShadowCol = shadowColor,
        };
        _buildOutlines![_buildOutlineCount++] = instance;

        AppendSegment(clipToArena ? SegmentKind.AnalyticOutline : SegmentKind.AnalyticOutlineUnclipped, start, 1);
        if (clipToArena)
        {
            DeferClippedOutlineOverlay(ref instance, SegmentKind.AnalyticClipEdgeOverlay, _buildArenaSdf!, null);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 LocalDeltaToScreen(in WDir p)
    {
        var pX = p.X;
        var pZ = p.Z;
        return new(pX * _buildScaledCos - pZ * _buildScaledSin, pZ * _buildScaledCos + pX * _buildScaledSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float LocalPixelScale()
    {
        EnsureArenaPrepared();
        return _buildPixelScale;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 UnitWorldDirectionToScreen(float worldX, float worldZ)
        => new(worldX * _buildDirectionCos - worldZ * _buildDirectionSin, worldZ * _buildDirectionCos + worldX * _buildDirectionSin);

    private static bool TryNormalizeScreenDirection(in WDir direction, out Vector2 screenDirection, out float worldX, out float worldZ)
    {
        var dirX = direction.X;
        var dirZ = direction.Z;
        var lenSq = dirX * dirX + dirZ * dirZ;
        if (!(lenSq > 1e-12f))
        {
            screenDirection = default;
            worldX = worldZ = 0f;
            return false;
        }

        EnsureArenaPrepared();

        // Most callers pass Angle.ToDirection() or an already-normalized direction. Avoid sqrt/div
        // entirely for that common case; fall back to exact normalization for arbitrary WDir callers
        if (Math.Abs(lenSq - 1f) <= 1e-6f)
        {
            worldX = dirX;
            worldZ = dirZ;
        }
        else
        {
            var invLen = 1f / MathF.Sqrt(lenSq);
            worldX = dirX * invLen;
            worldZ = dirZ * invLen;
        }

        screenDirection = UnitWorldDirectionToScreen(worldX, worldZ);
        return true;
    }
}

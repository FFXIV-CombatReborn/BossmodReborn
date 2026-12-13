using Dalamud.Bindings.ImGui;
using System.Buffers;
using System.Diagnostics;
using System.Threading;
using TerraFX.Interop.DirectX;

namespace BossMod;

[SkipLocalsInit]
public static unsafe partial class Dx11ArenaRenderer
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MeshVertex
    {
        // NDC position; custom mesh VS is intentionally just a passthrough
        public Vector2 Pos;
        public uint Col;

        // Per-triangle bit mask, repeated on all three vertices:
        // bit 0 = edge BC (opposite vertex A) is a visible polygon boundary
        // bit 1 = edge CA (opposite vertex B) is a visible polygon boundary
        // bit 2 = edge AB (opposite vertex C) is a visible polygon boundary
        // Zero disables mesh-edge AA entirely (used by arena mask/background meshes)
        public uint BoundaryMask;

    }

    // Compact payload for the specialized actor/marker triangle stroke. Its byte layout matches
    // AnalyticInstance's descriptor shape, but the pipeline owns a dedicated input-layout object created from the triangle-stroke VS signature
    [StructLayout(LayoutKind.Sequential)]
    private struct PrimitiveTriangleStrokeInstance
    {
        public Vector2 AL;
        public Vector2 AR;
        public Vector2 BL;
        public Vector2 BR;
        public Vector4 CLR; // xy = CL, zw = CR
        public uint Col;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StrokeInstance
    {
        // Compact joined-polyline segment. The VS reconstructs neighboring directions/miter joins
        // and expands one instance into the six raster vertices for the segment. Positions are NDC;
        // NdcToPx converts NDC deltas directly to framebuffer pixels
        public Vector2 PrevNdc;
        public Vector2 ANdc;
        public Vector2 BNdc;
        public Vector2 NextNdc;
        public Vector2 NdcToPx;
        public Vector2 WidthsPx; // x = colored half-width, y = shadow half-width (0 when disabled)
        public uint Col;
        public uint ShadowCol;
        public uint Flags; // bit 0 = start cap, bit 1 = end cap
    }

    private const float OneThird = 1f / 3f;
    public const int MaxWorldLineTransforms = 1024;
    // Shared indexed-quad buffer also contains sequential quads for procedural WorldCurve lines.
    // 65k generated lines per curve is far beyond practical tessellation while keeping the one-time
    // index buffer small (~1.5 MiB). Ordinary quad draws consume only the first six indices.
    private const int MaxIndexedWorldCurveLines = 65536;

    // Affine local-to-world transform for GPU-projected Camera/world overlays
    // Stored as a normal row-vector System.Numerics matrix so local * World matches
    // FFXIVClientStructs Matrix4x3.TransformCoordinate semantics
    [StructLayout(LayoutKind.Sequential)]
    [method: MethodImpl(MethodImplOptions.AggressiveInlining)]

    public struct WorldLineTransform(in Matrix4x4 matrix) : IEquatable<WorldLineTransform>
    {
        public Matrix4x4 Matrix = matrix;

        public static WorldLineTransform Identity => new(Matrix4x4.Identity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool Equals(WorldLineTransform other) => Matrix.Equals(other.Matrix);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override readonly bool Equals(object? obj) => obj is WorldLineTransform other && Equals(other);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override readonly int GetHashCode() => Matrix.GetHashCode();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly Vector3 TransformPoint(in Vector3 point) => Vector3.Transform(point, Matrix);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(WorldLineTransform left, WorldLineTransform right) => left.Equals(right);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(WorldLineTransform left, WorldLineTransform right) => !(left == right);
    }

    // Immutable local-space edge cached by high-volume world visualizers
    [StructLayout(LayoutKind.Sequential)]
    [method: MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly struct WorldLineLocalSegment(Vector3 from, Vector3 to)
    {
        public readonly Vector3 From = from;
        public readonly Vector3 To = to;
    }

    // Compact GPU line instance. Endpoints may be world-space (TransformIndex=0 / identity)
    // or collider-local with TransformIndex selecting the packet's local-to-world table
    [StructLayout(LayoutKind.Sequential)]
    [method: MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly struct WorldLineInstance(Vector3 from, Vector3 to, uint color, float thickness = 1f, uint transformIndex = 0u)
    {
        public readonly Vector3 From = from;
        public readonly float Thickness = thickness;
        public readonly Vector3 To = to;
        public readonly uint Col = color;
        public readonly uint TransformIndex = transformIndex;
    }

    public enum WorldCurveKind : uint
    {
        Circle = 1,
        Sphere = 2,
        Cylinder = 3,
        ArcSector = 4
    }

    // Compact procedural world-curve instance. The GPU expands one instance into all requested
    // line segments, then feeds each generated endpoint pair through the same projection/near-plane and screen-space AA path as WorldLineInstance
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct WorldCurveInstance
    {
        public readonly Vector3 Center;
        public readonly float Radius;
        // Generation parameters are precomputed once on the CPU so the procedural VS only needs one
        // sincos per generated line instead of independently evaluating both endpoints:
        // Circle/Sphere: x/y = sin/cos angular step, z = reciprocal segment count.
        // Cylinder: x = local half-height, y/z = sin/cos angular step, w = reciprocal segment count.
        // ArcSector: x = first arc angle, y = angular step, z/w = sin/cos angular step.
        public readonly Vector4 Params;
        public readonly uint Col;
        public readonly float Thickness;
        public readonly uint TransformIndex;
        // low 3 bits = WorldCurveKind, upper bits = base angular segment count
        public readonly uint Packed;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private WorldCurveInstance(Vector3 center, float radius, Vector4 @params, uint color, float thickness, uint transformIndex, WorldCurveKind kind, int segments)
        {
            Center = center;
            Radius = radius;
            Params = @params;
            Col = color;
            Thickness = thickness;
            TransformIndex = transformIndex;
            Packed = (uint)segments * 8u + (uint)kind;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WorldCurveInstance Circle(Vector3 center, float radius, uint color, float thickness, int segments, uint transformIndex = 0u)
        {
            var invSegments = segments > 0 ? 1f / segments : 0f;
            var (sinStep, cosStep) = MathF.SinCos(2f * MathF.PI * invSegments);
            return new(center, radius, new Vector4(sinStep, cosStep, invSegments, 0f), color, thickness, transformIndex, WorldCurveKind.Circle, segments);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WorldCurveInstance Sphere(Vector3 center, float radius, uint color, float thickness, int segments, uint transformIndex = 0u)
        {
            var invSegments = segments > 0 ? 1f / segments : 0f;
            var (sinStep, cosStep) = MathF.SinCos(2f * MathF.PI * invSegments);
            return new(center, radius, new Vector4(sinStep, cosStep, invSegments, 0f), color, thickness, transformIndex, WorldCurveKind.Sphere, segments);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WorldCurveInstance Cylinder(Vector3 center, float radius, float halfHeight, uint color, float thickness, int segments, uint transformIndex = 0u)
        {
            var invSegments = segments > 0 ? 1f / segments : 0f;
            var (sinStep, cosStep) = MathF.SinCos(2f * MathF.PI * invSegments);
            return new(center, radius, new Vector4(halfHeight, sinStep, cosStep, invSegments), color, thickness, transformIndex, WorldCurveKind.Cylinder, segments);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WorldCurveInstance ArcSector(Vector3 center, float radius, Vector2 directionSinCos, Vector2 halfWidthSinCos, uint color, float thickness, int arcSegments, uint transformIndex = 0u)
        {
            // These direction vectors use (sin, cos). Recover the two angles once per curve, then
            // precompute the per-segment rotation so the VS can derive endpoint B from endpoint A.
            var centerAngle = MathF.Atan2(directionSinCos.X, directionSinCos.Y);
            var halfWidth = MathF.Atan2(halfWidthSinCos.X, halfWidthSinCos.Y);
            if (halfWidth < 0f)
            {
                halfWidth += 2f * MathF.PI;
            }
            halfWidth = Math.Min(halfWidth, MathF.PI);
            var step = arcSegments > 0 ? 2f * halfWidth / arcSegments : 0f;
            var (sinStep, cosStep) = MathF.SinCos(step);
            return new(center, radius, new Vector4(centerAngle - halfWidth, step, sinStep, cosStep), color, thickness, transformIndex, WorldCurveKind.ArcSector, arcSegments);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly struct WorldProjectedArrowInstance(Vector3 origin, float length, Vector2 directionXZ, float shaftWidth, float headLength, float headWidth, float projectionHeight, uint color)
    {
        public readonly Vector3 Origin = origin;
        public readonly float Length = length;
        public readonly Vector2 DirectionXZ = directionXZ;
        public readonly Vector2 Widths = new(Math.Max(0f, shaftWidth), Math.Max(0f, headWidth)); // x shaft width, y head width
        public readonly Vector2 HeadProjection = new(Math.Clamp(headLength, 0f, Math.Max(0f, length)), Math.Max(0f, projectionHeight)); // x head length, y +/- projection height
        public readonly uint Col = color;
    }

    public enum WorldProjectedShapeKind : uint
    {
        CircleDonut = 0,
        Rect = 1,
        Cone = 2,
        Capsule = 3,
        ArcCapsule = 4,
        Cross = 5,
        Triangle = 6,
        Sdf = 7,
        Eye3D = 8,
    }

    // World-projected MiniArena primitive. Most kinds reconstruct the visible scene surface and
    // evaluate an X/Z SDF there; Eye3D instead ray-intersects a volumetric analytic lens. BoundsXZ
    // remains an absolute world-space conservative AABB for the shared screen-quad VS path.
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct WorldProjectedShapeInstance
    {
        public readonly Vector3 Origin;
        public readonly float ProjectionHeight;
        public readonly Vector2 BoundsMinXZ;
        public readonly Vector2 BoundsMaxXZ;
        public readonly Vector2 DirectionXZ;
        public readonly Vector2 Aux;
        public readonly Vector4 Params0;
        public readonly Vector4 Params1;
        public readonly uint Col;
        public readonly uint Packed; // low 8 bits kind, bit 8 = outline-only, bit 9 = filled shape with outline, bit 10 = suppress zone wave, bit 11 = inverted gaze
        public readonly float OutlineWidth;
        public readonly uint OutlineCol;
        public readonly Vector2 WaveOriginXZ;

        private WorldProjectedShapeInstance(Vector3 origin, float projectionHeight, Vector2 boundsMinXZ, Vector2 boundsMaxXZ,
            Vector2 directionXZ, Vector2 aux, Vector4 params0, Vector4 params1, uint color, WorldProjectedShapeKind kind, float outlineWidth, uint outlineColor = 0, bool fillWithOutline = false, Vector2 waveOriginXZ = default, bool suppressZoneWave = false, bool invertedGaze = false)
        {
            Origin = origin;
            ProjectionHeight = Math.Max(0f, projectionHeight);
            var pad = new Vector2(Math.Max(0f, outlineWidth) * 0.5f + 0.02f);
            BoundsMinXZ = boundsMinXZ - pad;
            BoundsMaxXZ = boundsMaxXZ + pad;
            DirectionXZ = directionXZ;
            Aux = aux;
            Params0 = params0;
            Params1 = params1;
            Col = color;
            OutlineWidth = Math.Max(0f, outlineWidth);
            OutlineCol = outlineColor;
            WaveOriginXZ = waveOriginXZ;
            Packed = (uint)kind | (OutlineWidth > 0f ? (fillWithOutline ? 0x200u : 0x100u) : 0u) | (suppressZoneWave ? 0x400u : 0u) | (invertedGaze ? 0x800u : 0u);
        }

        public static WorldProjectedShapeInstance Circle(Vector3 center, float radius, uint color, float projectionHeight, float outlineWidth = 0f, float innerRadius = 0f)
        {
            radius = Math.Max(0f, radius);
            innerRadius = Math.Clamp(innerRadius, 0f, radius);
            var centerXZ = center.XZ();
            var r = new Vector2(radius);
            return new(center, projectionHeight, centerXZ - r, centerXZ + r, default, default,
                new Vector4(radius, innerRadius, 0f, 0f), default, color, WorldProjectedShapeKind.CircleDonut, outlineWidth, waveOriginXZ: centerXZ);
        }

        public static WorldProjectedShapeInstance Rect(Vector3 origin, Vector2 directionXZ, float lenFront, float lenBack, float halfWidth, uint color, float projectionHeight, float outlineWidth = 0f)
        {
            var halfLength = 0.5f * Math.Max(0f, lenFront + lenBack);
            var centerShift = 0.5f * (lenFront - lenBack);
            var originXZ = origin.XZ();
            var centerXZ = originXZ + directionXZ * centerShift;
            var center = new Vector3(centerXZ.X, origin.Y, centerXZ.Y);
            var perp = new Vector2(-directionXZ.Y, directionXZ.X);
            var extent = Vector2.Abs(directionXZ) * halfLength + Vector2.Abs(perp) * Math.Max(0f, halfWidth);
            return new(center, projectionHeight, centerXZ - extent, centerXZ + extent, directionXZ, default,
                new Vector4(halfLength, Math.Max(0f, halfWidth), 0f, 0f), default, color, WorldProjectedShapeKind.Rect, outlineWidth, waveOriginXZ: originXZ);
        }

        public static WorldProjectedShapeInstance Cone(Vector3 center, float innerRadius, float outerRadius, Vector2 directionXZ, float halfAngle, uint color, float projectionHeight, float outlineWidth = 0f)
        {
            outerRadius = Math.Max(0f, outerRadius);
            innerRadius = Math.Clamp(innerRadius, 0f, outerRadius);
            halfAngle = Math.Clamp(Math.Abs(halfAngle), 0f, MathF.PI);
            var centerXZ = center.XZ();
            var (sinHalfAngle, cosHalfAngle) = MathF.SinCos(halfAngle);
            var r = new Vector2(outerRadius);
            return new(center, projectionHeight, centerXZ - r, centerXZ + r, directionXZ, new Vector2(sinHalfAngle, cosHalfAngle),
                new Vector4(outerRadius, innerRadius, halfAngle, 0f), default, color, WorldProjectedShapeKind.Cone, outlineWidth, waveOriginXZ: centerXZ);
        }

        public static WorldProjectedShapeInstance Capsule(Vector3 start, Vector2 directionXZ, float radius, float length, uint color, float projectionHeight, float outlineWidth = 0f, bool suppressZoneWave = false)
        {
            radius = Math.Max(0f, radius);
            length = Math.Max(0f, length);
            var halfSegment = 0.5f * length;
            var startXZ = start.XZ();
            var centerXZ = startXZ + directionXZ * halfSegment;
            var center = new Vector3(centerXZ.X, start.Y, centerXZ.Y);
            var endA = centerXZ - directionXZ * halfSegment;
            var endB = centerXZ + directionXZ * halfSegment;
            var r = new Vector2(radius);
            return new(center, projectionHeight, Vector2.Min(endA, endB) - r, Vector2.Max(endA, endB) + r, directionXZ, default,
                new Vector4(halfSegment, radius, 0f, 0f), default, color, WorldProjectedShapeKind.Capsule, outlineWidth,
                waveOriginXZ: startXZ, suppressZoneWave: suppressZoneWave);
        }

        public static WorldProjectedShapeInstance ArcCapsule(Vector3 orbitCenter, Vector2 startDirectionXZ, float orbitRadius, float radius, float angularLength, uint color, float projectionHeight, float outlineWidth = 0f, bool suppressZoneWave = false)
        {
            orbitRadius = Math.Max(0f, orbitRadius);
            radius = Math.Max(0f, radius);
            var (sinSweep, cosSweep) = MathF.SinCos(angularLength);
            var startX = startDirectionXZ.X;
            var startY = startDirectionXZ.Y;
            var endDirectionXZ = new Vector2(startX * cosSweep + startY * sinSweep, startY * cosSweep - startX * sinSweep);
            var centerXZ = orbitCenter.XZ();
            var extent = new Vector2(orbitRadius + radius);
            return new(orbitCenter, projectionHeight, centerXZ - extent, centerXZ + extent, startDirectionXZ, endDirectionXZ,
                new Vector4(orbitRadius, radius, angularLength, 0f), default, color, WorldProjectedShapeKind.ArcCapsule, outlineWidth,
                waveOriginXZ: centerXZ + startDirectionXZ * orbitRadius, suppressZoneWave: suppressZoneWave);
        }

        // Camera-facing analytic 3D eye. The pixel shader interprets this as the intersection of two
        // equal ellipsoids (a biconvex lens), then adds a larger animated mist volume around it.
        // ProjectionHeight is deliberately the conservative world-space bound radius here rather than
        // a terrain receiver band; Eye3D takes a dedicated volumetric path in projected_shape_ps.
        public static WorldProjectedShapeInstance Eye3D(Vector3 center, float halfWidth, float halfHeight, float halfDepth, float mistRadius, uint color, uint borderColor, bool inverted = false)
        {
            halfWidth = Math.Max(0.05f, halfWidth);
            halfHeight = Math.Clamp(halfHeight, 0.05f, halfWidth);
            halfDepth = Math.Max(0.05f, halfDepth);
            mistRadius = Math.Max(0f, mistRadius);
            var centerXZ = center.XZ();
            var boundRadius = Math.Max(Math.Max(halfWidth + mistRadius, halfHeight + mistRadius), halfDepth + mistRadius);
            var e = new Vector2(boundRadius);
            return new(center, boundRadius, centerXZ - e, centerXZ + e, default, default,
                new Vector4(halfWidth, halfHeight, halfDepth, mistRadius), new Vector4(boundRadius, 0f, 0f, 0f),
                color, WorldProjectedShapeKind.Eye3D, 0f, borderColor, waveOriginXZ: centerXZ, invertedGaze: inverted);
        }

        public static WorldProjectedShapeInstance Cross(Vector3 center, Vector2 directionXZ, float range, float halfWidth, uint color, float projectionHeight, float outlineWidth = 0f)
        {
            range = Math.Max(0f, range);
            halfWidth = Math.Max(0f, halfWidth);
            var centerXZ = center.XZ();
            var e = new Vector2(Math.Max(range, halfWidth));
            return new(center, projectionHeight, centerXZ - e, centerXZ + e, directionXZ, default,
                new Vector4(range, halfWidth, 0f, 0f), default, color, WorldProjectedShapeKind.Cross, outlineWidth, waveOriginXZ: centerXZ);
        }

        public static WorldProjectedShapeInstance Triangle(Vector3 a, Vector3 b, Vector3 c, uint color, float projectionHeight, float outlineWidth = 0f)
        {
            var center = (a + b + c) * OneThird;
            var centerXZ = center.XZ();
            var aXZ = a.XZ();
            var bXZ = b.XZ();
            var cXZ = c.XZ();
            var aRel = aXZ - centerXZ;
            var bRel = bXZ - centerXZ;
            var cRel = cXZ - centerXZ;
            var min = Vector2.Min(aXZ, Vector2.Min(bXZ, cXZ));
            var max = Vector2.Max(aXZ, Vector2.Max(bXZ, cXZ));
            return new(center, projectionHeight, min, max, aRel, bRel, new Vector4(cRel.X, cRel.Y, 0f, 0f), default, color, WorldProjectedShapeKind.Triangle, outlineWidth, waveOriginXZ: aXZ);
        }

        // Dedicated actor marker primitive. PosRot is kept intact until this point so its real world Y
        // becomes the terrain-projection origin; W supplies facing while X/Z supply the footprint center.
        // This lets actor markers use a much smaller receiver/bounds height than generic arena-projected
        // triangles without losing grounded actors on floors whose authored reference Y differs locally.
        public static WorldProjectedShapeInstance ActorTriangle(Vector4 posRot, float scale, uint fillColor, uint outlineColor, float projectionHeight, float outlineWidth)
        {
            scale = Math.Max(0f, scale);
            var (sin, cos) = MathF.SinCos(posRot.W);
            var directionXZ = new Vector2(sin, cos);
            var orthoR = new Vector2(-cos, sin);
            var centerXZ = new Vector2(posRot.X, posRot.Z);
            var aXZ = centerXZ + directionXZ * (scale * 0.7f);
            var backXZ = centerXZ - directionXZ * (scale * 0.35f);
            var sideXZ = orthoR * (scale * 0.433f);
            var bXZ = backXZ + sideXZ;
            var cXZ = backXZ - sideXZ;
            var min = Vector2.Min(aXZ, Vector2.Min(bXZ, cXZ));
            var max = Vector2.Max(aXZ, Vector2.Max(bXZ, cXZ));
            var height = Math.Max(0f, projectionHeight);
            return new(new Vector3(posRot.X, posRot.Y, posRot.Z), height, min, max, aXZ - centerXZ, bXZ - centerXZ,
                new Vector4(cXZ.X - centerXZ.X, cXZ.Y - centerXZ.Y, 0f, 0f), new Vector4(height, 0f, 0f, 0f), fillColor, WorldProjectedShapeKind.Triangle, outlineWidth, outlineColor, fillWithOutline: true, suppressZoneWave: true);
        }

        // One projected triangle instance containing both fill and outline. This is primarily used by
        // actor markers so scene-depth reconstruction, character classification and arena clipping are evaluated once
        public static WorldProjectedShapeInstance TriangleFilledOutlined(Vector3 a, Vector3 b, Vector3 c, uint fillColor, uint outlineColor, float projectionHeight, float outlineWidth, float boundsProjectionHeight = 0f)
        {
            var center = (a + b + c) * OneThird;
            var centerXZ = center.XZ();
            var aXZ = a.XZ();
            var bXZ = b.XZ();
            var cXZ = c.XZ();
            var aRel = aXZ - centerXZ;
            var bRel = bXZ - centerXZ;
            var cRel = cXZ - centerXZ;
            var min = Vector2.Min(aXZ, Vector2.Min(bXZ, cXZ));
            var max = Vector2.Max(aXZ, Vector2.Max(bXZ, cXZ));
            var conservativeHeight = Math.Max(projectionHeight, boundsProjectionHeight);
            return new(center, projectionHeight, min, max, aRel, bRel,
                new Vector4(cRel.X, cRel.Y, 0f, 0f), new Vector4(conservativeHeight, 0f, 0f, 0f), fillColor, WorldProjectedShapeKind.Triangle, outlineWidth, outlineColor, fillWithOutline: true, suppressZoneWave: true);
        }

        public static WorldProjectedShapeInstance Sdf(Vector3 referenceOrigin, Vector2 boundsMinXZ, Vector2 boundsMaxXZ, uint color, float projectionHeight, float outlineWidth = 0f)
            => new(referenceOrigin, projectionHeight, boundsMinXZ, boundsMaxXZ, default, default, default, default, color, WorldProjectedShapeKind.Sdf, outlineWidth, waveOriginXZ: referenceOrigin.XZ());

        private WorldProjectedShapeInstance(in WorldProjectedShapeInstance source, Vector4 params1, uint packed, Vector3 origin, float projectionHeight)
        {
            Origin = origin;
            ProjectionHeight = projectionHeight;
            BoundsMinXZ = source.BoundsMinXZ;
            BoundsMaxXZ = source.BoundsMaxXZ;
            DirectionXZ = source.DirectionXZ;
            Aux = source.Aux;
            Params0 = source.Params0;
            Params1 = params1;
            Col = source.Col;
            Packed = packed;
            OutlineWidth = source.OutlineWidth;
            OutlineCol = source.OutlineCol;
            WaveOriginXZ = source.WaveOriginXZ;
        }

        // Reuse a terrain footprint on another physical floor without changing its X/Z geometry,
        // padding or style. Eye3D has an authoritative height and does not use this operation.
        public WorldProjectedShapeInstance WithProjectionLayer(float y, float projectionHeight, float holeFillRadius)
        {
            var height = Math.Max(0f, projectionHeight);
            var params1 = Params1;
            if ((Packed & 0xFFu) == (uint)WorldProjectedShapeKind.Triangle)
            {
                params1.X = height; // the triangle's conservative vertical bound follows this floor too
            }
            params1.Y = Math.Clamp(holeFillRadius, 0f, 2f);
            return new(this, params1, Packed, new Vector3(Origin.X, y, Origin.Z), height);
        }

        // Params1.y carries the optional world-space closing radius without growing the instance or input layout. ProjectionHeight == 0 selects the authored reference plane.
        public WorldProjectedShapeInstance WithHoleFillRadius(float holeFillRadius)
        {
            var params1 = Params1;
            params1.Y = Math.Clamp(holeFillRadius, 0f, 2f);
            return new(this, params1, Packed, Origin, ProjectionHeight);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WorldProjectedSdfConstants
    {
        public Vector4 ShapeSdfMap;
        public Vector4 ArenaSdfMap;
        public Vector4 Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ZoneWaveConstants
    {
        public Vector4 Params; // x = elapsed seconds; remaining lanes reserved for future tuning
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WorldOverlayConstants
    {
        public Vector4 RiskColor; // straight-alpha color, with fade/intensity included in alpha
        public Vector4 RiskParams; // xy = framebuffer size, z = pulse phase, w reserved
    }

    private struct WorldProjectedSdfBinding
    {
        public ID3D11ShaderResourceView* View;
        // xy = world-space padded-domain minimum, zw = reciprocal world-space span.
        public Vector4 Map;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WorldLineConstants
    {
        public Matrix4x4 ViewProj;
        public Matrix4x4 InvViewProj;
        public Vector4 NearPlane;
        public Vector4 Viewport; // x/y framebuffer dimensions, z logical->framebuffer pixel scale
        // xy maps framebuffer pixels to scene-depth texels; zw maps framebuffer pixels to NDC.
        // Supplying these once per packet removes uniform divisions from every world-space pixel/vertex.
        public Vector4 RasterScale;
        public Vector4 SceneDepthParams; // xy scene depth actual dimensions, z line-occlusion tolerance in world units, w = scene depth available
        public Vector4 SceneInfoParams; // x = character-classification texture available, y = near-black character threshold
    }

    // Prefix-compatible with D3D11_SHADER_RESOURCE_VIEW_DESC for a Texture2D view. TerraFX exposes
    // the native anonymous union through generated nested types; this compact descriptor keeps the
    // callsite independent of those generated union member names.
    [StructLayout(LayoutKind.Sequential)]
    private struct Texture2DShaderResourceViewDesc
    {
        public DXGI_FORMAT Format;
        public D3D_SRV_DIMENSION ViewDimension;
        public uint MostDetailedMip;
        public uint MipLevels;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TextInstance
    {
        // One glyph quad. RectNdc = (minX, minY, maxX, maxY), UvRect = (u0, v0, u1, v1).
        // The VS expands this to the same six triangle-list vertices as the other indexed-quad paths.
        public Vector4 RectNdc;
        public Vector4 UvRect;
        public uint Col;
        public uint OutlineCol;
        public float OutlineWidthPx;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WorldTextInstance
    {
        // Fixed-screen-size glyph quad anchored at a true world-space point. RectPx stores framebuffer-
        // pixel offsets from the projected anchor; the world-text VS applies those offsets in clip space
        // while preserving the anchor depth for scene-depth occlusion in the pixel shader.
        public Vector3 Center;
        public float Reserved;
        public Vector4 RectPx;
        public Vector4 UvRect;
        public uint Col;
        public uint OutlineCol;
        public float OutlineWidthPx;
    }

    // Immutable metrics loaded once from the embedded compiled MSDF metadata. Plane bounds are in em
    // units with a bottom-up Y axis; UVs are normalized to Direct3D's top-left texture convention
    private readonly struct ArenaFontGlyph(float advance, Vector4 planeBounds, Vector4 uvRect, bool hasQuad)
    {
        public readonly float Advance = advance;
        public readonly Vector4 PlaneBounds = planeBounds; // left, bottom, right, top in em
        public readonly Vector4 UvRect = uvRect;      // u0, v0, u1, v1, top-left texture origin
        public readonly bool HasQuad = hasQuad;
    }

    private readonly struct ArenaFontMetrics(float lineHeight, float ascender, float descender)
    {
        public readonly float LineHeight = lineHeight;
        public readonly float Ascender = ascender;
        public readonly float Descender = descender;
    }

    // Fixed-layout v2 metadata records used by arena_font_msdf.bin. These structs are deliberately
    // 4-byte packed and contain no references so the embedded byte payload can be viewed directly with
    // MemoryMarshal.Cast<byte, T>() instead of decoding individual fields with BinaryReader.
    private const uint ArenaFontBinaryMagic = 0x46534D42u; // bytes: B M S F
    private const uint ArenaFontBinaryVersion = 2u;
    private const uint ArenaFontBinaryAtlasTypeMsdf = 1u;
    private const uint ArenaFontVariantText = 1u;
    private const uint ArenaFontVariantIcons = 2u;
    private const uint ArenaFontGlyphHasQuad = 1u;
    private const int ArenaFontBinaryHeaderSize = 40;
    private const int ArenaFontBinaryVariantSize = 44;
    private const int ArenaFontBinaryGlyphSize = 44;
    private const int ArenaFontBinaryKerningSize = 12;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ArenaFontBinaryHeader
    {
        public uint Magic;
        public uint Version;
        public uint AtlasType;
        public uint YOrigin;
        public float DistanceRange;
        public float DistanceRangeMiddle;
        public float Size;
        public int Width;
        public int Height;
        public int VariantCount;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ArenaFontBinaryVariant
    {
        public uint Kind;
        public float EmSize;
        public float LineHeight;
        public float Ascender;
        public float Descender;
        public float UnderlineY;
        public float UnderlineThickness;
        public int GlyphOffset;
        public int GlyphCount;
        public int KerningOffset;
        public int KerningCount;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ArenaFontBinaryGlyph
    {
        public uint Unicode;
        public float Advance;
        public float PlaneLeft;
        public float PlaneBottom;
        public float PlaneRight;
        public float PlaneTop;
        public float U0;
        public float V0;
        public float U1;
        public float V1;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ArenaFontBinaryKerning
    {
        public uint Unicode1;
        public uint Unicode2;
        public float Advance;
    }

    private sealed unsafe class ArenaSdfResource
    {
        public ID3D11ShaderResourceView* View;
        public float MinX;
        public float MinZ;
        public float SpanX;
        public float SpanZ;
        public float InvSpanX;
        public float InvSpanZ;
        public int Width;
        public int Height;
        public int ByteSize;
        public long LastUse;
        // Frame in which this resource was first published. Progressive refinement only starts after
        // the polygon survives into a later frame, so one-frame dynamic AOEs/bounds do not flood the worker.
        public int CreatedFrame = -1;
    }

    // CPU-side SDF payload produced by the background worker. It intentionally contains no D3D
    // objects so expensive polygon sampling can run independently from the immediate-context thread.
    private sealed class SdfCpuData
    {
        public required ushort[] Packed;
        public int TotalSampleCount;
        public int Width;
        public int Height;
        public int MipLevels;
        public float MinX;
        public float MinZ;
        public float SpanX;
        public float SpanZ;

        public void ReturnPacked()
        {
            var packed = Packed;
            Packed = null!;
            if (packed != null)
            {
                ArrayPool<ushort>.Shared.Return(packed, clearArray: false);
            }
        }
    }

    private sealed class CustomSdfBuildRequest(RelSimplifiedComplexPolygon polygon, int longResolution, int generation, bool arenaCache)
    {
        public readonly RelSimplifiedComplexPolygon Polygon = polygon;
        public readonly int LongResolution = longResolution;
        public readonly int Generation = generation;
        // Both arena and custom SDFs share one CPU worker so a changing arena cannot compete with
        // changing mechanics for an entire second ThreadPool core. GPU publication remains cache-specific.
        public readonly bool ArenaCache = arenaCache;
    }

    private sealed class CompletedCustomSdfBuild(CustomSdfBuildRequest request, SdfCpuData data)
    {
        public readonly CustomSdfBuildRequest Request = request;
        public readonly SdfCpuData Data = data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct OutlineSdfConstants
    {
        // uv.x = dot(float3(SV_POSITION.xy, 1), UvRow0.xyz)
        // uv.y = dot(float3(SV_POSITION.xy, 1), UvRow1.xyz)
        // UvRow1.w converts arena-local SDF world units to framebuffer pixels.
        public Vector4 UvRow0;
        public Vector4 UvRow1;
        // xy converts distance outside the finite UV domain back to framebuffer pixels.
        // This is invariant for a binding and avoids two length/reciprocal pairs per SDF sample.
        public Vector4 OutsideScale;
        // xy/zw are the explicit SampleGrad x/y gradients, including the stable -0.5 LOD bias.
        public Vector4 MipGrad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AnalyticInstance
    {
        // One generic analytic instance. The VS emits an axis-aligned bounding quad; the PS evaluates
        // the actual shape in screen-pixel space. Params.W is the shape kind (0 circle/donut, 1 rect, 2 cone, 3 capsule, 4 arc capsule, 5 cross, 6 eye/lens)
        public Vector2 CenterNdc;
        public Vector2 ExtentNdc;
        public Vector2 ExtentPx;
        public Vector2 DirectionScreen;
        public Vector4 Params;
        public uint Col;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct OutlineInstance
    {
        public Vector2 CenterNdc;
        public Vector2 ExtentNdc;
        public Vector2 ExtentPx;
        public Vector2 DirectionScreen;
        public Vector4 Params;
        // Extra per-shape payload: cone = (sinHalfAngle, halfAngle), arc capsule = precomputed
        // end direction, triangle = (third vertex Y, 0). Other analytic outline kinds leave it zero.
        public Vector2 Extra;
        public Vector2 WidthsPx; // x = colored-line half-width, y = shadow half-width
        public uint Col;
        public uint ShadowCol;
    }

    private enum SegmentKind : byte
    {
        Mesh,
        PrimitiveMesh,
        PrimitiveTriangleStroke,
        Stroke,
        WorldLine,
        WorldCurve,
        WorldProjectedArrow,
        WorldProjectedShape,
        Analytic,
        ScreenAnalytic,
        AnalyticOutline,
        AnalyticOutlineUnclipped,
        CustomSdfFill,
        CustomSdfOutline,
        ArenaSdfOutline,
        AnalyticClipEdgeOverlay,
        CustomClipEdgeOverlay,
        Text,
        WorldText,
        Sprite
    }

    private struct DrawSegment
    {
        public SegmentKind Kind;
        public int Start;
        public int Count;
        // Index into BatchPacket.CustomSdfs for segments that sample a custom polygon SDF
        // Ordinary segments leave this at -1
        public int CustomSdfBinding;
        // Index into BatchPacket.Sprites for textured screen quads; ordinary segments leave this at -1.
        public int SpriteBinding;
    }

    private struct CustomSdfBinding
    {
        public ID3D11ShaderResourceView* View;
        public OutlineSdfConstants Constants;
    }

    private struct SpriteBinding
    {
        public ID3D11ShaderResourceView* View;
    }

    // Clipped outlines are drawn normally in submission order, then only the arena-generated
    // clipping edge is replayed once at EndArena. This lets that edge win over the arena border
    // without moving the geometry or promoting the whole outline above later arena content
    private struct DeferredOutlineOverlay
    {
        public OutlineInstance Instance;
        public SegmentKind Kind;
        public ID3D11ShaderResourceView* ArenaSdfView;
        public OutlineSdfConstants ArenaSdfConstants;
        public ID3D11ShaderResourceView* CustomSdfView;
        public OutlineSdfConstants CustomSdfConstants;
        public Vector2 ClipOffset;
        public Vector2 ClipScale;
        public int FramebufferWidth;
        public int FramebufferHeight;
    }

    private sealed class BatchPacket
    {
        public MeshVertex[]? MeshVertices;
        public int MeshVertexCount;
        public int ArenaSdfMaskOutlineStart = -1;
        public PrimitiveTriangleStrokeInstance[]? PrimitiveTriangleStrokes;
        public int PrimitiveTriangleStrokeCount;
        public StrokeInstance[]? StrokeInstances;
        public int StrokeInstanceCount;
        public WorldLineInstance[]? WorldLines;
        public int WorldLineCount;
        public WorldCurveInstance[]? WorldCurves;
        public int WorldCurveCount;
        public WorldProjectedArrowInstance[]? WorldProjectedArrows;
        public int WorldProjectedArrowCount;
        public WorldProjectedShapeInstance[]? WorldProjectedShapes;
        public int WorldProjectedShapeCount;
        public WorldProjectedSdfBinding[]? WorldProjectedSdfs;
        public int WorldProjectedSdfCount;
        public WorldLineTransform[]? WorldLineTransforms;
        public int WorldLineTransformCount;
        public WorldLineConstants WorldLineConstants;
        public ID3D11ShaderResourceView* SceneDepthView;
        public ID3D11ShaderResourceView* SceneInfoView;
        public AnalyticInstance[]? Analytics;
        public int AnalyticCount;
        public OutlineInstance[]? Outlines;
        public int OutlineCount;
        public TextInstance[]? TextInstances;
        public int TextInstanceCount;
        public WorldTextInstance[]? WorldTextInstances;
        public int WorldTextInstanceCount;
        public SpriteBinding[]? Sprites;
        public int SpriteCount;
        public ID3D11ShaderResourceView* ArenaSdfView;
        public OutlineSdfConstants OutlineSdfConstants;
        public CustomSdfBinding[]? CustomSdfs;
        public int CustomSdfCount;
        public bool NeedsStencil;
        public bool UsesZoneWave;
        // True when any submitted segment explicitly switches away from the inherited depth/stencil state.
        // Computed while building so the render callback does not rescan the ordered segment list.
        public bool ModifiesDepthState;
        public long StencilKey;
        public DrawSegment[]? Segments;
        public int SegmentCount;
        public Vector2 ClipOffset;
        public Vector2 ClipScale;
        public int FramebufferWidth;
        public int FramebufferHeight;
        // Relative byte offsets in the shared dynamic upload buffer are finalized when the packet is
        // assembled, keeping the render callback focused on mapping/copying/drawing.
        public int UploadBytes;
        public uint MeshOffsetBytes;
        public uint PrimitiveTriangleStrokeOffsetBytes;
        public uint StrokeOffsetBytes;
        public uint WorldLineOffsetBytes;
        public uint WorldCurveOffsetBytes;
        public uint WorldProjectedArrowOffsetBytes;
        public uint WorldProjectedShapeOffsetBytes;
        public uint AnalyticOffsetBytes;
        public uint OutlineOffsetBytes;
        public uint TextOffsetBytes;
        public uint WorldTextOffsetBytes;
        public int SubmitFrame;
        // Camera/world packets render into the texture presented by WorldOverlayNode instead of the
        // composited swapchain. A separate marker packet resolves that texture once per frame.
        public bool WorldOverlayTarget;
        public bool IsWorldOverlayPresent;
        public Vector4 ScreenRiskColor;
        public float ScreenRiskPhase;
        // Deferred clipping-edge replay is correctness-sensitive: it must land after and obscure
        // the arena border. Give these packets a fresh dynamic-buffer backing allocation instead of sharing the same-frame NO_OVERWRITE ring with the border packet
        public bool IsDeferredOverlay;
    }

    private static readonly ImDrawCallback DrawCallback = RenderBatchCallback;
    // DX11 objects below are process/game-owned COM resources used from the deferred ImGui render callback.
    // Hot reload can call Shutdown while a callback from the previous UI frame is still executing, so
    // teardown must be mutually exclusive with callback execution. Lock ordering is always _rendererLock -> PendingPackets when both are needed.
    private static readonly Lock _rendererLock = new();
    private static volatile bool _shutDown = true;
    private static bool _isInitialized;
    private static readonly Dictionary<nint, BatchPacket> PendingPackets = [];
    private static readonly Stack<BatchPacket> BatchPacketPool = new(16);

    // Arena shapes are considered immutable: replacement creates a new polygon object, so reference identity is
    // both the cache key and the invalidation/version rule
    private static readonly Dictionary<RelSimplifiedComplexPolygon, ArenaSdfResource> ArenaSdfCache = [with(ReferenceEqualityComparer.Instance)];
    // Custom polygons are immutable by convention too; reference identity avoids structural hashing and
    // makes cache invalidation identical to arena-shape replacement. Adaptive resolutions make an entry
    // count alone a poor memory limit, so both caches use byte budgets with a generous entry-count guard
    private const long ArenaSdfCacheBudgetBytes = 8L * 1024 * 1024;
    private const long CustomSdfCacheBudgetBytes = 12L * 1024 * 1024;
    private const int MaxCachedArenaSdfs = 16;
    private const int MaxCachedCustomSdfs = 64;
    private const float TargetSdfPixelsPerTexel = 0.5f;
    private const int MinSdfLongResolution = 64;
    // A new custom polygon gets this tiny exact-distance preview synchronously. A square 32px SDF
    // evaluates only 1365 samples including its complete mip chain, versus ~1.4M at 1024px.
    // Refinement is deferred until the same polygon survives into a later frame.
    private const int CustomSdfPreviewLongResolution = 128;
    // Arena/stencil bounds use the same tiny first-frame exact map. Unlike an async-only miss this
    // guarantees clipping/background primitives always have a valid SDF, even if the bounds object
    // is rebuilt every frame. Persistent bounds refine in the background.
    private const int ArenaSdfPreviewLongResolution = 128;
    private const int MaxSdfResolution = 1024;
    private const int SdfResolutionAlignment = 16;
    private static readonly Dictionary<RelSimplifiedComplexPolygon, ArenaSdfResource> CustomSdfCache = [with(ReferenceEqualityComparer.Instance)];

    // Custom SDF sampling is CPU-heavy and can be safely generated off-thread because polygons are
    // immutable by renderer convention. A single background worker avoids turning a burst of new
    // mechanics into competing ThreadPool jobs. Texture/SRV creation remains on the render thread.
    private static readonly Lock _customSdfBuildLock = new();
    private static readonly Queue<CustomSdfBuildRequest> _customSdfBuildQueue = [];
    private static readonly Queue<CompletedCustomSdfBuild> _completedCustomSdfBuildQueue = [];
    private static readonly Queue<CompletedCustomSdfBuild> _completedArenaSdfBuildQueue = [];
    private static int _completedCustomSdfCount;
    private static int _completedArenaSdfCount;
    private static WorldOverlayConstants _lastWorldOverlayConstants;
    private static bool _worldOverlayConstantsValid;
    private static bool _worldLineTransformIdentityUploaded;
    private static readonly HashSet<RelSimplifiedComplexPolygon> _pendingCustomSdfBuilds = [with(ReferenceEqualityComparer.Instance)];
    private static readonly HashSet<RelSimplifiedComplexPolygon> _pendingArenaSdfBuilds = [with(ReferenceEqualityComparer.Instance)];
    private const int MaxPendingCustomSdfBuilds = 64;
    private static bool _customSdfWorkerRunning;
    private static int _customSdfBuildGeneration;

    // Byte totals only change on create/upgrade/evict. Keep them incrementally instead of scanning
    // every cache entry on every SDF lookup in the steady-state render path
    private static long _arenaSdfCacheBytes;
    private static long _customSdfCacheBytes;
    private static long _arenaSdfUseCounter;
    private static long _nextPacketId;
    private static long _nextArenaStencilKey;
    private static long _renderedStencilKey;
    private static int _submitFrame = -1;

    private static ID3D11Device* _device;
    private static ID3D11DeviceContext* _context;

    private static ID3D11VertexShader* _meshVertexShader;
    private static ID3D11PixelShader* _meshPixelShader;
    private static ID3D11InputLayout* _meshInputLayout;

    // Compact instanced triangle-stroke pipeline for the hot actor marker outline path.
    private static ID3D11VertexShader* _primitiveTriangleStrokeVertexShader;
    private static ID3D11InputLayout* _primitiveTriangleStrokeInputLayout;

    private static ID3D11VertexShader* _strokeVertexShader;
    private static ID3D11PixelShader* _strokePixelShader;
    private static ID3D11InputLayout* _strokeInputLayout;

    private static ID3D11VertexShader* _worldLineVertexShader;
    private static ID3D11InputLayout* _worldLineInputLayout;
    private static ID3D11VertexShader* _worldCurveVertexShader;
    private static ID3D11InputLayout* _worldCurveInputLayout;
    private static ID3D11VertexShader* _worldProjectedArrowVertexShader;
    private static ID3D11PixelShader* _worldProjectedArrowPixelShader;
    private static ID3D11InputLayout* _worldProjectedArrowInputLayout;
    private static ID3D11VertexShader* _worldProjectedShapeVertexShader;
    private static ID3D11PixelShader* _worldProjectedShapePixelShader;
    private static ID3D11InputLayout* _worldProjectedShapeInputLayout;
    private static ID3D11VertexShader* _worldOverlayVertexShader;
    private static ID3D11PixelShader* _worldOverlayPixelShader;
    private static ID3D11Buffer* _worldOverlayConstantBuffer;
    private static ID3D11Buffer* _worldProjectedSdfConstantBuffer;
    private static ID3D11Buffer* _worldLineConstantBuffer;
    private static ID3D11Buffer* _worldLineTransformBuffer;
    private static ID3D11ShaderResourceView* _sceneDepthView;
    private static nint _sceneDepthTextureIdentity;
    private static ID3D11ShaderResourceView* _sceneInfoView;
    private static nint _sceneInfoViewIdentity;
    private static ID3D11Texture2D* _worldOverlayBaseTexture;
    private static ID3D11RenderTargetView* _worldOverlayBaseRenderTarget;
    private static ID3D11ShaderResourceView* _worldOverlayBaseView;
    private static ID3D11Texture2D* _worldOverlayOutputTexture;
    private static ID3D11RenderTargetView* _worldOverlayOutputRenderTarget;
    private static ID3D11ShaderResourceView* _worldOverlayOutputView;
    private static WorldOverlayNode? _worldOverlayNode;
    // Backing textures are capacity-sized rather than exact framebuffer-sized. Keeping the largest
    // recent allocation avoids feeding FFXIV/D3D11 a new pair of full-screen textures on every resize.
    private static int _worldOverlayCapacityWidth;
    private static int _worldOverlayCapacityHeight;
    private static int _worldOverlayBaseFrame = -1;
    private static bool _worldOverlayLastSucceeded;

    // Full-screen overlay targets are expensive and native Texture destruction can be delayed. During
    // an interactive window resize, wait until the requested framebuffer size has remained unchanged
    // for several submitted frames before allocating another pair of full-screen targets. While the
    // size is unstable, world packets use their existing non-overlay fallback path.
    private const int WorldOverlayResizeStableFrames = 6;
    private const int WorldOverlayCapacityAlignment = 256;
    private static int _worldOverlayPendingWidth;
    private static int _worldOverlayPendingHeight;
    private static int _worldOverlayPendingStableFrames;
    private static int _worldOverlayPendingLastSubmitFrame = -1;

    // Stable world-render settings. Scene depth hides line/curve pixels behind world geometry. Native
    // UI ordering is handled structurally by WorldOverlayNode's background layer, never inferred from
    // the already-composited backbuffer (whose alpha also contains world particle billboards).
    private const float WorldSceneOcclusionTolerance = 0.05f;
    private const float WorldSceneCharacterMaskThreshold = 0.05f;
    public static bool WorldSceneDepthAvailable => _sceneDepthView != null;
    public static bool WorldNativeUiLayerAvailable => _worldOverlayLastSucceeded && _worldOverlayNode != null;

    private static ID3D11VertexShader* _analyticVertexShader;
    private static ID3D11PixelShader* _analyticPixelShader;
    private static ID3D11InputLayout* _analyticInputLayout;

    private static ID3D11VertexShader* _textVertexShader;
    private static ID3D11PixelShader* _textPixelShader;
    private static ID3D11PixelShader* _spritePixelShader;
    private static ID3D11InputLayout* _textInputLayout;
    private static ID3D11VertexShader* _worldTextVertexShader;
    private static ID3D11PixelShader* _worldTextPixelShader;
    private static ID3D11InputLayout* _worldTextInputLayout;
    // Arena text is completely independent of ImGui's dynamic font atlas. The immutable MSDF
    // texture and metrics are embedded alongside the compiled shaders and owned by this renderer.
    private static ID3D11ShaderResourceView* _arenaFontAtlasView;
    private static Dictionary<uint, ArenaFontGlyph>? _arenaTextGlyphs;
    private static Dictionary<uint, ArenaFontGlyph>? _arenaIconGlyphs;
    private static Dictionary<ulong, float>? _arenaTextKerning;
    private static ArenaFontMetrics _arenaTextMetrics;
    private static ArenaFontMetrics _arenaIconMetrics;

    private static ID3D11VertexShader* _outlineShapeVertexShader;
    private static ID3D11PixelShader* _outlineShapePixelShader;
    private static ID3D11PixelShader* _outlineUnclippedPixelShader;
    private static ID3D11PixelShader* _customOutlinePixelShader;
    private static ID3D11PixelShader* _arenaSdfOutlinePixelShader;
    private static ID3D11PixelShader* _arenaSdfStencilPixelShader;
    private static ID3D11PixelShader* _customSdfFillPixelShader;
    private static ID3D11PixelShader* _outlineClipEdgePixelShader;
    private static ID3D11PixelShader* _customClipEdgePixelShader;
    private static ID3D11InputLayout* _outlineShapeInputLayout;

    private static ID3D11DepthStencilState* _stencilWriteState;
    private static ID3D11DepthStencilState* _stencilTestState;
    private static ID3D11DepthStencilState* _stencilDisabledState;
    private static ID3D11DepthStencilView* _stencilView;
    private static ID3D11SamplerState* _arenaSdfSampler;
    private static ID3D11Buffer* _outlineSdfConstantBuffer;
    private static ID3D11Buffer* _customSdfConstantBuffer;
    private static ID3D11Buffer* _zoneWaveConstantBuffer;
    private static readonly long ZoneWaveEpoch = Stopwatch.GetTimestamp();

    // Retryable resource creation can fail every frame while the device is under pressure. Log the first
    // failure immediately, then at most once every five seconds until the resource recovers.
    private static readonly long D3D11RetryFailureLogIntervalTicks = 5L * Stopwatch.Frequency;
    private static long _lastQuadIndexBufferFailureLogTimestamp;
    private static long _lastStencilTargetFailureLogTimestamp;
    private static long _lastUploadVertexBufferFailureLogTimestamp;
    private static long _lastWorldOverlayFailureLogTimestamp;
    private static long _lastSceneDepthViewFailureLogTimestamp;
    // Shared immutable 0,1,2 / 0,2,3 quad indices. Stroke/world-line/analytic/outline/text VS paths only need four unique corners
    private static ID3D11Buffer* _quadIndexBuffer;
    private static int _stencilWidth;
    private static int _stencilHeight;

    // All transient geometry/instance payloads share one dynamic D3D11 vertex buffer. Input layouts select the interpretation at bind time; packet-relative stream offsets are computed once during packet assembly and only rebased when uploaded
    private static ID3D11Buffer* _uploadVertexBuffer;
    private static int _uploadVertexCapacityBytes;
    private static int _uploadRenderFrame = -1;
    private static int _uploadCursorBytes;
    private static uint _uploadMeshOffsetBytes;
    private static uint _uploadPrimitiveTriangleStrokeOffsetBytes;
    private static uint _uploadStrokeOffsetBytes;
    private static uint _uploadWorldLineOffsetBytes;
    private static uint _uploadWorldCurveOffsetBytes;
    private static uint _uploadWorldProjectedArrowOffsetBytes;
    private static uint _uploadWorldProjectedShapeOffsetBytes;
    private static uint _uploadAnalyticOffsetBytes;
    private static uint _uploadOutlineOffsetBytes;
    private static uint _uploadTextOffsetBytes;
    private static uint _uploadWorldTextOffsetBytes;

    private static OutlineSdfConstants _lastOutlineSdfConstants;
    private static OutlineSdfConstants _lastCustomSdfConstants;
    private static WorldProjectedSdfConstants _lastWorldProjectedSdfConstants;
    private static WorldLineConstants _lastUploadedWorldLineConstants;
    private static bool _outlineSdfConstantsValid;
    private static bool _customSdfConstantsValid;
    private static bool _worldProjectedSdfConstantsValid;
    private static bool _uploadedWorldLineConstantsValid;
    private static int _zoneWaveUploadFrame = -1;

    // Current arena/run build state
    private static MeshVertex[]? _buildMeshVertices;
    private static int _buildMeshVertexCount;
    private static int _buildArenaSdfMaskOutlineStart = -1;
    private static PrimitiveTriangleStrokeInstance[]? _buildPrimitiveTriangleStrokes;
    private static int _buildPrimitiveTriangleStrokeCount;
    private static StrokeInstance[]? _buildStrokeInstances;
    private static int _buildStrokeInstanceCount;
    private static WorldLineInstance[]? _buildWorldLines;
    private static int _buildWorldLineCount;
    private static WorldCurveInstance[]? _buildWorldCurves;
    private static int _buildWorldCurveCount;
    private static WorldProjectedArrowInstance[]? _buildWorldProjectedArrows;
    private static int _buildWorldProjectedArrowCount;
    private static WorldProjectedShapeInstance[]? _buildWorldProjectedShapes;
    private static int _buildWorldProjectedShapeCount;
    private static WorldProjectedSdfBinding[]? _buildWorldProjectedSdfs;
    private static int _buildWorldProjectedSdfCount;
    private static WorldLineTransform[]? _buildWorldLineTransforms;
    private static int _buildWorldLineTransformCount;
    private static WorldLineConstants _buildWorldLineConstants;
    private static bool _buildWorldLineConstantsValid;
    private static Matrix4x4 _buildWorldLineViewProj;
    private static Matrix4x4 _buildWorldLineInvViewProj;
    private static Vector4 _buildWorldLineNearPlane;
    private static Vector2 _buildWorldSceneDepthSize;
    private static bool _buildWorldSceneDepthAvailable;
    private static bool _buildWorldSceneInfoAvailable;
    private static bool _buildWorldLineConfigured;
    private static AnalyticInstance[]? _buildAnalytics;
    private static int _buildAnalyticCount;
    private static OutlineInstance[]? _buildOutlines;
    private static int _buildOutlineCount;
    private static TextInstance[]? _buildTextInstances;
    private static int _buildTextInstanceCount;
    private static WorldTextInstance[]? _buildWorldTextInstances;
    private static int _buildWorldTextInstanceCount;
    private static SpriteBinding[]? _buildSprites;
    private static int _buildSpriteCount;
    private static bool _buildNeedsStencil;
    private static bool _buildUsesZoneWave;
    private static bool _buildModifiesDepthState;
    private static long _arenaStencilKey;
    private static bool _arenaStencilMaskQueued;
    private static DrawSegment[]? _buildSegments;
    private static int _buildSegmentCount;
    // ImDrawList-style path replacement. Points remain arena-local until PathStroke so arcs and lines share the same distance-based AA stroke path as AddLine/AddPolygon
    private static readonly List<WDir> BuildPath = [with(128)];
    private const float PathArcMaxErrorPx = 0.25f;
    private const int PathArcMaxSegments = 512;
    private static readonly List<DeferredOutlineOverlay> DeferredOutlineOverlays = [with(16)];
    private static bool _arenaActive;
    private static bool _arenaPrepared;
    private static ImDrawListPtr _buildDrawList;
    private static Vector2 _buildClipOffset;
    private static Vector2 _buildClipScale;
    private static Vector2 _buildViewportPos;
    private static Vector2 _buildViewportSize;
    // Standalone screen batches (Camera/world overlays) are attached to a background draw list and
    // therefore provide their viewport explicitly instead of inheriting the current ImGui window
    private static bool _buildViewportOverride;
    private static Vector2 _buildViewportOverridePos;
    private static Vector2 _buildViewportOverrideSize;
    // Precomputed transform invariants for the current active DX11 arena. These are initialized lazily with the viewport/framebuffer state
    private static Vector2 _buildNdcScale;
    private static Vector2 _buildNdcOffset;
    private static Vector2 _buildCenterNdc;
    private static Vector2 _buildExtentNdcScale;
    private static Vector2 _buildNdcToPx;
    private static Vector4 _buildLocalToNdc; // x-from-X, x-from-Z, y-from-X, y-from-Z
    private static float _buildPixelScale;
    private static float _buildWorldPixelScale;
    // Maximum framebuffer pixel scale for SDF resolution selection, cached once per arena
    private static float _buildSdfResolutionPixelScale;
    private static float _buildOutlineAaPadScreen;
    private static float _buildInvScreenScale;
    private static float _buildDirectionCos;
    private static float _buildDirectionSin;
    private static float _buildAbsScaledCos;
    private static float _buildAbsScaledSin;
    private static float _buildSdfWxPx;
    private static float _buildSdfWxPy;
    private static float _buildSdfWzPx;
    private static float _buildSdfWzPy;
    private static float _buildSdfWx0;
    private static float _buildSdfWz0;
    private static int _buildFramebufferWidth;
    private static int _buildFramebufferHeight;

    internal static void SetWorldOverlayNode(WorldOverlayNode? node)
    {
        lock (_rendererLock)
        {
            _worldOverlayNode = node;
            _worldOverlayLastSucceeded = node != null && _worldOverlayOutputView != null;
        }
    }

    // Arena world-local -> screen transform, copied from MiniArena.Begin().
    private static float _buildCenterX;
    private static float _buildCenterY;
    private static float _buildScaledCos;
    private static float _buildScaledSin;
    private static float _buildScreenScale;
    private static RelSimplifiedComplexPolygon? _arenaShape;
    private static ArenaSdfResource? _buildArenaSdf;
    private static OutlineSdfConstants _buildOutlineSdfConstants;
    private static CustomSdfBinding[]? _buildCustomSdfs;
    private static int _buildCustomSdfCount;

    // call once during plugin initialization with dalamud.UiBuilder.DeviceHandle
    public static void Initialize(nint deviceHandle)
    {
        // Dispose any previous renderer generation first. Shutdown serializes against an in-flight
        // RenderBatchCallback and leaves the gate closed until all new resources are ready.
        Shutdown();

        lock (_rendererLock)
        {
            _device = (ID3D11Device*)deviceHandle;
            _device->AddRef();

            ID3D11DeviceContext* context = null;
            _device->GetImmediateContext(&context);
            _context = context;
            if (_context == null)
            {
                Service.Logger.Error("DX11 renderer: ID3D11Device.GetImmediateContext returned null during initialization");
            }

            if (_context != null && CreateShadersAndLayouts() && CreateStencilStates() && CreateArenaSdfPipelineResources() && CreateArenaFontResources())
            {
                // Publish the initialized generation only after every object required by callbacks exists.
                _shutDown = false;
                _isInitialized = true;
                return;
            }
        }

        // Initialization failed. Keep the gate closed and release whatever was created. The failing
        // D3D creation helper logs its HRESULT/device-removed reason before control reaches here.
        Service.Logger.Error("DX11 renderer initialization failed; renderer remains disabled for this generation");
        Shutdown();
    }

    public static void Shutdown()
    {
        lock (_rendererLock)
        {
            // Close the gate before touching any COM object. A callback that has not started yet will
            // return without using renderer state; an already-running callback owns _rendererLock, so
            // we wait here until its draw/state-restore finally block has completed.
            _shutDown = true;
            _isInitialized = false;
            _arenaActive = false;
            BuildPath.Clear();
            ResetBuildRun(returnArrays: true);
            InvalidateAsyncCustomSdfBuilds();

            lock (PendingPackets)
            {
                foreach (var packet in PendingPackets.Values)
                {
                    ReturnPacketArrays(packet);
                }
                PendingPackets.Clear();
                _submitFrame = -1;
            }

            Release(ref _uploadVertexBuffer);
            Release(ref _outlineSdfConstantBuffer);
            Release(ref _customSdfConstantBuffer);
            Release(ref _zoneWaveConstantBuffer);
            Release(ref _quadIndexBuffer);
            Release(ref _arenaSdfSampler);
            Release(ref _stencilView);
            Release(ref _stencilWriteState);
            Release(ref _stencilTestState);
            Release(ref _stencilDisabledState);
            Release(ref _meshInputLayout);
            Release(ref _strokeInputLayout);
            Release(ref _worldLineInputLayout);
            Release(ref _worldCurveInputLayout);
            Release(ref _worldProjectedArrowInputLayout);
            Release(ref _worldProjectedShapeInputLayout);
            Release(ref _worldOverlayConstantBuffer);
            Release(ref _worldProjectedSdfConstantBuffer);
            Release(ref _worldLineConstantBuffer);
            Release(ref _worldLineTransformBuffer);
            Release(ref _sceneDepthView);
            _sceneDepthTextureIdentity = 0;
            Release(ref _sceneInfoView);
            _sceneInfoViewIdentity = 0;
            ReleaseWorldOverlayResources();
            ResetWorldOverlayResizeDebounce();
            Release(ref _analyticInputLayout);
            Release(ref _textInputLayout);
            Release(ref _worldTextInputLayout);
            Release(ref _arenaFontAtlasView);
            _arenaTextGlyphs = null;
            _arenaIconGlyphs = null;
            _arenaTextKerning = null;
            _arenaTextMetrics = default;
            _arenaIconMetrics = default;
            _worldOverlayConstantsValid = false;
            _lastWorldOverlayConstants = default;
            _worldLineTransformIdentityUploaded = false;
            Release(ref _outlineShapeInputLayout);
            Release(ref _meshVertexShader);
            Release(ref _meshPixelShader);
            Release(ref _primitiveTriangleStrokeVertexShader);
            Release(ref _primitiveTriangleStrokeInputLayout);
            Release(ref _strokeVertexShader);
            Release(ref _strokePixelShader);
            Release(ref _worldLineVertexShader);
            Release(ref _worldCurveVertexShader);
            Release(ref _worldProjectedArrowVertexShader);
            Release(ref _worldProjectedArrowPixelShader);
            Release(ref _worldProjectedShapeVertexShader);
            Release(ref _worldProjectedShapePixelShader);
            Release(ref _worldOverlayVertexShader);
            Release(ref _worldOverlayPixelShader);
            Release(ref _analyticVertexShader);
            Release(ref _analyticPixelShader);
            Release(ref _textVertexShader);
            Release(ref _textPixelShader);
            Release(ref _spritePixelShader);
            Release(ref _worldTextVertexShader);
            Release(ref _worldTextPixelShader);
            Release(ref _outlineShapeVertexShader);
            Release(ref _outlineShapePixelShader);
            Release(ref _outlineUnclippedPixelShader);
            Release(ref _customOutlinePixelShader);
            Release(ref _arenaSdfOutlinePixelShader);
            Release(ref _arenaSdfStencilPixelShader);
            Release(ref _customSdfFillPixelShader);
            Release(ref _outlineClipEdgePixelShader);
            Release(ref _customClipEdgePixelShader);

            ReleaseDeferredOutlineOverlays();

            foreach (var resource in ArenaSdfCache.Values)
            {
                var view = resource.View;
                if (view != null)
                {
                    view->Release();
                }
            }
            ArenaSdfCache.Clear();
            foreach (var resource in CustomSdfCache.Values)
            {
                var view = resource.View;
                if (view != null)
                {
                    view->Release();
                }
            }
            CustomSdfCache.Clear();
            _arenaSdfCacheBytes = 0;
            _customSdfCacheBytes = 0;
            _arenaSdfUseCounter = 0;
            _arenaShape = null;
            _buildArenaSdf = null;
            _buildCustomSdfs = null;
            _buildCustomSdfCount = 0;

            if (_context != null)
            {
                _context->Release();
                _context = null;
            }

            if (_device != null)
            {
                _device->Release();
                _device = null;
            }

            _uploadVertexCapacityBytes = 0;
            _uploadRenderFrame = -1;
            _uploadCursorBytes = 0;
            _uploadMeshOffsetBytes = 0u;
            _uploadPrimitiveTriangleStrokeOffsetBytes = 0u;
            _uploadStrokeOffsetBytes = 0u;
            _uploadWorldLineOffsetBytes = 0u;
            _uploadWorldCurveOffsetBytes = 0u;
            _uploadWorldProjectedArrowOffsetBytes = 0u;
            _uploadWorldProjectedShapeOffsetBytes = 0u;
            _uploadAnalyticOffsetBytes = 0u;
            _uploadOutlineOffsetBytes = 0u;
            _uploadTextOffsetBytes = 0u;
            _outlineSdfConstantsValid = false;
            _customSdfConstantsValid = false;
            _worldProjectedSdfConstantsValid = false;
            _uploadedWorldLineConstantsValid = false;
            _lastWorldProjectedSdfConstants = default;
            _lastUploadedWorldLineConstants = default;
            _zoneWaveUploadFrame = -1;
            _stencilWidth = 0;
            _stencilHeight = 0;
            _lastQuadIndexBufferFailureLogTimestamp = 0;
            _lastStencilTargetFailureLogTimestamp = 0;
            _lastUploadVertexBufferFailureLogTimestamp = 0;
            _lastWorldOverlayFailureLogTimestamp = 0;
            _lastSceneDepthViewFailureLogTimestamp = 0;
            _arenaStencilKey = 0L;
            _arenaStencilMaskQueued = false;
            _renderedStencilKey = 0L;
        }
    }
}

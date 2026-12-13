using Dalamud.Bindings.ImGui;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    // Starts accumulation for one MiniArena. Arena background and clipping are SDF-driven. Arena shapes are considered immutable and keyed by object identity
    public static bool BeginArena(ImDrawListPtr drawList, RelSimplifiedComplexPolygon arenaShape, float centerX, float centerY, float scaledCos, float scaledSin, float screenScale)
    {
        if (!_isInitialized)
        {
            return false;
        }

        if (_arenaActive)
        {
            EndArena();
        }

        ReleaseDeferredOutlineOverlays();
        BuildPath.Clear();
        ResetBuildRun(returnArrays: true);
        // Safe publication point: no active arena build retains an ArenaSdfResource directly here.
        DrainCompletedArenaSdfBuilds();

        _buildDrawList = drawList;
        _arenaActive = true;
        _arenaPrepared = false;
        _buildViewportOverride = false;
        _arenaShape = arenaShape;
        _buildArenaSdf = null;
        _buildOutlineSdfConstants = default;
        _buildCustomSdfs = null;
        _buildCustomSdfCount = 0;
        _buildWorldLineConfigured = false;
        _buildWorldLineConstantsValid = false;
        _buildWorldLineTransformCount = 0;
        _buildWorldLineInvViewProj = default;
        _buildWorldSceneDepthSize = default;
        _buildWorldSceneDepthAvailable = false;
        _buildWorldSceneInfoAvailable = false;
        _buildCenterX = centerX;
        _buildCenterY = centerY;
        _buildScaledCos = scaledCos;
        _buildScaledSin = scaledSin;
        _buildScreenScale = screenScale;
        // Renderer build state is single-threaded by design (the immediate D3D11/ImGui render thread)
        _arenaStencilKey = NextArenaStencilKey();
        _arenaStencilMaskQueued = false;

        // Viewport/framebuffer state is deliberately deferred until the first actual DX11 primitive.
        // Empty arenas therefore do not cross into ImGui viewport/IO queries or packet-frame cleanup.
        return true;
    }

    // Changes the clipping polygon for subsequently submitted arena primitives. The current ordered
    // run is flushed first, so each callback owns exactly one arena SDF/stencil generation. Switching
    // back to an earlier polygon still receives a fresh generation key because another mask may have
    // overwritten the private stencil target in between.
    public static bool SetArenaStencil(RelSimplifiedComplexPolygon arenaShape)
    {
        if (!_isInitialized || !_arenaActive)
        {
            return false;
        }
        if (ReferenceEquals(_arenaShape, arenaShape))
        {
            return true;
        }

        if (!Flush())
        {
            return false;
        }

        // If Flush produced a packet it retained the old arena SRV; if the run was empty there is no
        // packet that can consume the build reference. Either way, drop the direct build reference
        // before publishing completed arena refinements.
        _buildArenaSdf = null;
        _buildOutlineSdfConstants = default;
        DrainCompletedArenaSdfBuilds();
        _arenaShape = arenaShape;
        _arenaStencilKey = NextArenaStencilKey();
        _arenaStencilMaskQueued = false;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long NextArenaStencilKey()
    {
        var key = ++_nextArenaStencilKey;
        if (key == 0L)
        {
            key = ++_nextArenaStencilKey;
        }
        return key;
    }

    // Ensures an arbitrary world-projection clip has a cached SDF while the radar's real screen scale
    // is available. This deliberately does not replace _arenaShape or _buildArenaSdf: the live 2D
    // stencil remains untouched while the later world batch reuses the immutable cached resource.
    public static bool PrepareArenaSdfForWorldProjection(RelSimplifiedComplexPolygon arenaShape)
    {
        if (!_isInitialized || !_arenaActive || arenaShape == null)
        {
            return false;
        }
        EnsureBuildRunStarted();
        if (_buildArenaSdf == null)
        {
            DrainCompletedArenaSdfBuilds();
        }
        return GetOrCreateArenaSdfResource(arenaShape) != null;
    }

    // Starts one standalone screen-space batch on an arbitrary ImGui draw list. This is used by
    // Camera/world overlays: ImGui only hosts the deferred callback; all line rasterization is DX11.
    // Coordinates submitted through AppendScreenLine are absolute logical screen coordinates.
    public static bool BeginScreenBatch(ImDrawListPtr drawList, Vector2 viewportPos, Vector2 viewportSize)
    {
        if (!_isInitialized)
        {
            return false;
        }

        if (_arenaActive)
        {
            EndArena();
        }

        ReleaseDeferredOutlineOverlays();
        BuildPath.Clear();
        ResetBuildRun(returnArrays: true);
        DrainCompletedArenaSdfBuilds();

        _buildDrawList = drawList;
        _arenaActive = true;
        _arenaPrepared = false;
        _buildViewportOverride = true;
        _buildViewportOverridePos = viewportPos;
        _buildViewportOverrideSize = new Vector2(Math.Max(1f, viewportSize.X), Math.Max(1f, viewportSize.Y));
        _arenaShape = null;
        _buildArenaSdf = null;
        _buildOutlineSdfConstants = default;
        _buildCustomSdfs = null;
        _buildCustomSdfCount = 0;
        _buildWorldLineConfigured = false;
        _buildWorldLineConstantsValid = false;
        _buildWorldLineTransformCount = 0;
        _buildWorldLineInvViewProj = default;
        _buildWorldSceneDepthSize = default;
        _buildWorldSceneDepthAvailable = false;
        _buildWorldSceneInfoAvailable = false;

        // Identity local transform. Standalone screen primitives bypass arena-local conversion, but
        // keeping these invariants valid makes shared packet/setup code safe and inexpensive.
        _buildCenterX = 0f;
        _buildCenterY = 0f;
        _buildScaledCos = 1f;
        _buildScaledSin = 0f;
        _buildScreenScale = 1f;
        _arenaStencilKey = 0L;
        _arenaStencilMaskQueued = false;
        return true;
    }

    // Starts a standalone Camera/world batch whose primitives are projected by the GPU
    public static bool BeginWorldBatch(ImDrawListPtr drawList, Vector2 viewportPos, Vector2 viewportSize, in Matrix4x4 viewProj, in Vector4 nearPlane, ReadOnlySpan<WorldLineTransform> transforms, bool needsProjectedReceiverMask)
    {
        if (!BeginScreenBatch(drawList, viewportPos, viewportSize))
        {
            return false;
        }

        var len = transforms.Length;
        if (len > MaxWorldLineTransforms)
        {
            EndScreenBatch();
            return false;
        }

        if (len != 0)
        {
            EnsureWorldLineTransformBuildCapacity(len);
            transforms.CopyTo(_buildWorldLineTransforms);
        }
        _buildWorldLineTransformCount = len;

        // Capture projection in the same UI-submission epoch in which the scene resources below are
        // selected. The deferred DX callback can execute after the game thread has advanced the camera;
        // reading it there mixes the next matrix with this packet's depth and briefly rejects patches
        // of otherwise valid floor geometry while the camera moves.
        if (!TryReadStableGameViewProjection(out var snapshotViewProj) || !TryBuildWorldProjectionSnapshot(snapshotViewProj, out var snapshotInvViewProj, out var snapshotNearPlane))
        {
            snapshotViewProj = viewProj;
            if (!TryBuildWorldProjectionSnapshot(snapshotViewProj, out snapshotInvViewProj, out snapshotNearPlane))
            {
                snapshotInvViewProj = Matrix4x4.Identity;
                snapshotNearPlane = nearPlane;
            }
        }
        _buildWorldLineViewProj = snapshotViewProj;
        _buildWorldLineInvViewProj = snapshotInvViewProj;
        _buildWorldLineNearPlane = snapshotNearPlane;
        _buildWorldSceneDepthAvailable = TryUpdateSceneDepthResource(out _buildWorldSceneDepthSize);
        _buildWorldSceneInfoAvailable = false;
        if (needsProjectedReceiverMask && _buildWorldSceneDepthAvailable && TryUpdateSceneInfoResource(out var sceneInfoSize))
        {
            // Both resources are produced by the same deferred scene pass and normally have identical
            // active dimensions. Refuse the mask if that invariant changes: sampling a mismatched
            // classification texel would cut unrelated floor pixels around character silhouettes.
            _buildWorldSceneInfoAvailable = Math.Abs(sceneInfoSize.X - _buildWorldSceneDepthSize.X) < 0.5f
                && Math.Abs(sceneInfoSize.Y - _buildWorldSceneDepthSize.Y) < 0.5f;
        }
        _buildWorldLineConfigured = true;
        return true;
    }

    // Appends compact local/world line instances without CPU clipping/projection
    public static void AppendWorldLines(ReadOnlySpan<WorldLineInstance> lines)
    {
        if (lines.IsEmpty || !_isInitialized || !_arenaActive || !_buildWorldLineConfigured || _buildWorldLineTransformCount == 0)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureWorldLineConstants();
        var len = lines.Length;
        EnsureWorldLineBuildCapacity(_buildWorldLineCount + len);
        var start = _buildWorldLineCount;
        lines.CopyTo(_buildWorldLines!.AsSpan(start, len));
        _buildWorldLineCount += len;
        AppendSegment(SegmentKind.WorldLine, start, len);
    }

    // Appends procedural line-based world curves. lineCountPerInstance is the exact number of
    // generated line segments for each instance in this contiguous run; runs with different counts
    // stay separate so one indexed instanced draw can expand every curve without CPU endpoint generation
    public static void AppendWorldCurves(ReadOnlySpan<WorldCurveInstance> curves, int lineCountPerInstance)
    {
        if (curves.IsEmpty || lineCountPerInstance <= 0 || lineCountPerInstance > MaxIndexedWorldCurveLines || !_isInitialized || !_arenaActive || !_buildWorldLineConfigured || _buildWorldLineTransformCount == 0)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureWorldLineConstants();
        var len = curves.Length;
        EnsureWorldCurveBuildCapacity(_buildWorldCurveCount + len);
        var start = _buildWorldCurveCount;
        curves.CopyTo(_buildWorldCurves!.AsSpan(start, len));
        _buildWorldCurveCount += len;
        // WorldCurve does not use a custom SDF binding; this existing integer payload stores the
        // per-instance generated line count and also prevents incompatible runs from coalescing
        AppendSegment(SegmentKind.WorldCurve, start, len, lineCountPerInstance);
    }

    // Projected arrows are X/Z shapes evaluated against reconstructed FFXIV scene depth. The sampled
    // scene surface supplies the final world height, so these do not use the line/curve occlusion test.
    public static void AppendWorldProjectedArrows(ReadOnlySpan<WorldProjectedArrowInstance> arrows)
    {
        if (arrows.IsEmpty || !_isInitialized || !_arenaActive || !_buildWorldLineConfigured)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureWorldLineConstants();
        var len = arrows.Length;
        EnsureWorldProjectedArrowBuildCapacity(_buildWorldProjectedArrowCount + len);
        var start = _buildWorldProjectedArrowCount;
        arrows.CopyTo(_buildWorldProjectedArrows!.AsSpan(start, len));
        _buildWorldProjectedArrowCount += len;
        AppendSegment(SegmentKind.WorldProjectedArrow, start, len);
    }

    // Appends one ordered run of world-projected MiniArena primitives sharing the same optional
    // custom-shape and arena SDF bindings. Camera groups only consecutive compatible shapes, so this
    // reduces binding resolution/copy overhead without changing draw order or visual semantics.
    public static void AppendWorldProjectedShapes(ReadOnlySpan<WorldProjectedShapeInstance> shapes,
        RelSimplifiedComplexPolygon? shapeSdf = null, WPos shapeSdfOrigin = default,
        RelSimplifiedComplexPolygon? arenaSdf = null, WPos arenaSdfOrigin = default)
    {
        if (shapes.IsEmpty || !_isInitialized || !_arenaActive || !_buildWorldLineConfigured)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureWorldLineConstants();

        var shapeBinding = shapeSdf != null ? GetOrAddWorldProjectedSdfBinding(shapeSdf, shapeSdfOrigin, arenaCache: false) : -1;

        // A raw SDF primitive cannot render without its custom-shape resource. This normally follows
        // directly from shapeSdf != null, but retain the fail-closed invariant for generic callers.
        var len = shapes.Length;
        if (shapeBinding < 0)
        {
            for (var i = 0; i < len; ++i)
            {
                if ((shapes[i].Packed & 0xFFu) == (uint)WorldProjectedShapeKind.Sdf)
                {
                    return;
                }
            }
        }

        var arenaBinding = arenaSdf != null ? GetOrAddWorldProjectedSdfBinding(arenaSdf, arenaSdfOrigin, arenaCache: true) : -1;
        if (arenaSdf != null && arenaBinding < 0)
        {
            return;
        }

        EnsureWorldProjectedShapeBuildCapacity(_buildWorldProjectedShapeCount + len);
        var start = _buildWorldProjectedShapeCount;
        shapes.CopyTo(_buildWorldProjectedShapes!.AsSpan(start, len));
        _buildWorldProjectedShapeCount += len;
        // Only bind/update the animation constant buffer when this projected run contains a filled
        // zone. Outline-only primitives and actor markers (bit 10) stay on the static path.
        for (var i = 0; i < len; ++i)
        {
            ref readonly var shape = ref shapes[i];
            if ((shape.Packed & 0x100u) == 0u && (shape.Packed & 0x400u) == 0u)
            {
                _buildUsesZoneWave = true;
                break;
            }
        }
        AppendSegment(SegmentKind.WorldProjectedShape, start, len, shapeBinding, arenaBinding);
    }
}

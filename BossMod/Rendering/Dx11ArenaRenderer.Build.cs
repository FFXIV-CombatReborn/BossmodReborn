using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using System.Buffers;
using System.Threading;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    // Flushes the current ordered run into one ImGui callback. The callback may issue multiple GPU
    // draws if mesh and analytic shapes alternate, but state save/restore and callback overhead are paid only once for the run
    public static bool Flush()
    {
        if (!_arenaActive || _buildSegmentCount == 0)
        {
            return true;
        }

        var segmentCount = _buildSegmentCount;
        var segmentArray = _buildSegments!;

        var packet = RentBatchPacket();
        packet.MeshVertices = _buildMeshVertices;
        packet.MeshVertexCount = _buildMeshVertexCount;
        packet.ArenaSdfMaskOutlineStart = _buildArenaSdfMaskOutlineStart;
        packet.PrimitiveTriangleStrokes = _buildPrimitiveTriangleStrokes;
        packet.PrimitiveTriangleStrokeCount = _buildPrimitiveTriangleStrokeCount;
        packet.StrokeInstances = _buildStrokeInstances;
        packet.StrokeInstanceCount = _buildStrokeInstanceCount;
        packet.WorldLines = _buildWorldLines;
        packet.WorldLineCount = _buildWorldLineCount;
        packet.WorldCurves = _buildWorldCurves;
        packet.WorldCurveCount = _buildWorldCurveCount;
        packet.WorldProjectedArrows = _buildWorldProjectedArrows;
        packet.WorldProjectedArrowCount = _buildWorldProjectedArrowCount;
        packet.WorldProjectedShapes = _buildWorldProjectedShapes;
        packet.WorldProjectedShapeCount = _buildWorldProjectedShapeCount;
        packet.WorldProjectedSdfs = _buildWorldProjectedSdfs;
        packet.WorldProjectedSdfCount = _buildWorldProjectedSdfCount;
        packet.WorldLineTransforms = _buildWorldLineTransforms;
        packet.WorldLineTransformCount = _buildWorldLineTransformCount;
        packet.WorldLineConstants = _buildWorldLineConstants;
        packet.SceneDepthView = _buildWorldSceneDepthAvailable ? _sceneDepthView : null;
        packet.SceneInfoView = _buildWorldSceneInfoAvailable ? _sceneInfoView : null;
        packet.Analytics = _buildAnalytics;
        packet.AnalyticCount = _buildAnalyticCount;
        packet.Outlines = _buildOutlines;
        packet.OutlineCount = _buildOutlineCount;
        packet.TextInstances = _buildTextInstances;
        packet.TextInstanceCount = _buildTextInstanceCount;
        packet.WorldTextInstances = _buildWorldTextInstances;
        packet.WorldTextInstanceCount = _buildWorldTextInstanceCount;
        packet.Sprites = _buildSprites;
        packet.SpriteCount = _buildSpriteCount;
        packet.ArenaSdfView = _buildArenaSdf?.View;
        packet.OutlineSdfConstants = _buildOutlineSdfConstants;
        packet.CustomSdfs = _buildCustomSdfs;
        packet.CustomSdfCount = _buildCustomSdfCount;
        packet.NeedsStencil = _buildNeedsStencil;
        packet.UsesZoneWave = _buildUsesZoneWave;
        packet.ModifiesDepthState = _buildModifiesDepthState;
        packet.StencilKey = _buildNeedsStencil ? _arenaStencilKey : 0;
        packet.Segments = segmentArray;
        packet.SegmentCount = segmentCount;
        packet.ClipOffset = _buildClipOffset;
        packet.ClipScale = _buildClipScale;
        packet.FramebufferWidth = _buildFramebufferWidth;
        packet.FramebufferHeight = _buildFramebufferHeight;
        packet.WorldOverlayTarget = _buildWorldLineConfigured;
        PreparePacketUploadLayout(packet);

        if (packet.ArenaSdfView != null)
        {
            packet.ArenaSdfView->AddRef();
        }
        if (packet.SceneDepthView != null)
        {
            packet.SceneDepthView->AddRef();
        }
        if (packet.SceneInfoView != null)
        {
            packet.SceneInfoView->AddRef();
        }
        // Custom SDF bindings were AddRef'd when they entered the build packet, so cache eviction is safe before Flush(). Ownership of those retained references transfers to BatchPacket
        // Packet owns these arrays after this point
        _buildMeshVertices = null;
        _buildPrimitiveTriangleStrokes = null;
        _buildStrokeInstances = null;
        _buildWorldLines = null;
        _buildWorldCurves = null;
        _buildWorldProjectedArrows = null;
        _buildWorldProjectedShapes = null;
        _buildWorldProjectedSdfs = null;
        _buildWorldLineTransforms = null;
        _buildAnalytics = null;
        _buildOutlines = null;
        _buildTextInstances = null;
        _buildWorldTextInstances = null;
        _buildSprites = null;
        _buildCustomSdfs = null;
        _buildSegments = null;
        _buildMeshVertexCount = 0;
        _buildArenaSdfMaskOutlineStart = -1;
        _buildPrimitiveTriangleStrokeCount = 0;
        _buildStrokeInstanceCount = 0;
        _buildWorldLineCount = 0;
        _buildWorldCurveCount = 0;
        _buildWorldProjectedArrowCount = 0;
        _buildWorldProjectedShapeCount = 0;
        _buildWorldProjectedSdfCount = 0;
        _buildWorldLineTransformCount = 0;
        _buildWorldLineConstantsValid = false;
        _buildAnalyticCount = 0;
        _buildOutlineCount = 0;
        _buildTextInstanceCount = 0;
        _buildWorldTextInstanceCount = 0;
        _buildSpriteCount = 0;
        _buildSegmentCount = 0;
        _buildNeedsStencil = false;
        _buildUsesZoneWave = false;
        _buildModifiesDepthState = false;
        _buildArenaSdf = null;
        _buildOutlineSdfConstants = default;
        _buildCustomSdfCount = 0;
        var packetId = RegisterPacket(packet);
        try
        {
            _buildDrawList.AddCallback(DrawCallback, (void*)packetId);
            if (packet.ArenaSdfMaskOutlineStart >= 0)
            {
                _arenaStencilMaskQueued = true;
            }
            return true;
        }
        catch (Exception)
        {
            if (RemovePacket(packetId) is BatchPacket abandoned)
            {
                ReturnPacketArrays(abandoned);
            }
            return false;
        }
    }

    public static void EndArena()
    {
        if (!_arenaActive)
        {
            return;
        }

        Flush();
        BuildPath.Clear();
        QueueDeferredOutlineOverlays();
        FinishArena();
    }

    // Finishes a standalone screen-space batch without arena-border replay work
    public static void EndScreenBatch()
    {
        if (!_arenaActive)
        {
            return;
        }

        Flush();
        BuildPath.Clear();
        FinishArena();
    }

    // Queued after all Camera/world callbacks, including on frames with no world primitives. The
    // marker clears stale content and resolves the accumulated premultiplied render target into the
    // straight-alpha texture consumed by FFXIV's native background overlay node.
    public static void QueueWorldOverlayPresent(ImDrawListPtr drawList, Vector2 viewportSize, Vector4 screenRiskColor = default, float screenRiskPhase = 0f)
    {
        if (!_isInitialized)
        {
            return;
        }

        PrepareFrame();
        var scale = ImGui.GetIO().DisplayFramebufferScale;
        var scaleX = scale.X > 0f ? scale.X : 1f;
        var scaleY = scale.Y > 0f ? scale.Y : 1f;
        var packet = RentBatchPacket();
        packet.IsWorldOverlayPresent = true;
        packet.ScreenRiskColor = screenRiskColor;
        packet.ScreenRiskPhase = screenRiskPhase;
        packet.FramebufferWidth = Math.Max(1, (int)MathF.Round(viewportSize.X * scaleX));
        packet.FramebufferHeight = Math.Max(1, (int)MathF.Round(viewportSize.Y * scaleY));

        var packetId = RegisterPacket(packet);
        try
        {
            drawList.AddCallback(DrawCallback, (void*)packetId);
        }
        catch
        {
            if (RemovePacket(packetId) is BatchPacket abandoned)
            {
                ReturnPacketArrays(abandoned);
            }
        }
    }

    private static void DeferClippedOutlineOverlay(ref OutlineInstance instance, SegmentKind kind, ArenaSdfResource arenaSdf, ArenaSdfResource? customSdf)
    {
        if (arenaSdf.View == null)
        {
            return;
        }

        // Layer-aware arenas can use several clipping SDFs in one ordered draw stream. Retain the
        // arena binding per overlay; QueueDeferredOutlineOverlays coalesces consecutive equal bindings
        // into packets after the visible arena border has been submitted
        arenaSdf.View->AddRef();

        if (customSdf != null && customSdf.View != null)
        {
            customSdf.View->AddRef();
        }

        DeferredOutlineOverlays.Add(new DeferredOutlineOverlay
        {
            Instance = instance,
            Kind = kind,
            ArenaSdfView = arenaSdf.View,
            ArenaSdfConstants = BuildOutlineSdfConstants(arenaSdf),
            CustomSdfView = customSdf != null ? customSdf.View : null,
            CustomSdfConstants = customSdf != null ? BuildOutlineSdfConstants(customSdf) : default,
            ClipOffset = _buildClipOffset,
            ClipScale = _buildClipScale,
            FramebufferWidth = _buildFramebufferWidth,
            FramebufferHeight = _buildFramebufferHeight,
        });
    }

    private static bool QueueDeferredOutlineOverlays()
    {
        var count = DeferredOutlineOverlays.Count;
        if (count == 0)
        {
            return true;
        }

        try
        {
            var overlays = CollectionsMarshal.AsSpan(DeferredOutlineOverlays);
            var start = 0;
            while (start < count)
            {
                var end = start + 1;
                ref readonly var first = ref overlays[start];
                while (end < count)
                {
                    ref readonly var next = ref overlays[end];
                    if (next.ArenaSdfView != first.ArenaSdfView || next.ClipOffset != first.ClipOffset || next.ClipScale != first.ClipScale
                        || next.FramebufferWidth != first.FramebufferWidth || next.FramebufferHeight != first.FramebufferHeight)
                    {
                        break;
                    }
                    ++end;
                }

                QueueDeferredOutlineOverlayRange(overlays, start, end);
                start = end;
            }

            DeferredOutlineOverlays.Clear();
            return true;
        }
        catch (Exception)
        {
            ReleaseDeferredOutlineOverlays();
            return false;
        }
    }

    private static void QueueDeferredOutlineOverlayRange(Span<DeferredOutlineOverlay> overlays, int start, int end)
    {
        var count = end - start;
        var hasCustomSdf = false;
        for (var i = start; i < end; ++i)
        {
            if (overlays[i].CustomSdfView != null)
            {
                hasCustomSdf = true;
                break;
            }
        }

        BatchPacket? packet = null;
        try
        {
            ref var first = ref overlays[start];
            packet = RentBatchPacket();
            packet.Outlines = ArrayPool<OutlineInstance>.Shared.Rent(count);
            packet.Segments = ArrayPool<DrawSegment>.Shared.Rent(count); // worst case: every overlay changes kind/SDF
            packet.CustomSdfs = hasCustomSdf ? ArrayPool<CustomSdfBinding>.Shared.Rent(count) : null; // worst case: every overlay uses a distinct custom SDF
            packet.ArenaSdfView = first.ArenaSdfView;
            packet.OutlineSdfConstants = first.ArenaSdfConstants;
            packet.NeedsStencil = false;
            packet.ModifiesDepthState = true;
            packet.StencilKey = 0;
            packet.ClipOffset = first.ClipOffset;
            packet.ClipScale = first.ClipScale;
            packet.FramebufferWidth = first.FramebufferWidth;
            packet.FramebufferHeight = first.FramebufferHeight;
            packet.IsDeferredOverlay = true;
            first.ArenaSdfView = null; // packet owns this retained reference

            var customCount = 0;
            var segmentCount = 0;
            var customBindings = packet.CustomSdfs;
            for (var i = start; i < end; ++i)
            {
                ref var overlay = ref overlays[i];
                var localIndex = i - start;
                packet.Outlines[localIndex] = overlay.Instance;

                if (i != start && overlay.ArenaSdfView != null)
                {
                    // The packet already retained this run's arena SRV through its first overlay.
                    overlay.ArenaSdfView->Release();
                    overlay.ArenaSdfView = null;
                }

                var customBinding = -1;
                if (overlay.CustomSdfView != null)
                {
                    var view = overlay.CustomSdfView;
                    for (var b = 0; b < customCount; ++b)
                    {
                        if (customBindings![b].View == view)
                        {
                            customBinding = b;
                            break;
                        }
                    }

                    if (customBinding < 0)
                    {
                        customBinding = customCount++;
                        customBindings![customBinding] = new CustomSdfBinding
                        {
                            View = view,
                            Constants = overlay.CustomSdfConstants,
                        };
                        packet.CustomSdfCount = customCount;
                        overlay.CustomSdfView = null;
                    }
                    else
                    {
                        view->Release();
                        overlay.CustomSdfView = null;
                    }
                }

                if (segmentCount != 0)
                {
                    ref var previous = ref packet.Segments[segmentCount - 1];
                    if (previous.Kind == overlay.Kind && previous.CustomSdfBinding == customBinding && previous.Start + previous.Count == localIndex)
                    {
                        ++previous.Count;
                        continue;
                    }
                }

                packet.Segments[segmentCount++] = new DrawSegment
                {
                    Kind = overlay.Kind,
                    Start = localIndex,
                    Count = 1,
                    CustomSdfBinding = customBinding,
                };
            }

            packet.OutlineCount = count;
            packet.SegmentCount = segmentCount;
            packet.CustomSdfCount = customCount;
            PreparePacketUploadLayout(packet);

            var packetId = RegisterPacket(packet);
            packet = null; // PendingPackets owns it now.
            try
            {
                _buildDrawList.AddCallback(DrawCallback, (void*)packetId);
            }
            catch
            {
                if (RemovePacket(packetId) is BatchPacket abandoned)
                {
                    ReturnPacketArrays(abandoned);
                }
                throw;
            }
        }
        catch
        {
            if (packet != null)
            {
                ReturnPacketArrays(packet);
            }
            throw;
        }
    }

    private static void ReleaseDeferredOutlineOverlays()
    {
        var overlays = CollectionsMarshal.AsSpan(DeferredOutlineOverlays);
        var len = overlays.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var overlay = ref overlays[i];
            if (overlay.ArenaSdfView != null)
            {
                overlay.ArenaSdfView->Release();
                overlay.ArenaSdfView = null;
            }
            if (overlay.CustomSdfView != null)
            {
                overlay.CustomSdfView->Release();
                overlay.CustomSdfView = null;
            }
        }
        DeferredOutlineOverlays.Clear();
    }

    private static void FinishArena()
    {
        _arenaActive = false;
        _arenaPrepared = false;
        _buildViewportOverride = false;
        _buildWorldLineConfigured = false;
        _buildWorldLineConstantsValid = false;
        _buildWorldLineTransformCount = 0;
        _arenaShape = null;
        ReleaseDeferredOutlineOverlays();
        ResetBuildRun(returnArrays: true);
    }

    private static void EnsureArenaPrepared()
    {
        if (_arenaPrepared)
        {
            return;
        }

        PrepareFrame();

        if (_buildViewportOverride)
        {
            _buildViewportPos = _buildViewportOverridePos;
            _buildViewportSize = _buildViewportOverrideSize;
        }
        else
        {
            var viewport = ImGui.GetWindowViewport();
            _buildViewportPos = viewport.Pos;
            _buildViewportSize = viewport.Size;
        }
        var viewportSizeX = _buildViewportSize.X;
        var viewportSizeY = _buildViewportSize.Y;
        var viewportWidth = Math.Max(1f, viewportSizeX);
        var viewportHeight = Math.Max(1f, viewportSizeY);
        _buildNdcScale = new(2f / viewportWidth, -2f / viewportHeight);

        var viewportPosX = _buildViewportPos.X;
        var viewportPosY = _buildViewportPos.Y;
        _buildNdcOffset = new(-1f - viewportPosX * _buildNdcScale.X, 1f - viewportPosY * _buildNdcScale.Y);
        _buildCenterNdc = new(_buildCenterX * _buildNdcScale.X + _buildNdcOffset.X, _buildCenterY * _buildNdcScale.Y + _buildNdcOffset.Y);
        _buildExtentNdcScale = new(Math.Abs(_buildNdcScale.X), Math.Abs(_buildNdcScale.Y));
        _buildLocalToNdc = new(_buildScaledCos * _buildNdcScale.X, -_buildScaledSin * _buildNdcScale.X, _buildScaledSin * _buildNdcScale.Y, _buildScaledCos * _buildNdcScale.Y);

        _buildClipOffset = _buildViewportPos;
        _buildClipScale = ImGui.GetIO().DisplayFramebufferScale;

        if (_buildClipScale.X <= 0f)
        {
            _buildClipScale.X = 1f;
        }
        if (_buildClipScale.Y <= 0f)
        {
            _buildClipScale.Y = 1f;
        }

        var clipScaleX = _buildClipScale.X;
        var clipScaleY = _buildClipScale.Y;
        _buildFramebufferWidth = Math.Max(1, (int)MathF.Round(viewportSizeX * clipScaleX));
        _buildFramebufferHeight = Math.Max(1, (int)MathF.Round(viewportSizeY * clipScaleY));
        _buildNdcToPx = new(0.5f * _buildFramebufferWidth, -0.5f * _buildFramebufferHeight);

        _buildPixelScale = 0.5f * (clipScaleX + clipScaleY);
        var safePixelScale = Math.Max(_buildPixelScale, 1e-5f);
        _buildWorldPixelScale = _buildScreenScale * _buildPixelScale;
        _buildSdfResolutionPixelScale = _buildScreenScale * Math.Max(clipScaleX, clipScaleY);
        _buildOutlineAaPadScreen = 2f / safePixelScale;

        var safeScreenScale = Math.Max(_buildScreenScale, 1e-5f);
        _buildInvScreenScale = 1f / safeScreenScale;
        _buildDirectionCos = _buildScaledCos * _buildInvScreenScale;
        _buildDirectionSin = _buildScaledSin * _buildInvScreenScale;
        _buildAbsScaledCos = Math.Abs(_buildScaledCos);
        _buildAbsScaledSin = Math.Abs(_buildScaledSin);

        // Precompute framebuffer-pixel -> arena-local affine coefficients used by every SDF binding.
        // BuildOutlineSdfConstants then only has to apply the resource-specific min/span transform.
        var invClipX = 1f / clipScaleX;
        var invClipY = 1f / clipScaleY;
        var invClipXScale = invClipX * _buildInvScreenScale;
        var invCliYScale = invClipY * _buildInvScreenScale;
        _buildSdfWxPx = _buildDirectionCos * invClipXScale;
        _buildSdfWxPy = _buildDirectionSin * invCliYScale;
        _buildSdfWzPx = -_buildDirectionSin * invClipXScale;
        _buildSdfWzPy = _buildDirectionCos * invCliYScale;

        var logicalDx0 = viewportPosX - _buildCenterX;
        var logicalDy0 = viewportPosY - _buildCenterY;
        _buildSdfWx0 = (logicalDx0 * _buildDirectionCos + logicalDy0 * _buildDirectionSin) * _buildInvScreenScale;
        _buildSdfWz0 = (-logicalDx0 * _buildDirectionSin + logicalDy0 * _buildDirectionCos) * _buildInvScreenScale;

        _arenaPrepared = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void EnsureBuildRunStarted()
    {
        EnsureArenaPrepared();
        DrainCompletedCustomSdfBuilds();
    }

    private static OutlineInstance BuildSdfFillInstance(ArenaSdfResource sdf, uint color)
    {
        var spanX = sdf.SpanX;
        var spanZ = sdf.SpanZ;
        var centerOffset = new WDir(sdf.MinX + 0.5f * spanX, sdf.MinZ + 0.5f * spanZ);
        var halfX = 0.5f * spanX;
        var halfZ = 0.5f * spanZ;
        var extentScreen = new Vector2(_buildAbsScaledCos * halfX + _buildAbsScaledSin * halfZ, _buildAbsScaledSin * halfX + _buildAbsScaledCos * halfZ);

        return new OutlineInstance
        {
            CenterNdc = LocalToNdc(centerOffset),
            ExtentNdc = extentScreen * _buildExtentNdcScale,
            ExtentPx = extentScreen * _buildPixelScale,
            DirectionScreen = default,
            Params = default,
            Extra = default,
            WidthsPx = default,
            Col = color,
            ShadowCol = 0u,
        };
    }

    private static void EnsureStencilMaskBuilt()
    {
        if (_buildArenaSdfMaskOutlineStart >= 0)
        {
            _buildNeedsStencil = true;
            return;
        }

        // The private stencil target survives between our callbacks and ImGui never binds it. Once
        // one packet for this arena has queued an SDF mask instance, subsequent packets only need the same generation key
        if (_arenaStencilMaskQueued)
        {
            _buildNeedsStencil = true;
            return;
        }

        if (!EnsureArenaSdfForBuild())
        {
            return;
        }

        EnsureOutlineBuildCapacity(_buildOutlineCount + 1);
        _buildArenaSdfMaskOutlineStart = _buildOutlineCount;
        _buildOutlines![_buildOutlineCount++] = BuildSdfFillInstance(_buildArenaSdf!, 0xFFFFFFFF);
        _buildNeedsStencil = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteNdcMeshVertex(Vector2 p, uint color, uint boundaryMask, MeshVertex[] vertices, ref int dst)
    {
        vertices[dst++] = new MeshVertex { Pos = p, Col = color, BoundaryMask = boundaryMask };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteMeshVertex(in WDir p, uint color, uint boundaryMask, MeshVertex[] vertices, ref int dst)
    {
        vertices[dst++] = new MeshVertex { Pos = LocalToNdc(p), Col = color, BoundaryMask = boundaryMask };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 ScreenToNdc(float x, float y) => new(x * _buildNdcScale.X + _buildNdcOffset.X, y * _buildNdcScale.Y + _buildNdcOffset.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2 ScreenToNdc(Vector2 p) => new(p.X * _buildNdcScale.X + _buildNdcOffset.X, p.Y * _buildNdcScale.Y + _buildNdcOffset.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendSegment(SegmentKind kind, int start, int count, int customSdfBinding = -1, int spriteBinding = -1)
    {
        if (count == 0)
        {
            return;
        }

        // Mesh and arena-clipped analytic fills inherit the packet's current stencil mode. Every
        // other segment kind explicitly switches depth/stencil state in RenderBatchCallback.
        if (kind is not SegmentKind.Mesh and not SegmentKind.Analytic)
        {
            _buildModifiesDepthState = true;
        }

        var n = _buildSegmentCount;
        if (n != 0)
        {
            ref var previous = ref _buildSegments![n - 1];
            if (previous.Kind == kind && previous.CustomSdfBinding == customSdfBinding && previous.SpriteBinding == spriteBinding && previous.Start + previous.Count == start)
            {
                previous.Count += count;
                return;
            }
        }

        EnsureSegmentBuildCapacity(n + 1);
        _buildSegments![n] = new DrawSegment { Kind = kind, Start = start, Count = count, CustomSdfBinding = customSdfBinding, SpriteBinding = spriteBinding };
        _buildSegmentCount = n + 1;
    }

    private static void EnsureSegmentBuildCapacity(int required)
    {
        if (_buildSegments != null && required <= _buildSegments.Length)
        {
            return;
        }

        var capacity = _buildSegments?.Length ?? 32;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<DrawSegment>.Shared.Rent(capacity);
        if (_buildSegments != null)
        {
            if (_buildSegmentCount != 0)
            {
                Array.Copy(_buildSegments, replacement, _buildSegmentCount);
            }
            ArrayPool<DrawSegment>.Shared.Return(_buildSegments);
        }
        _buildSegments = replacement;
    }

    private static void EnsureMeshBuildCapacity(int required)
    {
        if (_buildMeshVertices != null && required <= _buildMeshVertices.Length)
        {
            return;
        }

        var capacity = _buildMeshVertices?.Length ?? 4096;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<MeshVertex>.Shared.Rent(capacity);
        if (_buildMeshVertices != null)
        {
            if (_buildMeshVertexCount != 0)
            {
                Array.Copy(_buildMeshVertices, replacement, _buildMeshVertexCount);
            }
            ArrayPool<MeshVertex>.Shared.Return(_buildMeshVertices);
        }
        _buildMeshVertices = replacement;
    }

    private static void EnsureWorldLineBuildCapacity(int required)
    {
        if (_buildWorldLines != null && required <= _buildWorldLines.Length)
        {
            return;
        }

        var capacity = _buildWorldLines?.Length ?? 256;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldLineInstance>.Shared.Rent(capacity);
        if (_buildWorldLines != null)
        {
            if (_buildWorldLineCount != 0)
            {
                Array.Copy(_buildWorldLines, replacement, _buildWorldLineCount);
            }
            ArrayPool<WorldLineInstance>.Shared.Return(_buildWorldLines);
        }
        _buildWorldLines = replacement;
    }

    private static void EnsureWorldCurveBuildCapacity(int required)
    {
        if (_buildWorldCurves != null && required <= _buildWorldCurves.Length)
        {
            return;
        }

        var capacity = _buildWorldCurves?.Length ?? 32;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldCurveInstance>.Shared.Rent(capacity);
        if (_buildWorldCurves != null)
        {
            if (_buildWorldCurveCount != 0)
            {
                Array.Copy(_buildWorldCurves, replacement, _buildWorldCurveCount);
            }
            ArrayPool<WorldCurveInstance>.Shared.Return(_buildWorldCurves);
        }
        _buildWorldCurves = replacement;
    }

    private static void EnsureWorldProjectedArrowBuildCapacity(int required)
    {
        if (_buildWorldProjectedArrows != null && required <= _buildWorldProjectedArrows.Length)
        {
            return;
        }

        var capacity = _buildWorldProjectedArrows?.Length ?? 16;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldProjectedArrowInstance>.Shared.Rent(capacity);
        if (_buildWorldProjectedArrows != null)
        {
            if (_buildWorldProjectedArrowCount != 0)
            {
                Array.Copy(_buildWorldProjectedArrows, replacement, _buildWorldProjectedArrowCount);
            }
            ArrayPool<WorldProjectedArrowInstance>.Shared.Return(_buildWorldProjectedArrows);
        }
        _buildWorldProjectedArrows = replacement;
    }

    private static void EnsureWorldProjectedShapeBuildCapacity(int required)
    {
        if (_buildWorldProjectedShapes != null && required <= _buildWorldProjectedShapes.Length)
        {
            return;
        }

        var capacity = _buildWorldProjectedShapes?.Length ?? 64;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldProjectedShapeInstance>.Shared.Rent(capacity);
        if (_buildWorldProjectedShapes != null)
        {
            if (_buildWorldProjectedShapeCount != 0)
            {
                Array.Copy(_buildWorldProjectedShapes, replacement, _buildWorldProjectedShapeCount);
            }
            ArrayPool<WorldProjectedShapeInstance>.Shared.Return(_buildWorldProjectedShapes);
        }
        _buildWorldProjectedShapes = replacement;
    }

    private static void EnsureWorldProjectedSdfBindingBuildCapacity(int required)
    {
        if (_buildWorldProjectedSdfs != null && required <= _buildWorldProjectedSdfs.Length)
        {
            return;
        }

        var capacity = _buildWorldProjectedSdfs?.Length ?? 8;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldProjectedSdfBinding>.Shared.Rent(capacity);
        if (_buildWorldProjectedSdfs != null)
        {
            if (_buildWorldProjectedSdfCount != 0)
            {
                Array.Copy(_buildWorldProjectedSdfs, replacement, _buildWorldProjectedSdfCount);
            }
            ArrayPool<WorldProjectedSdfBinding>.Shared.Return(_buildWorldProjectedSdfs);
        }
        _buildWorldProjectedSdfs = replacement;
    }

    private static void EnsureWorldLineTransformBuildCapacity(int required)
    {
        if (_buildWorldLineTransforms != null && required <= _buildWorldLineTransforms.Length)
        {
            return;
        }

        var capacity = _buildWorldLineTransforms?.Length ?? 16;
        while (capacity < required)
        {
            capacity *= 2;
        }
        capacity = Math.Min(capacity, MaxWorldLineTransforms);

        var replacement = ArrayPool<WorldLineTransform>.Shared.Rent(capacity);
        if (_buildWorldLineTransforms != null)
        {
            if (_buildWorldLineTransformCount != 0)
            {
                Array.Copy(_buildWorldLineTransforms, replacement, _buildWorldLineTransformCount);
            }
            ArrayPool<WorldLineTransform>.Shared.Return(_buildWorldLineTransforms);
        }
        _buildWorldLineTransforms = replacement;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsFinite(in Matrix4x4 matrix)
        => float.IsFinite(matrix.M11) && float.IsFinite(matrix.M12) && float.IsFinite(matrix.M13) && float.IsFinite(matrix.M14)
        && float.IsFinite(matrix.M21) && float.IsFinite(matrix.M22) && float.IsFinite(matrix.M23) && float.IsFinite(matrix.M24)
        && float.IsFinite(matrix.M31) && float.IsFinite(matrix.M32) && float.IsFinite(matrix.M33) && float.IsFinite(matrix.M34)
        && float.IsFinite(matrix.M41) && float.IsFinite(matrix.M42) && float.IsFinite(matrix.M43) && float.IsFinite(matrix.M44);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsFinite(in Vector4 vector)
        => float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z) && float.IsFinite(vector.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector4 ExtractReverseZNearPlane(in Matrix4x4 viewProj)
    {
        // HLSL uses row-vector world * ViewProj. With D3D reverse-Z, the near clipping inequality is
        // clip.z - clip.w < 0, so extracting column Z minus column W keeps clipping tied to exactly
        // the same matrix as projection. Reading RenderCamera.ViewMatrix separately can mix epochs.
        return new(
            viewProj.M13 - viewProj.M14,
            viewProj.M23 - viewProj.M24,
            viewProj.M33 - viewProj.M34,
            viewProj.M43 - viewProj.M44);
    }

    private static bool TryBuildWorldProjectionSnapshot(in Matrix4x4 viewProj, out Matrix4x4 invViewProj, out Vector4 nearPlane)
    {
        invViewProj = default;
        nearPlane = default;
        if (!IsFinite(viewProj) || !Matrix4x4.Invert(viewProj, out invViewProj) || !IsFinite(invViewProj))
        {
            return false;
        }

        nearPlane = ExtractReverseZNearPlane(viewProj);
        return IsFinite(nearPlane) && nearPlane.X * nearPlane.X + nearPlane.Y * nearPlane.Y + nearPlane.Z * nearPlane.Z > 1e-12f;
    }

    private static bool TryReadStableGameViewProjection(out Matrix4x4 viewProj)
    {
        viewProj = default;
        var control = Control.Instance();
        if (control == null)
        {
            return false;
        }

        // Control's 64-byte matrix has no sequence counter. Require three identical copies so UI
        // submission never records a torn but accidentally invertible game-thread update.
        Matrix4x4 first = control->ViewProjectionMatrix;
        Thread.MemoryBarrier();
        Matrix4x4 second = control->ViewProjectionMatrix;
        Thread.MemoryBarrier();
        Matrix4x4 third = control->ViewProjectionMatrix;
        if (!first.Equals(second) || !second.Equals(third))
        {
            return false;
        }

        viewProj = third;
        return true;
    }

    private static void EnsureWorldLineConstants()
    {
        if (_buildWorldLineConstantsValid || !_buildWorldLineConfigured)
        {
            return;
        }

        var framebufferWidth = Math.Max(_buildFramebufferWidth, 1);
        var framebufferHeight = Math.Max(_buildFramebufferHeight, 1);
        var depthWidth = Math.Max(_buildWorldSceneDepthSize.X, 1f);
        var depthHeight = Math.Max(_buildWorldSceneDepthSize.Y, 1f);
        _buildWorldLineConstants = new WorldLineConstants
        {
            ViewProj = _buildWorldLineViewProj,
            InvViewProj = _buildWorldLineInvViewProj,
            NearPlane = _buildWorldLineNearPlane,
            Viewport = new Vector4(framebufferWidth, framebufferHeight, Math.Max(_buildPixelScale, 1e-5f), 0f),
            RasterScale = new Vector4(depthWidth / framebufferWidth, depthHeight / framebufferHeight, 2f / framebufferWidth, 2f / framebufferHeight),
            SceneDepthParams = new Vector4(_buildWorldSceneDepthSize, WorldSceneOcclusionTolerance, _buildWorldSceneDepthAvailable ? 1f : 0f),
            SceneInfoParams = new Vector4(_buildWorldSceneInfoAvailable ? 1f : 0f, WorldSceneCharacterMaskThreshold, 0f, 0f),
        };
        _buildWorldLineConstantsValid = true;
    }

    private static void EnsurePrimitiveTriangleStrokeBuildCapacity(int required)
    {
        if (_buildPrimitiveTriangleStrokes != null && required <= _buildPrimitiveTriangleStrokes.Length)
        {
            return;
        }

        var capacity = _buildPrimitiveTriangleStrokes?.Length ?? 128;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<PrimitiveTriangleStrokeInstance>.Shared.Rent(capacity);
        if (_buildPrimitiveTriangleStrokes != null)
        {
            if (_buildPrimitiveTriangleStrokeCount != 0)
            {
                Array.Copy(_buildPrimitiveTriangleStrokes, replacement, _buildPrimitiveTriangleStrokeCount);
            }
            ArrayPool<PrimitiveTriangleStrokeInstance>.Shared.Return(_buildPrimitiveTriangleStrokes);
        }
        _buildPrimitiveTriangleStrokes = replacement;
    }

    private static void EnsureStrokeInstanceBuildCapacity(int required)
    {
        if (_buildStrokeInstances != null && required <= _buildStrokeInstances.Length)
        {
            return;
        }

        var capacity = _buildStrokeInstances?.Length ?? 256;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<StrokeInstance>.Shared.Rent(capacity);
        if (_buildStrokeInstances != null)
        {
            if (_buildStrokeInstanceCount != 0)
            {
                Array.Copy(_buildStrokeInstances, replacement, _buildStrokeInstanceCount);
            }
            ArrayPool<StrokeInstance>.Shared.Return(_buildStrokeInstances);
        }
        _buildStrokeInstances = replacement;
    }

    private static void EnsureAnalyticBuildCapacity(int required)
    {
        if (_buildAnalytics != null && required <= _buildAnalytics.Length)
        {
            return;
        }

        var capacity = _buildAnalytics?.Length ?? 128;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<AnalyticInstance>.Shared.Rent(capacity);
        if (_buildAnalytics != null)
        {
            if (_buildAnalyticCount != 0)
            {
                Array.Copy(_buildAnalytics, replacement, _buildAnalyticCount);
            }
            ArrayPool<AnalyticInstance>.Shared.Return(_buildAnalytics);
        }
        _buildAnalytics = replacement;
    }

    private static void EnsureOutlineBuildCapacity(int required)
    {
        if (_buildOutlines != null && required <= _buildOutlines.Length)
        {
            return;
        }

        var capacity = _buildOutlines?.Length ?? 64;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<OutlineInstance>.Shared.Rent(capacity);
        if (_buildOutlines != null)
        {
            if (_buildOutlineCount != 0)
            {
                Array.Copy(_buildOutlines, replacement, _buildOutlineCount);
            }
            ArrayPool<OutlineInstance>.Shared.Return(_buildOutlines);
        }
        _buildOutlines = replacement;
    }

    private static void EnsureWorldTextInstanceBuildCapacity(int required)
    {
        if (_buildWorldTextInstances != null && required <= _buildWorldTextInstances.Length)
        {
            return;
        }

        var capacity = _buildWorldTextInstances?.Length ?? 128;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<WorldTextInstance>.Shared.Rent(capacity);
        if (_buildWorldTextInstances != null)
        {
            if (_buildWorldTextInstanceCount != 0)
            {
                Array.Copy(_buildWorldTextInstances, replacement, _buildWorldTextInstanceCount);
            }

            ArrayPool<WorldTextInstance>.Shared.Return(_buildWorldTextInstances);
        }
        _buildWorldTextInstances = replacement;
    }

    private static void EnsureSpriteBuildCapacity(int required)
    {
        if (_buildSprites != null && required <= _buildSprites.Length)
        {
            return;
        }

        var capacity = _buildSprites?.Length ?? 16;
        while (capacity < required)
        {
            capacity *= 2;
        }
        var replacement = ArrayPool<SpriteBinding>.Shared.Rent(capacity);
        if (_buildSprites != null)
        {
            if (_buildSpriteCount != 0)
            {
                Array.Copy(_buildSprites, replacement, _buildSpriteCount);
            }
            ArrayPool<SpriteBinding>.Shared.Return(_buildSprites, clearArray: false);
        }
        _buildSprites = replacement;
    }

    private static void EnsureTextInstanceBuildCapacity(int required)
    {
        if (_buildTextInstances != null && required <= _buildTextInstances.Length)
        {
            return;
        }

        var capacity = _buildTextInstances?.Length ?? 256;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<TextInstance>.Shared.Rent(capacity);
        if (_buildTextInstances != null)
        {
            if (_buildTextInstanceCount != 0)
            {
                Array.Copy(_buildTextInstances, replacement, _buildTextInstanceCount);
            }
            ArrayPool<TextInstance>.Shared.Return(_buildTextInstances);
        }
        _buildTextInstances = replacement;
    }

    private static void EnsureCustomSdfBindingBuildCapacity(int required)
    {
        if (_buildCustomSdfs != null && required <= _buildCustomSdfs.Length)
        {
            return;
        }

        var capacity = _buildCustomSdfs?.Length ?? 8;
        while (capacity < required)
        {
            capacity *= 2;
        }

        var replacement = ArrayPool<CustomSdfBinding>.Shared.Rent(capacity);
        if (_buildCustomSdfs != null)
        {
            if (_buildCustomSdfCount != 0)
            {
                Array.Copy(_buildCustomSdfs, replacement, _buildCustomSdfCount);
            }
            ArrayPool<CustomSdfBinding>.Shared.Return(_buildCustomSdfs, clearArray: false);
        }
        _buildCustomSdfs = replacement;
    }

    private static void ResetBuildRun(bool returnArrays)
    {
        if (returnArrays)
        {
            if (_buildMeshVertices != null)
            {
                ArrayPool<MeshVertex>.Shared.Return(_buildMeshVertices);
            }
            if (_buildPrimitiveTriangleStrokes != null)
            {
                ArrayPool<PrimitiveTriangleStrokeInstance>.Shared.Return(_buildPrimitiveTriangleStrokes);
            }
            if (_buildStrokeInstances != null)
            {
                ArrayPool<StrokeInstance>.Shared.Return(_buildStrokeInstances);
            }
            if (_buildWorldLines != null)
            {
                ArrayPool<WorldLineInstance>.Shared.Return(_buildWorldLines);
            }
            if (_buildWorldCurves != null)
            {
                ArrayPool<WorldCurveInstance>.Shared.Return(_buildWorldCurves);
            }
            if (_buildWorldProjectedArrows != null)
            {
                ArrayPool<WorldProjectedArrowInstance>.Shared.Return(_buildWorldProjectedArrows);
            }
            if (_buildWorldProjectedShapes != null)
            {
                ArrayPool<WorldProjectedShapeInstance>.Shared.Return(_buildWorldProjectedShapes);
            }
            if (_buildWorldProjectedSdfs != null)
            {
                for (var i = 0; i < _buildWorldProjectedSdfCount; ++i)
                {
                    if (_buildWorldProjectedSdfs[i].View != null)
                    {
                        _buildWorldProjectedSdfs[i].View->Release();
                    }
                }
                ArrayPool<WorldProjectedSdfBinding>.Shared.Return(_buildWorldProjectedSdfs, clearArray: false);
            }
            if (_buildWorldLineTransforms != null)
            {
                ArrayPool<WorldLineTransform>.Shared.Return(_buildWorldLineTransforms);
            }
            if (_buildAnalytics != null)
            {
                ArrayPool<AnalyticInstance>.Shared.Return(_buildAnalytics);
            }
            if (_buildOutlines != null)
            {
                ArrayPool<OutlineInstance>.Shared.Return(_buildOutlines);
            }
            if (_buildTextInstances != null)
            {
                ArrayPool<TextInstance>.Shared.Return(_buildTextInstances);
            }
            if (_buildWorldTextInstances != null)
            {
                ArrayPool<WorldTextInstance>.Shared.Return(_buildWorldTextInstances);
            }
            if (_buildSprites != null)
            {
                for (var i = 0; i < _buildSpriteCount; ++i)
                {
                    var view = _buildSprites[i].View;
                    if (view != null)
                    {
                        view->Release();
                    }
                }
                ArrayPool<SpriteBinding>.Shared.Return(_buildSprites, clearArray: false);
            }
            if (_buildCustomSdfs != null)
            {
                for (var i = 0; i < _buildCustomSdfCount; ++i)
                {
                    if (_buildCustomSdfs[i].View != null)
                    {
                        _buildCustomSdfs[i].View->Release();
                    }
                }
                ArrayPool<CustomSdfBinding>.Shared.Return(_buildCustomSdfs, clearArray: false);
            }
            if (_buildSegments != null)
            {
                ArrayPool<DrawSegment>.Shared.Return(_buildSegments);
            }
        }

        _buildMeshVertices = null;
        _buildPrimitiveTriangleStrokes = null;
        _buildStrokeInstances = null;
        _buildWorldLines = null;
        _buildWorldCurves = null;
        _buildWorldProjectedArrows = null;
        _buildWorldProjectedShapes = null;
        _buildWorldProjectedSdfs = null;
        _buildWorldLineTransforms = null;
        _buildAnalytics = null;
        _buildOutlines = null;
        _buildTextInstances = null;
        _buildWorldTextInstances = null;
        _buildSprites = null;
        _buildCustomSdfs = null;
        _buildSegments = null;
        _buildMeshVertexCount = 0;
        _buildArenaSdfMaskOutlineStart = -1;
        _buildPrimitiveTriangleStrokeCount = 0;
        _buildStrokeInstanceCount = 0;
        _buildWorldLineCount = 0;
        _buildWorldCurveCount = 0;
        _buildWorldProjectedArrowCount = 0;
        _buildWorldProjectedShapeCount = 0;
        _buildWorldProjectedSdfCount = 0;
        _buildWorldLineTransformCount = 0;
        _buildWorldLineConstantsValid = false;
        _buildAnalyticCount = 0;
        _buildOutlineCount = 0;
        _buildTextInstanceCount = 0;
        _buildWorldTextInstanceCount = 0;
        _buildSpriteCount = 0;
        _buildSegmentCount = 0;
        _buildNeedsStencil = false;
        _buildUsesZoneWave = false;
        _buildModifiesDepthState = false;
        _buildArenaSdf = null;
        _buildOutlineSdfConstants = default;
        _buildCustomSdfCount = 0;
    }
}

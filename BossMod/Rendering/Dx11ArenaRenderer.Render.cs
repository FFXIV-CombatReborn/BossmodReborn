using Dalamud.Bindings.ImGui;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    private static void RenderBatchCallback(ImDrawList* parentList, ImDrawCmd* cmd)
    {
        // The ImGui callback may run concurrently with plugin hot-reload teardown. Serialize the
        // complete callback, including its finally/state restoration, against Shutdown so none of
        // the global D3D11 objects can be released while native driver calls are in flight.
        lock (_rendererLock)
        {
            if (_shutDown)
            {
                return;
            }

            RenderBatchCallbackImpl(parentList, cmd);
        }
    }

    private static void RenderBatchCallbackImpl(ImDrawList* parentList, ImDrawCmd* cmd)
    {
        BatchPacket? packet = null;

        ID3D11Buffer* oldVertexBuffer = null;
        ID3D11Buffer* oldIndexBuffer = null;
        ID3D11InputLayout* oldInputLayout = null;
        ID3D11VertexShader* oldVertexShader = null;
        ID3D11PixelShader* oldPixelShader = null;
        // The arena renderer owns PS resource slots t1-t7. Text uses t3, world-space scene
        // occlusion uses FFXIV scene depth at t4, the per-pixel character classification uses t5,
        // and terrain-projected polygon/arena SDFs use t6/t7. Native UI ordering is structural.
        var oldPsSrvs = stackalloc ID3D11ShaderResourceView*[8];
        var oldAuxSamplers = stackalloc ID3D11SamplerState*[3];
        var oldAuxConstantBuffers = stackalloc ID3D11Buffer*[2];
        // Scratch storage must be allocated outside try/finally: Reuse these two slots for world VS capture, bind and restore
        var worldLineBufferScratch = stackalloc ID3D11Buffer*[2];
        for (var i = 0; i < 8; ++i)
        {
            oldPsSrvs[i] = null;
        }
        for (var i = 0; i < 3; ++i)
        {
            oldAuxSamplers[i] = null;
        }
        oldAuxConstantBuffers[0] = null;
        oldAuxConstantBuffers[1] = null;
        ID3D11ShaderResourceView* fontAtlasSrv = null;
        var capturedSrvFirstSlot = 0u;
        var capturedSrvCount = 0u;
        var capturedSamplerFirstSlot = 0u;
        var capturedSamplerCount = 0u;
        var capturedConstantBufferFirstSlot = 0u;
        var capturedConstantBufferCount = 0u;
        ID3D11Buffer* oldWorldLineVsConstantBuffers0 = null;
        ID3D11Buffer* oldWorldLineVsConstantBuffers1 = null;
        ID3D11Buffer* oldWorldLinePsConstantBuffer = null;
        ID3D11Buffer* oldWorldProjectedSdfPsConstantBuffer = null;
        ID3D11Buffer* oldZoneWavePsConstantBuffer = null;
        var worldLineVsConstantBuffersCaptured = false;
        var worldLineVsConstantBufferCount = 0u;
        var worldLinePsConstantBufferCaptured = false;
        var worldProjectedSdfPsConstantBufferCaptured = false;
        var zoneWavePsConstantBufferCaptured = false;
        ID3D11DepthStencilState* oldDepthStencilState = null;
        ID3D11RenderTargetView* oldRenderTarget = null;
        ID3D11DepthStencilView* oldDepthStencilView = null;
        var oldStride = 0u;
        var oldOffset = 0u;
        DXGI_FORMAT oldIndexFormat = default;
        var oldIndexOffset = 0u;
        var oldStencilRef = 0u;
        var coreStateCaptured = false;
        var indexStateCaptured = false;
        var depthStateCaptured = false;
        var auxSrvStateCaptured = false;
        var auxSamplerStateCaptured = false;
        var auxConstantBufferStateCaptured = false;
        var renderTargetCaptured = false;

        try
        {
            if (cmd == null || cmd->UserCallbackData == null || !_isInitialized)
            {
                return;
            }

            packet = RemovePacket((nint)cmd->UserCallbackData);
            if (packet == null)
            {
                return;
            }
            if (packet.IsWorldOverlayPresent)
            {
                PresentWorldOverlay(packet.FramebufferWidth, packet.FramebufferHeight, packet.SubmitFrame, packet.ScreenRiskColor, packet.ScreenRiskPhase);
                return;
            }
            if (packet.Segments == null || packet.SegmentCount == 0)
            {
                return;
            }

            // Reject fully clipped callbacks before touching dynamic buffers or D3D state. This matters for collapsed/partially hidden arena windows where ImGui still carries the callback
            var clip = cmd->ClipRect;
            var coX = packet.ClipOffset.X;
            var coY = packet.ClipOffset.Y;
            var csX = packet.ClipScale.X;
            var csY = packet.ClipScale.Y;
            var clipMinX = (clip.X - coX) * csX;
            var clipMinY = (clip.Y - coY) * csY;
            var clipMaxX = (clip.Z - coX) * csX;
            var clipMaxY = (clip.W - coY) * csY;
            if (clipMaxX <= clipMinX || clipMaxY <= clipMinY)
            {
                return;
            }

            // If the native layer cannot allocate during startup/device pressure, keep world
            // primitives visible as an ordinary background draw for this frame. They remain free of
            // the particle-corrupted alpha mask even in this degraded path.
            if (packet.WorldOverlayTarget && !EnsureWorldOverlayResources(packet.FramebufferWidth, packet.FramebufferHeight, packet.SubmitFrame))
            {
                packet.WorldOverlayTarget = false;
            }

            var uploadBytes = packet.UploadBytes;
            if (uploadBytes != 0 && !EnsureUploadVertexBuffer(uploadBytes))
            {
                return;
            }
            if (packet.NeedsStencil && !EnsureStencilTarget(packet.FramebufferWidth, packet.FramebufferHeight))
            {
                return;
            }
            var populateStencil = packet.NeedsStencil && _renderedStencilKey != packet.StencilKey;

            if (uploadBytes != 0)
            {
                UploadPacket(packet, uploadBytes);
            }

            // Capture only state this callback actually needs to restore. ImGui already uses TRIANGLELIST, and normal ImGui draw commands program their own scissor rectangles
            _context->IAGetVertexBuffers(0u, 1u, &oldVertexBuffer, &oldStride, &oldOffset);
            _context->IAGetInputLayout(&oldInputLayout);
            _context->VSGetShader(&oldVertexShader, null, null);
            _context->PSGetShader(&oldPixelShader, null, null);
            coreStateCaptured = true;

            if (packet.UsesZoneWave && _zoneWaveConstantBuffer != null)
            {
                _context->PSGetConstantBuffers(7u, 1u, &oldZoneWavePsConstantBuffer);
                zoneWavePsConstantBufferCaptured = true;
                UploadZoneWaveConstants(packet.SubmitFrame);
                var zoneWaveConstants = _zoneWaveConstantBuffer;
                _context->PSSetConstantBuffers(7u, 1u, &zoneWaveConstants);
            }

            var usesIndexedQuad = packet.AnalyticCount != 0 || packet.OutlineCount != 0 || packet.TextInstanceCount != 0 || packet.WorldTextInstanceCount != 0 ||
                packet.StrokeInstanceCount != 0 || packet.WorldLineCount != 0 || packet.WorldCurveCount != 0 || packet.WorldProjectedArrowCount != 0 || packet.WorldProjectedShapeCount != 0 || packet.NeedsStencil;
            if (usesIndexedQuad)
            {
                // A transient startup allocation failure must not permanently disable every indexed
                // primitive until plugin reload. Retry lazily on each frame that actually needs it.
                if (!EnsureQuadIndexBuffer())
                {
                    return;
                }

                _context->IAGetIndexBuffer(&oldIndexBuffer, &oldIndexFormat, &oldIndexOffset);
                _context->IASetIndexBuffer(_quadIndexBuffer, (DXGI_FORMAT)42 /* R32_UINT */, 0u);
                indexStateCaptured = true;
            }

            var usesArenaSdf = packet.ArenaSdfView != null && (packet.OutlineCount != 0 || packet.NeedsStencil);
            var usesCustomSdf = packet.CustomSdfCount != 0;
            var usesWorldProjectedSdf = packet.WorldProjectedSdfCount != 0;
            var usesSdf = usesArenaSdf || usesCustomSdf || usesWorldProjectedSdf;
            var usesText = packet.TextInstanceCount != 0 || packet.WorldTextInstanceCount != 0;
            var usesWorldProjection = packet.WorldLineCount != 0 || packet.WorldCurveCount != 0 || packet.WorldProjectedArrowCount != 0 || packet.WorldProjectedShapeCount != 0 || packet.WorldTextInstanceCount != 0;
            var usesWorldTransforms = packet.WorldLineCount != 0 || packet.WorldCurveCount != 0;
            if (usesWorldProjection)
            {
                if (usesWorldTransforms && packet.WorldLineTransforms == null)
                {
                    return;
                }

                worldLineVsConstantBufferCount = usesWorldTransforms ? 2u : 1u;
                _context->VSGetConstantBuffers(1u, worldLineVsConstantBufferCount, worldLineBufferScratch);
                oldWorldLineVsConstantBuffers0 = worldLineBufferScratch[0];
                oldWorldLineVsConstantBuffers1 = usesWorldTransforms ? worldLineBufferScratch[1] : null;
                worldLineVsConstantBuffersCaptured = true;

                UploadWorldLineConstants(ref packet.WorldLineConstants);
                worldLineBufferScratch[0] = _worldLineConstantBuffer;
                if (usesWorldTransforms)
                {
                    UploadWorldLineTransforms(packet.WorldLineTransforms!, packet.WorldLineTransformCount);
                    worldLineBufferScratch[1] = _worldLineTransformBuffer;
                }
                _context->VSSetConstantBuffers(1u, worldLineVsConstantBufferCount, worldLineBufferScratch);

                // stroke_ps is shared by screen and world strokes. World VS paths mark their pixels
                // with flag bit 2; projected receivers additionally use scene classification at t5.
                _context->PSGetConstantBuffers(4u, 1u, &oldWorldLinePsConstantBuffer);
                worldLinePsConstantBufferCaptured = true;
                var worldConstants = _worldLineConstantBuffer;
                _context->PSSetConstantBuffers(4u, 1u, &worldConstants);

                if (packet.WorldProjectedShapeCount != 0)
                {
                    _context->PSGetConstantBuffers(5u, 1u, &oldWorldProjectedSdfPsConstantBuffer);
                    worldProjectedSdfPsConstantBufferCaptured = true;
                    var projectedSdfConstants = _worldProjectedSdfConstantBuffer;
                    _context->PSSetConstantBuffers(5u, 1u, &projectedSdfConstants);

                }
            }

            // The build path records whether any segment explicitly switches depth/stencil mode,
            // avoiding an ordered-segment rescan in this latency-sensitive callback
            if (packet.NeedsStencil || packet.ModifiesDepthState)
            {
                _context->OMGetDepthStencilState(&oldDepthStencilState, &oldStencilRef);
                depthStateCaptured = true;
            }

            if (usesText)
            {
                // Text samples the renderer-owned immutable MSDF atlas. It is created once during
                // Initialize and released only while holding _rendererLock in Shutdown, so glyph UVs
                // and the texture identity are a permanent matched pair for this renderer generation.
                fontAtlasSrv = _arenaFontAtlasView;
            }

            var usesWorldSceneDepth = usesWorldProjection && packet.SceneDepthView != null;
            var usesProjectedReceivers = packet.WorldProjectedArrowCount != 0 || packet.WorldProjectedShapeCount != 0;
            var usesWorldSceneInfo = usesProjectedReceivers && packet.SceneInfoView != null;
            var highestAuxSrvSlot = usesWorldProjectedSdf ? 7u : usesWorldSceneInfo ? 5u : usesWorldSceneDepth ? 4u : usesText ? 3u : usesSdf ? 2u : 0u;
            if (highestAuxSrvSlot != 0u)
            {
                // Capture one contiguous t1..tN range. This preserves any backend-owned resources in
                // the gaps while allowing world-space strokes to temporarily occupy t4.
                _context->PSGetShaderResources(1u, highestAuxSrvSlot, oldPsSrvs + 1);
                capturedSrvFirstSlot = 1u;
                capturedSrvCount = highestAuxSrvSlot;
                auxSrvStateCaptured = true;
            }

            if (usesWorldSceneDepth)
            {
                var sceneDepth = packet.SceneDepthView;
                _context->PSSetShaderResources(4u, 1u, &sceneDepth);
            }
            if (usesWorldSceneInfo)
            {
                var sceneInfo = packet.SceneInfoView;
                _context->PSSetShaderResources(5u, 1u, &sceneInfo);
            }
            if (usesSdf && usesText)
            {
                _context->PSGetSamplers(1u, 3u, oldAuxSamplers);
                capturedSamplerFirstSlot = 1u;
                capturedSamplerCount = 3u;
                auxSamplerStateCaptured = true;
            }
            else if (usesSdf)
            {
                _context->PSGetSamplers(1u, 1u, oldAuxSamplers);
                capturedSamplerFirstSlot = 1u;
                capturedSamplerCount = 1u;
                auxSamplerStateCaptured = true;
            }
            else if (usesText)
            {
                _context->PSGetSamplers(3u, 1u, oldAuxSamplers + 2);
                capturedSamplerFirstSlot = 3u;
                capturedSamplerCount = 1u;
                auxSamplerStateCaptured = true;
            }

            if (usesArenaSdf && usesCustomSdf)
            {
                _context->PSGetConstantBuffers(1u, 2u, oldAuxConstantBuffers);
                capturedConstantBufferFirstSlot = 1u;
                capturedConstantBufferCount = 2u;
                auxConstantBufferStateCaptured = true;
            }
            else if (usesArenaSdf)
            {
                _context->PSGetConstantBuffers(1u, 1u, oldAuxConstantBuffers);
                capturedConstantBufferFirstSlot = 1u;
                capturedConstantBufferCount = 1u;
                auxConstantBufferStateCaptured = true;
            }
            else if (usesCustomSdf)
            {
                _context->PSGetConstantBuffers(2u, 1u, oldAuxConstantBuffers + 1);
                capturedConstantBufferFirstSlot = 2u;
                capturedConstantBufferCount = 1u;
                auxConstantBufferStateCaptured = true;
            }

            // The MSDF atlas is renderer-owned; t1-t3 above are captured only so this callback can
            // restore the backend's state afterward.
            if (packet.NeedsStencil || packet.WorldOverlayTarget)
            {
                _context->OMGetRenderTargets(1u, &oldRenderTarget, &oldDepthStencilView);
                renderTargetCaptured = true;
            }

            if (packet.WorldOverlayTarget)
            {
                if (_worldOverlayBaseFrame != packet.SubmitFrame)
                {
                    var transparent = stackalloc float[4];
                    transparent[0] = transparent[1] = transparent[2] = transparent[3] = 0f;
                    _context->ClearRenderTargetView(_worldOverlayBaseRenderTarget, transparent);
                    _worldOverlayBaseFrame = packet.SubmitFrame;
                }
                var overlayTarget = _worldOverlayBaseRenderTarget;
                _context->OMSetRenderTargets(1u, &overlayTarget, null);
            }

            var scissor = new RECT
            {
                left = Math.Max(0, (int)clipMinX),
                top = Math.Max(0, (int)clipMinY),
                right = Math.Min(packet.FramebufferWidth, (int)clipMaxX),
                bottom = Math.Min(packet.FramebufferHeight, (int)clipMaxY),
            };
            if (scissor.right <= scissor.left || scissor.bottom <= scissor.top)
            {
                return;
            }

            _context->RSSetScissorRects(1u, &scissor);

            // Track actual IA/VB/VS family separately from the pixel shader. All outline variants
            // share one vertex path; CustomSdfFill shares the mesh vertex path.
            const byte vertexNone = 0, vertexMesh = 1, vertexStroke = 2, vertexAnalytic = 3, vertexOutline = 4, vertexText = 5, vertexWorldLine = 6, vertexWorldCurve = 7, vertexPrimitiveTriangleStroke = 8, vertexWorldProjectedArrow = 9, vertexWorldProjectedShape = 10, vertexWorldText = 11;
            var boundVertexFamily = vertexNone;
            ID3D11PixelShader* boundPixelShader = null;
            var boundCustomSdfBinding = -1;
            var boundWorldShapeSdfBinding = int.MinValue;
            var boundWorldArenaSdfBinding = int.MinValue;
            var boundSpriteBinding = -1; // -1 means renderer font atlas is currently bound at t3

            if (usesArenaSdf)
            {
                UploadOutlineSdfConstants(packet.OutlineSdfConstants);
            }

            // Constant-buffer objects are packet-invariant. Bind b1/b2 once up front; custom-SDF
            // binding changes only need to update b2 contents and t2 afterwards.
            if (usesArenaSdf && usesCustomSdf)
            {
                var sdfConstants = stackalloc ID3D11Buffer*[2];
                sdfConstants[0] = _outlineSdfConstantBuffer;
                sdfConstants[1] = _customSdfConstantBuffer;
                _context->PSSetConstantBuffers(1u, 2u, sdfConstants);
            }
            else if (usesArenaSdf)
            {
                var sdfConstants = _outlineSdfConstantBuffer;
                _context->PSSetConstantBuffers(1u, 1u, &sdfConstants);
            }
            else if (usesCustomSdf)
            {
                var sdfConstants = _customSdfConstantBuffer;
                _context->PSSetConstantBuffers(2u, 1u, &sdfConstants);
            }

            // Arena SDF (t1) and text atlas (t3) can be installed together when both are used.
            // Preserve the captured t2 value until/if the first custom-SDF segment replaces it.
            if (usesArenaSdf && usesText && fontAtlasSrv != null)
            {
                var views = stackalloc ID3D11ShaderResourceView*[3];
                views[0] = packet.ArenaSdfView;
                views[1] = oldPsSrvs[2];
                views[2] = fontAtlasSrv;
                _context->PSSetShaderResources(1u, 3u, views);
            }
            else
            {
                if (usesArenaSdf)
                {
                    var sdfView = packet.ArenaSdfView;
                    _context->PSSetShaderResources(1u, 1u, &sdfView);
                }
                if (usesText && fontAtlasSrv != null)
                {
                    var textView = fontAtlasSrv;
                    _context->PSSetShaderResources(3u, 1u, &textView);
                }
            }

            // s1 and s3 use the same sampler. When both are needed, update the contiguous s1-s3
            // range in one driver call while preserving the captured s2 binding.
            if (usesSdf && usesText)
            {
                var samplers = stackalloc ID3D11SamplerState*[3];
                samplers[0] = _arenaSdfSampler;
                samplers[1] = oldAuxSamplers[1];
                samplers[2] = _arenaSdfSampler;
                _context->PSSetSamplers(1u, 3u, samplers);
            }
            else if (usesSdf)
            {
                var sdfSampler = _arenaSdfSampler;
                _context->PSSetSamplers(1u, 1u, &sdfSampler);
            }
            else if (usesText)
            {
                var textSampler = _arenaSdfSampler;
                _context->PSSetSamplers(3u, 1u, &textSampler);
            }

            if (packet.NeedsStencil)
            {
                if (populateStencil)
                {
                    // Populate our private stencil buffer only once for this arena. The DSV is private
                    // to Dx11ArenaRenderer, so its contents remain valid across intervening ImGui draw
                    // commands and later callbacks until another arena generation replaces it.
                    _context->ClearDepthStencilView(_stencilView, 0x2 /* D3D11_CLEAR_STENCIL */, 1f, 0);
                    // Stencil generation is intentionally colorless. The visible arena background
                    // is drawn immediately afterward as a solid bounds quad through this exact mask.
                    _context->OMSetRenderTargets(0u, null, _stencilView);
                    _context->OMSetDepthStencilState(_stencilWriteState, 1u);
                    BindPipeline(vertexOutline, _arenaSdfStencilPixelShader, ref boundVertexFamily, ref boundPixelShader);
                    _context->DrawIndexedInstanced(6u, 1u, 0u, 0, (uint)packet.ArenaSdfMaskOutlineStart);
                    _renderedStencilKey = packet.StencilKey;
                }

                // Pair the active ImGui RTV with our private stencil for all arena-clipped draws
                var rtv = packet.WorldOverlayTarget ? _worldOverlayBaseRenderTarget : oldRenderTarget;
                _context->OMSetRenderTargets(1, &rtv, _stencilView);
                _context->OMSetDepthStencilState(_stencilTestState, 1u);
            }

            // 0 = inherited/unknown, 1 = arena stencil test, 2 = stencil disabled.
            var boundDepthMode = packet.NeedsStencil ? 1 : 0;
            var segments = packet.Segments!;
            var count = packet.SegmentCount;
            for (var segmentIndex = 0; segmentIndex < count; ++segmentIndex)
            {
                var segment = segments[segmentIndex];
                switch (segment.Kind)
                {
                    case SegmentKind.CustomSdfFill:
                        if (!packet.NeedsStencil || !BindCustomSdf(packet, segment.CustomSdfBinding, ref boundCustomSdfBinding))
                        {
                            break;
                        }

                        // Arena clipping comes from the already-populated stencil, just like the ZoneRelPoly path
                        // The pixel shader evaluates the custom SDF and applies a centered one-pixel coverage ramp at its boundary
                        if (boundDepthMode != 1)
                        {
                            _context->OMSetDepthStencilState(_stencilTestState, 1u);
                            boundDepthMode = 1;
                        }
                        BindPipeline(vertexMesh, _customSdfFillPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->Draw((uint)segment.Count, (uint)segment.Start);
                        break;

                    case SegmentKind.AnalyticOutline:
                        if (packet.ArenaSdfView == null)
                        {
                            break;
                        }

                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _outlineShapePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.AnalyticOutlineUnclipped:
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _outlineUnclippedPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.ArenaSdfOutline:
                        if (packet.ArenaSdfView == null)
                        {
                            break;
                        }

                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _arenaSdfOutlinePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.CustomSdfOutline:
                        if (packet.ArenaSdfView == null || !BindCustomSdf(packet, segment.CustomSdfBinding, ref boundCustomSdfBinding))
                        {
                            break;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _customOutlinePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.AnalyticClipEdgeOverlay:
                        if (packet.ArenaSdfView == null)
                        {
                            break;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _outlineClipEdgePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.CustomClipEdgeOverlay:
                        if (packet.ArenaSdfView == null || !BindCustomSdf(packet, segment.CustomSdfBinding, ref boundCustomSdfBinding))
                        {
                            break;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexOutline, _customClipEdgePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.Text:
                        if (fontAtlasSrv == null)
                        {
                            break;
                        }
                        if (boundSpriteBinding != -1)
                        {
                            var textView = fontAtlasSrv;
                            _context->PSSetShaderResources(3u, 1u, &textView);
                            boundSpriteBinding = -1;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexText, _textPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.WorldText:
                        if (fontAtlasSrv == null)
                        {
                            break;
                        }
                        if (boundSpriteBinding != -1)
                        {
                            var textView = fontAtlasSrv;
                            _context->PSSetShaderResources(3u, 1u, &textView);
                            boundSpriteBinding = -1;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexWorldText, _worldTextPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;

                    case SegmentKind.Sprite:
                        var binding = segment.SpriteBinding;
                        if ((uint)binding >= (uint)packet.SpriteCount || packet.Sprites == null)
                        {
                            break;
                        }
                        if (boundSpriteBinding != binding)
                        {
                            var spriteView = packet.Sprites[binding].View;
                            if (spriteView == null)
                            {
                                break;
                            }

                            _context->PSSetShaderResources(3u, 1u, &spriteView);
                            boundSpriteBinding = binding;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexText, _spritePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.ScreenAnalytic:
                        // Fixed-size screen decorations are intentionally not clipped by ArenaBounds
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexAnalytic, _analyticPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.WorldLine:
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexWorldLine, _strokePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.WorldCurve:
                        if (segment.CustomSdfBinding <= 0)
                        {
                            break;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexWorldCurve, _strokePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        var indicesPerCurve = (uint)segment.CustomSdfBinding * 6u;
                        _context->DrawIndexedInstanced(indicesPerCurve, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.WorldProjectedArrow:
                        // The arrow pixel shader samples scene depth to reconstruct the visible world surface;
                        // it is projected onto that surface rather than depth-occluded like line geometry
                        if (packet.SceneDepthView == null)
                        {
                            break;
                        }
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexWorldProjectedArrow, _worldProjectedArrowPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.WorldProjectedShape:
                        if (packet.SceneDepthView == null)
                        {
                            break;
                        }
                        BindWorldProjectedSdfs(packet, segment.CustomSdfBinding, segment.SpriteBinding, ref boundWorldShapeSdfBinding, ref boundWorldArenaSdfBinding);
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexWorldProjectedShape, _worldProjectedShapePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.Stroke:
                        // Polylines are intentionally unclipped, matching the existing primitive path
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexStroke, _strokePixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                    case SegmentKind.PrimitiveTriangleStroke:
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexPrimitiveTriangleStroke, _meshPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawInstanced(18u, (uint)segment.Count, 0u, (uint)segment.Start);
                        break;
                    case SegmentKind.PrimitiveMesh:
                        // General-purpose primitives are intentionally not clipped to ArenaBounds
                        // Keep the ImGui window scissor, but bypass our private arena stencil
                        if (boundDepthMode != 2)
                        {
                            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);
                            boundDepthMode = 2;
                        }
                        BindPipeline(vertexMesh, _meshPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->Draw((uint)segment.Count, (uint)segment.Start);
                        break;
                    case SegmentKind.Mesh:
                        if (packet.NeedsStencil && boundDepthMode != 1)
                        {
                            _context->OMSetDepthStencilState(_stencilTestState, 1u);
                            boundDepthMode = 1;
                        }
                        BindPipeline(vertexMesh, _meshPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->Draw((uint)segment.Count, (uint)segment.Start);
                        break;
                    case SegmentKind.Analytic:
                        if (packet.NeedsStencil && boundDepthMode != 1)
                        {
                            _context->OMSetDepthStencilState(_stencilTestState, 1u);
                            boundDepthMode = 1;
                        }
                        BindPipeline(vertexAnalytic, _analyticPixelShader, ref boundVertexFamily, ref boundPixelShader);
                        _context->DrawIndexedInstanced(6u, (uint)segment.Count, 0u, 0, (uint)segment.Start);
                        break;
                }
            }
        }
        finally
        {
            if (renderTargetCaptured)
            {
                if (oldRenderTarget != null)
                {
                    var restoreRtv = oldRenderTarget;
                    _context->OMSetRenderTargets(1u, &restoreRtv, oldDepthStencilView);
                }
                else
                {
                    _context->OMSetRenderTargets(0u, null, oldDepthStencilView);
                }
            }

            if (depthStateCaptured)
            {
                _context->OMSetDepthStencilState(oldDepthStencilState, oldStencilRef);
            }

            if (worldLineVsConstantBuffersCaptured)
            {
                worldLineBufferScratch[0] = oldWorldLineVsConstantBuffers0;
                worldLineBufferScratch[1] = oldWorldLineVsConstantBuffers1;
                _context->VSSetConstantBuffers(1u, worldLineVsConstantBufferCount, worldLineBufferScratch);
            }
            if (worldLinePsConstantBufferCaptured)
            {
                _context->PSSetConstantBuffers(4u, 1u, &oldWorldLinePsConstantBuffer);
            }
            if (worldProjectedSdfPsConstantBufferCaptured)
            {
                _context->PSSetConstantBuffers(5u, 1u, &oldWorldProjectedSdfPsConstantBuffer);
            }
            if (zoneWavePsConstantBufferCaptured)
            {
                _context->PSSetConstantBuffers(7u, 1u, &oldZoneWavePsConstantBuffer);
            }

            if (indexStateCaptured)
            {
                _context->IASetIndexBuffer(oldIndexBuffer, oldIndexFormat, oldIndexOffset);
            }

            if (coreStateCaptured)
            {
                _context->IASetVertexBuffers(0u, 1u, &oldVertexBuffer, &oldStride, &oldOffset);
                _context->IASetInputLayout(oldInputLayout);
                _context->VSSetShader(oldVertexShader, null, 0u);
                _context->PSSetShader(oldPixelShader, null, 0u);
            }

            if (auxSrvStateCaptured)
            {
                _context->PSSetShaderResources(capturedSrvFirstSlot, capturedSrvCount, oldPsSrvs + (int)capturedSrvFirstSlot);
            }
            if (auxSamplerStateCaptured)
            {
                _context->PSSetSamplers(capturedSamplerFirstSlot, capturedSamplerCount, oldAuxSamplers + (int)capturedSamplerFirstSlot - 1);
            }
            if (auxConstantBufferStateCaptured)
            {
                _context->PSSetConstantBuffers(capturedConstantBufferFirstSlot, capturedConstantBufferCount, oldAuxConstantBuffers + (int)capturedConstantBufferFirstSlot - 1);
            }

            // No scissor restore is needed: the DX11 ImGui backend applies a fresh scissor to every
            // following normal draw command, while custom callbacks are responsible for their own

            if (oldIndexBuffer != null)
            {
                oldIndexBuffer->Release();
            }
            if (oldVertexBuffer != null)
            {
                oldVertexBuffer->Release();
            }
            if (oldInputLayout != null)
            {
                oldInputLayout->Release();
            }
            if (oldVertexShader != null)
            {
                oldVertexShader->Release();
            }
            if (oldPixelShader != null)
            {
                oldPixelShader->Release();
            }
            if (auxSrvStateCaptured)
            {
                var first = (int)capturedSrvFirstSlot;
                var end = first + (int)capturedSrvCount;
                for (var i = first; i < end; ++i)
                {
                    if (oldPsSrvs[i] != null)
                    {
                        oldPsSrvs[i]->Release();
                    }
                }
            }
            if (auxSamplerStateCaptured)
            {
                var first = (int)capturedSamplerFirstSlot - 1;
                var end = first + (int)capturedSamplerCount;
                for (var i = first; i < end; ++i)
                {
                    if (oldAuxSamplers[i] != null)
                    {
                        oldAuxSamplers[i]->Release();
                    }
                }
            }
            if (auxConstantBufferStateCaptured)
            {
                var first = (int)capturedConstantBufferFirstSlot - 1;
                var end = first + (int)capturedConstantBufferCount;
                for (var i = first; i < end; ++i)
                {
                    if (oldAuxConstantBuffers[i] != null)
                    {
                        oldAuxConstantBuffers[i]->Release();
                    }
                }
            }
            if (oldWorldLineVsConstantBuffers0 != null)
            {
                oldWorldLineVsConstantBuffers0->Release();
            }
            if (oldWorldLineVsConstantBuffers1 != null)
            {
                oldWorldLineVsConstantBuffers1->Release();
            }
            if (oldWorldLinePsConstantBuffer != null)
            {
                oldWorldLinePsConstantBuffer->Release();
            }
            if (oldWorldProjectedSdfPsConstantBuffer != null)
            {
                oldWorldProjectedSdfPsConstantBuffer->Release();
            }
            if (oldZoneWavePsConstantBuffer != null)
            {
                oldZoneWavePsConstantBuffer->Release();
            }
            if (oldDepthStencilState != null)
            {
                oldDepthStencilState->Release();
            }
            if (oldRenderTarget != null)
            {
                oldRenderTarget->Release();
            }
            if (oldDepthStencilView != null)
            {
                oldDepthStencilView->Release();
            }

            if (packet != null)
            {
                ReturnPacketArrays(packet);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SameWorldLineConstants(ref WorldLineConstants a, ref WorldLineConstants b)
        => a.ViewProj.Equals(b.ViewProj) && a.InvViewProj.Equals(b.InvViewProj) && a.NearPlane == b.NearPlane && a.Viewport == b.Viewport && a.RasterScale == b.RasterScale
            && a.SceneDepthParams == b.SceneDepthParams && a.SceneInfoParams == b.SceneInfoParams;

    private static void UploadWorldLineConstants(ref WorldLineConstants constants)
    {
        if (_uploadedWorldLineConstantsValid && SameWorldLineConstants(ref _lastUploadedWorldLineConstants, ref constants))
        {
            return;
        }

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        _context->Map((ID3D11Resource*)_worldLineConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);
        try
        {
            *(WorldLineConstants*)mapped.pData = constants;
            _lastUploadedWorldLineConstants = constants;
            _uploadedWorldLineConstantsValid = true;
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_worldLineConstantBuffer, 0u);
        }
    }

    private static void UploadWorldLineTransforms(WorldLineTransform[] transforms, int count)
    {
        var isIdentityOnly = count == 1 && transforms[0].Equals(WorldLineTransform.Identity);
        if (isIdentityOnly && _worldLineTransformIdentityUploaded)
        {
            return;
        }

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        _context->Map((ID3D11Resource*)_worldLineTransformBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);
        try
        {
            fixed (WorldLineTransform* source = transforms)
            {
                var bytes = (nuint)(count * sizeof(WorldLineTransform));
                Buffer.MemoryCopy(source, mapped.pData, (nuint)(MaxWorldLineTransforms * sizeof(WorldLineTransform)), bytes);
            }
            _worldLineTransformIdentityUploaded = isIdentityOnly;
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_worldLineTransformBuffer, 0u);
        }
    }

    private static void BindVertexFamily(byte family)
    {
        var buffer = _uploadVertexBuffer;
        switch (family)
        {
            case 1: // mesh
                {
                    var stride = (uint)sizeof(MeshVertex);
                    var offset = _uploadMeshOffsetBytes;
                    _context->IASetInputLayout(_meshInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_meshVertexShader, null, 0u);
                    break;
                }
            case 8: // compact primitive triangle stroke; layout is intentionally analytic-compatible
                {
                    var stride = (uint)sizeof(PrimitiveTriangleStrokeInstance);
                    var offset = _uploadPrimitiveTriangleStrokeOffsetBytes;
                    _context->IASetInputLayout(_primitiveTriangleStrokeInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_primitiveTriangleStrokeVertexShader, null, 0u);
                    break;
                }
            case 2: // stroke
                {
                    var stride = (uint)sizeof(StrokeInstance);
                    var offset = _uploadStrokeOffsetBytes;
                    _context->IASetInputLayout(_strokeInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_strokeVertexShader, null, 0u);
                    break;
                }
            case 6: // world line instance
                {
                    var stride = (uint)sizeof(WorldLineInstance);
                    var offset = _uploadWorldLineOffsetBytes;
                    _context->IASetInputLayout(_worldLineInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_worldLineVertexShader, null, 0u);
                    break;
                }
            case 7: // procedural world curve instance
                {
                    var stride = (uint)sizeof(WorldCurveInstance);
                    var offset = _uploadWorldCurveOffsetBytes;
                    _context->IASetInputLayout(_worldCurveInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_worldCurveVertexShader, null, 0u);
                    break;
                }
            case 9: // terrain-projected world arrow
                {
                    var stride = (uint)sizeof(WorldProjectedArrowInstance);
                    var offset = _uploadWorldProjectedArrowOffsetBytes;
                    _context->IASetInputLayout(_worldProjectedArrowInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_worldProjectedArrowVertexShader, null, 0u);
                    break;
                }
            case 10: // terrain-projected MiniArena shape
                {
                    var stride = (uint)sizeof(WorldProjectedShapeInstance);
                    var offset = _uploadWorldProjectedShapeOffsetBytes;
                    _context->IASetInputLayout(_worldProjectedShapeInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_worldProjectedShapeVertexShader, null, 0u);
                    break;
                }
            case 11: // camera-facing world text/icon billboard
                {
                    var stride = (uint)sizeof(WorldTextInstance);
                    var offset = _uploadWorldTextOffsetBytes;
                    _context->IASetInputLayout(_worldTextInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_worldTextVertexShader, null, 0u);
                    break;
                }
            case 3: // analytic
                {
                    var stride = (uint)sizeof(AnalyticInstance);
                    var offset = _uploadAnalyticOffsetBytes;
                    _context->IASetInputLayout(_analyticInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_analyticVertexShader, null, 0u);
                    break;
                }
            case 4: // outline
                {
                    var stride = (uint)sizeof(OutlineInstance);
                    var offset = _uploadOutlineOffsetBytes;
                    _context->IASetInputLayout(_outlineShapeInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_outlineShapeVertexShader, null, 0u);
                    break;
                }
            case 5: // text
                {
                    var stride = (uint)sizeof(TextInstance);
                    var offset = _uploadTextOffsetBytes;
                    _context->IASetInputLayout(_textInputLayout);
                    _context->IASetVertexBuffers(0u, 1u, &buffer, &stride, &offset);
                    _context->VSSetShader(_textVertexShader, null, 0u);
                    break;
                }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool BindCustomSdf(BatchPacket packet, int bindingIndex, ref int boundBindingIndex)
    {
        if ((uint)bindingIndex >= (uint)packet.CustomSdfCount || packet.CustomSdfs == null)
        {
            return false;
        }
        if (boundBindingIndex == bindingIndex)
        {
            return true;
        }

        ref var binding = ref packet.CustomSdfs[bindingIndex];
        if (binding.View == null)
        {
            return false;
        }

        UploadCustomSdfConstants(binding.Constants);
        var view = binding.View;
        _context->PSSetShaderResources(2u, 1u, &view);
        boundBindingIndex = bindingIndex;
        return true;
    }

    private static void BindWorldProjectedSdfs(BatchPacket packet, int shapeBindingIndex, int arenaBindingIndex,
        ref int boundShapeBindingIndex, ref int boundArenaBindingIndex)
    {
        if (shapeBindingIndex == boundShapeBindingIndex && arenaBindingIndex == boundArenaBindingIndex)
        {
            return;
        }

        var constants = default(WorldProjectedSdfConstants);
        var views = stackalloc ID3D11ShaderResourceView*[2];
        views[0] = null;
        views[1] = null;
        if (packet.WorldProjectedSdfs != null)
        {
            if ((uint)shapeBindingIndex < (uint)packet.WorldProjectedSdfCount)
            {
                ref var binding = ref packet.WorldProjectedSdfs[shapeBindingIndex];
                views[0] = binding.View;
                constants.ShapeSdfMap = binding.Map;
                constants.Flags.X = binding.View != null ? 1f : 0f;
            }
            if ((uint)arenaBindingIndex < (uint)packet.WorldProjectedSdfCount)
            {
                ref var binding = ref packet.WorldProjectedSdfs[arenaBindingIndex];
                views[1] = binding.View;
                constants.ArenaSdfMap = binding.Map;
                constants.Flags.Y = binding.View != null ? 1f : 0f;
            }
        }

        UploadWorldProjectedSdfConstants(constants);
        // A packet with no projected SDF bindings must not touch t6/t7: those slots were not captured,
        // and the zero flags already guarantee the shader never samples them. This also removes one
        // driver call from the common analytic projected-shape path.
        if (packet.WorldProjectedSdfCount != 0)
        {
            _context->PSSetShaderResources(6u, 2u, views);
        }
        boundShapeBindingIndex = shapeBindingIndex;
        boundArenaBindingIndex = arenaBindingIndex;
    }

    private static void BindPipeline(byte vertexFamily, ID3D11PixelShader* pixelShader, ref byte boundVertexFamily, ref ID3D11PixelShader* boundPixelShader)
    {
        if (boundVertexFamily != vertexFamily)
        {
            BindVertexFamily(vertexFamily);
            boundVertexFamily = vertexFamily;
        }
        if (boundPixelShader != pixelShader)
        {
            _context->PSSetShader(pixelShader, null, 0u);
            boundPixelShader = pixelShader;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AlignUploadOffset(int value) => (value + 15) & ~15;

    private static void PreparePacketUploadLayout(BatchPacket packet)
    {
        var offset = 0;

        packet.MeshOffsetBytes = (uint)offset;
        offset += packet.MeshVertexCount * sizeof(MeshVertex);

        offset = AlignUploadOffset(offset);
        packet.PrimitiveTriangleStrokeOffsetBytes = (uint)offset;
        offset += packet.PrimitiveTriangleStrokeCount * sizeof(PrimitiveTriangleStrokeInstance);

        offset = AlignUploadOffset(offset);
        packet.StrokeOffsetBytes = (uint)offset;
        offset += packet.StrokeInstanceCount * sizeof(StrokeInstance);

        offset = AlignUploadOffset(offset);
        packet.WorldLineOffsetBytes = (uint)offset;
        offset += packet.WorldLineCount * sizeof(WorldLineInstance);

        offset = AlignUploadOffset(offset);
        packet.WorldCurveOffsetBytes = (uint)offset;
        offset += packet.WorldCurveCount * sizeof(WorldCurveInstance);

        offset = AlignUploadOffset(offset);
        packet.WorldProjectedArrowOffsetBytes = (uint)offset;
        offset += packet.WorldProjectedArrowCount * sizeof(WorldProjectedArrowInstance);

        offset = AlignUploadOffset(offset);
        packet.WorldProjectedShapeOffsetBytes = (uint)offset;
        offset += packet.WorldProjectedShapeCount * sizeof(WorldProjectedShapeInstance);

        offset = AlignUploadOffset(offset);
        packet.AnalyticOffsetBytes = (uint)offset;
        offset += packet.AnalyticCount * sizeof(AnalyticInstance);

        offset = AlignUploadOffset(offset);
        packet.OutlineOffsetBytes = (uint)offset;
        offset += packet.OutlineCount * sizeof(OutlineInstance);

        offset = AlignUploadOffset(offset);
        packet.TextOffsetBytes = (uint)offset;
        offset += packet.TextInstanceCount * sizeof(TextInstance);

        offset = AlignUploadOffset(offset);
        packet.WorldTextOffsetBytes = (uint)offset;
        offset += packet.WorldTextInstanceCount * sizeof(WorldTextInstance);

        packet.UploadBytes = offset;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ApplyPacketUploadOffsets(BatchPacket packet, int baseOffset)
    {
        var add = (uint)baseOffset;
        _uploadMeshOffsetBytes = packet.MeshOffsetBytes + add;
        _uploadPrimitiveTriangleStrokeOffsetBytes = packet.PrimitiveTriangleStrokeOffsetBytes + add;
        _uploadStrokeOffsetBytes = packet.StrokeOffsetBytes + add;
        _uploadWorldLineOffsetBytes = packet.WorldLineOffsetBytes + add;
        _uploadWorldCurveOffsetBytes = packet.WorldCurveOffsetBytes + add;
        _uploadWorldProjectedArrowOffsetBytes = packet.WorldProjectedArrowOffsetBytes + add;
        _uploadWorldProjectedShapeOffsetBytes = packet.WorldProjectedShapeOffsetBytes + add;
        _uploadAnalyticOffsetBytes = packet.AnalyticOffsetBytes + add;
        _uploadOutlineOffsetBytes = packet.OutlineOffsetBytes + add;
        _uploadTextOffsetBytes = packet.TextOffsetBytes + add;
        _uploadWorldTextOffsetBytes = packet.WorldTextOffsetBytes + add;
    }

    private static void UploadPacket(BatchPacket packet, int totalBytes)
    {
        // Start each render frame with DISCARD, then append later packets with NO_OVERWRITE while
        // capacity permits. This avoids forcing a resource rename/discard for every custom-SDF packet.
        var baseOffset = 0;
        var mapType = (D3D11_MAP)4; // WRITE_DISCARD
        if (!packet.IsDeferredOverlay && _uploadRenderFrame == packet.SubmitFrame)
        {
            var candidate = AlignUploadOffset(_uploadCursorBytes);
            if (candidate <= _uploadVertexCapacityBytes - totalBytes)
            {
                baseOffset = candidate;
                mapType = (D3D11_MAP)5; // WRITE_NO_OVERWRITE
            }
        }
        else
        {
            // A deferred clipping-edge overlay deliberately DISCARDs even within the same frame.
            // D3D11 resource renaming keeps preceding border draws on the old backing allocation,
            // while this final replay gets isolated storage and therefore cannot alias their data.
            _uploadRenderFrame = packet.SubmitFrame;
        }

        ApplyPacketUploadOffsets(packet, baseOffset);

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        _context->Map((ID3D11Resource*)_uploadVertexBuffer, 0, mapType, 0, &mapped);
        try
        {
            var basePtr = (byte*)mapped.pData;

            if (packet.MeshVertexCount != 0)
            {
                var sourceArray = packet.MeshVertices;
                var bytes = (nuint)(packet.MeshVertexCount * sizeof(MeshVertex));
                fixed (MeshVertex* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadMeshOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadMeshOffsetBytes), bytes);
                }
            }

            if (packet.PrimitiveTriangleStrokeCount != 0)
            {
                var sourceArray = packet.PrimitiveTriangleStrokes;
                var bytes = (nuint)(packet.PrimitiveTriangleStrokeCount * sizeof(PrimitiveTriangleStrokeInstance));
                fixed (PrimitiveTriangleStrokeInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadPrimitiveTriangleStrokeOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadPrimitiveTriangleStrokeOffsetBytes), bytes);
                }
            }

            if (packet.StrokeInstanceCount != 0)
            {
                var sourceArray = packet.StrokeInstances;
                var bytes = (nuint)(packet.StrokeInstanceCount * sizeof(StrokeInstance));
                fixed (StrokeInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadStrokeOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadStrokeOffsetBytes), bytes);
                }
            }

            if (packet.WorldLineCount != 0)
            {
                var sourceArray = packet.WorldLines;
                var bytes = (nuint)(packet.WorldLineCount * sizeof(WorldLineInstance));
                fixed (WorldLineInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadWorldLineOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadWorldLineOffsetBytes), bytes);
                }
            }

            if (packet.WorldCurveCount != 0)
            {
                var sourceArray = packet.WorldCurves;
                var bytes = (nuint)(packet.WorldCurveCount * sizeof(WorldCurveInstance));
                fixed (WorldCurveInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadWorldCurveOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadWorldCurveOffsetBytes), bytes);
                }
            }

            if (packet.WorldProjectedArrowCount != 0)
            {
                var sourceArray = packet.WorldProjectedArrows;
                var bytes = (nuint)(packet.WorldProjectedArrowCount * sizeof(WorldProjectedArrowInstance));
                fixed (WorldProjectedArrowInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadWorldProjectedArrowOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadWorldProjectedArrowOffsetBytes), bytes);
                }
            }

            if (packet.WorldProjectedShapeCount != 0)
            {
                var sourceArray = packet.WorldProjectedShapes;
                var bytes = (nuint)(packet.WorldProjectedShapeCount * sizeof(WorldProjectedShapeInstance));
                fixed (WorldProjectedShapeInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadWorldProjectedShapeOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadWorldProjectedShapeOffsetBytes), bytes);
                }
            }

            if (packet.AnalyticCount != 0)
            {
                var sourceArray = packet.Analytics;
                var bytes = (nuint)(packet.AnalyticCount * sizeof(AnalyticInstance));
                fixed (AnalyticInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadAnalyticOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadAnalyticOffsetBytes), bytes);
                }
            }

            if (packet.OutlineCount != 0)
            {
                var sourceArray = packet.Outlines;
                var bytes = (nuint)(packet.OutlineCount * sizeof(OutlineInstance));
                fixed (OutlineInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadOutlineOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadOutlineOffsetBytes), bytes);
                }
            }

            if (packet.TextInstanceCount != 0)
            {
                var sourceArray = packet.TextInstances;
                var bytes = (nuint)(packet.TextInstanceCount * sizeof(TextInstance));
                fixed (TextInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadTextOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadTextOffsetBytes), bytes);
                }
            }

            if (packet.WorldTextInstanceCount != 0)
            {
                var sourceArray = packet.WorldTextInstances;
                var bytes = (nuint)(packet.WorldTextInstanceCount * sizeof(WorldTextInstance));
                fixed (WorldTextInstance* source = sourceArray)
                {
                    Buffer.MemoryCopy(source, basePtr + (int)_uploadWorldTextOffsetBytes, (nuint)(_uploadVertexCapacityBytes - (int)_uploadWorldTextOffsetBytes), bytes);
                }
            }
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_uploadVertexBuffer, 0u);
            _uploadCursorBytes = AlignUploadOffset(baseOffset + totalBytes);
        }
    }
}

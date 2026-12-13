using Dalamud.Bindings.ImGui;
using System.Buffers;
using System.Diagnostics;
using System.Threading;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    private static string FormatHResult(HRESULT hr) => $"0x{(uint)(int)hr:X8}";

    private static void LogD3D11Failure(string operation, HRESULT hr, string? details = null)
    {
        var removedReason = _device != null ? _device->GetDeviceRemovedReason() : default;
        var suffix = string.IsNullOrEmpty(details) ? string.Empty : $", {details}";
        Service.Log($"DX11 renderer: {operation} failed: HRESULT={FormatHResult(hr)}, deviceRemovedReason={FormatHResult(removedReason)}{suffix}");
    }

    private static void LogD3D11FailureThrottled(ref long lastTimestamp, string operation, HRESULT hr, string? details = null)
    {
        var now = Stopwatch.GetTimestamp();
        if (lastTimestamp != 0 && now - lastTimestamp < D3D11RetryFailureLogIntervalTicks)
        {
            return;
        }

        lastTimestamp = now;
        LogD3D11Failure(operation, hr, details);
    }

    private static void UploadZoneWaveConstants(int submitFrame)
    {
        // All packets submitted by one ImGui frame should share a phase. Besides avoiding tiny visual
        // seams across layer/stencil packets, this reduces a dynamic constant-buffer map to once/frame.
        if (_zoneWaveConstantBuffer == null || _zoneWaveUploadFrame == submitFrame)
        {
            return;
        }

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        var hr = _context->Map((ID3D11Resource*)_zoneWaveConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);
        if (hr >= 0)
        {
            var elapsedSeconds = (float)((Stopwatch.GetTimestamp() - ZoneWaveEpoch) / (double)Stopwatch.Frequency);
            *(ZoneWaveConstants*)mapped.pData = new ZoneWaveConstants { Params = new Vector4(elapsedSeconds, 0f, 0f, 0f) };
            _context->Unmap((ID3D11Resource*)_zoneWaveConstantBuffer, 0u);
            _zoneWaveUploadFrame = submitFrame;
        }
    }

    private static bool CreateArenaSdfPipelineResources()
    {
        D3D11_SAMPLER_DESC samplerDesc = default;
        samplerDesc.Filter = (D3D11_FILTER)0x15; // MIN_MAG_MIP_LINEAR
        samplerDesc.AddressU = (D3D11_TEXTURE_ADDRESS_MODE)3; // CLAMP
        samplerDesc.AddressV = (D3D11_TEXTURE_ADDRESS_MODE)3;
        samplerDesc.AddressW = (D3D11_TEXTURE_ADDRESS_MODE)3;
        samplerDesc.MaxAnisotropy = 1u;
        samplerDesc.MipLODBias = 0f; // explicit -0.5 bias is applied to SampleGrad gradients in the SDF shaders
        samplerDesc.ComparisonFunc = (D3D11_COMPARISON_FUNC)1; // NEVER
        samplerDesc.MinLOD = 0f;
        samplerDesc.MaxLOD = float.MaxValue;

        ID3D11SamplerState* sampler = null;
        var samplerHr = _device->CreateSamplerState(&samplerDesc, &sampler);
        if (samplerHr < 0 || sampler == null)
        {
            LogD3D11Failure("CreateSamplerState(arena SDF sampler)", samplerHr);
            return false;
        }
        _arenaSdfSampler = sampler;

        if (!CreateDynamicConstantBuffer((uint)sizeof(OutlineSdfConstants), "outline SDF constants", out _outlineSdfConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)sizeof(OutlineSdfConstants), "custom SDF constants", out _customSdfConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)sizeof(ZoneWaveConstants), "zone-wave constants", out _zoneWaveConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)sizeof(WorldOverlayConstants), "world-overlay constants", out _worldOverlayConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)sizeof(WorldProjectedSdfConstants), "world-projected SDF constants", out _worldProjectedSdfConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)sizeof(WorldLineConstants), "world-line constants", out _worldLineConstantBuffer) ||
            !CreateDynamicConstantBuffer((uint)(MaxWorldLineTransforms * sizeof(WorldLineTransform)), "world-line transforms", out _worldLineTransformBuffer))
        {
            return false;
        }

        // The quad index buffer is the only startup resource we deliberately allow to be transiently
        // unavailable. Actor triangles use non-indexed draws, so publishing the renderer lets those
        // remain visible while RenderBatchCallback retries this allocation on subsequent frames.
        _ = EnsureQuadIndexBuffer();
        return true;
    }

    private static bool CreateDynamicConstantBuffer(uint byteWidth, string name, out ID3D11Buffer* buffer)
    {
        buffer = null;
        D3D11_BUFFER_DESC desc = default;
        desc.ByteWidth = byteWidth;
        desc.Usage = (D3D11_USAGE)2; // D3D11_USAGE_DYNAMIC
        desc.BindFlags = 0x4u; // D3D11_BIND_CONSTANT_BUFFER
        desc.CPUAccessFlags = 0x10000u; // D3D11_CPU_ACCESS_WRITE

        ID3D11Buffer* created = null;
        var hr = _device->CreateBuffer(&desc, null, &created);
        if (hr < 0 || created == null)
        {
            LogD3D11Failure($"CreateBuffer({name})", hr, $"bytes={byteWidth}");
            return false;
        }

        buffer = created;
        return true;
    }

    private static bool EnsureQuadIndexBuffer()
    {
        if (_quadIndexBuffer != null)
        {
            return true;
        }
        if (_device == null)
        {
            return false;
        }

        // One shared index buffer serves both ordinary single quads and procedural WorldCurve runs.
        // Build it with immutable initial data in the CreateBuffer call so a transient creation failure
        // never leaves a null resource passed to UpdateSubresource.
        var quadIndexCount = MaxIndexedWorldCurveLines * 6;
        D3D11_BUFFER_DESC desc = default;
        desc.ByteWidth = (uint)(quadIndexCount * sizeof(uint));
        desc.Usage = 0; // D3D11_USAGE_DEFAULT
        desc.BindFlags = 0x2u; // D3D11_BIND_INDEX_BUFFER

        var quadIndices = ArrayPool<uint>.Shared.Rent(quadIndexCount);
        try
        {
            for (var line = 0; line < MaxIndexedWorldCurveLines; ++line)
            {
                var vertex = (uint)(line * 4);
                var index = line * 6;
                quadIndices[index] = vertex;
                quadIndices[index + 1] = vertex + 1u;
                quadIndices[index + 2] = vertex + 2u;
                quadIndices[index + 3] = vertex;
                quadIndices[index + 4] = vertex + 2u;
                quadIndices[index + 5] = vertex + 3u;
            }

            fixed (uint* indices = quadIndices)
            {
                D3D11_SUBRESOURCE_DATA initialData = default;
                initialData.pSysMem = indices;

                ID3D11Buffer* created = null;
                var hr = _device->CreateBuffer(&desc, &initialData, &created);
                if (hr < 0 || created == null)
                {
                    LogD3D11FailureThrottled(ref _lastQuadIndexBufferFailureLogTimestamp,
                        "CreateBuffer(shared quad index buffer)", hr, $"bytes={desc.ByteWidth}, indices={quadIndexCount}");
                    return false;
                }

                _lastQuadIndexBufferFailureLogTimestamp = 0;
                _quadIndexBuffer = created;
                return true;
            }
        }
        finally
        {
            ArrayPool<uint>.Shared.Return(quadIndices);
        }
    }

    private static bool EnsureUploadVertexBuffer(int requiredBytes)
    {
        if (_uploadVertexBuffer != null && requiredBytes <= _uploadVertexCapacityBytes)
        {
            return true;
        }

        Release(ref _uploadVertexBuffer);
        _uploadRenderFrame = -1;
        _uploadCursorBytes = 0;
        var capacity = Math.Max(128 * 1024, _uploadVertexCapacityBytes);
        while (capacity < requiredBytes)
        {
            capacity *= 2;
        }

        if (!CreateDynamicVertexBuffer(capacity, out _uploadVertexBuffer))
        {
            _uploadVertexCapacityBytes = 0;
            return false;
        }

        _uploadVertexCapacityBytes = capacity;
        return true;
    }

    private static bool CreateDynamicVertexBuffer(int byteWidth, out ID3D11Buffer* buffer)
    {
        buffer = null;
        D3D11_BUFFER_DESC desc = default;
        desc.ByteWidth = (uint)byteWidth;
        desc.Usage = (D3D11_USAGE)2; // D3D11_USAGE_DYNAMIC
        desc.BindFlags = 0x1u; // D3D11_BIND_VERTEX_BUFFER
        desc.CPUAccessFlags = 0x10000u; // D3D11_CPU_ACCESS_WRITE

        ID3D11Buffer* created = null;
        var hr = _device->CreateBuffer(&desc, null, &created);
        if (hr < 0 || created == null)
        {
            LogD3D11FailureThrottled(ref _lastUploadVertexBufferFailureLogTimestamp,
                "CreateBuffer(dynamic upload vertex buffer)", hr, $"bytes={byteWidth}");
            return false;
        }

        _lastUploadVertexBufferFailureLogTimestamp = 0;
        buffer = created;
        return true;
    }

    private static bool EnsureStencilTarget(int width, int height)
    {
        if (_stencilView != null && _stencilWidth == width && _stencilHeight == height)
        {
            return true;
        }
        if (_device == null || width <= 0 || height <= 0)
        {
            return false;
        }

        // Create the replacement first. If allocation fails under transient device/VRAM pressure,
        // leave the previous target intact rather than publishing a null DSV or dereferencing a null texture.
        D3D11_TEXTURE2D_DESC desc = default;
        desc.Width = (uint)width;
        desc.Height = (uint)height;
        desc.MipLevels = 1u;
        desc.ArraySize = 1u;
        desc.Format = (DXGI_FORMAT)45; // DXGI_FORMAT_D24_UNORM_S8_UINT
        desc.SampleDesc.Count = 1u;
        desc.SampleDesc.Quality = 0u;
        desc.Usage = 0; // D3D11_USAGE_DEFAULT
        desc.BindFlags = 0x40u; // D3D11_BIND_DEPTH_STENCIL

        ID3D11Texture2D* texture = null;
        var hr = _device->CreateTexture2D(&desc, null, &texture);
        if (hr < 0 || texture == null)
        {
            LogD3D11FailureThrottled(ref _lastStencilTargetFailureLogTimestamp,
                "CreateTexture2D(arena stencil target)", hr, $"size={width}x{height}, format=D24_UNORM_S8_UINT");
            return false;
        }

        ID3D11DepthStencilView* view = null;
        hr = _device->CreateDepthStencilView((ID3D11Resource*)texture, null, &view);
        texture->Release(); // the view takes its own resource reference on success
        if (hr < 0 || view == null)
        {
            LogD3D11FailureThrottled(ref _lastStencilTargetFailureLogTimestamp,
                "CreateDepthStencilView(arena stencil target)", hr, $"size={width}x{height}");
            return false;
        }

        _lastStencilTargetFailureLogTimestamp = 0;
        Release(ref _stencilView);
        _stencilView = view;
        _stencilWidth = width;
        _stencilHeight = height;
        _renderedStencilKey = 0L;
        return true;
    }

    private static bool CreateStencilStates()
    {
        if (!CreateStencilState(write: true, out _stencilWriteState) || !CreateStencilState(write: false, out _stencilTestState) || !CreateStencilDisabledState(out _stencilDisabledState))
        {
            return false;
        }
        return true;
    }

    private static bool CreateStencilState(bool write, out ID3D11DepthStencilState* state)
    {
        state = null;
        D3D11_DEPTH_STENCIL_DESC desc = default;
        desc.DepthEnable = BOOL.FALSE;
        desc.DepthWriteMask = 0; // ZERO
        desc.DepthFunc = (D3D11_COMPARISON_FUNC)8;      // ALWAYS
        desc.StencilEnable = BOOL.TRUE;
        desc.StencilReadMask = 0xFF;
        desc.StencilWriteMask = write ? (byte)0xFF : (byte)0;

        D3D11_DEPTH_STENCILOP_DESC face = default;
        face.StencilFailOp = (D3D11_STENCIL_OP)1;       // KEEP
        face.StencilDepthFailOp = (D3D11_STENCIL_OP)1;  // KEEP
        face.StencilPassOp = (D3D11_STENCIL_OP)(write ? 3 : 1); // REPLACE : KEEP
        face.StencilFunc = (D3D11_COMPARISON_FUNC)(write ? 8 : 3); // ALWAYS : EQUAL
        desc.FrontFace = face;
        desc.BackFace = face;

        ID3D11DepthStencilState* created = null;
        var hr = _device->CreateDepthStencilState(&desc, &created);
        if (hr < 0 || created == null)
        {
            LogD3D11Failure($"CreateDepthStencilState(arena stencil {(write ? "write" : "test")})", hr);
            return false;
        }
        state = created;
        return true;
    }

    private static bool CreateStencilDisabledState(out ID3D11DepthStencilState* state)
    {
        state = null;
        D3D11_DEPTH_STENCIL_DESC desc = default;
        desc.DepthEnable = BOOL.FALSE;
        desc.DepthWriteMask = 0;
        desc.DepthFunc = (D3D11_COMPARISON_FUNC)8; // ALWAYS
        desc.StencilEnable = BOOL.FALSE;

        ID3D11DepthStencilState* created = null;
        var hr = _device->CreateDepthStencilState(&desc, &created);
        if (hr < 0 || created == null)
        {
            LogD3D11Failure("CreateDepthStencilState(stencil disabled)", hr);
            return false;
        }
        state = created;
        return true;
    }

    private static void PrepareFrame()
    {
        var frame = ImGui.GetFrameCount();
        // MiniArena submission and the renderer callback can overlap across the ImGui/render
        // boundary. Keep frame cleanup synchronized with callback packet removal; otherwise a new
        // frame can reclaim a packet before its queued draw callback consumes it
        if (Volatile.Read(ref _submitFrame) == frame)
        {
            return;
        }

        // Packet lifetime is owned by the queued ImGui callback, not by the ImGui frame number.
        // UI submission can advance to frame N+1 while the render thread is still consuming frame N.
        // Reclaiming PendingPackets here races RenderBatchCallback: the callback can subsequently
        // receive a valid packet id that has already been removed/repooled and silently draw nothing.
        // Successfully queued packets are removed and returned by RenderBatchCallback's finally block.
        // Failed AddCallback registrations clean themselves up at the call site, and Shutdown() remains
        // the final owner for callbacks that are genuinely abandoned during teardown
        Volatile.Write(ref _submitFrame, frame);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static BatchPacket RentBatchPacket()
        => BatchPacketPool.TryPop(out var packet) ? packet : new BatchPacket();

    private static nint RegisterPacket(BatchPacket packet)
    {
        packet.SubmitFrame = Volatile.Read(ref _submitFrame);
        // Every packet originates from a prepared arena/run, so frame cleanup already happened in
        // EnsureArenaPrepared. Synchronize ownership with RenderBatchCallback/PrepareFrame
        lock (PendingPackets)
        {
            nint id;
            do
            {
                id = (nint)(++_nextPacketId);
            } while (id == 0 || PendingPackets.ContainsKey(id));

            PendingPackets.Add(id, packet);
            return id;
        }
    }

    private static BatchPacket? RemovePacket(nint id)
    {
        lock (PendingPackets)
        {
            return !PendingPackets.Remove(id, out var packet) ? null : packet;
        }
    }

    private static void ReturnPacketArrays(BatchPacket packet)
    {
        if (packet.ArenaSdfView != null)
        {
            packet.ArenaSdfView->Release();
        }
        if (packet.SceneDepthView != null)
        {
            packet.SceneDepthView->Release();
        }
        if (packet.SceneInfoView != null)
        {
            packet.SceneInfoView->Release();
        }
        if (packet.CustomSdfs != null)
        {
            var count = packet.CustomSdfCount;
            for (var i = 0; i < count; ++i)
            {
                var view = packet.CustomSdfs[i].View;
                if (view != null)
                {
                    view->Release();
                }
            }
            ArrayPool<CustomSdfBinding>.Shared.Return(packet.CustomSdfs, clearArray: false);
        }
        if (packet.WorldProjectedSdfs != null)
        {
            var count = packet.WorldProjectedSdfCount;
            for (var i = 0; i < count; ++i)
            {
                var view = packet.WorldProjectedSdfs[i].View;
                if (view != null)
                {
                    view->Release();
                }
            }
            ArrayPool<WorldProjectedSdfBinding>.Shared.Return(packet.WorldProjectedSdfs, clearArray: false);
        }
        if (packet.Sprites != null)
        {
            var count = packet.SpriteCount;
            for (var i = 0; i < count; ++i)
            {
                var view = packet.Sprites[i].View;
                if (view != null)
                {
                    view->Release();
                }
            }
            ArrayPool<SpriteBinding>.Shared.Return(packet.Sprites, clearArray: false);
        }
        if (packet.MeshVertices is MeshVertex[] mv)
        {
            ArrayPool<MeshVertex>.Shared.Return(mv);
        }
        if (packet.PrimitiveTriangleStrokes is PrimitiveTriangleStrokeInstance[] pts)
        {
            ArrayPool<PrimitiveTriangleStrokeInstance>.Shared.Return(pts);
        }
        if (packet.StrokeInstances is StrokeInstance[] sv)
        {
            ArrayPool<StrokeInstance>.Shared.Return(sv);
        }
        if (packet.WorldLines is WorldLineInstance[] wli)
        {
            ArrayPool<WorldLineInstance>.Shared.Return(wli);
        }
        if (packet.WorldCurves is WorldCurveInstance[] wc)
        {
            ArrayPool<WorldCurveInstance>.Shared.Return(wc);
        }
        if (packet.WorldProjectedArrows is WorldProjectedArrowInstance[] wpa)
        {
            ArrayPool<WorldProjectedArrowInstance>.Shared.Return(wpa);
        }
        if (packet.WorldProjectedShapes is WorldProjectedShapeInstance[] wps)
        {
            ArrayPool<WorldProjectedShapeInstance>.Shared.Return(wps);
        }
        if (packet.WorldLineTransforms is WorldLineTransform[] wlt)
        {
            ArrayPool<WorldLineTransform>.Shared.Return(wlt);
        }
        if (packet.Analytics is AnalyticInstance[] a)
        {
            ArrayPool<AnalyticInstance>.Shared.Return(a);
        }
        if (packet.Outlines is OutlineInstance[] o)
        {
            ArrayPool<OutlineInstance>.Shared.Return(o);
        }
        if (packet.TextInstances is TextInstance[] t)
        {
            ArrayPool<TextInstance>.Shared.Return(t);
        }
        if (packet.WorldTextInstances is WorldTextInstance[] wt)
        {
            ArrayPool<WorldTextInstance>.Shared.Return(wt);
        }
        if (packet.Segments is DrawSegment[] s)
        {
            ArrayPool<DrawSegment>.Shared.Return(s);
        }

        packet.MeshVertices = null;
        packet.MeshVertexCount = 0;
        packet.ArenaSdfMaskOutlineStart = -1;
        packet.PrimitiveTriangleStrokes = null;
        packet.PrimitiveTriangleStrokeCount = 0;
        packet.StrokeInstances = null;
        packet.StrokeInstanceCount = 0;
        packet.WorldLines = null;
        packet.WorldLineCount = 0;
        packet.WorldCurves = null;
        packet.WorldCurveCount = 0;
        packet.WorldProjectedArrows = null;
        packet.WorldProjectedArrowCount = 0;
        packet.WorldProjectedShapes = null;
        packet.WorldProjectedShapeCount = 0;
        packet.WorldProjectedSdfs = null;
        packet.WorldProjectedSdfCount = 0;
        packet.WorldLineTransforms = null;
        packet.WorldLineTransformCount = 0;
        packet.WorldLineConstants = default;
        packet.SceneDepthView = null;
        packet.SceneInfoView = null;
        packet.Analytics = null;
        packet.AnalyticCount = 0;
        packet.Outlines = null;
        packet.OutlineCount = 0;
        packet.TextInstances = null;
        packet.TextInstanceCount = 0;
        packet.WorldTextInstances = null;
        packet.WorldTextInstanceCount = 0;
        packet.Sprites = null;
        packet.SpriteCount = 0;
        packet.ArenaSdfView = null;
        packet.OutlineSdfConstants = default;
        packet.CustomSdfs = null;
        packet.CustomSdfCount = 0;
        packet.NeedsStencil = false;
        packet.UsesZoneWave = false;
        packet.ModifiesDepthState = false;
        packet.StencilKey = 0;
        packet.Segments = null;
        packet.SegmentCount = 0;
        packet.ClipOffset = default;
        packet.ClipScale = default;
        packet.FramebufferWidth = 0;
        packet.FramebufferHeight = 0;
        packet.UploadBytes = 0;
        packet.MeshOffsetBytes = 0u;
        packet.PrimitiveTriangleStrokeOffsetBytes = 0u;
        packet.StrokeOffsetBytes = 0u;
        packet.WorldLineOffsetBytes = 0u;
        packet.WorldCurveOffsetBytes = 0u;
        packet.WorldProjectedArrowOffsetBytes = 0u;
        packet.WorldProjectedShapeOffsetBytes = 0u;
        packet.AnalyticOffsetBytes = 0u;
        packet.OutlineOffsetBytes = 0u;
        packet.TextOffsetBytes = 0u;
        packet.WorldTextOffsetBytes = 0u;
        packet.SubmitFrame = -1;
        packet.WorldOverlayTarget = false;
        packet.IsWorldOverlayPresent = false;
        packet.ScreenRiskColor = default;
        packet.ScreenRiskPhase = 0f;
        packet.IsDeferredOverlay = false;
        BatchPacketPool.Push(packet);
    }

    private static void Release<T>(ref T* value) where T : unmanaged
    {
        if (value == null)
        {
            return;
        }

        // Every D3D11 interface begins with IUnknown; Release is slot-compatible. Cast through
        // IUnknown so this helper works for all TerraFX COM interface pointer types.
        ((IUnknown*)value)->Release();
        value = null;
    }
}

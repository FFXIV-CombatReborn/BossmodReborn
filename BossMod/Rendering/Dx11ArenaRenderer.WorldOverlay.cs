using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    private static bool EnsureWorldOverlayResources(int width, int height, int submitFrame)
    {
        var node = _worldOverlayNode;
        if (node == null || !node.IsAttached || width <= 0 || height <= 0)
        {
            return false;
        }

        var haveResources = _worldOverlayBaseTexture != null && _worldOverlayBaseRenderTarget != null && _worldOverlayBaseView != null &&
            _worldOverlayOutputTexture != null && _worldOverlayOutputRenderTarget != null && _worldOverlayOutputView != null;

        // The backing textures are allowed to be larger than the current framebuffer. AtkUldPart's
        // Width/Height select the visible top-left portion of the texture, so a smaller window can use
        // the existing allocation without stretching the old framebuffer or reallocating anything.
        if (haveResources && width <= _worldOverlayCapacityWidth && height <= _worldOverlayCapacityHeight)
        {
            node.SetDisplaySize(width, height);
            ResetWorldOverlayResizeDebounce();
            return true;
        }

        // Growth is the only reason to replace an existing allocation. Keep the old GPU resources
        // alive while the requested size is still changing so shrinking back within capacity is free.
        // Hide the native image during this short fallback period to avoid displaying stale content.
        if (!WorldOverlaySizeSettled(width, height, submitFrame))
        {
            if (haveResources)
            {
                node.SetDisplaySize(0, 0);
            }
            return false;
        }

        var allocationWidth = GrowWorldOverlayCapacity(width, _worldOverlayCapacityWidth);
        var allocationHeight = GrowWorldOverlayCapacity(height, _worldOverlayCapacityHeight);

        if (!CreateWorldOverlayTexture(allocationWidth, allocationHeight, out var baseTexture, out var baseRenderTarget, out var baseView))
        {
            return false;
        }

        var outputWrapper = node.CreateTexture(allocationWidth, allocationHeight);
        var outputTexture = outputWrapper != null ? (ID3D11Texture2D*)outputWrapper->D3D11Texture2D : null;
        var outputView = outputWrapper != null ? (ID3D11ShaderResourceView*)outputWrapper->D3D11ShaderResourceView : null;
        if (outputWrapper == null || outputTexture == null || outputView == null)
        {
            Release(ref baseView);
            Release(ref baseRenderTarget);
            Release(ref baseTexture);
            if (outputWrapper != null)
            {
                outputWrapper->DecRef();
            }
            return false;
        }

        // Hold renderer-side references independently from the native Texture wrapper owned by the node.
        outputTexture->AddRef();
        outputView->AddRef();
        ID3D11RenderTargetView* outputRenderTarget = null;
        var outputRtvHr = _device->CreateRenderTargetView((ID3D11Resource*)outputTexture, null, &outputRenderTarget);
        if (outputRtvHr < 0 || outputRenderTarget == null)
        {
            LogD3D11FailureThrottled(ref _lastWorldOverlayFailureLogTimestamp,
                "CreateRenderTargetView(world overlay output)", outputRtvHr, $"allocation={allocationWidth}x{allocationHeight}, display={width}x{height}");
            outputView->Release();
            outputTexture->Release();
            outputWrapper->DecRef();
            Release(ref baseView);
            Release(ref baseRenderTarget);
            Release(ref baseTexture);
            return false;
        }

        // SetTexture consumes outputWrapper and releases the node's previous wrapper. The display size
        // remains the real framebuffer size even though the new texture may include capacity headroom.
        node.SetTexture(outputWrapper, width, height);

        // Only after the replacement is complete do we release the renderer-side references to the
        // previous allocation. This keeps failure paths non-destructive and makes resize recovery cheap.
        ReleaseWorldOverlayResources();
        _worldOverlayBaseTexture = baseTexture;
        _worldOverlayBaseRenderTarget = baseRenderTarget;
        _worldOverlayBaseView = baseView;
        _worldOverlayOutputTexture = outputTexture;
        _worldOverlayOutputRenderTarget = outputRenderTarget;
        _worldOverlayOutputView = outputView;
        _worldOverlayCapacityWidth = allocationWidth;
        _worldOverlayCapacityHeight = allocationHeight;
        _worldOverlayBaseFrame = -1;
        return true;
    }

    private static int GrowWorldOverlayCapacity(int requested, int current)
    {
        // Align upward instead of allocating the exact window size. A small amount of headroom prevents
        // a one-pixel or small incremental resize from immediately creating another texture generation.
        var target = Math.Max(requested, current);
        var alignment = WorldOverlayCapacityAlignment;
        return (target + alignment - 1) / alignment * alignment;
    }

    private static bool WorldOverlaySizeSettled(int width, int height, int submitFrame)
    {
        if (_worldOverlayPendingWidth != width || _worldOverlayPendingHeight != height)
        {
            _worldOverlayPendingWidth = width;
            _worldOverlayPendingHeight = height;
            _worldOverlayPendingStableFrames = 1;
            _worldOverlayPendingLastSubmitFrame = submitFrame;
            return WorldOverlayResizeStableFrames <= 1;
        }

        if (_worldOverlayPendingLastSubmitFrame != submitFrame)
        {
            _worldOverlayPendingLastSubmitFrame = submitFrame;
            if (_worldOverlayPendingStableFrames < WorldOverlayResizeStableFrames)
            {
                ++_worldOverlayPendingStableFrames;
            }
        }

        if (_worldOverlayPendingStableFrames < WorldOverlayResizeStableFrames)
        {
            return false;
        }

        ResetWorldOverlayResizeDebounce();
        return true;
    }

    private static void ResetWorldOverlayResizeDebounce()
    {
        _worldOverlayPendingWidth = 0;
        _worldOverlayPendingHeight = 0;
        _worldOverlayPendingStableFrames = 0;
        _worldOverlayPendingLastSubmitFrame = -1;
    }

    private static bool CreateWorldOverlayTexture(int width, int height, out ID3D11Texture2D* texture, out ID3D11RenderTargetView* renderTarget, out ID3D11ShaderResourceView* view)
    {
        texture = null;
        renderTarget = null;
        view = null;

        D3D11_TEXTURE2D_DESC desc = default;
        desc.Width = (uint)width;
        desc.Height = (uint)height;
        desc.MipLevels = 1u;
        desc.ArraySize = 1u;
        desc.Format = (DXGI_FORMAT)87; // DXGI_FORMAT_B8G8R8A8_UNORM
        desc.SampleDesc.Count = 1u;
        desc.Usage = 0; // D3D11_USAGE_DEFAULT
        desc.BindFlags = 0x28u; // D3D11_BIND_SHADER_RESOURCE | D3D11_BIND_RENDER_TARGET

        ID3D11Texture2D* createdTexture = null;
        var textureHr = _device->CreateTexture2D(&desc, null, &createdTexture);
        if (textureHr < 0 || createdTexture == null)
        {
            LogD3D11FailureThrottled(ref _lastWorldOverlayFailureLogTimestamp,
                "CreateTexture2D(world overlay base)", textureHr, $"size={width}x{height}, format=B8G8R8A8_UNORM");
            return false;
        }

        ID3D11RenderTargetView* createdRenderTarget = null;
        var rtvHr = _device->CreateRenderTargetView((ID3D11Resource*)createdTexture, null, &createdRenderTarget);
        if (rtvHr < 0 || createdRenderTarget == null)
        {
            LogD3D11FailureThrottled(ref _lastWorldOverlayFailureLogTimestamp,
                "CreateRenderTargetView(world overlay base)", rtvHr, $"size={width}x{height}");
            createdTexture->Release();
            return false;
        }

        ID3D11ShaderResourceView* createdView = null;
        var srvHr = _device->CreateShaderResourceView((ID3D11Resource*)createdTexture, null, &createdView);
        if (srvHr < 0 || createdView == null)
        {
            LogD3D11FailureThrottled(ref _lastWorldOverlayFailureLogTimestamp,
                "CreateShaderResourceView(world overlay base)", srvHr, $"size={width}x{height}");
            createdRenderTarget->Release();
            createdTexture->Release();
            return false;
        }

        _lastWorldOverlayFailureLogTimestamp = 0;
        texture = createdTexture;
        renderTarget = createdRenderTarget;
        view = createdView;
        return true;
    }

    private static void PresentWorldOverlay(int width, int height, int submitFrame, Vector4 screenRiskColor, float screenRiskPhase)
    {
        _worldOverlayLastSucceeded = false;
        if (!EnsureWorldOverlayResources(width, height, submitFrame))
        {
            return;
        }

        var overlayConstants = new WorldOverlayConstants
        {
            RiskColor = screenRiskColor,
            RiskParams = new Vector4(width, height, screenRiskPhase, 0f),
        };
        if (!_worldOverlayConstantsValid || _lastWorldOverlayConstants.RiskColor != overlayConstants.RiskColor || _lastWorldOverlayConstants.RiskParams != overlayConstants.RiskParams)
        {
            D3D11_MAPPED_SUBRESOURCE mapped = default;
            if (_worldOverlayConstantBuffer == null || _context->Map((ID3D11Resource*)_worldOverlayConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped) < 0)
            {
                return;
            }
            *(WorldOverlayConstants*)mapped.pData = overlayConstants;
            _context->Unmap((ID3D11Resource*)_worldOverlayConstantBuffer, 0u);
            _lastWorldOverlayConstants = overlayConstants;
            _worldOverlayConstantsValid = true;
        }

        if (_worldOverlayBaseFrame != submitFrame)
        {
            var transparent = stackalloc float[4];
            transparent[0] = transparent[1] = transparent[2] = transparent[3] = 0f;
            _context->ClearRenderTargetView(_worldOverlayBaseRenderTarget, transparent);
            _worldOverlayBaseFrame = submitFrame;
        }

        ID3D11RenderTargetView* oldRenderTarget = null;
        ID3D11DepthStencilView* oldDepthStencilView = null;
        ID3D11BlendState* oldBlendState = null;
        ID3D11DepthStencilState* oldDepthStencilState = null;
        ID3D11VertexShader* oldVertexShader = null;
        ID3D11PixelShader* oldPixelShader = null;
        ID3D11ShaderResourceView* oldInputView = null;
        ID3D11Buffer* oldPixelConstants = null;
        var oldBlendFactor = stackalloc float[4];
        uint oldSampleMask = 0;
        uint oldStencilRef = 0;

        _context->OMGetRenderTargets(1u, &oldRenderTarget, &oldDepthStencilView);
        _context->OMGetBlendState(&oldBlendState, oldBlendFactor, &oldSampleMask);
        _context->OMGetDepthStencilState(&oldDepthStencilState, &oldStencilRef);
        _context->VSGetShader(&oldVertexShader, null, null);
        _context->PSGetShader(&oldPixelShader, null, null);
        _context->PSGetShaderResources(0u, 1u, &oldInputView);
        _context->PSGetConstantBuffers(0u, 1u, &oldPixelConstants);

        try
        {
            // The resolve shader outputs straight alpha. In stream-safe mode, use Dalamud's
            // current target and source-alpha blend state instead of the native UI texture.
            var streamSafe = BossModule.WindowConfig.StreamSafeWorldOverlays;
            var outputTarget = streamSafe ? oldRenderTarget : _worldOverlayOutputRenderTarget;
            if (outputTarget == null)
            {
                return;
            }
            _context->OMSetRenderTargets(1u, &outputTarget, null);
            _context->OMSetBlendState(streamSafe ? oldBlendState : null, streamSafe ? oldBlendFactor : null, uint.MaxValue);
            _context->OMSetDepthStencilState(_stencilDisabledState, 0u);

            var scissor = new RECT { left = 0, top = 0, right = width, bottom = height };
            _context->RSSetScissorRects(1u, &scissor);
            _context->VSSetShader(_worldOverlayVertexShader, null, 0u);
            _context->PSSetShader(_worldOverlayPixelShader, null, 0u);
            var constants = _worldOverlayConstantBuffer;
            _context->PSSetConstantBuffers(0u, 1u, &constants);
            var baseView = _worldOverlayBaseView;
            _context->PSSetShaderResources(0u, 1u, &baseView);
            _context->Draw(3u, 0u);
            _worldOverlayLastSucceeded = true;
        }
        finally
        {
            if (oldRenderTarget != null)
            {
                var restoreTarget = oldRenderTarget;
                _context->OMSetRenderTargets(1u, &restoreTarget, oldDepthStencilView);
            }
            else
            {
                _context->OMSetRenderTargets(0u, null, oldDepthStencilView);
            }
            _context->OMSetBlendState(oldBlendState, oldBlendFactor, oldSampleMask);
            _context->OMSetDepthStencilState(oldDepthStencilState, oldStencilRef);
            _context->VSSetShader(oldVertexShader, null, 0u);
            _context->PSSetShader(oldPixelShader, null, 0u);
            _context->PSSetShaderResources(0u, 1u, &oldInputView);
            _context->PSSetConstantBuffers(0u, 1u, &oldPixelConstants);

            if (oldPixelConstants != null)
            {
                oldPixelConstants->Release();
            }

            if (oldInputView != null)
            {
                oldInputView->Release();
            }
            if (oldPixelShader != null)
            {
                oldPixelShader->Release();
            }
            if (oldVertexShader != null)
            {
                oldVertexShader->Release();
            }
            if (oldDepthStencilState != null)
            {
                oldDepthStencilState->Release();
            }
            if (oldBlendState != null)
            {
                oldBlendState->Release();
            }
            if (oldDepthStencilView != null)
            {
                oldDepthStencilView->Release();
            }
            if (oldRenderTarget != null)
            {
                oldRenderTarget->Release();
            }
        }
    }

    private static void ReleaseWorldOverlayResources()
    {
        Release(ref _worldOverlayOutputView);
        Release(ref _worldOverlayOutputRenderTarget);
        Release(ref _worldOverlayOutputTexture);
        Release(ref _worldOverlayBaseView);
        Release(ref _worldOverlayBaseRenderTarget);
        Release(ref _worldOverlayBaseTexture);
        _worldOverlayCapacityWidth = 0;
        _worldOverlayCapacityHeight = 0;
        _worldOverlayBaseFrame = -1;
        _worldOverlayLastSucceeded = false;
    }

    private static bool TryUpdateSceneDepthResource(out Vector2 actualSize)
    {
        actualSize = default;
        if (_device == null)
        {
            return false;
        }

        var manager = RenderTargetManager.Instance();
        var depth = manager != null ? manager->DepthStencil : null;
        if (depth == null || depth->D3D11Texture2D == null)
        {
            ReleaseSceneDepthResource();
            return false;
        }

        var texture = (ID3D11Texture2D*)depth->D3D11Texture2D;
        D3D11_TEXTURE2D_DESC textureDesc = default;
        texture->GetDesc(&textureDesc);
        if (textureDesc.SampleDesc.Count != 1u)
        {
            // The current shader path uses Texture2D.Load. FFXIV's normal scene depth is single-sample;
            // fail open (ordinary overlay) if that ever changes rather than binding the wrong SRV type.
            ReleaseSceneDepthResource();
            return false;
        }

        var srvFormat = SceneDepthSrvFormat(textureDesc.Format);
        if (srvFormat == 0)
        {
            ReleaseSceneDepthResource();
            return false;
        }

        var identity = (nint)texture;
        if (_sceneDepthView == null || _sceneDepthTextureIdentity != identity)
        {
            ID3D11ShaderResourceView* newView = null;
            D3D11_SHADER_RESOURCE_VIEW_DESC nativeDesc = default;
            var srvDesc = (Texture2DShaderResourceViewDesc*)&nativeDesc;
            *srvDesc = new Texture2DShaderResourceViewDesc
            {
                Format = srvFormat,
                ViewDimension = (D3D_SRV_DIMENSION)4, // D3D_SRV_DIMENSION_TEXTURE2D
                MostDetailedMip = 0u,
                MipLevels = 1u,
            };
            var hr = _device->CreateShaderResourceView((ID3D11Resource*)texture, &nativeDesc, &newView);
            if (hr < 0 || newView == null)
            {
                LogD3D11FailureThrottled(ref _lastSceneDepthViewFailureLogTimestamp,
                    "CreateShaderResourceView(scene depth)", hr, $"format={(uint)srvFormat}, textureIdentity=0x{identity:X}");
                ReleaseSceneDepthResource();
                return false;
            }

            _lastSceneDepthViewFailureLogTimestamp = 0;
            Release(ref _sceneDepthView);
            _sceneDepthView = newView;
            _sceneDepthTextureIdentity = identity;
        }

        var width = depth->ActualWidth > 0 ? (float)depth->ActualWidth : textureDesc.Width;
        var height = depth->ActualHeight > 0 ? (float)depth->ActualHeight : textureDesc.Height;
        if (width <= 0f || height <= 0f)
        {
            return false;
        }
        actualSize = new Vector2(width, height);
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static DXGI_FORMAT SceneDepthSrvFormat(DXGI_FORMAT source)
        => (int)source switch
        {
            19 or 20 or 21 => (DXGI_FORMAT)21, // R32G8X24_TYPELESS / D32_FLOAT_S8X24_UINT -> R32_FLOAT_X8X24_TYPELESS
            39 or 40 or 41 => (DXGI_FORMAT)41, // R32_TYPELESS / D32_FLOAT -> R32_FLOAT
            44 or 45 or 46 => (DXGI_FORMAT)46, // R24G8_TYPELESS / D24_UNORM_S8_UINT -> R24_UNORM_X8_TYPELESS
            _ => 0,
        };

    private static void ReleaseSceneDepthResource()
    {
        Release(ref _sceneDepthView);
        _sceneDepthTextureIdentity = 0;
    }

    private static bool TryUpdateSceneInfoResource(out Vector2 actualSize)
    {
        actualSize = default;
        if (_device == null)
        {
            return false;
        }

        var manager = RenderTargetManager.Instance();
        var sceneInfo = manager != null ? manager->GBuffers[3].Value : null;
        if (sceneInfo == null || sceneInfo->D3D11Texture2D == null || sceneInfo->D3D11ShaderResourceView == null)
        {
            ReleaseSceneInfoResource();
            return false;
        }

        var texture = (ID3D11Texture2D*)sceneInfo->D3D11Texture2D;
        D3D11_TEXTURE2D_DESC textureDesc = default;
        texture->GetDesc(&textureDesc);
        if (textureDesc.SampleDesc.Count != 1u)
        {
            // Projected receiver shaders use Texture2D.Load. Refuse an unexpected multisampled target
            // rather than binding it through the wrong shader resource type.
            ReleaseSceneInfoResource();
            return false;
        }

        var sourceView = (ID3D11ShaderResourceView*)sceneInfo->D3D11ShaderResourceView;
        var identity = (nint)sourceView;
        if (_sceneInfoView == null || _sceneInfoViewIdentity != identity)
        {
            // Unlike scene depth, this texture already has a compatible SRV owned by the game. Hold
            // our own reference because ImGui can execute the queued packet after the build call ends.
            sourceView->AddRef();
            Release(ref _sceneInfoView);
            _sceneInfoView = sourceView;
            _sceneInfoViewIdentity = identity;
        }

        var width = sceneInfo->ActualWidth > 0 ? (float)sceneInfo->ActualWidth : textureDesc.Width;
        var height = sceneInfo->ActualHeight > 0 ? (float)sceneInfo->ActualHeight : textureDesc.Height;
        if (width <= 0f || height <= 0f)
        {
            return false;
        }

        actualSize = new Vector2(width, height);
        return true;
    }

    private static void ReleaseSceneInfoResource()
    {
        Release(ref _sceneInfoView);
        _sceneInfoViewIdentity = 0;
    }
}

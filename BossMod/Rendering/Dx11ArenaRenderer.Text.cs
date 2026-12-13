using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    // Appends a Dalamud-owned RGBA texture as a screen-space quad. Keep ImTextureID opaque at the
    // public call sites; unwrap it only here at the DX11 backend boundary. Dalamud's texture-wrap
    // implementation documents Handle as the low-level TerraFX IUnknown (DX11: SRV). AddRef immediately
    // so the deferred callback owns the resource independently of GetWrapOrEmpty's current-frame lifetime.
    public static void AppendSpriteScreen(Vector2 min, Vector2 max, IDalamudTextureWrap texture, uint color = 0xFFFFFFFFu)
    {
        if (!_arenaActive || !(max.X > min.X) || !(max.Y > min.Y) || (color & 0xFF000000u) == 0)
        {
            return;
        }

        var textureId = texture.Handle;
        var rawHandle = Unsafe.BitCast<ImTextureID, ulong>(textureId);
        if (rawHandle == 0)
        {
            return;
        }

        EnsureBuildRunStarted();

        var view = (ID3D11ShaderResourceView*)(nuint)rawHandle;
        var binding = -1;
        for (var i = 0; i < _buildSpriteCount; ++i)
        {
            if (_buildSprites![i].View == view)
            {
                binding = i;
                break;
            }
        }
        if (binding < 0)
        {
            EnsureSpriteBuildCapacity(_buildSpriteCount + 1);
            binding = _buildSpriteCount++;
            view->AddRef();
            _buildSprites![binding] = new SpriteBinding { View = view };
        }

        var start = _buildTextInstanceCount;
        EnsureTextInstanceBuildCapacity(start + 1);
        var p00 = ScreenToNdc(min);
        var p11 = ScreenToNdc(max);
        _buildTextInstances![start] = new TextInstance
        {
            RectNdc = new Vector4(p00.X, p00.Y, p11.X, p11.Y),
            UvRect = new Vector4(0f, 0f, 1f, 1f),
            Col = color,
            OutlineCol = 0u,
            OutlineWidthPx = 0f,
        };
        _buildTextInstanceCount = start + 1;
        AppendSegment(SegmentKind.Sprite, start, 1, spriteBinding: binding);
    }

    // Appends centered screen-space text from the renderer-owned immutable MSDF atlas. No ImFontPtr,
    // ImFontGlyph, ImTextureID, or dynamic ImGui atlas state survives into the deferred callback.
    public static void AppendTextScreen(Vector2 center, string text, float renderSize, uint color, uint outlineColor = 0u, float outlineWidthPx = 0f)
        => AppendMsdfTextScreen(center, text, renderSize, color, iconFont: false, outlineColor, outlineWidthPx);

    // Font Awesome 5 Free Solid lives in the same atlas as the text font but has its own metrics table.
    public static void AppendIconScreen(Vector2 center, string text, float renderSize, uint color)
        => AppendMsdfTextScreen(center, text, renderSize, color, iconFont: true, 0u, 0f);

    // Camera-facing, fixed-screen-size text/icon anchored at a true world-space point. Unlike
    // AppendTextScreen this path participates in world scene-depth occlusion; native UI ordering is
    // provided by the background overlay addon that presents the completed world texture.
    public static void AppendWorldTextBillboard(Vector3 center, string text, float renderSize, uint color, bool iconFont = false, uint outlineColor = 0u, float outlineWidthPx = 0f)
        => AppendMsdfTextWorldBillboard(center, text, renderSize, color, iconFont, outlineColor, outlineWidthPx);

    private static void AppendMsdfTextScreen(Vector2 center, string text, float renderSize, uint color, bool iconFont, uint outlineColor, float outlineWidthPx)
    {
        if (!_arenaActive || !(renderSize > 0f) || string.IsNullOrEmpty(text) || (color & 0xFF000000u) == 0)
        {
            return;
        }

        var glyphs = iconFont ? _arenaIconGlyphs : _arenaTextGlyphs;
        if (glyphs == null || glyphs.Count == 0)
        {
            return;
        }

        var metrics = iconFont ? _arenaIconMetrics : _arenaTextMetrics;
        var lineHeightEm = metrics.LineHeight > 0f ? metrics.LineHeight : 1f;
        var lineAdvance = lineHeightEm * renderSize;

        // First pass measures using the exact same advances/kerning as emission. Missing ordinary
        // text falls back to '?'; missing icon codepoints are skipped instead of drawing misleading glyphs.
        var lineWidth = 0f;
        var maxWidth = 0f;
        var lineCount = 1;
        var visibleGlyphs = 0;
        var previous = 0u;
        var hasPrevious = false;

        var len = text.Length;
        for (var i = 0; i < len;)
        {
            var codepoint = ReadCodepoint(text, ref i);
            if (codepoint == '\r')
            {
                continue;
            }
            if (codepoint == '\n')
            {
                maxWidth = Math.Max(maxWidth, lineWidth);
                lineWidth = 0f;
                ++lineCount;
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!TryGetArenaGlyph(glyphs, codepoint, iconFont, out var glyph, out var resolvedCodepoint))
            {
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!iconFont && hasPrevious)
            {
                lineWidth += GetArenaTextKerning(previous, resolvedCodepoint) * renderSize;
            }
            lineWidth += glyph.Advance * renderSize;
            if (glyph.HasQuad)
            {
                ++visibleGlyphs;
            }
            previous = resolvedCodepoint;
            hasPrevious = true;
        }
        maxWidth = Math.Max(maxWidth, lineWidth);

        if (visibleGlyphs == 0)
        {
            return;
        }

        EnsureBuildRunStarted();
        var start = _buildTextInstanceCount;
        EnsureTextInstanceBuildCapacity(start + visibleGlyphs);
        var instances = _buildTextInstances!;
        var dst = start;

        var x0 = MathF.Floor(center.X - 0.5f * maxWidth);
        // Font metrics use an em-space baseline with +Y upward. Center the complete line box and
        // convert to screen +Y-down coordinates when applying each glyph's plane bounds below.
        var baseline0 = center.Y - 0.5f * (lineCount - 1) * lineAdvance + 0.5f * (metrics.Ascender + metrics.Descender) * renderSize;
        var x = x0;
        var baseline = baseline0;
        previous = 0u;
        hasPrevious = false;

        for (var i = 0; i < text.Length;)
        {
            var codepoint = ReadCodepoint(text, ref i);
            if (codepoint == '\r')
            {
                continue;
            }
            if (codepoint == '\n')
            {
                x = x0;
                baseline += lineAdvance;
                previous = 0;
                hasPrevious = false;
                continue;
            }

            if (!TryGetArenaGlyph(glyphs, codepoint, iconFont, out var glyph, out var resolvedCodepoint))
            {
                previous = 0;
                hasPrevious = false;
                continue;
            }

            if (!iconFont && hasPrevious)
            {
                x += GetArenaTextKerning(previous, resolvedCodepoint) * renderSize;
            }

            if (glyph.HasQuad)
            {
                var pb = glyph.PlaneBounds;
                var x1 = x + pb.X * renderSize;
                var y1 = baseline - pb.W * renderSize; // top in +Y-up -> screen top
                var x2 = x + pb.Z * renderSize;
                var y2 = baseline - pb.Y * renderSize; // bottom in +Y-up -> screen bottom
                var p00 = ScreenToNdc(x1, y1);
                var p11 = ScreenToNdc(x2, y2);
                instances[dst++] = new TextInstance
                {
                    RectNdc = new Vector4(p00.X, p00.Y, p11.X, p11.Y),
                    UvRect = glyph.UvRect,
                    Col = color,
                    OutlineCol = outlineColor,
                    OutlineWidthPx = outlineWidthPx,
                };
            }

            x += glyph.Advance * renderSize;
            previous = resolvedCodepoint;
            hasPrevious = true;
        }

        var count = dst - start;
        _buildTextInstanceCount = dst;
        AppendSegment(SegmentKind.Text, start, count);
    }

    private static void AppendMsdfTextWorldBillboard(Vector3 center, string text, float renderSize, uint color, bool iconFont, uint outlineColor, float outlineWidthPx)
    {
        if (!_arenaActive || !_buildWorldLineConfigured || renderSize <= 0f || string.IsNullOrEmpty(text) || (color & 0xFF000000u) == 0)
        {
            return;
        }

        var glyphs = iconFont ? _arenaIconGlyphs : _arenaTextGlyphs;
        if (glyphs == null || glyphs.Count == 0)
        {
            return;
        }

        var metrics = iconFont ? _arenaIconMetrics : _arenaTextMetrics;
        var lineHeightEm = metrics.LineHeight > 0f ? metrics.LineHeight : 1f;
        var lineAdvance = lineHeightEm * renderSize;

        // Measure exactly as the screen-text path does so centering, fallback glyphs and kerning are
        // identical. The only difference is that emitted rectangles remain offsets around the world
        // anchor instead of being converted to absolute NDC on the CPU.
        var lineWidth = 0f;
        var maxWidth = 0f;
        var lineCount = 1;
        var visibleGlyphs = 0;
        var previous = 0u;
        var hasPrevious = false;

        var len = text.Length;
        for (var i = 0; i < len;)
        {
            var codepoint = ReadCodepoint(text, ref i);
            if (codepoint == '\r')
            {
                continue;
            }
            if (codepoint == '\n')
            {
                maxWidth = Math.Max(maxWidth, lineWidth);
                lineWidth = 0f;
                ++lineCount;
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!TryGetArenaGlyph(glyphs, codepoint, iconFont, out var glyph, out var resolvedCodepoint))
            {
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!iconFont && hasPrevious)
            {
                lineWidth += GetArenaTextKerning(previous, resolvedCodepoint) * renderSize;
            }
            lineWidth += glyph.Advance * renderSize;
            if (glyph.HasQuad)
            {
                ++visibleGlyphs;
            }
            previous = resolvedCodepoint;
            hasPrevious = true;
        }
        maxWidth = Math.Max(maxWidth, lineWidth);
        if (visibleGlyphs == 0)
        {
            return;
        }

        EnsureBuildRunStarted();
        EnsureWorldLineConstants();

        // RectPx is stored in physical framebuffer pixels because the world-text VS uses RasterScale
        // (2 / framebuffer dimension) directly. This keeps the public fontSize semantics in logical
        // ImGui pixels while remaining correct on high-DPI framebuffers
        var scaleX = Math.Max(_buildClipScale.X, 1e-5f);
        var scaleY = Math.Max(_buildClipScale.Y, 1e-5f);

        var start = _buildWorldTextInstanceCount;
        EnsureWorldTextInstanceBuildCapacity(start + visibleGlyphs);
        var instances = _buildWorldTextInstances!;
        var dst = start;

        var x0 = -0.5f * maxWidth;
        var baseline0 = -0.5f * (lineCount - 1) * lineAdvance + 0.5f * (metrics.Ascender + metrics.Descender) * renderSize;
        var x = x0;
        var baseline = baseline0;
        previous = 0u;
        hasPrevious = false;

        for (var i = 0; i < len;)
        {
            var codepoint = ReadCodepoint(text, ref i);
            if (codepoint == '\r')
            {
                continue;
            }
            if (codepoint == '\n')
            {
                x = x0;
                baseline += lineAdvance;
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!TryGetArenaGlyph(glyphs, codepoint, iconFont, out var glyph, out var resolvedCodepoint))
            {
                previous = 0u;
                hasPrevious = false;
                continue;
            }

            if (!iconFont && hasPrevious)
            {
                x += GetArenaTextKerning(previous, resolvedCodepoint) * renderSize;
            }

            if (glyph.HasQuad)
            {
                var pb = glyph.PlaneBounds;
                var x1 = (x + pb.X * renderSize) * scaleX;
                var y1 = (baseline - pb.W * renderSize) * scaleY;
                var x2 = (x + pb.Z * renderSize) * scaleX;
                var y2 = (baseline - pb.Y * renderSize) * scaleY;
                instances[dst++] = new WorldTextInstance
                {
                    Center = center,
                    RectPx = new Vector4(x1, y1, x2, y2),
                    UvRect = glyph.UvRect,
                    Col = color,
                    OutlineCol = outlineColor,
                    // Match AppendTextScreen semantics: glyph dimensions follow framebuffer scale,
                    // while the MSDF outline width is passed to the pixel shader unchanged
                    OutlineWidthPx = Math.Max(0f, outlineWidthPx)
                };
            }

            x += glyph.Advance * renderSize;
            previous = resolvedCodepoint;
            hasPrevious = true;
        }

        var count = dst - start;
        _buildWorldTextInstanceCount = dst;
        AppendSegment(SegmentKind.WorldText, start, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryGetArenaGlyph(Dictionary<uint, ArenaFontGlyph> glyphs, uint codepoint, bool iconFont, out ArenaFontGlyph glyph, out uint resolvedCodepoint)
    {
        if (glyphs.TryGetValue(codepoint, out glyph))
        {
            resolvedCodepoint = codepoint;
            return true;
        }
        if (!iconFont && codepoint != '?' && glyphs.TryGetValue('?', out glyph))
        {
            resolvedCodepoint = '?';
            return true;
        }
        resolvedCodepoint = 0;
        glyph = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float GetArenaTextKerning(uint left, uint right)
    {
        var kerning = _arenaTextKerning;
        if (kerning == null)
        {
            return 0f;
        }
        var key = ((ulong)left << 32) | right;
        return kerning.TryGetValue(key, out var amount) ? amount : 0f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ReadCodepoint(string text, ref int index)
    {
        var first = text[index++];
        if (char.IsHighSurrogate(first) && index < text.Length)
        {
            var second = text[index];
            if (char.IsLowSurrogate(second))
            {
                ++index;
                return (uint)char.ConvertToUtf32(first, second);
            }
        }
        return char.IsSurrogate(first) ? 0xFFFDu : first;
    }

    private static ReadOnlySpan<byte> FontResourceBytes(System.IO.Stream stream)
    {
        var length = checked((int)stream.Length);
        if (stream is System.IO.UnmanagedMemoryStream unmanaged && unmanaged.PositionPointer != null)
        {
            return new ReadOnlySpan<byte>(unmanaged.PositionPointer, length);
        }

        var bytes = GC.AllocateUninitializedArray<byte>(length);
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static bool CreateArenaFontResources()
    {
        var assembly = typeof(Dx11ArenaRenderer).Assembly;
        using var rgb = assembly.GetManifestResourceStream("BossMod.Fonts.Compiled.arena_font_msdf.rgb");
        using var metadata = assembly.GetManifestResourceStream("BossMod.Fonts.Compiled.arena_font_msdf.bin");
        if (!BitConverter.IsLittleEndian || rgb == null || metadata == null || rgb.Length <= 0 || metadata.Length <= 0)
        {
            return false;
        }

        try
        {
            return CreateArenaFontResourcesFromBinary(FontResourceBytes(rgb), FontResourceBytes(metadata));
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool CreateArenaFontResourcesFromBinary(ReadOnlySpan<byte> rgbBottomUp, ReadOnlySpan<byte> metadata)
    {
        var lenM = metadata.Length;
        if (sizeof(ArenaFontBinaryHeader) != ArenaFontBinaryHeaderSize || sizeof(ArenaFontBinaryVariant) != ArenaFontBinaryVariantSize ||
            sizeof(ArenaFontBinaryGlyph) != ArenaFontBinaryGlyphSize || sizeof(ArenaFontBinaryKerning) != ArenaFontBinaryKerningSize ||
            lenM < ArenaFontBinaryHeaderSize)
        {
            return false;
        }

        var headerRecords = MemoryMarshal.Cast<byte, ArenaFontBinaryHeader>(metadata[..ArenaFontBinaryHeaderSize]);
        if (headerRecords.Length != 1)
        {
            return false;
        }

        ref readonly var header = ref headerRecords[0];
        if (header.Magic != ArenaFontBinaryMagic || header.Version != ArenaFontBinaryVersion || header.AtlasType != ArenaFontBinaryAtlasTypeMsdf ||
            header.YOrigin != 0u || header.Width <= 0 || header.Height <= 0 || header.VariantCount is < 0 or > 64)
        {
            return false;
        }

        var variantBytes = header.VariantCount * ArenaFontBinaryVariantSize;
        var dataStart = ArenaFontBinaryHeaderSize + variantBytes;
        if (dataStart > lenM)
        {
            return false;
        }

        var variants = MemoryMarshal.Cast<byte, ArenaFontBinaryVariant>(metadata.Slice(ArenaFontBinaryHeaderSize, variantBytes));
        if (variants.Length != header.VariantCount)
        {
            return false;
        }

        // Validate the converter's tightly packed section layout before taking any further casts
        var expectedOffset = dataStart;
        var lenV = variants.Length;
        for (var i = 0; i < lenV; ++i)
        {
            ref readonly var variant = ref variants[i];
            var countG = variant.GlyphCount;
            var countK = variant.KerningCount;
            if (variant.Kind > ArenaFontVariantIcons || countG is < 0 or > 1_000_000 || countK is < 0 or > 10_000_000 || variant.GlyphOffset != expectedOffset)
            {
                return false;
            }

            expectedOffset += countG * ArenaFontBinaryGlyphSize;
            if (variant.KerningOffset != expectedOffset)
            {
                return false;
            }
            expectedOffset += countK * ArenaFontBinaryKerningSize;
            if (expectedOffset > lenM)
            {
                return false;
            }
        }
        if (expectedOffset != lenM)
        {
            return false;
        }

        var width = header.Width;
        var height = header.Height;

        // -format bin emits exactly the three MSDF channels as raw bytes. msdfgen's atlas bitmap
        // is bottom-up, while D3D11 texture memory/UV convention is top-down. The v2 metadata converter
        // has already normalized UVs; the texture bytes still need the same one-time row flip/alpha expansion.
        var rgbByteCount = width * height * 3;
        var rgbaByteCount = width * height * 4;
        if (rgbBottomUp.Length != rgbByteCount)
        {
            return false;
        }
        var rgbaTopDown = GC.AllocateUninitializedArray<byte>(rgbaByteCount);
        for (var dstY = 0; dstY < height; ++dstY)
        {
            var srcY = height - 1 - dstY;
            var src = srcY * width * 3;
            var dst = dstY * width * 4;
            for (var x = 0; x < width; ++x)
            {
                rgbaTopDown[dst++] = rgbBottomUp[src++];
                rgbaTopDown[dst++] = rgbBottomUp[src++];
                rgbaTopDown[dst++] = rgbBottomUp[src++];
                rgbaTopDown[dst++] = 0xFF;
            }
        }

        Dictionary<uint, ArenaFontGlyph>? textGlyphs = null;
        Dictionary<uint, ArenaFontGlyph>? iconGlyphs = null;
        Dictionary<ulong, float>? textKerning = null;
        ArenaFontMetrics textMetrics = default;
        ArenaFontMetrics iconMetrics = default;

        for (var variantIndex = 0; variantIndex < lenV; ++variantIndex)
        {
            ref readonly var variant = ref variants[variantIndex];
            var isText = variant.Kind == ArenaFontVariantText;
            var isIcons = variant.Kind == ArenaFontVariantIcons;
            if (!isText && !isIcons)
            {
                continue;
            }

            var countG = variant.GlyphCount;
            var metrics = new ArenaFontMetrics(variant.LineHeight, variant.Ascender, variant.Descender);
            var glyphBytes = countG * ArenaFontBinaryGlyphSize;
            var glyphRecords = MemoryMarshal.Cast<byte, ArenaFontBinaryGlyph>(metadata.Slice(variant.GlyphOffset, glyphBytes));
            var lenG = glyphRecords.Length;
            if (glyphRecords.Length != countG)
            {
                return false;
            }

            var glyphTable = new Dictionary<uint, ArenaFontGlyph>(countG);
            for (var i = 0; i < lenG; ++i)
            {
                ref readonly var glyph = ref glyphRecords[i];
                if ((glyph.Flags & ~ArenaFontGlyphHasQuad) != 0u)
                {
                    return false;
                }

                var hasQuad = (glyph.Flags & ArenaFontGlyphHasQuad) != 0u;
                glyphTable[glyph.Unicode] = hasQuad ? new ArenaFontGlyph(glyph.Advance, new Vector4(glyph.PlaneLeft, glyph.PlaneBottom, glyph.PlaneRight, glyph.PlaneTop),
                        new Vector4(glyph.U0, glyph.V0, glyph.U1, glyph.V1), hasQuad: true) : new ArenaFontGlyph(glyph.Advance, default, default, hasQuad: false);
            }

            var countK = variant.KerningCount;
            var variantKerning = isText ? new Dictionary<ulong, float>(countK) : null;
            if (countK != 0)
            {
                var kerningBytes = countK * ArenaFontBinaryKerningSize;
                var kerningRecords = MemoryMarshal.Cast<byte, ArenaFontBinaryKerning>(metadata.Slice(variant.KerningOffset, kerningBytes));
                var lenK = kerningRecords.Length;
                if (lenK != countK)
                {
                    return false;
                }

                if (variantKerning != null)
                {
                    for (var i = 0; i < lenK; ++i)
                    {
                        ref readonly var kerning = ref kerningRecords[i];
                        variantKerning[((ulong)kerning.Unicode1 << 32) | kerning.Unicode2] = kerning.Advance;
                    }
                }
            }

            if (isText)
            {
                textGlyphs = glyphTable;
                textMetrics = metrics;
                textKerning = variantKerning;
            }
            else
            {
                iconGlyphs = glyphTable;
                iconMetrics = metrics;
            }
        }

        if (textGlyphs == null || iconGlyphs == null || !textGlyphs.ContainsKey('?'))
        {
            return false;
        }

        D3D11_TEXTURE2D_DESC textureDesc = default;
        textureDesc.Width = (uint)width;
        textureDesc.Height = (uint)height;
        textureDesc.MipLevels = 1u;
        textureDesc.ArraySize = 1u;
        textureDesc.Format = (DXGI_FORMAT)28; // R8G8B8A8_UNORM -- MSDF values are linear, never sRGB
        textureDesc.SampleDesc.Count = 1u;
        textureDesc.Usage = 0; // D3D11_USAGE_DEFAULT
        textureDesc.BindFlags = 0x8u; // D3D11_BIND_SHADER_RESOURCE

        ID3D11Texture2D* texture = null;
        HRESULT hr;
        fixed (byte* pixels = rgbaTopDown)
        {
            D3D11_SUBRESOURCE_DATA initialData = default;
            initialData.pSysMem = pixels;
            initialData.SysMemPitch = (uint)(width * 4);
            hr = _device->CreateTexture2D(&textureDesc, &initialData, &texture);
        }
        if (hr < 0 || texture == null)
        {
            LogD3D11Failure("CreateTexture2D(arena font atlas)", hr, $"size={width}x{height}, bytes={rgbaByteCount}");
            return false;
        }

        ID3D11ShaderResourceView* view = null;
        hr = _device->CreateShaderResourceView((ID3D11Resource*)texture, null, &view);
        texture->Release();
        if (hr < 0 || view == null)
        {
            LogD3D11Failure("CreateShaderResourceView(arena font atlas)", hr, $"size={width}x{height}");
            return false;
        }

        _arenaFontAtlasView = view;
        _arenaTextGlyphs = textGlyphs;
        _arenaIconGlyphs = iconGlyphs;
        _arenaTextKerning = textKerning;
        _arenaTextMetrics = textMetrics;
        _arenaIconMetrics = iconMetrics;
        return true;
    }
}

using TerraFX.Interop.DirectX;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    private static bool CreateShadersAndLayouts()
    {
        if (!CreateVertexShaderResource("world_overlay_vs.cso", out _worldOverlayVertexShader, out _) ||
            !CreatePixelShaderResource("world_overlay_ps.cso", out _worldOverlayPixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("mesh_vs.cso", out _meshVertexShader, out var meshVsBytecode))
        {
            return false;
        }
        CreateMeshInputLayout(meshVsBytecode, out _meshInputLayout);
        if (_meshInputLayout == null)
        {
            return false;
        }
        if (!CreateVertexShaderResource("primitive_triangle_stroke_vs.cso", out _primitiveTriangleStrokeVertexShader, out var primitiveTriangleStrokeVsBytecode))
        {
            return false;
        }
        CreateAnalyticInputLayout(primitiveTriangleStrokeVsBytecode, out _primitiveTriangleStrokeInputLayout);
        if (_primitiveTriangleStrokeInputLayout == null)
        {
            return false;
        }
        if (!CreatePixelShaderResource("mesh_ps.cso", out _meshPixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("stroke_vs.cso", out _strokeVertexShader, out var strokeVsBytecode))
        {
            return false;
        }
        CreateStrokeInputLayout(strokeVsBytecode, out _strokeInputLayout);
        if (_strokeInputLayout == null)
        {
            return false;
        }
        if (!CreatePixelShaderResource("stroke_ps.cso", out _strokePixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("world_line_vs.cso", out _worldLineVertexShader, out var worldLineVsBytecode))
        {
            return false;
        }
        CreateWorldLineInputLayout(worldLineVsBytecode, out _worldLineInputLayout);
        if (_worldLineInputLayout == null)
        {
            return false;
        }
        if (!CreateVertexShaderResource("world_curve_vs.cso", out _worldCurveVertexShader, out var worldCurveVsBytecode))
        {
            return false;
        }
        CreateWorldCurveInputLayout(worldCurveVsBytecode, out _worldCurveInputLayout);
        if (_worldCurveInputLayout == null)
        {
            return false;
        }
        if (!CreateVertexShaderResource("projected_arrow_vs.cso", out _worldProjectedArrowVertexShader, out var projectedArrowVsBytecode))
        {
            return false;
        }
        CreateWorldProjectedArrowInputLayout(projectedArrowVsBytecode, out _worldProjectedArrowInputLayout);
        if (_worldProjectedArrowInputLayout == null || !CreatePixelShaderResource("projected_arrow_ps.cso", out _worldProjectedArrowPixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("projected_shape_vs.cso", out _worldProjectedShapeVertexShader, out var projectedShapeVsBytecode))
        {
            return false;
        }
        CreateWorldProjectedShapeInputLayout(projectedShapeVsBytecode, out _worldProjectedShapeInputLayout);
        if (_worldProjectedShapeInputLayout == null || !CreatePixelShaderResource("projected_shape_ps.cso", out _worldProjectedShapePixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("text_vs.cso", out _textVertexShader, out var textVsBytecode))
        {
            return false;
        }
        CreateTextInputLayout(textVsBytecode, out _textInputLayout);
        if (_textInputLayout == null)
        {
            return false;
        }
        if (!CreatePixelShaderResource("text_ps.cso", out _textPixelShader))
        {
            return false;
        }
        if (!CreatePixelShaderResource("sprite_ps.cso", out _spritePixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("world_text_vs.cso", out _worldTextVertexShader, out var worldTextVsBytecode))
        {
            return false;
        }
        CreateWorldTextInputLayout(worldTextVsBytecode, out _worldTextInputLayout);
        if (_worldTextInputLayout == null || !CreatePixelShaderResource("world_text_ps.cso", out _worldTextPixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("analytic_vs.cso", out _analyticVertexShader, out var analyticVsBytecode))
        {
            return false;
        }
        CreateAnalyticInputLayout(analyticVsBytecode, out _analyticInputLayout);
        if (_analyticInputLayout == null)
        {
            return false;
        }
        if (!CreatePixelShaderResource("analytic_ps.cso", out _analyticPixelShader))
        {
            return false;
        }
        if (!CreateVertexShaderResource("outline_shape_vs.cso", out _outlineShapeVertexShader, out var outlineShapeVsBytecode))
        {
            return false;
        }
        CreateOutlineShapeInputLayout(outlineShapeVsBytecode, out _outlineShapeInputLayout);
        if (_outlineShapeInputLayout == null)
        {
            return false;
        }

        return
            CreatePixelShaderResource("outline_shape_ps.cso", out _outlineShapePixelShader) &&
            CreatePixelShaderResource("outline_unclipped_ps.cso", out _outlineUnclippedPixelShader) &&
            CreatePixelShaderResource("outline_clip_edge_ps.cso", out _outlineClipEdgePixelShader) &&
            CreatePixelShaderResource("arena_sdf_outline_ps.cso", out _arenaSdfOutlinePixelShader) &&
            CreatePixelShaderResource("arena_sdf_stencil_ps.cso", out _arenaSdfStencilPixelShader) &&
            CreatePixelShaderResource("custom_sdf_fill_ps.cso", out _customSdfFillPixelShader) &&
            CreatePixelShaderResource("custom_outline_ps.cso", out _customOutlinePixelShader) &&
            CreatePixelShaderResource("custom_clip_edge_ps.cso", out _customClipEdgePixelShader);
    }

    private static byte[]? LoadShaderBytecode(string fileName)
    {
        var assembly = typeof(Dx11ArenaRenderer).Assembly;
        var resourceName = $"BossMod.Shaders.Compiled.{fileName}";
        using var stream = assembly.GetManifestResourceStream(resourceName);
        var len = stream?.Length ?? 0;
        if (stream == null || len <= 0 || len > int.MaxValue)
        {
            return null;
        }
        var bytes = GC.AllocateUninitializedArray<byte>((int)len);
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static bool CreateVertexShaderResource(string fileName, out ID3D11VertexShader* shader, out byte[] bytecode)
    {
        shader = null;
        bytecode = LoadShaderBytecode(fileName) ?? [];
        var len = bytecode.Length;
        if (len == 0)
        {
            Service.Log($"DX11 renderer: embedded vertex shader resource is missing or empty: {fileName}");
            return false;
        }

        fixed (byte* pBytecode = bytecode)
        {
            ID3D11VertexShader* created = null;
            var hr = _device->CreateVertexShader(pBytecode, (nuint)len, null, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure($"CreateVertexShader({fileName})", hr, $"bytecodeBytes={len}");
                return false;
            }
            shader = created;
            return true;
        }
    }

    private static bool CreatePixelShaderResource(string fileName, out ID3D11PixelShader* shader)
    {
        shader = null;
        var bytecode = LoadShaderBytecode(fileName);
        var len = bytecode?.Length ?? 0;
        if (bytecode == null || len == 0)
        {
            Service.Log($"DX11 renderer: embedded pixel shader resource is missing or empty: {fileName}");
            return false;
        }

        fixed (byte* pBytecode = bytecode)
        {
            ID3D11PixelShader* created = null;
            var hr = _device->CreatePixelShader(pBytecode, (nuint)len, null, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure($"CreatePixelShader({fileName})", hr, $"bytecodeBytes={len}");
                return false;
            }
            shader = created;
            return true;
        }
    }

    private static void CreateMeshInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");

        fixed (byte* pPosition = position)
        fixed (byte* pColor = color)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[3];
            elements[0] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pPosition,
                SemanticIndex = 0u,
                Format = (DXGI_FORMAT)16, // R32G32_FLOAT
                InputSlot = 0u,
                AlignedByteOffset = 0u,
                InputSlotClass = 0, // PER_VERTEX
                InstanceDataStepRate = 0u,
            };
            elements[1] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pColor,
                SemanticIndex = 0u,
                Format = (DXGI_FORMAT)28, // R8G8B8A8_UNORM
                InputSlot = 0u,
                AlignedByteOffset = 8u,
                InputSlotClass = 0,
                InstanceDataStepRate = 0u,
            };
            elements[2] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pTexcoord,
                SemanticIndex = 0u,
                Format = (DXGI_FORMAT)42, // R32_UINT
                InputSlot = 0u,
                AlignedByteOffset = 12u,
                InputSlotClass = 0,
                InstanceDataStepRate = 0u,
            };

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 3u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(mesh)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }
    }

    private static void CreateStrokeInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");

        fixed (byte* pPosition = position)
        fixed (byte* pColor = color)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[9];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)16, 0u);   // float2 prevNdc
            elements[1] = InstanceElement((sbyte*)pPosition, 1u, (DXGI_FORMAT)16, 8u);   // float2 aNdc
            elements[2] = InstanceElement((sbyte*)pPosition, 2u, (DXGI_FORMAT)16, 16u);  // float2 bNdc
            elements[3] = InstanceElement((sbyte*)pPosition, 3u, (DXGI_FORMAT)16, 24u);  // float2 nextNdc
            elements[4] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)16, 32u);  // float2 ndcToPx
            elements[5] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)16, 40u);  // float2 widthsPx
            elements[6] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 48u);     // RGBA8 foreground
            elements[7] = InstanceElement((sbyte*)pColor, 1u, (DXGI_FORMAT)28, 52u);     // RGBA8 shadow
            elements[8] = InstanceElement((sbyte*)pTexcoord, 3u, (DXGI_FORMAT)42, 56u);  // R32_UINT flags

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 9u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(stroke)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1, // PER_INSTANCE_DATA
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateWorldLineInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pPosition = position)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[5];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)6, 0u);
            elements[1] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)41, 12u);
            elements[2] = InstanceElement((sbyte*)pPosition, 1u, (DXGI_FORMAT)6, 16u);
            elements[3] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 28u);
            elements[4] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)42, 32u); // R32_UINT transform index

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 5u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(world line)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateWorldCurveInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pPosition = position)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[7];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)6, 0u);   // float3 center
            elements[1] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)41, 12u); // float radius
            elements[2] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)2, 16u);  // float4 params
            elements[3] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 32u);    // RGBA8
            elements[4] = InstanceElement((sbyte*)pTexcoord, 2u, (DXGI_FORMAT)41, 36u); // float thickness
            elements[5] = InstanceElement((sbyte*)pTexcoord, 3u, (DXGI_FORMAT)42, 40u); // uint transform index
            elements[6] = InstanceElement((sbyte*)pTexcoord, 4u, (DXGI_FORMAT)42, 44u); // uint kind/segments

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 7u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(world curve)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateWorldProjectedArrowInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pPosition = position)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[6];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)6, 0u);   // float3 origin
            elements[1] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)41, 12u); // float length
            elements[2] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)16, 16u); // float2 directionXZ
            elements[3] = InstanceElement((sbyte*)pTexcoord, 2u, (DXGI_FORMAT)16, 24u); // float2 widths
            elements[4] = InstanceElement((sbyte*)pTexcoord, 3u, (DXGI_FORMAT)16, 32u); // float2 head/projection
            elements[5] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 40u);    // RGBA8

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 6u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(world projected arrow)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateWorldProjectedShapeInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pPosition = position)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[11];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)6, 0u);    // float3 origin
            elements[1] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)41, 12u); // float projection height
            elements[2] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)2, 16u);  // float4 bounds XZ
            elements[3] = InstanceElement((sbyte*)pTexcoord, 2u, (DXGI_FORMAT)2, 32u);  // float4 direction/aux
            elements[4] = InstanceElement((sbyte*)pTexcoord, 3u, (DXGI_FORMAT)2, 48u);  // float4 params0
            elements[5] = InstanceElement((sbyte*)pTexcoord, 4u, (DXGI_FORMAT)2, 64u);  // float4 params1
            elements[6] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 80u);    // fill/primary RGBA8
            elements[7] = InstanceElement((sbyte*)pTexcoord, 5u, (DXGI_FORMAT)42, 84u); // uint packed kind/flags
            elements[8] = InstanceElement((sbyte*)pTexcoord, 6u, (DXGI_FORMAT)41, 88u); // float outline width
            elements[9] = InstanceElement((sbyte*)pColor, 1u, (DXGI_FORMAT)28, 92u);    // optional outline RGBA8
            elements[10] = InstanceElement((sbyte*)pTexcoord, 7u, (DXGI_FORMAT)16, 96u); // float2 wave origin XZ

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 11u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(world projected shape)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateTextInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[5];
            elements[0] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pTexcoord,
                SemanticIndex = 0u,
                Format = (DXGI_FORMAT)2, // R32G32B32A32_FLOAT
                InputSlot = 0u,
                AlignedByteOffset = 0u,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
            elements[1] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pTexcoord,
                SemanticIndex = 1u,
                Format = (DXGI_FORMAT)2, // R32G32B32A32_FLOAT
                InputSlot = 0u,
                AlignedByteOffset = 16u,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
            elements[2] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pColor,
                SemanticIndex = 0u,
                Format = (DXGI_FORMAT)28, // R8G8B8A8_UNORM
                InputSlot = 0u,
                AlignedByteOffset = 32u,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
            elements[3] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pColor,
                SemanticIndex = 1u,
                Format = (DXGI_FORMAT)28, // R8G8B8A8_UNORM
                InputSlot = 0u,
                AlignedByteOffset = 36u,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
            elements[4] = new D3D11_INPUT_ELEMENT_DESC
            {
                SemanticName = (sbyte*)pTexcoord,
                SemanticIndex = 2u,
                Format = (DXGI_FORMAT)41, // R32_FLOAT
                InputSlot = 0u,
                AlignedByteOffset = 40u,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 5u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(text)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }
    }

    private static void CreateWorldTextInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var position = Encoding.ASCII.GetBytes("POSITION\0");
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pPosition = position)
        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[6];
            elements[0] = InstanceElement((sbyte*)pPosition, 0u, (DXGI_FORMAT)6, 0u);   // float3 center
            elements[1] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)2, 16u); // float4 rect framebuffer px
            elements[2] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)2, 32u); // float4 uv rect
            elements[3] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 48u);   // RGBA8
            elements[4] = InstanceElement((sbyte*)pColor, 1u, (DXGI_FORMAT)28, 52u);   // RGBA8
            elements[5] = InstanceElement((sbyte*)pTexcoord, 2u, (DXGI_FORMAT)41, 56u); // outline px

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 6u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(world text)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1,
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateAnalyticInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var texcoord = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var color = Encoding.ASCII.GetBytes("COLOR\0");

        fixed (byte* pTexcoord = texcoord)
        fixed (byte* pColor = color)
        fixed (byte* pBytecode = vsBytecode)
        {
            var elements = stackalloc D3D11_INPUT_ELEMENT_DESC[6];
            elements[0] = InstanceElement((sbyte*)pTexcoord, 0u, (DXGI_FORMAT)16, 0u);   // centerNdc float2
            elements[1] = InstanceElement((sbyte*)pTexcoord, 1u, (DXGI_FORMAT)16, 8u);   // extentNdc float2
            elements[2] = InstanceElement((sbyte*)pTexcoord, 2u, (DXGI_FORMAT)16, 16u);  // extentPx float2
            elements[3] = InstanceElement((sbyte*)pTexcoord, 3u, (DXGI_FORMAT)16, 24u);  // direction float2
            elements[4] = InstanceElement((sbyte*)pTexcoord, 4u, (DXGI_FORMAT)2, 32u);   // params float4
            elements[5] = InstanceElement((sbyte*)pColor, 0u, (DXGI_FORMAT)28, 48u);     // color RGBA8

            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(elements, 6u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(analytic)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }

        static D3D11_INPUT_ELEMENT_DESC InstanceElement(sbyte* semantic, uint semanticIndex, DXGI_FORMAT format, uint offset)
            => new()
            {
                SemanticName = semantic,
                SemanticIndex = semanticIndex,
                Format = format,
                InputSlot = 0u,
                AlignedByteOffset = offset,
                InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1, // PER_INSTANCE_DATA
                InstanceDataStepRate = 1u,
            };
    }

    private static void CreateOutlineShapeInputLayout(ReadOnlySpan<byte> vsBytecode, out ID3D11InputLayout* layout)
    {
        layout = null;
        var tex = Encoding.ASCII.GetBytes("TEXCOORD\0");
        var col = Encoding.ASCII.GetBytes("COLOR\0");
        fixed (byte* pTex = tex)
        fixed (byte* pCol = col)
        fixed (byte* pBytecode = vsBytecode)
        {
            var e = stackalloc D3D11_INPUT_ELEMENT_DESC[9];
            e[0] = Inst((sbyte*)pTex, 0u, (DXGI_FORMAT)16, 0u, 0u);
            e[1] = Inst((sbyte*)pTex, 1u, (DXGI_FORMAT)16, 8u, 0u);
            e[2] = Inst((sbyte*)pTex, 2u, (DXGI_FORMAT)16, 16u, 0u);
            e[3] = Inst((sbyte*)pTex, 3u, (DXGI_FORMAT)16, 24u, 0u);
            e[4] = Inst((sbyte*)pTex, 4u, (DXGI_FORMAT)2, 32u, 0u);
            e[5] = Inst((sbyte*)pTex, 7u, (DXGI_FORMAT)16, 48u, 0u); // extra
            e[6] = Inst((sbyte*)pTex, 6u, (DXGI_FORMAT)16, 56u, 0u); // widths
            e[7] = Inst((sbyte*)pCol, 0u, (DXGI_FORMAT)28, 64u, 0u);
            e[8] = Inst((sbyte*)pCol, 1u, (DXGI_FORMAT)28, 68u, 0u);
            ID3D11InputLayout* created = null;
            var hr = _device->CreateInputLayout(e, 9u, pBytecode, (nuint)vsBytecode.Length, &created);
            if (hr < 0 || created == null)
            {
                LogD3D11Failure("CreateInputLayout(outline shape)", hr, $"bytecodeBytes={vsBytecode.Length}");
            }
            layout = created;
        }
    }

    private static D3D11_INPUT_ELEMENT_DESC Inst(sbyte* semantic, uint index, DXGI_FORMAT format, uint offset, uint slot)
        => new() { SemanticName = semantic, SemanticIndex = index, Format = format, InputSlot = slot, AlignedByteOffset = offset, InputSlotClass = (D3D11_INPUT_CLASSIFICATION)1, InstanceDataStepRate = 1 };
}

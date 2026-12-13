using Dalamud.Bindings.ImGui;
using System.Buffers;
using System.Diagnostics;
using System.Threading;
using TerraFX.Interop.DirectX;

namespace BossMod;

public static unsafe partial class Dx11ArenaRenderer
{
    private static int GetOrAddWorldProjectedSdfBinding(RelSimplifiedComplexPolygon polygon, WPos worldOrigin, bool arenaCache)
    {
        var resource = GetOrCreateWorldProjectedSdfResource(polygon, arenaCache);
        if (resource == null || resource.View == null)
        {
            return -1;
        }

        var map = new Vector4(worldOrigin.X + resource.MinX, worldOrigin.Z + resource.MinZ, resource.InvSpanX, resource.InvSpanZ);
        var bindings = _buildWorldProjectedSdfs;
        for (var i = 0; i < _buildWorldProjectedSdfCount; ++i)
        {
            if (bindings![i].View == resource.View && bindings[i].Map == map)
            {
                return i;
            }
        }

        EnsureWorldProjectedSdfBindingBuildCapacity(_buildWorldProjectedSdfCount + 1);
        resource.View->AddRef();
        var index = _buildWorldProjectedSdfCount++;
        _buildWorldProjectedSdfs![index] = new WorldProjectedSdfBinding { View = resource.View, Map = map };
        return index;
    }

    private static ArenaSdfResource? GetOrCreateWorldProjectedSdfResource(RelSimplifiedComplexPolygon polygon, bool arenaCache)
    {
        if (arenaCache)
        {
            // World projection have at least an 8 px/world-unit target, but reach it progressively instead of synchronously rebuilding the clip
            return GetOrCreateArenaSdfResource(polygon, Math.Max(_buildSdfResolutionPixelScale, 8f));
        }

        if (CustomSdfCache.TryGetValue(polygon, out var cached))
        {
            cached.LastUse = ++_arenaSdfUseCounter;
            var frame = ImGui.GetFrameCount();
            var desired = ComputeSdfLongResolution(Math.Max(cached.SpanX, cached.SpanZ), Math.Max(_buildSdfResolutionPixelScale, 8f));
            if (frame != cached.CreatedFrame && Math.Max(cached.Width, cached.Height) < desired)
            {
                QueueCustomSdfBuild(polygon, NextCustomSdfLongResolution(cached, desired));
            }
            return cached;
        }

        // Projection-only custom polygons get the same immediate coarse preview as 2D polygons,
        // so a fresh animated AOE never disappears while waiting for its background refinement.
        var resource = BuildSdfPreview(polygon, ImGui.GetFrameCount(), CustomSdfPreviewLongResolution);
        if (resource == null)
        {
            return null;
        }
        CustomSdfCache.Add(polygon, resource);
        resource.LastUse = ++_arenaSdfUseCounter;
        _customSdfCacheBytes += resource.ByteSize;
        TrimSdfCache(CustomSdfCache, resource, ref _customSdfCacheBytes, CustomSdfCacheBudgetBytes, MaxCachedCustomSdfs);
        return resource;
    }

    private static int GetOrAddBuildCustomSdfBinding(ArenaSdfResource resource)
    {
        var bindings = _buildCustomSdfs;
        for (var i = 0; i < _buildCustomSdfCount; ++i)
        {
            if (bindings![i].View == resource.View)
            {
                return i;
            }
        }

        EnsureCustomSdfBindingBuildCapacity(_buildCustomSdfCount + 1);
        // Retain immediately, not only at Flush(). Cache trimming may evict this resource while the
        // packet is still being assembled, and the deferred callback must remain independent of that
        resource.View->AddRef();
        var index = _buildCustomSdfCount++;
        _buildCustomSdfs![index] = new CustomSdfBinding
        {
            View = resource.View,
            Constants = BuildOutlineSdfConstants(resource),
        };
        return index;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void QueueCustomSdfBuild(RelSimplifiedComplexPolygon polygon, int longResolution)
        => QueueProgressiveSdfBuild(polygon, longResolution, arenaCache: false);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void QueueArenaSdfBuild(RelSimplifiedComplexPolygon polygon, int longResolution)
        => QueueProgressiveSdfBuild(polygon, longResolution, arenaCache: true);

    private static void QueueProgressiveSdfBuild(RelSimplifiedComplexPolygon polygon, int longResolution, bool arenaCache)
    {
        if (!_isInitialized || _shutDown)
        {
            return;
        }

        longResolution = Math.Clamp(AlignSdfResolution(longResolution), SdfResolutionAlignment, MaxSdfResolution);
        var cache = arenaCache ? ArenaSdfCache : CustomSdfCache;
        if (cache.TryGetValue(polygon, out var existing) && Math.Max(existing.Width, existing.Height) >= longResolution)
        {
            return;
        }

        // RelSimplifiedComplexPolygon lazily owns its exact boundary index. Force that one-time
        // publication on the renderer thread; background jobs only perform read-only distance queries.
        polygon.VerifyPolygonIndexExistance();

        lock (_customSdfBuildLock)
        {
            var pending = arenaCache ? _pendingArenaSdfBuilds : _pendingCustomSdfBuilds;
            if (pending.Contains(polygon) || _pendingCustomSdfBuilds.Count + _pendingArenaSdfBuilds.Count >= MaxPendingCustomSdfBuilds)
            {
                return;
            }

            var request = new CustomSdfBuildRequest(polygon, longResolution, _customSdfBuildGeneration, arenaCache);
            pending.Add(polygon);
            _customSdfBuildQueue.Enqueue(request);

            if (_customSdfWorkerRunning)
            {
                return;
            }

            _customSdfWorkerRunning = true;
            if (!ThreadPool.QueueUserWorkItem(static _ => RunCustomSdfWorker()))
            {
                _customSdfWorkerRunning = false;
                _customSdfBuildQueue.Dequeue();
                pending.Remove(polygon);
            }
        }
    }

    private static void RunCustomSdfWorker()
    {
        while (true)
        {
            CustomSdfBuildRequest request;
            lock (_customSdfBuildLock)
            {
                if (_customSdfBuildQueue.Count == 0)
                {
                    _customSdfWorkerRunning = false;
                    return;
                }
                request = _customSdfBuildQueue.Dequeue();
            }

            var data = BuildAdaptiveSdfCpu(request.Polygon, request.LongResolution);

            lock (_customSdfBuildLock)
            {
                if (data != null && request.Generation == _customSdfBuildGeneration)
                {
                    var completed = new CompletedCustomSdfBuild(request, data);
                    if (request.ArenaCache)
                    {
                        _completedArenaSdfBuildQueue.Enqueue(completed);
                        Volatile.Write(ref _completedArenaSdfCount, _completedArenaSdfBuildQueue.Count);
                    }
                    else
                    {
                        _completedCustomSdfBuildQueue.Enqueue(completed);
                        Volatile.Write(ref _completedCustomSdfCount, _completedCustomSdfBuildQueue.Count);
                    }
                }
                else
                {
                    data?.ReturnPacked();
                    // InvalidateAsyncCustomSdfBuilds already clears old-generation membership. Do not
                    // remove a same-polygon request that may have been queued by a newer generation.
                    if (request.Generation == _customSdfBuildGeneration)
                    {
                        (request.ArenaCache ? _pendingArenaSdfBuilds : _pendingCustomSdfBuilds).Remove(request.Polygon);
                    }
                }
            }
        }
    }

    // Custom SDFs are packet-bound immediately (with AddRef), so completed custom refinements can be
    // published throughout build submission without invalidating an in-progress resource reference.
    private static void DrainCompletedCustomSdfBuilds()
    {
        if (Volatile.Read(ref _completedCustomSdfCount) == 0)
        {
            return;
        }
        while (true)
        {
            CompletedCustomSdfBuild completed;
            lock (_customSdfBuildLock)
            {
                if (_completedCustomSdfBuildQueue.Count == 0)
                {
                    Volatile.Write(ref _completedCustomSdfCount, 0);
                    return;
                }
                completed = _completedCustomSdfBuildQueue.Dequeue();
                Volatile.Write(ref _completedCustomSdfCount, _completedCustomSdfBuildQueue.Count);
            }
            PublishCompletedSdfBuild(completed, arenaCache: false);
        }
    }

    // Arena SDFs are held directly in _buildArenaSdf for the lifetime of an arena/stencil build.
    // Drain this queue only at safe boundaries where _buildArenaSdf is null, before the next arena
    // generation takes ownership. This avoids releasing/replacing an SRV underneath an active stencil.
    private static void DrainCompletedArenaSdfBuilds()
    {
        Debug.Assert(_buildArenaSdf == null);
        if (Volatile.Read(ref _completedArenaSdfCount) == 0)
        {
            return;
        }
        while (true)
        {
            CompletedCustomSdfBuild completed;
            lock (_customSdfBuildLock)
            {
                if (_completedArenaSdfBuildQueue.Count == 0)
                {
                    Volatile.Write(ref _completedArenaSdfCount, 0);
                    return;
                }
                completed = _completedArenaSdfBuildQueue.Dequeue();
                Volatile.Write(ref _completedArenaSdfCount, _completedArenaSdfBuildQueue.Count);
            }
            PublishCompletedSdfBuild(completed, arenaCache: true);
        }
    }

    private static void PublishCompletedSdfBuild(CompletedCustomSdfBuild completed, bool arenaCache)
    {
        var request = completed.Request;
        var data = completed.Data;
        try
        {
            if (!_isInitialized || _shutDown || request.Generation != _customSdfBuildGeneration)
            {
                return;
            }

            var replacement = UploadAdaptiveSdfResource(data);
            if (replacement == null)
            {
                return;
            }

            replacement.LastUse = ++_arenaSdfUseCounter;
            var cache = arenaCache ? ArenaSdfCache : CustomSdfCache;
            if (cache.TryGetValue(request.Polygon, out var existing))
            {
                if (Math.Max(replacement.Width, replacement.Height) <= Math.Max(existing.Width, existing.Height))
                {
                    replacement.View->Release();
                    return;
                }

                replacement.CreatedFrame = existing.CreatedFrame;
                cache[request.Polygon] = replacement;
                if (arenaCache)
                {
                    _arenaSdfCacheBytes += replacement.ByteSize - existing.ByteSize;
                }
                else
                {
                    _customSdfCacheBytes += replacement.ByteSize - existing.ByteSize;
                }
                if (existing.View != null)
                {
                    existing.View->Release();
                }
            }
            else
            {
                cache.Add(request.Polygon, replacement);
                if (arenaCache)
                {
                    _arenaSdfCacheBytes += replacement.ByteSize;
                }
                else
                {
                    _customSdfCacheBytes += replacement.ByteSize;
                }
            }

            if (arenaCache)
            {
                TrimSdfCache(ArenaSdfCache, replacement, ref _arenaSdfCacheBytes, ArenaSdfCacheBudgetBytes, MaxCachedArenaSdfs);
            }
            else
            {
                TrimSdfCache(CustomSdfCache, replacement, ref _customSdfCacheBytes, CustomSdfCacheBudgetBytes, MaxCachedCustomSdfs);
            }
        }
        finally
        {
            data.ReturnPacked();
            lock (_customSdfBuildLock)
            {
                if (request.Generation == _customSdfBuildGeneration)
                {
                    (arenaCache ? _pendingArenaSdfBuilds : _pendingCustomSdfBuilds).Remove(request.Polygon);
                }
            }
        }
    }

    private static void InvalidateAsyncCustomSdfBuilds()
    {
        lock (_customSdfBuildLock)
        {
            ++_customSdfBuildGeneration;

            _customSdfBuildQueue.Clear();
            while (_completedCustomSdfBuildQueue.Count != 0)
            {
                _completedCustomSdfBuildQueue.Dequeue().Data.ReturnPacked();
            }
            while (_completedArenaSdfBuildQueue.Count != 0)
            {
                _completedArenaSdfBuildQueue.Dequeue().Data.ReturnPacked();
            }
            Volatile.Write(ref _completedCustomSdfCount, 0);
            Volatile.Write(ref _completedArenaSdfCount, 0);
            _pendingCustomSdfBuilds.Clear();
            _pendingArenaSdfBuilds.Clear();
            // Do not force _customSdfWorkerRunning false: an in-flight old-generation job may still be
            // sampling. It will discard its result, then service any new-generation work queued later.
        }
    }

    private static ArenaSdfResource? GetOrCreateCustomSdf(RelSimplifiedComplexPolygon polygon)
    {
        var frame = ImGui.GetFrameCount();
        if (!CustomSdfCache.TryGetValue(polygon, out var resource))
        {
            // Always generate a small exact SDF immediately. This keeps genuinely dynamic custom AOEs
            // visible even when callers replace the polygon object every frame. The preview is deliberately
            // much smaller than the normal 64px floor so its synchronous cost stays bounded.
            resource = BuildSdfPreview(polygon, frame, CustomSdfPreviewLongResolution);
            if (resource == null)
            {
                return null;
            }
            CustomSdfCache.Add(polygon, resource);
            _customSdfCacheBytes += resource.ByteSize;
            resource.LastUse = ++_arenaSdfUseCounter;
            TrimSdfCache(CustomSdfCache, resource, ref _customSdfCacheBytes, CustomSdfCacheBudgetBytes, MaxCachedCustomSdfs);
            return resource;
        }

        // Do not refine a polygon merely because both its 2D and world-projected paths touched it in
        // the same frame. Only polygons that survive into a later frame earn background work. This is
        // important for animated/custom AOEs that allocate a fresh polygon every update.
        var desired = ComputeSdfLongResolution(Math.Max(resource.SpanX, resource.SpanZ));
        if (frame != resource.CreatedFrame && Math.Max(resource.Width, resource.Height) < desired)
        {
            QueueCustomSdfBuild(polygon, NextCustomSdfLongResolution(resource, desired));
        }

        resource.LastUse = ++_arenaSdfUseCounter;
        return resource;
    }

    private static ArenaSdfResource? BuildSdfPreview(RelSimplifiedComplexPolygon polygon, int frame, int longResolution)
    {
        // Prime lazy polygon indexing on the renderer thread before sampling. This is also done by the
        // async queue, but preview-only one-frame polygons never need to enter that queue at all.
        polygon.VerifyPolygonIndexExistance();
        var data = BuildAdaptiveSdfCpu(polygon, longResolution);
        if (data == null)
        {
            return null;
        }

        try
        {
            var resource = UploadAdaptiveSdfResource(data);
            resource?.CreatedFrame = frame;
            return resource;
        }
        finally
        {
            data.ReturnPacked();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int NextCustomSdfLongResolution(ArenaSdfResource resource, int desired)
    {
        var current = Math.Max(resource.Width, resource.Height);
        var next = Math.Max(MinSdfLongResolution, current * 2);
        return Math.Min(desired, Math.Min(MaxSdfResolution, AlignSdfResolution(next)));
    }

    private static bool EnsureArenaSdfForBuild()
    {
        if (_buildArenaSdf != null)
        {
            return true;
        }

        var polygon = _arenaShape;
        if (polygon == null)
        {
            return false;
        }

        var resource = GetOrCreateArenaSdfResource(polygon);
        if (resource == null)
        {
            return false;
        }

        _buildArenaSdf = resource;
        _buildOutlineSdfConstants = BuildOutlineSdfConstants(resource);
        return true;
    }

    private static ArenaSdfResource? GetOrCreateArenaSdfResource(RelSimplifiedComplexPolygon polygon)
        => GetOrCreateArenaSdfResource(polygon, _buildSdfResolutionPixelScale);

    private static ArenaSdfResource? GetOrCreateArenaSdfResource(RelSimplifiedComplexPolygon polygon, float resolutionPixelScale)
    {
        var frame = ImGui.GetFrameCount();
        if (!ArenaSdfCache.TryGetValue(polygon, out var resource))
        {
            // Arena clipping cannot tolerate an async-only cache miss: stencil/background paths expect
            // a valid resource immediately. Publish a tiny exact map synchronously, then refine only if
            // the same immutable bounds polygon survives into a later frame.
            resource = BuildSdfPreview(polygon, frame, ArenaSdfPreviewLongResolution);
            if (resource == null)
            {
                return null;
            }
            ArenaSdfCache.Add(polygon, resource);
            _arenaSdfCacheBytes += resource.ByteSize;
            resource.LastUse = ++_arenaSdfUseCounter;
            TrimSdfCache(ArenaSdfCache, resource, ref _arenaSdfCacheBytes, ArenaSdfCacheBudgetBytes, MaxCachedArenaSdfs);
            return resource;
        }

        var desired = ComputeSdfLongResolution(Math.Max(resource.SpanX, resource.SpanZ), resolutionPixelScale);
        if (frame != resource.CreatedFrame && Math.Max(resource.Width, resource.Height) < desired)
        {
            QueueArenaSdfBuild(polygon, NextCustomSdfLongResolution(resource, desired));
        }

        resource.LastUse = ++_arenaSdfUseCounter;
        return resource;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool NeedsSdfResolutionUpgrade(ArenaSdfResource resource)
        => Math.Max(resource.Width, resource.Height) < ComputeSdfLongResolution(Math.Max(resource.SpanX, resource.SpanZ));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ComputeSdfLongResolution(float maxSpan)
        => ComputeSdfLongResolution(maxSpan, _buildSdfResolutionPixelScale);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ComputeSdfLongResolution(float maxSpan, float resolutionPixelScale)
    {
        // The SDF stores world-space distance and is bilinearly sampled. Keep texels at roughly
        // half a framebuffer pixel or finer, while retaining a small floor for zoomed
        // out arenas and a hard cap for memory/build cost. The explicit scale overload is used by
        // background jobs so they never read mutable per-frame renderer state.
        var screenPixels = maxSpan * Math.Max(resolutionPixelScale, 1e-5f);
        var requested = (int)MathF.Ceiling(screenPixels / TargetSdfPixelsPerTexel);
        requested = Math.Clamp(requested, MinSdfLongResolution, MaxSdfResolution);
        return Math.Min(MaxSdfResolution, AlignSdfResolution(requested));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AlignSdfResolution(int value) => (value + SdfResolutionAlignment - 1) & -SdfResolutionAlignment;

    private static void TrimSdfCache(Dictionary<RelSimplifiedComplexPolygon, ArenaSdfResource> cache, ArenaSdfResource keep,
        ref long cacheBytes, long byteBudget, int maxEntries)
    {
        // Called only after create/upgrade, when size or entry count can actually exceed a limit.
        // Eviction is rare, so a linear LRU scan here is cheaper than maintaining a second ordered structure.
        while ((cacheBytes > byteBudget || cache.Count > maxEntries) && cache.Count > 1)
        {
            RelSimplifiedComplexPolygon? oldestKey = null;
            ArenaSdfResource? oldest = null;
            foreach (var pair in cache)
            {
                if (ReferenceEquals(pair.Value, keep))
                {
                    continue;
                }
                if (oldest == null || pair.Value.LastUse < oldest.LastUse)
                {
                    oldestKey = pair.Key;
                    oldest = pair.Value;
                }
            }

            if (oldestKey == null || oldest == null)
            {
                break;
            }

            cache.Remove(oldestKey);
            cacheBytes -= oldest.ByteSize;
            if (oldest.View != null)
            {
                oldest.View->Release();
            }
        }
    }

    private static ArenaSdfResource? BuildAdaptiveSdfResource(RelSimplifiedComplexPolygon polygon)
    {
        var index = polygon.VerifyPolygonIndexExistance();
        index.GetBoundsVector(out var boundsMin, out var boundsMax);
        var rawSpanX = Math.Max(boundsMax.X - boundsMin.X, 1e-3f);
        var rawSpanZ = Math.Max(boundsMax.Y - boundsMin.Y, 1e-3f);
        var maxRawSpan = Math.Max(rawSpanX, rawSpanZ);
        var padding = Math.Max(0.5f, maxRawSpan * 0.125f);
        var longResolution = ComputeSdfLongResolution(Math.Max(rawSpanX + 2f * padding, rawSpanZ + 2f * padding));
        var data = BuildAdaptiveSdfCpu(polygon, longResolution);
        if (data == null)
        {
            return null;
        }

        try
        {
            return UploadAdaptiveSdfResource(data);
        }
        finally
        {
            data.ReturnPacked();
        }
    }

    private static SdfCpuData? BuildAdaptiveSdfCpu(RelSimplifiedComplexPolygon polygon, int longResolution)
    {
        // The exact boundary index is required below to build every SDF mip, and it already owns the
        // polygon's raw local AABB. Reusing it avoids a separate full contour scan and gives all SDF
        // and projected-quad paths one consistent bounds source. QueueCustomSdfBuild primes lazy index
        // creation on the render thread before this method is used by the worker.
        var index = polygon.VerifyPolygonIndexExistance();
        index.GetBoundsVector(out var boundsMin, out var boundsMax);

        var minX = boundsMin.X;
        var minZ = boundsMin.Y;
        var maxX = boundsMax.X;
        var maxZ = boundsMax.Y;

        var rawSpanX = Math.Max(maxX - minX, 1e-3f);
        var rawSpanZ = Math.Max(maxZ - minZ, 1e-3f);
        var maxRawSpan = Math.Max(rawSpanX, rawSpanZ);

        // Keep enough positive-distance space around the polygon for centered thick outlines. The SDF remains local-space and cached; camera rotation does not invalidate it.
        var padding = Math.Max(0.5f, maxRawSpan * 0.125f);
        minX -= padding;
        minZ -= padding;
        maxX += padding;
        maxZ += padding;

        var spanX = maxX - minX;
        var spanZ = maxZ - minZ;
        var maxSpan = Math.Max(spanX, spanZ);
        // Background jobs and the synchronous preview pass an explicit long-axis resolution so this
        // method never reads mutable per-frame scale state. Preview is allowed below the normal 64px floor.
        longResolution = Math.Clamp(AlignSdfResolution(longResolution), SdfResolutionAlignment, MaxSdfResolution);
        // Padding guarantees even a degenerate/thin polygon has a useful short dimension
        var invMax = 1f / maxSpan;
        var width = Math.Clamp(AlignSdfResolution((int)MathF.Ceiling(longResolution * spanX * invMax)), SdfResolutionAlignment, MaxSdfResolution);
        var height = Math.Clamp(AlignSdfResolution((int)MathF.Ceiling(longResolution * spanZ * invMax)), SdfResolutionAlignment, MaxSdfResolution);
        // Build a full mip chain, but do NOT derive coarse levels by averaging the previous SDF.
        // Averaging scalar distances moves/rounds the zero contour at polygon corners. Instead every
        // mip independently samples the exact polygon distance field over the same world-space domain.
        var mipLevels = 1;
        var mipWidth = width;
        var mipHeight = height;
        var totalSampleCount = width * height;
        while (mipWidth > 1 || mipHeight > 1)
        {
            mipWidth = Math.Max(1, mipWidth >> 1);
            mipHeight = Math.Max(1, mipHeight >> 1);
            totalSampleCount += mipWidth * mipHeight;
            ++mipLevels;
        }

        var baseSampleCount = width * height;
        var samples = ArrayPool<float>.Shared.Rent(baseSampleCount);
        var packed = ArrayPool<ushort>.Shared.Rent(totalSampleCount);
        try
        {
            // PolygonBoundaryIndex2D evaluates the true unique-edge distance field at each mip's own texel centers
            var packedOffset = 0;
            mipWidth = width;
            mipHeight = height;
            for (var mip = 0; mip < mipLevels; ++mip)
            {
                var mipSampleCount = mipWidth * mipHeight;
                index.FillSignedDistanceGrid(samples, mipWidth, mipHeight, minX, minZ, spanX, spanZ);
                for (var i = 0; i < mipSampleCount; ++i)
                {
                    packed[packedOffset + i] = BitConverter.HalfToUInt16Bits((Half)samples[i]);
                }
                packedOffset += mipSampleCount;
                mipWidth = Math.Max(1, mipWidth >> 1);
                mipHeight = Math.Max(1, mipHeight >> 1);
            }

            return new SdfCpuData
            {
                Packed = packed,
                TotalSampleCount = totalSampleCount,
                Width = width,
                Height = height,
                MipLevels = mipLevels,
                MinX = minX,
                MinZ = minZ,
                SpanX = spanX,
                SpanZ = spanZ,
            };
        }
        finally
        {
            ArrayPool<float>.Shared.Return(samples, clearArray: false);
        }
    }

    private static ArenaSdfResource? UploadAdaptiveSdfResource(SdfCpuData data)
    {
        var device = _device;
        if (device == null)
        {
            return null;
        }

        var width = data.Width;
        var height = data.Height;
        var mipLevels = data.MipLevels;
        var packed = data.Packed;

        D3D11_TEXTURE2D_DESC desc = default;
        desc.Width = (uint)width;
        desc.Height = (uint)height;
        desc.MipLevels = (uint)mipLevels;
        desc.ArraySize = 1u;
        desc.Format = (DXGI_FORMAT)54; // DXGI_FORMAT_R16_FLOAT
        desc.SampleDesc.Count = 1u;
        desc.Usage = 0; // DEFAULT
        desc.BindFlags = 0x8u; // SHADER_RESOURCE

        ID3D11Texture2D* texture = null;
        fixed (ushort* source = packed)
        {
            var init = stackalloc D3D11_SUBRESOURCE_DATA[mipLevels];
            var texelOffset = 0;
            var mipWidth = width;
            var mipHeight = height;
            for (var mip = 0; mip < mipLevels; ++mip)
            {
                var mipSampleCount = mipWidth * mipHeight;
                init[mip] = default;
                init[mip].pSysMem = source + texelOffset;
                init[mip].SysMemPitch = (uint)(mipWidth * sizeof(ushort));
                init[mip].SysMemSlicePitch = (uint)(mipSampleCount * sizeof(ushort));
                texelOffset += mipSampleCount;
                mipWidth = Math.Max(1, mipWidth >> 1);
                mipHeight = Math.Max(1, mipHeight >> 1);
            }
            device->CreateTexture2D(&desc, init, &texture);
        }

        if (texture == null)
        {
            return null;
        }

        ID3D11ShaderResourceView* view = null;
        device->CreateShaderResourceView((ID3D11Resource*)texture, null, &view);
        texture->Release();
        if (view == null)
        {
            return null;
        }

        var spanX = data.SpanX;
        var spanZ = data.SpanZ;
        return new ArenaSdfResource
        {
            View = view,
            MinX = data.MinX,
            MinZ = data.MinZ,
            SpanX = spanX,
            SpanZ = spanZ,
            InvSpanX = 1f / spanX,
            InvSpanZ = 1f / spanZ,
            Width = width,
            Height = height,
            ByteSize = data.TotalSampleCount * sizeof(ushort),
            LastUse = 0L,
            CreatedFrame = ImGui.GetFrameCount(),
        };
    }

    private static OutlineSdfConstants BuildOutlineSdfConstants(ArenaSdfResource sdf)
    {
        var invSpanX = sdf.InvSpanX;
        var invSpanZ = sdf.InvSpanZ;
        var uv0 = new Vector4(_buildSdfWxPx * invSpanX, _buildSdfWxPy * invSpanX, (_buildSdfWx0 - sdf.MinX) * invSpanX, 0f);
        var uv1 = new Vector4(_buildSdfWzPx * invSpanZ, _buildSdfWzPy * invSpanZ, (_buildSdfWz0 - sdf.MinZ) * invSpanZ, _buildWorldPixelScale);
        var uv0X = uv0.X;
        var uv1X = uv1.X;
        var uv0Y = uv0.Y;
        var uv1Y = uv1.Y;
        var gradU = MathF.Sqrt(uv0X * uv0X + uv0Y * uv0Y);
        var gradV = MathF.Sqrt(uv1X * uv1X + uv1Y * uv1Y);
        var outsideScale = new Vector4(1f / Math.Max(gradU, 1e-7f), 1f / Math.Max(gradV, 1e-7f), 0f, 0f);
        const float sdfMipGradScale = 0.70710678f;
        var mipGrad = new Vector4(uv0X * sdfMipGradScale, uv1X * sdfMipGradScale, uv0Y * sdfMipGradScale, uv1Y * sdfMipGradScale);
        return new OutlineSdfConstants { UvRow0 = uv0, UvRow1 = uv1, OutsideScale = outsideScale, MipGrad = mipGrad };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SameSdfConstants(in OutlineSdfConstants a, in OutlineSdfConstants b)
        => a.UvRow0 == b.UvRow0 && a.UvRow1 == b.UvRow1 && a.OutsideScale == b.OutsideScale && a.MipGrad == b.MipGrad;

    private static void UploadOutlineSdfConstants(in OutlineSdfConstants constants)
    {
        if (_outlineSdfConstantsValid && SameSdfConstants(_lastOutlineSdfConstants, constants))
        {
            return;
        }

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        var hr = _context->Map((ID3D11Resource*)_outlineSdfConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);

        try
        {
            *(OutlineSdfConstants*)mapped.pData = constants;
            _lastOutlineSdfConstants = constants;
            _outlineSdfConstantsValid = true;
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_outlineSdfConstantBuffer, 0u);
        }
    }

    private static void UploadCustomSdfConstants(in OutlineSdfConstants constants)
    {
        if (_customSdfConstantsValid && SameSdfConstants(_lastCustomSdfConstants, constants))
        {
            return;
        }

        D3D11_MAPPED_SUBRESOURCE mapped = default;
        var hr = _context->Map((ID3D11Resource*)_customSdfConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);
        try
        {
            *(OutlineSdfConstants*)mapped.pData = constants;
            _lastCustomSdfConstants = constants;
            _customSdfConstantsValid = true;
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_customSdfConstantBuffer, 0u);
        }
    }

    private static void UploadWorldProjectedSdfConstants(in WorldProjectedSdfConstants constants)
    {
        if (_worldProjectedSdfConstantBuffer == null || _worldProjectedSdfConstantsValid && SameWorldProjectedSdfConstants(_lastWorldProjectedSdfConstants, constants))
        {
            return;
        }
        D3D11_MAPPED_SUBRESOURCE mapped = default;
        _context->Map((ID3D11Resource*)_worldProjectedSdfConstantBuffer, 0u, (D3D11_MAP)4, 0u, &mapped);
        try
        {
            *(WorldProjectedSdfConstants*)mapped.pData = constants;
            _lastWorldProjectedSdfConstants = constants;
            _worldProjectedSdfConstantsValid = true;
        }
        finally
        {
            _context->Unmap((ID3D11Resource*)_worldProjectedSdfConstantBuffer, 0u);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SameWorldProjectedSdfConstants(in WorldProjectedSdfConstants a, in WorldProjectedSdfConstants b)
        => a.ShapeSdfMap == b.ShapeSdfMap && a.ArenaSdfMap == b.ArenaSdfMap && a.Flags == b.Flags;
}

using Dalamud.Plugin.Ipc;
using System.Threading;

namespace BossMod;

internal sealed class NavRebornTerrain : IDisposable
{
    private const int Padding = 16;

    internal sealed record Tile(WPos Center, Bitmap Bitmap)
    {
        public bool Contains(Vector3 player)
        {
            var offset = (new WPos(player) - Center) / Bitmap.PixelSize;
            var x = (int)MathF.Floor(offset.X) + Bitmap.Width / 2;
            var z = (int)MathF.Floor(offset.Z) + Bitmap.Height / 2;
            return (uint)x < Bitmap.Width && (uint)z < Bitmap.Height && !Bitmap[x, z];
        }

        public Bitmap.Region Region(Pathfinding.Map map)
        {
            var offset = (map.Center - Center) / Bitmap.PixelSize;
            var left = (Bitmap.Width - map.Width) / 2 + (int)MathF.Round(offset.X);
            var top = (Bitmap.Height - map.Height) / 2 + (int)MathF.Round(offset.Z);
            return new(Bitmap, new(left, top, left + map.Width, top + map.Height));
        }
    }

    private readonly record struct Request(Guid Mesh, ushort Zone, ushort Duty, Vector3 Start, WPos Center, float Resolution, int Size)
    {
        public bool Covers(Request next, int margin = Padding, float height = 1.25f)
        {
            if (Mesh != next.Mesh || Zone != next.Zone || Duty != next.Duty || Resolution != next.Resolution || Size != next.Size
                || MathF.Abs(Start.Y - next.Start.Y) > height)
                return false;

            var offset = (next.Center - Center) / Resolution;
            return MathF.Abs(offset.X) <= margin && MathF.Abs(offset.Z) <= margin
                && MathF.Abs(offset.X - MathF.Round(offset.X)) < 0.001f && MathF.Abs(offset.Z - MathF.Round(offset.Z)) < 0.001f;
        }
    }

    private readonly ICallGateSubscriber<Guid> _ground = Service.PluginInterface.GetIpcSubscriber<Guid>("NavReborn.Mesh.GroundId");
    private readonly ICallGateSubscriber<Vector3, Vector2, float, int, CancellationToken, Task<byte[]>> _bitmap =
        Service.PluginInterface.GetIpcSubscriber<Vector3, Vector2, float, int, CancellationToken, Task<byte[]>>("NavReborn.Query.Mesh.GetLocalBitmap");
    private readonly ICallGateSubscriber<Vector3, Vector3, bool, bool> _line =
        Service.PluginInterface.GetIpcSubscriber<Vector3, Vector3, bool, bool>("NavReborn.Query.Mesh.HasLineOfSight");
    private CancellationTokenSource? _cancel;
    private Task<Tile?>? _pending;
    private Request _request;
    private Request _active;
    private long _retryAt;
    private long _blockedUntil;
    public Tile? Current { get; private set; }
    public SDCircle? Blocked { get; private set; }

    private void CancelPending()
    {
        _cancel?.Cancel();
        _cancel?.Dispose();
        _cancel = null;
        _pending = null;
    }

    public void Reset()
    {
        CancelPending();
        Current = null;
        Blocked = null;
        _retryAt = 0;
    }

    public void Dispose() => Reset();

    public void Update(WorldState ws, AIHints hints, Vector3 player)
    {
        var now = Environment.TickCount64;
        if (Current == null && now < _retryAt)
            return;

        try
        {
            var id = _ground.HasFunction && _bitmap.HasFunction && _line.HasFunction ? _ground.InvokeFunc() : Guid.Empty;
            if (id == Guid.Empty)
            {
                Reset();
                _retryAt = now + 500;
                return;
            }

            var bounds = hints.PathfindMapBounds;
            var resolution = bounds.MapResolution;
            var size = 2 * ((int)MathF.Ceiling(bounds.Radius / resolution) + Padding);
            var next = new Request(id, ws.CurrentZone, ws.CurrentCFCID, player, hints.PathfindMapCenter, resolution, size);
            if (_pending != null && !_request.Covers(next))
                CancelPending();
            if (Current != null && (!_active.Covers(next) || !Current.Contains(player)))
            {
                Current = null;
                Blocked = null;
            }
            if (now >= _blockedUntil)
                Blocked = null;

            if (_pending is { IsCompleted: true })
            {
                var tile = _pending.Result;
                _pending = null;
                _cancel?.Dispose();
                _cancel = null;
                if (tile == null || !tile.Contains(player))
                {
                    _retryAt = now + 500;
                    return;
                }
                Current = tile;
                _active = _request;
            }

            if (_pending == null && now >= _retryAt && (Current == null || !_active.Covers(next, Padding / 2, 0.75f)))
            {
                _request = next;
                _cancel = new(2000);
                _pending = Load(next, _cancel.Token);
            }
        }
        catch (Exception ex)
        {
            Service.LogVerbose($"[AI] NavReborn terrain unavailable: {ex.Message}");
            Reset();
            _retryAt = now + 1000;
        }
    }

    private async Task<Tile?> Load(Request request, CancellationToken cancel)
    {
        try
        {
            var size = request.Size;
            var bytes = await _bitmap.InvokeFunc(request.Start, request.Center.ToVec2(), request.Resolution, size, cancel).WaitAsync(cancel).ConfigureAwait(false);
            if (bytes.Length != ((size + 31) >> 5) * 4 * size)
                return null;
            var bitmap = new Bitmap(size, size, default, default, (int)(1024 / request.Resolution));
            bytes.CopyTo(bitmap.Pixels, 0);
            return new(request.Center, bitmap);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            Service.LogVerbose($"[AI] NavReborn bitmap request failed: {ex.Message}");
            return null;
        }
    }

    public bool CanWalk(Vector3 start, WPos end, bool remember)
    {
        try
        {
            if (_line.InvokeFunc(start, end.ToVec3(start.Y), true))
                return true;

            if (remember && Blocked == null && Current != null)
            {
                var from = new WPos(start.X, start.Z);
                var low = from;
                var high = end;
                var res = Current.Bitmap.PixelSize;
                for (var i = 0; i < 7 && (high - low).LengthSq() > res * res; ++i)
                {
                    var mid = WPos.Lerp(low, high, 0.5f);
                    if (_line.InvokeFunc(start, mid.ToVec3(start.Y), true))
                        low = mid;
                    else
                        high = mid;
                }
                var dir = high - from;
                if (dir.LengthSq() > 0)
                {
                    Blocked = new(from + dir.Normalized() * MathF.Max(dir.Length(), 1.5f * res), 0.4f * res);
                    _blockedUntil = Environment.TickCount64 + 750;
                }
            }
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }
}

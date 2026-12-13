using Dalamud.Bindings.ImGui;

namespace BossMod;

internal readonly record struct RadarDragRegion(Vector2 Min, Vector2 Max, PolygonBoundaryIndex2D? Shape = null,
    Vector2 Center = default, WDir CenterOffset = default, float Cos = 0, float Sin = 0)
{
    public bool Contains(Vector2 point)
    {
        if (!(point.X >= Min.X && point.X < Max.X && point.Y >= Min.Y && point.Y < Max.Y))
        {
            return false;
        }

        if (Shape == null)
        {
            return true;
        }

        var delta = point - Center;
        var scaleSq = Cos * Cos + Sin * Sin;
        return scaleSq > 0 && Shape.Contains(CenterOffset + new WDir(delta.X * Cos + delta.Y * Sin, delta.Y * Cos - delta.X * Sin) / scaleSq);
    }
}

internal sealed unsafe class RadarDragInput : IDisposable
{
    private readonly ImGuiContextHookCallback _beforeFrame;
    private ImGuiContextPtr _context;
    private ImGuiWindow* _window;
    private uint _hook;
    private int _frame;
    private RadarDragRegion _region;
    public bool AcceptsMouse { get; private set; }

    public RadarDragInput() => _beforeFrame = BeforeFrame;

    public void SetRegion(RadarDragRegion region)
    {
        if (_hook == 0)
        {
            _context = ImGui.GetCurrentContext();
            var hook = new ImGuiContextHook { Type = ImGuiContextHookType.NewFramePre, Callback = (void*)Marshal.GetFunctionPointerForDelegate(_beforeFrame) };
            _hook = ImGuiP.AddContextHook(_context, ref hook);
        }
        _region = region;
        _window = ImGuiP.GetCurrentWindow();
        _frame = ImGui.GetFrameCount();
    }

    private void BeforeFrame(ImGuiContext* context, ImGuiContextHook* hook)
    {
        AcceptsMouse = false;
        if (_window == null)
        {
            return;
        }

        if (_frame == context->FrameCount)
        {
            var config = BossModuleManager.Config;
            AcceptsMouse = config.EnableRadar && config.TrishaMode && !config.Lock
                && (context->MovingWindow == _window || _region.Contains(FrameMousePosition(context)));
        }
        if (AcceptsMouse)
        {
            _window->Flags &= ~ImGuiWindowFlags.NoMouseInputs;
        }
        else
        {
            _window->Flags |= ImGuiWindowFlags.NoMouseInputs;
        }

        _window = null;
    }

    private static Vector2 FrameMousePosition(ImGuiContext* context)
    {
        ref var io = ref context->IO;
        var point = io.MousePos;
        var events = context->InputEventsQueue;
        var moved = false;
        for (var i = 0; i < events.Size; ++i)
        {
            ref var e = ref events.Data[i];
            if (e.Type == ImGuiInputEventType.MousePos)
            {
                var next = new Vector2(MathF.Floor(e.Union.MousePos.PosX), MathF.Floor(e.Union.MousePos.PosY));
                moved |= next != point;
                point = next;
            }
            else if (io.ConfigInputTrickleEventQueue != 0 && BlocksNextPosition(context, in e, moved))
            {
                break;
            }
        }
        return point;
    }

    private static bool BlocksNextPosition(ImGuiContext* context, in ImGuiInputEvent e, bool moved)
    {
        switch (e.Type)
        {
            case ImGuiInputEventType.MouseButton:
                return new ImGuiIOPtr(&context->IO).MouseDown[e.Union.MouseButton.Button] != (e.Union.MouseButton.Down != 0);
            case ImGuiInputEventType.MouseWheel:
                return e.Union.MouseWheel.WheelX != 0 || e.Union.MouseWheel.WheelY != 0;
            case ImGuiInputEventType.Key:
                var key = e.Union.Key;
                var data = ImGuiP.GetKeyData(key.Key);
                return data.Down != (key.Down != 0) || data.AnalogValue != key.AnalogValue;
            case ImGuiInputEventType.Text:
                return moved || context->WantTextInputNextFrame == 1;
            default:
                return false;
        }
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            ImGuiP.RemoveContextHook(_context, _hook);
        }

        _hook = 0;
        _window = null;
        _region = default;
        AcceptsMouse = false;
    }
}

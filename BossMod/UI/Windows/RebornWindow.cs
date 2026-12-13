using Dalamud.Bindings.ImGui;
using RebornMaterial;

namespace BossMod.RebornUI;

public abstract class RebornWindow : M3Window, IDisposable
{
    public bool DisposeOnClose;

    protected RebornWindow(string name, bool detached, Vector2 initialSize, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, flags)
    {
        DisposeOnClose = detached;
        Size = initialSize;
        SizeCondition = ImGuiCond.FirstUseEver;
        AllowClickthrough = AllowPinning = false;
        UIWindow.Register(this, detached);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public override void OnClose()
    {
        base.OnClose();
        if (DisposeOnClose)
        {
            Dispose();
        }
    }

    public void OpenAndBringToFront()
    {
        IsOpen = true;
        BringToFront();
    }

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using RebornMaterial;

namespace BossMod.RebornUI;

public abstract class RebornFoldWindow : M3FoldWindow, IDisposable
{
    public bool DisposeOnClose;

    protected RebornFoldWindow(string name, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null, bool detached = false) : base(name, brandLabel, initialSize, constraints)
    {
        DisposeOnClose = detached;
        AllowClickthrough = AllowPinning = true;
        Service.Config.Get<InterfaceConfig>().RestoreWindowAppearance(this);
        UIWindow.Register(this, detached);
    }

    public void Dispose()
    {
        SaveAppearance();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected override void DrawLast()
    {
        if (!ImGui.IsAnyItemActive())
        {
            SaveAppearance();
        }
    }

    public override void OnClose()
    {
        SaveAppearance();
        base.OnClose();
        if (DisposeOnClose)
        {
            Dispose();
        }
    }

    internal virtual bool SaveAppearance(bool notify = true) => Service.Config.Get<InterfaceConfig>().SaveWindowAppearance(this, notify: notify);

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

public abstract class RebornPanelWindow : M3PanelWindow, IDisposable
{
    public bool DisposeOnClose;

    protected RebornPanelWindow(string name, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null, bool detached = false) : base(name, brandLabel, initialSize, constraints)
    {
        DisposeOnClose = detached;
        AllowClickthrough = AllowPinning = true;
        Service.Config.Get<InterfaceConfig>().RestoreWindowAppearance(this);
        UIWindow.Register(this, detached);
    }

    public void Dispose()
    {
        SaveAppearance();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected override void DrawLast()
    {
        if (!ImGui.IsAnyItemActive())
        {
            SaveAppearance();
        }
    }

    public override void OnClose()
    {
        SaveAppearance();
        base.OnClose();
        if (DisposeOnClose)
        {
            Dispose();
        }
    }

    internal bool SaveAppearance(bool notify = true) => Service.Config.Get<InterfaceConfig>().SaveWindowAppearance(this, notify: notify);

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

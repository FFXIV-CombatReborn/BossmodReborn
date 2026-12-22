using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using RebornMaterial;

namespace BossMod.RebornUI;

public abstract class RebornFoldWindow : M3FoldWindow, IDisposable
{
    public bool DisposeOnClose;
    protected readonly InterfaceConfig InterfaceConfig = Service.Config.Get<InterfaceConfig>();
    protected readonly string WindowAppearanceId;
    private InterfaceConfig.WindowAppearance _lastSavedAppearance;

    protected RebornFoldWindow(string name, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null, bool detached = false) : base(name, brandLabel, initialSize, constraints)
    {
        DisposeOnClose = detached;
        AllowClickthrough = AllowPinning = true;
        WindowAppearanceId = UIWindow.WindowId(name);
        InterfaceConfig.RestoreWindowAppearance(WindowAppearanceId, this);
        _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);
        UIWindow.Register(this, detached);
    }

    public void Dispose()
    {
        SaveAppearance();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual bool HasPendingAppearanceSave => false;

    protected override void DrawLast()
    {
        if (!ImGui.IsAnyItemActive() && (HasPendingAppearanceSave || WindowOpacity != _lastSavedAppearance.Opacity || BackgroundBlur != _lastSavedAppearance.Blur))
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

    internal virtual bool SaveAppearance(bool notify = true)
    {
        var changed = InterfaceConfig.SaveWindowAppearance(WindowAppearanceId, this, notify: notify);
        RecordSavedAppearance();
        return changed;
    }

    protected void RecordSavedAppearance() => _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

public abstract class RebornPanelWindow : M3PanelWindow, IDisposable
{
    public bool DisposeOnClose;
    protected readonly InterfaceConfig InterfaceConfig = Service.Config.Get<InterfaceConfig>();
    protected readonly string WindowAppearanceId;
    private InterfaceConfig.WindowAppearance _lastSavedAppearance;

    protected RebornPanelWindow(string name, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null, bool detached = false) : base(name, brandLabel, initialSize, constraints)
    {
        DisposeOnClose = detached;
        AllowClickthrough = AllowPinning = true;
        WindowAppearanceId = UIWindow.WindowId(name);
        InterfaceConfig.RestoreWindowAppearance(WindowAppearanceId, this);
        _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);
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
        if (!ImGui.IsAnyItemActive() && (WindowOpacity != _lastSavedAppearance.Opacity || BackgroundBlur != _lastSavedAppearance.Blur))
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

    internal bool SaveAppearance(bool notify = true)
    {
        var changed = InterfaceConfig.SaveWindowAppearance(WindowAppearanceId, this, notify: notify);
        _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);
        return changed;
    }

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

public abstract class RebornShellWindow : M3ShellWindow, IDisposable
{
    public bool DisposeOnClose;
    protected readonly InterfaceConfig InterfaceConfig = Service.Config.Get<InterfaceConfig>();
    protected readonly string WindowAppearanceId;
    private InterfaceConfig.WindowAppearance _lastSavedAppearance;

    protected RebornShellWindow(string name, string idPrefix, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null, bool detached = false)
        : base(name, idPrefix, M3Brand.Name, brandLabel, initialSize, constraints)
    {
        DisposeOnClose = detached;
        AllowClickthrough = AllowPinning = true;
        WindowAppearanceId = UIWindow.WindowId(name);
        InterfaceConfig.RestoreWindowAppearance(WindowAppearanceId, this);
        _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);
        UIWindow.Register(this, detached);
    }

    public void Dispose()
    {
        SaveAppearance();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual bool HasPendingAppearanceSave => false;

    protected override void DrawLast()
    {
        if (!ImGui.IsAnyItemActive() && (HasPendingAppearanceSave || WindowOpacity != _lastSavedAppearance.Opacity || BackgroundBlur != _lastSavedAppearance.Blur))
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

    internal virtual bool SaveAppearance(bool notify = true)
    {
        var changed = InterfaceConfig.SaveWindowAppearance(WindowAppearanceId, this, notify: notify);
        RecordSavedAppearance();
        return changed;
    }

    protected void RecordSavedAppearance() => _lastSavedAppearance = new(WindowOpacity, BackgroundBlur);

    protected virtual void Dispose(bool disposing) => UIWindow.Unregister(this);
}

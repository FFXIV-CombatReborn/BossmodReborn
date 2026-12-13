using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using RebornMaterial;

namespace BossMod;

// windows are automatically registered/unregistered with global window system on construction/disposal
// there are two common kinds of windows: 'normal' and 'detached'
// normal windows are expected to be managed by some class:
// - typically created and disposed together with an owner
// - show/hide state is decoupled from lifetime (window can be closed by ui interaction, then reopened again later)
// - expected to have globally unique name (violating this throws an exception)
// detached windows are 'fire and forget'
// - created when some event (e.g. user interaction) happens and not owned by the creator (can even outlive it)
// - initially opened, closing automatically disposes it
// - if another window with same name already exists, it is opened and focused instead; this can be detected by IsOpen being false after base class constructor runs
public abstract class UIWindow : Window, IDisposable
{
    public bool DisposeOnClose; // defaults to true for detached windows, false for normal windows

    protected UIWindow(string name, bool detached, Vector2 initialSize, ImGuiWindowFlags flags = ImGuiWindowFlags.None, List<TitleBarButton>? titleBarButtons = null) : base(name, flags)
    {
        DisposeOnClose = detached;
        Size = initialSize;
        SizeCondition = ImGuiCond.FirstUseEver;
        AllowClickthrough = AllowPinning = false; // this breaks uidev
        if (titleBarButtons != null)
        {
            TitleBarButtons = titleBarButtons;
        }
        Register(this, detached);
    }

    internal static bool Register(Window window, bool detached)
    {
        Window? existingWindow = null;
        var windows = Service.WindowSystem!.Windows;
        var id = WindowId(window.WindowName);
        for (var wi = 0; wi < windows.Count; ++wi)
        {
            if (WindowId(windows[wi].WindowName) == id)
            {
                existingWindow = (Window)windows[wi];
                break;
            }
        }

        if (existingWindow == null)
        {
            // standard case - just register window in window system
            Service.WindowSystem.AddWindow(window);
            window.IsOpen = detached;
            return true;
        }
        else if (detached)
        {
            // this is not an error - just ensure existing window is focused (note that IsOpen is left as false)
            if (existingWindow is M3FoldWindow fold)
            {
                fold.OpenAndRestore();
            }
            else
            {
                existingWindow.IsOpen = true;
                existingWindow.BringToFront();
            }
            return false;
        }
        else
        {
            // this is an error
            throw new InvalidOperationException($"Failed to register window {window.WindowName} due to name conflict");
        }
    }

    internal static void Unregister(Window window) => Service.WindowSystem?.RemoveWindow(window);

    internal static string WindowId(string name)
    {
        var index = name.IndexOf("###", StringComparison.Ordinal);
        return index >= 0 ? name[index..] : name;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public override void OnClose()
    {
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

    // note: it won't be called for a detached window that was never registered...
    protected virtual void Dispose(bool disposing) => Unregister(this);
}

// utility: window that uses custom delegate to perform drawing - allows avoiding creating derived classes in simple cases
public class UISimpleWindow(string name, Action draw, bool detached, Vector2 initialSize, ImGuiWindowFlags flags = ImGuiWindowFlags.None, List<TitleBarButton>? titleBarButtons = null)
    : UIWindow(name, detached, initialSize, flags, titleBarButtons)
{
    private readonly Action _draw = draw;

    public override void Draw() => _draw();
}

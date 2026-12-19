using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using RebornMaterial;

namespace BossMod.RebornUI;

internal sealed class FoldHost : RebornPanelWindow
{
    public readonly record struct HostAction(FontAwesomeIcon Icon, string Tooltip, Action Click);

    public readonly record struct FoldedToggle(Func<bool> IsOn, Action<bool> Set, FontAwesomeIcon OnIcon, string OnTooltip, FontAwesomeIcon OffIcon, string OffTooltip);

    private readonly UIWindow _inner;
    private readonly M3WindowAction[] _actions;
    private readonly Action[] _clicks;
    private readonly Func<(string, Vector4?)>? _status;
    private readonly string _title;
    private bool _innerShown;
    private FoldedToggle? _folded;
    private M3WindowAction[] _foldedOn = [];
    private M3WindowAction[] _foldedOff = [];

    public FoldedToggle? FoldedAction
    {
        get => _folded;
        set
        {
            _folded = value;
            if (value is { } f)
            {
                _foldedOn = [new("##host_folded", f.OnIcon, f.OnTooltip)];
                _foldedOff = [new("##host_folded", f.OffIcon, f.OffTooltip)];
            }
        }
    }

    private FoldHost(UIWindow inner, string title, Vector2 size, WindowSizeConstraints constraints, Func<(string, Vector4?)>? status, string[] tooltips, HostAction[] extra)
        : base(inner.WindowName, $"BMR - {System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title)}", size, constraints)
    {
        _inner = inner;
        _status = status;
        _title = title;
        RespectCloseHotkey = inner.RespectCloseHotkey;

        List<M3WindowAction> actions = [];
        List<Action> clicks = [];
        foreach (var a in extra)
        {
            actions.Add(new($"##host_action{actions.Count}", a.Icon, a.Tooltip));
            clicks.Add(a.Click);
        }

        var buttons = inner.TitleBarButtons;
        for (var i = 0; i < buttons.Count; ++i)
        {
            var button = buttons[i];
            actions.Add(new($"##host_action{actions.Count}", button.Icon, i < tooltips.Length ? tooltips[i] : Loc.N("Settings")));
            clicks.Add(() => button.Click?.Invoke(ImGuiMouseButton.Left));
        }
        _actions = [.. actions];
        _clicks = [.. clicks];
    }

    public static FoldHost? Wrap<T>(string title, Vector2 size, WindowSizeConstraints constraints, Func<(string, Vector4?)>? status = null, string[]? tooltips = null, params HostAction[] extra) where T : UIWindow
    {
        var system = Service.WindowSystem;
        if (system == null)
        {
            return null;
        }

        T? inner = null;
        foreach (var window in system.Windows)
        {
            if (window is T match)
            {
                inner = match;
                break;
            }
        }

        if (inner == null)
        {
            return null;
        }

        system.RemoveWindow(inner);
        try
        {
            return new FoldHost(inner, title, size, constraints, status, tooltips ?? [], extra);
        }
        catch
        {
            system.AddWindow(inner);
            throw;
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        var system = Service.WindowSystem;
        if (system != null && !IsRegistered(system, _inner))
        {
            system.AddWindow(_inner);
        }
    }

    protected override string Title => Loc.T(_title);

    protected override M3WindowAction[] WindowActions => Localize(_actions);

    protected override M3WindowAction[] FoldedActions => _folded is not { } f ? [] : Localize(f.IsOn() ? _foldedOn : _foldedOff);

    private static M3WindowAction[] Localize(M3WindowAction[] actions) => Array.ConvertAll(actions, static a => a with { Tooltip = Loc.T(a.Tooltip) });

    protected override int MinimumActions => _actions.Length;

    protected override ImGuiWindowFlags ExtraFlags => _inner.Flags & (ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoBringToFrontOnFocus);

    protected override bool BodyScrolls => (_inner.Flags & (ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)) == 0;

    protected override (string Text, Vector4? Color) Status => _status?.Invoke() ?? ("", null);

    protected override void OnWindowAction(int index) => _clicks[index]();

    protected override void OnFoldedAction(int index)
    {
        if (_folded is { } f)
        {
            f.Set(!f.IsOn());
        }
    }

    public override void PreOpenCheck()
    {
        _inner.PreOpenCheck();
        IsOpen = _inner.IsOpen;
    }

    public override void Update() => _inner.Update();

    public override bool DrawConditions() => _inner.DrawConditions();

    protected override void DrawContents() => _inner.Draw();

    public override void OnOpen()
    {
        base.OnOpen();
        if (!_innerShown)
        {
            _innerShown = true;
            _inner.OnOpen();
        }
    }

    public override void OnClose()
    {
        base.OnClose();
        HideInner();
    }

    protected override void OnCloseRequested()
    {
        _inner.IsOpen = false;
        HideInner();
        base.OnCloseRequested();
    }

    private void HideInner()
    {
        if (_innerShown)
        {
            _innerShown = false;
            _inner.OnClose();
        }
    }

    private static bool IsRegistered(WindowSystem system, Window window)
    {
        foreach (var w in system.Windows)
        {
            if (w == window)
            {
                return true;
            }
        }
        return false;
    }
}

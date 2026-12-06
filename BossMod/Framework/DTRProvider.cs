using BossMod.AI;
using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.Utility.Raii;

namespace BossMod;

internal sealed class DTRProvider : IDisposable
{
    private readonly RotationModuleManager _mgr;
    private readonly AIManager _ai;
    private readonly IDtrBarEntry _autorotationEntry = Service.DtrBar.Get("bmr-autorotation");
    private readonly IDtrBarEntry _aiEntry = Service.DtrBar.Get("bmr-ai");
    private static readonly AIConfig _aiConfig = Service.Config.Get<AIConfig>();
    private bool _wantOpenPopup;
    private bool _autoInitialized;
    private bool _lastAutoShown;
    private AutorotationConfig.DtrStatus _lastDtrMode;
    private BitmapFontIcon _lastAutoIcon;
    private string? _lastAutoName;
    private bool _aiInitialized;
    private bool _lastAiShown;
    private string? _lastAiStatus;

    public DTRProvider(RotationModuleManager manager, AIManager ai)
    {
        _mgr = manager;
        _ai = ai;

        _autorotationEntry.OnClick = _ => _wantOpenPopup = true;
        _aiEntry.Tooltip = "Click to turn automovement on or off";
        _aiEntry.OnClick = _ => AIControls.SetEnabled(_ai, _ai.Beh == null);
    }

    public void Dispose()
    {
        _autorotationEntry.Remove();
        _aiEntry.Remove();
    }

    public void Update()
    {
        var dtrMode = RotationModuleManager.Config.ShowDTR;
        var show = dtrMode != AutorotationConfig.DtrStatus.None;
        if (!_autoInitialized || show != _lastAutoShown)
        {
            _autorotationEntry.Shown = show;
            _lastAutoShown = show;
        }
        if (show)
        {
            var (icon, name) = _mgr.Preset == null ? (BitmapFontIcon.SwordSheathed, "Idle") : _mgr.Preset == RotationModuleManager.ForceDisable ? (BitmapFontIcon.SwordSheathed, "Disabled") : (BitmapFontIcon.SwordUnsheathed, _mgr.Preset.Name);
            if (!_autoInitialized || dtrMode != _lastDtrMode || icon != _lastAutoIcon || name != _lastAutoName)
            {
                Payload prefix = dtrMode == AutorotationConfig.DtrStatus.TextOnly ? new TextPayload("bmr: ") : new IconPayload(icon);
                _autorotationEntry.Text = new SeString(prefix, new TextPayload(name));
                _lastDtrMode = dtrMode;
                _lastAutoIcon = icon;
                _lastAutoName = name;
            }
        }
        _autoInitialized = true;

        var show2 = _aiConfig.ShowDTR;
        if (!_aiInitialized || show2 != _lastAiShown)
        {
            _aiEntry.Shown = show2;
            _lastAiShown = show2;
        }
        if (show2)
        {
            var aiStatus = AIControls.ShortStatus(_ai);
            if (!_aiInitialized || aiStatus != _lastAiStatus)
            {
                _aiEntry.Text = "AI: " + aiStatus;
                _lastAiStatus = aiStatus;
            }
        }
        _aiInitialized = true;

        if (_wantOpenPopup && _mgr.Player != null)
        {
            ImGui.OpenPopup("bmr_dtr_menu");
            _wantOpenPopup = false;
        }

        using var popup = ImRaii.Popup("bmr_dtr_menu");
        if (popup)
        {
            if (UIRotationWindow.DrawRotationSelector(_mgr))
            {
                ImGui.CloseCurrentPopup();
            }
        }
    }
}

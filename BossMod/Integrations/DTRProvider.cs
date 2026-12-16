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
    private readonly PlanManager _mgr;
    private readonly AIManager _ai;
    private readonly IDtrBarEntry _autorotationEntry = Service.DtrBar.Get("bmr-autorotation");
    private readonly IDtrBarEntry _aiEntry = Service.DtrBar.Get("bmr-ai");
    private static readonly AIConfig _aiConfig = Service.Config.Get<AIConfig>();
    private bool _wantOpenPopup;
    private bool _popupOpen;
    private bool _autoInitialized;
    private bool _lastAutoShown;
    private PlannerConfig.DtrStatus _lastDtrMode;
    private BitmapFontIcon _lastAutoIcon;
    private string? _lastAutoName;
    private bool _aiInitialized;
    private bool _lastAiShown;
    private string? _lastAiStatus;

    public DTRProvider(PlanManager manager, AIManager ai)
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
        var dtrMode = PlanManager.Config.ShowDTR;
        var show = dtrMode != PlannerConfig.DtrStatus.None;
        if (!_autoInitialized || show != _lastAutoShown)
        {
            _autorotationEntry.Shown = show;
            _lastAutoShown = show;
        }
        if (show)
        {
            var (icon, name) = _mgr.PlanSuspended ? (BitmapFontIcon.SwordSheathed, "Disabled") : _ai.Preset == null ? (BitmapFontIcon.SwordSheathed, "Idle") : (BitmapFontIcon.SwordUnsheathed, _ai.Preset.Name);
            if (!_autoInitialized || dtrMode != _lastDtrMode || icon != _lastAutoIcon || name != _lastAutoName)
            {
                Payload prefix = dtrMode == PlannerConfig.DtrStatus.TextOnly ? new TextPayload("bmr: ") : new IconPayload(icon);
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
            _popupOpen = true;
        }

        if (_popupOpen)
        {
            using var popup = ImRaii.Popup("bmr_dtr_menu");
            if (popup)
            {
                if (PlanWindow.DrawRotationSelector(_mgr, _ai))
                {
                    ImGui.CloseCurrentPopup();
                    _popupOpen = false;
                }
            }
            else
            {
                _popupOpen = false;
            }
        }
    }
}

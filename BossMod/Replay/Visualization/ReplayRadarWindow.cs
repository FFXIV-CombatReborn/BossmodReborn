using Dalamud.Bindings.ImGui;
using RebornMaterial;
using System.IO;

namespace BossMod;

internal sealed class ReplayRadarWindow : UIWindow
{
    private readonly Func<BossModule?> _module;
    private readonly Func<ZoneModule?> _zone;
    private readonly Func<int> _povSlot;
    private readonly Action<BossModule> _prepare;
    private readonly RadarDragInput _dragInput = new();
    private bool _directDrag;
    private bool _shouldRecenter;

    public ReplayRadarWindow(string replayPath, Func<BossModule?> module, Func<ZoneModule?> zone, Func<int> povSlot, Action<BossModule> prepare)
        : base($"Replay radar ({Path.GetFileNameWithoutExtension(replayPath)})###replay_radar_{replayPath}", false, new(400f, 400f))
    {
        _module = module;
        _zone = zone;
        _povSlot = povSlot;
        _prepare = prepare;
        RespectCloseHotkey = false;
    }

    public override void PreOpenCheck()
    {
        var config = BossModuleManager.Config;
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        if (config.TrishaMode)
        {
            Flags |= ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground;
        }

        var clickThrough = config.TrishaMode && (ShowZoneModule() || _module() != null);
        _directDrag = IsOpen && clickThrough && !config.Lock;
        if (!_directDrag)
        {
            _dragInput.Dispose();
        }

        if (config.Lock)
        {
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoInputs;
        }
        else if (clickThrough)
        {
            Flags |= ImGuiWindowFlags.NoNav;
            if (!_dragInput.AcceptsMouse)
            {
                Flags |= ImGuiWindowFlags.NoMouseInputs;
            }
        }

        ForceMainWindow = config.TrishaMode;
    }

    public override void PreDraw()
    {
        if (_shouldRecenter)
        {
            var viewport = ImGui.GetMainViewport();
            var windowSize = Size ?? new Vector2(400f, 400f);
            ImGui.SetNextWindowPos(viewport.Pos + viewport.Size * 0.5f - windowSize * 0.5f, ImGuiCond.Always);
            _shouldRecenter = false;
        }
    }

    public override void Draw()
    {
        var config = BossModuleManager.Config;
        if (ShowZoneModule())
        {
            if (_directDrag)
            {
                ImGui.BeginGroup();
            }

            _zone()?.DrawGlobalHints();
            if (_directDrag)
            {
                ImGui.EndGroup();
                _dragInput.SetRegion(new(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
            }
            return;
        }

        var module = _module();
        var pov = _povSlot();
        if (module == null || module.Raid[pov] == null)
        {
            M3Text.Draw(module == null ? "No boss module is active here." : "The point-of-view player is not in the world.", M3TextStyle.Muted);
            return;
        }

        _prepare(module);
        var arena = module.Arena;
        var embedded = arena.Embedded;
        arena.Embedded = false;
        arena.ScaleOverride = null;
        arena.NoWorldProjection = true;
        arena.Recenter = RecenterWindow;
        try
        {
            var azimuth = config.RotateArena ? module.WorldState.Client.CameraAzimuth : config.FlipArena ? 180f.Degrees() : default;
            module.Draw(azimuth, pov, !config.HintsInSeparateWindow, true);
            if (_directDrag)
            {
                _dragInput.SetRegion(arena.DragRegion());
            }
        }
        finally
        {
            arena.Embedded = embedded;
            arena.NoWorldProjection = false;
            arena.Recenter = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        _dragInput.Dispose();
        base.Dispose(disposing);
    }

    public void RecenterWindow()
    {
        _shouldRecenter = true;
        MiniArena.Config.RadarResize = true;
    }

    private bool ShowZoneModule()
    {
        var config = BossModuleManager.Config;
        return config.ShowGlobalHints && !config.HintsInSeparateWindow && _module()?.StateMachine.ActivePhase == null && (_zone()?.WantDrawHints() ?? false);
    }
}

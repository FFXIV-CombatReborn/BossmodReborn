using BossMod.AI;
using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Plugin;
using RebornMaterial;
using System.IO;

namespace BossMod.RebornUI;

internal static class MaterialUI
{
    private static IDalamudPluginInterface? _dalamud;
    private static InterfaceConfig? _interfaceConfig;
    private static SettingsWindow? _settings;
    private static readonly List<FoldHost> _folds = [];
    private static bool _frameFailed;
    private static bool _densityApplied;
    private static bool _lastCompact;
    private static float _lastTextScale;
    private static float _lastElementScale;
    private static float _lastPaddingScale;
    private static float _lastMotionScale;

    internal static bool ReducedMotion => _dalamud?.UiBuilder.ShouldUseReducedMotion ?? false;

    public static void Start(IDalamudPluginInterface dalamud, WorldState ws, PresetDatabase presets, PlanDatabase plans, PlanManager rotation, AIManager ai, DirectoryInfo replayDir)
    {
        try
        {
            StartCore(dalamud, ws, presets, plans, rotation, ai, replayDir);
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, "[RebornUI] Failed to start; the settings window is unavailable");
            Stop();
        }
    }

    private static void StartCore(IDalamudPluginInterface dalamud, WorldState ws, PresetDatabase presets, PlanDatabase plans, PlanManager rotation, AIManager ai, DirectoryInfo replayDir)
    {
        M3.ElementBaseline = M3Appearance.StandardElementBaseline;
        _interfaceConfig = Service.Config.Get<InterfaceConfig>();
        M3.Initialize(dalamud, _interfaceConfig);
        M3Brand.Name = "BossMod Reborn";
        M3Brand.Version = $"v{typeof(MaterialUI).Assembly.GetName().Version}";
        M3Brand.FallbackIcon = FontAwesomeIcon.Dragon;
        M3Brand.SetLogoResource(typeof(MaterialUI).Assembly, "BossMod.RebornUI.Images.Logo.png");
        ApplyDensityIfNeeded();
        Loc.Update(dalamud, _interfaceConfig.Language);
        _dalamud = dalamud;

        dalamud.UiBuilder.Draw += BeginFrame;

        _settings = new(Service.Config, ws, replayDir, presets, plans);

        var rotationHost = FoldHost.Wrap<PlanWindow>(Loc.N("Cooldown plan"), new(400f, 400f), new() { MinimumSize = new(260f, 140f), MaximumSize = new(5000f, 5000f) },
            () => RotationStatus(rotation, ai), [Loc.N("Edit presets")]);
        if (rotationHost != null)
        {
            _folds.Add(rotationHost);
        }

        var aiHost = FoldHost.Wrap<AIManagementWindow>(Loc.N("Automovement"), new(460f, 540f), new() { MinimumSize = new(300f, 160f), MaximumSize = new(5000f, 5000f) },
            () => AIStatus(ai), null, new FoldHost.HostAction(FontAwesomeIcon.Cog, Loc.N("Open the automovement settings"), () => OpenSettings(nameof(AIConfig))));
        if (aiHost != null)
        {
            aiHost.FoldedAction = new(() => ai.Beh != null, on => AIControls.SetEnabled(ai, on),
                FontAwesomeIcon.Pause, Loc.N("Stop automovement"), FontAwesomeIcon.Play, Loc.N("Start automovement"));
            _folds.Add(aiHost);
        }
    }

    public static bool OpenPlans(Type encounter)
    {
        if (_settings == null)
        {
            return false;
        }

        _settings.OpenPlans(encounter);
        return true;
    }

    public static bool OpenSettings(string page = "")
    {
        if (_settings == null)
        {
            return false;
        }

        _settings.Open(SettingsWindow.PageForTabName(page));
        return true;
    }

    public static bool OpenEncounterSettings(BossModuleRegistry.Info info, WorldState ws)
    {
        if (_settings == null)
        {
            return false;
        }

        _ = new EncounterSettingsWindow(info, ws);
        return true;
    }

    public static void Stop()
    {
        if (_dalamud == null)
        {
            return;
        }

        var dalamud = _dalamud;
        dalamud.UiBuilder.Draw -= BeginFrame;
        Try(() =>
        {
            var appearanceChanged = false;
            if (Service.WindowSystem is { } system)
            {
                foreach (var window in system.Windows)
                {
                    appearanceChanged |= window switch
                    {
                        RebornFoldWindow fold => fold.SaveAppearance(notify: false),
                        RebornPanelWindow panel => panel.SaveAppearance(notify: false),
                        _ => false
                    };
                }
            }

            if (appearanceChanged)
            {
                Service.Config.MarkChanged(Service.Config.Get<InterfaceConfig>());
            }
        });
        foreach (var fold in _folds)
        {
            Try(fold.Dispose);
        }
        _folds.Clear();
        if (_settings != null)
        {
            Try(_settings.Dispose);
            _settings = null;
        }
        Try(M3.Dispose);
        Loc.Reset();
        ModuleViewer.ResetIconCache();
        _lastRotationPresetName = null;
        _lastRotationStatus = "";
        _interfaceConfig = null;
        _dalamud = null;
        _frameFailed = false;
        _densityApplied = false;
    }

    private static void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, "[RebornUI] Cleanup failed");
        }
    }

    private static void BeginFrame()
    {
        if (_frameFailed)
        {
            return;
        }

        try
        {
            ApplyDensityIfNeeded();
            if (_dalamud is { } dalamud && _interfaceConfig is { } config)
            {
                Loc.Update(dalamud, config.Language);
            }
            M3.BeginFrame();
        }
        catch (Exception ex)
        {
            _frameFailed = true;
            Service.Logger.Error(ex, "[RebornUI] Per-frame update failed; it's off until the plugin reloads");
        }
    }

    private static void ApplyDensityIfNeeded()
    {
        if (_interfaceConfig is not { } cfg)
        {
            return;
        }

        if (!_densityApplied || _lastCompact != cfg.CompactSettings || _lastTextScale != cfg.TextScale || _lastElementScale != cfg.ElementScale
            || _lastPaddingScale != cfg.PaddingScale || _lastMotionScale != cfg.MotionScale)
        {
            _densityApplied = true;
            _lastCompact = cfg.CompactSettings;
            _lastTextScale = cfg.TextScale;
            _lastElementScale = cfg.ElementScale;
            _lastPaddingScale = cfg.PaddingScale;
            _lastMotionScale = cfg.MotionScale;
            M3Appearance.ApplyDensity();
        }
    }

    private static string? _lastRotationPresetName;
    private static string _lastRotationStatus = "";
    private static int _lastRotationVersion;

    private static (string, Vector4?) RotationStatus(PlanManager rotation, AIManager ai)
    {
        if (rotation.PlanSuspended)
        {
            return (Loc.T("Plan suspended"), M3.Scheme.Error);
        }
        var preset = ai.Preset;
        if (preset == null)
        {
            return (Loc.T("No preset active"), null);
        }
        var name = preset.Name;
        if (_lastRotationPresetName != name || _lastRotationVersion != Loc.Version)
        {
            _lastRotationPresetName = name;
            _lastRotationVersion = Loc.Version;
            _lastRotationStatus = Loc.F("Running {0}", name);
        }
        return (_lastRotationStatus, M3.Severity(M3Severity.Success));
    }

    internal static Vector4 TextColor(uint color) => M3.TextColor(ImGui.ColorConvertU32ToFloat4(color));

    private static (string, Vector4?) AIStatus(AIManager ai)
    {
        var (text, severity) = AIControls.Status(ai);
        return (text, severity is { } s ? M3.Severity(s) : null);
    }
}

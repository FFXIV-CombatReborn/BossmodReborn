using Dalamud.Interface;
using RebornMaterial;
using System.Text.Json;

namespace BossMod.RebornUI;

[ConfigDisplay(Name = "Interface", Order = -2, Tags = ["theme", "accent", "scale", "size", "material", "animation", "motion"])]
public sealed class InterfaceConfig : ConfigNode, IM3Settings
{
    [SectionStart("Theme", icon: FontAwesomeIcon.Palette)]
    [PropertyDisplay("Language", tooltip: "Language of the settings and other windows. Text without a translation stays in English.")]
    public UILanguage Language = UILanguage.Auto;

    [PropertyDisplay("Accent color", tooltip: "The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color.")]
    public Color AccentColor = Color.FromRGBA(0x5BA7B7FF);

    [PropertyDisplay("Text size", tooltip: "Scales the text, on top of Dalamud's own font size.", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.75f, 2f)]
    public float TextScale = 1f;

    [PropertyDisplay("Text contrast", tooltip: "Brightens text and descriptions against the background. 0% is the standard look.", format: "%.0f%", step: 0.05f, factor: 100f)]
    [PropertySlider(0f, 1f)]
    public float TextContrast = 0f;

    [PropertyDisplay("Control size", tooltip: "Scales buttons, switches, fields and the other controls.", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.75f, 2f)]
    public float ElementScale = 1f;

    [PropertyDisplay("Spacing", tooltip: "Scales the space around and between things, without resizing them.", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.5f, 2f)]
    public float PaddingScale = 1f;

    [PropertyDisplay("Animation length", tooltip: "How long animations take, such as folding a window or opening a card. 0% turns them off.", format: "%.0f%", step: 0.05f, factor: 100f)]
    [PropertySlider(0f, 2f)]
    public float MotionScale = 1f;

    [PropertyDisplay("Compact layout", tooltip: "Tighter padding and shorter rows, so more fits on screen.")]
    public bool CompactSettings = false;

    [PropertyDisplay("Inline descriptions", tooltip: "Show each setting's description under its name. Turn it off to show descriptions on hover instead.")]
    public bool InlineDescriptions = true;

    [PropertyDisplay("Icons-only sidebar", tooltip: "Turn the sidebar into a narrow strip of icons. Hover an icon to see its name.")]
    public bool IconSidebar = false;

    public readonly record struct WindowAppearance(float? Opacity, float? Blur);

    public Dictionary<string, WindowAppearance> WindowAppearances = [];

    public override void Deserialize(JsonElement json, JsonSerializerOptions options)
    {
        base.Deserialize(json, options);
        TextScale = ClampScale(TextScale, 0.75f, 2f);
        ElementScale = ClampScale(ElementScale, 0.75f, 2f);
        PaddingScale = ClampScale(PaddingScale, 0.5f, 2f);
        MotionScale = ClampScale(MotionScale, 0f, 2f);
        TextContrast = float.IsFinite(TextContrast) ? Math.Clamp(TextContrast, 0f, 1f) : 0f;
        AccentColor = Color.FromFloat4(AccentColor.ToFloat4() with { W = 1f });
    }

    internal void RestoreWindowAppearance(M3FoldWindow window)
        => RestoreWindowAppearance(UIWindow.WindowId(window.WindowName), window);

    internal void RestoreWindowAppearance(string key, M3FoldWindow window)
    {
        var saved = WindowAppearances.GetValueOrDefault(key);
        window.WindowOpacity = saved.Opacity is float opacity && float.IsFinite(opacity) && opacity < 0.995f
            ? Math.Clamp(opacity, 0.1f, 1f) : null;
        window.BackgroundBlur = saved.Blur is float blur && float.IsFinite(blur) && blur > 0.005f
            ? Math.Clamp(blur, 0f, 1f) : null;
    }

    internal bool SaveWindowAppearance(M3FoldWindow window, bool themeChanged = false, bool notify = true)
        => SaveWindowAppearance(UIWindow.WindowId(window.WindowName), window, themeChanged, notify);

    internal bool SaveWindowAppearance(string key, M3FoldWindow window, bool themeChanged = false, bool notify = true)
    {
        var next = new WindowAppearance(window.WindowOpacity, window.BackgroundBlur);
        if (WindowAppearances.GetValueOrDefault(key) != next)
        {
            var updated = new Dictionary<string, WindowAppearance>(WindowAppearances);
            if (next == default)
            {
                updated.Remove(key);
            }
            else
            {
                updated[key] = next;
            }

            WindowAppearances = updated;
            themeChanged = true;
        }

        if (themeChanged && notify)
        {
            Modified.Fire();
        }

        return themeChanged;
    }

    private static float ClampScale(float value, float min, float max)
        => float.IsFinite(value) ? Math.Clamp(value, min, max) : 1f;

    Vector4 IM3Settings.UiAccentColor
    {
        get => AccentColor.ToFloat4();
        set => AccentColor = Color.FromFloat4(value);
    }

    float IM3Settings.UiTextScale
    {
        get => TextScale;
        set => TextScale = value;
    }

    float IM3Settings.UiTextContrast
    {
        get => TextContrast;
        set => TextContrast = value;
    }

    float IM3Settings.UiElementScale
    {
        get => ElementScale;
        set => ElementScale = value;
    }

    float IM3Settings.UiPaddingScale
    {
        get => PaddingScale;
        set => PaddingScale = value;
    }

    float IM3Settings.UiMotionScale
    {
        get => MotionScale;
        set => MotionScale = value;
    }

    bool IM3Settings.UiIconSidebar
    {
        get => IconSidebar;
        set => IconSidebar = value;
    }

    bool IM3Settings.UiCompactLayout
    {
        get => CompactSettings;
        set => CompactSettings = value;
    }

    bool IM3Settings.UiInlineDescriptions
    {
        get => InlineDescriptions;
        set => InlineDescriptions = value;
    }

    bool IM3Settings.UiDescriptionTooltips => !InlineDescriptions;
}

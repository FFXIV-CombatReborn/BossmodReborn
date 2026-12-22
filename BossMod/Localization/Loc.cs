using Dalamud.Plugin;
using RebornMaterial;
using System.Globalization;
using System.Text.Json;

namespace BossMod;

[AttributeUsage(AttributeTargets.Field)]
public sealed class NotLocalizedAttribute : Attribute;

public enum UILanguage
{
    [PropertyDisplay("Same as Dalamud")]
    Auto,

    [PropertyDisplay("English"), NotLocalized]
    English,

    [PropertyDisplay("简体中文"), NotLocalized]
    ChineseSimplified,

    [PropertyDisplay("繁體中文"), NotLocalized]
    ChineseTraditional,

    [PropertyDisplay("日本語"), NotLocalized]
    Japanese,

    [PropertyDisplay("한국어"), NotLocalized]
    Korean,

    [PropertyDisplay("Français"), NotLocalized]
    French,

    [PropertyDisplay("Deutsch"), NotLocalized]
    German,
}

internal static class Loc
{
    private static Dictionary<string, string>? _table;
    private static UILanguage? _setting;
    private static string? _dalamudLanguage;
    private static readonly Dictionary<string[], string[]> _arrays = [];

    private static readonly string[] RebornMaterialTexts =
    [
        Loc.N("Search results"),
        Loc.N("Clear search"),
        Loc.N("Close search"),
        Loc.N("Something went wrong while drawing this page: {0}"),
    ];

    public static string ClientLanguage = "";

    public static UILanguage Current { get; private set; } = UILanguage.English;

    public static int Version { get; private set; }

    public static string N(string text) => text;

    public static string T(string text) => _table is { } table && table.TryGetValue(text, out var translated) ? translated : text;

    public static string F(string format, params object?[] args)
    {
        var translated = T(format);
        if (!ReferenceEquals(translated, format))
        {
            try
            {
                return string.Format(CultureInfo.CurrentCulture, translated, args);
            }
            catch (FormatException)
            {
                return string.Format(CultureInfo.CurrentCulture, format, args);
            }
        }
        return string.Format(CultureInfo.CurrentCulture, format, args);
    }

    public static string[] T(string[] texts)
    {
        if (_table == null)
        {
            return texts;
        }

        if (!_arrays.TryGetValue(texts, out var translated))
        {
            _arrays[texts] = translated = Array.ConvertAll(texts, static text => T(text));
        }
        return translated;
    }

    public static void Update(IDalamudPluginInterface dalamud, UILanguage setting)
    {
        var dalamudLanguage = dalamud.UiLanguage;
        if (setting == _setting && dalamudLanguage == _dalamudLanguage)
        {
            return;
        }

        _setting = setting;
        _dalamudLanguage = dalamudLanguage;
        Current = setting == UILanguage.Auto ? FromDalamud(dalamudLanguage) : setting;
        _table = Load(Code(Current));
        _arrays.Clear();
        ++Version;
        M3Localization.SetTranslator(_table == null ? null : static text => T(text));
        ApplyFonts();
    }

    public static void Reset()
    {
        _table = null;
        _arrays.Clear();
        _setting = null;
        _dalamudLanguage = null;
        Current = UILanguage.English;
        ++Version;
        M3Localization.SetTranslator(null);
    }

    private static Dictionary<string, string>? Load(string code)
    {
        if (code.Length == 0)
        {
            return null;
        }

        try
        {
            using var stream = typeof(Loc).Assembly.GetManifestResourceStream($"BossMod.Localization.{code}.json");
            if (stream == null)
            {
                return null;
            }

            var entries = JsonSerializer.Deserialize<Dictionary<string, string?>>(stream) ?? [];
            Dictionary<string, string> result = new(entries.Count, StringComparer.Ordinal);
            foreach (var (key, value) in entries)
            {
                if (!string.IsNullOrEmpty(value) && value != key)
                {
                    result[key] = value;
                }
            }
            return result.Count > 0 ? result : null;
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, $"[Localization] Failed to load {code}");
            return null;
        }
    }

    private static void ApplyFonts()
    {
        List<M3ExtraGlyphs> sets = [];
        foreach (var language in GeneratedEnumMetadata.Values<UILanguage>())
        {
            if (Script(language) is { } nameScript)
            {
                sets.Add(new(nameScript, GeneratedEnumMetadata.DisplayName(language)));
            }
        }

        if (Script(Current) is { } script && _table != null)
        {
            sets.Add(new(script, string.Concat(_table.Values)));
        }
        M3Fonts.SetExtraGlyphs(sets);
    }

    private static M3Script? Script(UILanguage language) => language switch
    {
        UILanguage.ChineseSimplified => M3Script.ChineseSimplified,
        UILanguage.ChineseTraditional => M3Script.ChineseTraditional,
        UILanguage.Japanese => M3Script.Japanese,
        UILanguage.Korean => M3Script.Korean,
        _ => null,
    };

    private static string Code(UILanguage language) => language switch
    {
        UILanguage.ChineseSimplified => "zh-Hans",
        UILanguage.ChineseTraditional => "zh-Hant",
        UILanguage.Japanese => "ja",
        UILanguage.Korean => "ko",
        UILanguage.French => "fr",
        UILanguage.German => "de",
        _ => "",
    };

    private static UILanguage FromDalamud(string? code) => code?.ToLowerInvariant() switch
    {
        "zh" or "zh-cn" or "zh-hans" => UILanguage.ChineseSimplified,
        "tw" or "zh-tw" or "zh-hant" => UILanguage.ChineseTraditional,
        "ja" => UILanguage.Japanese,
        "ko" => UILanguage.Korean,
        "fr" => UILanguage.French,
        "de" => UILanguage.German,
        _ => ClientLanguage is "Chinese" or "ChineseSimplified" ? UILanguage.ChineseSimplified : UILanguage.English,
    };
}

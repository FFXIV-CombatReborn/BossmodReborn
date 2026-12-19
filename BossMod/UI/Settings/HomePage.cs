using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.Diagnostics;
using System.IO;

namespace BossMod.RebornUI;

internal sealed class HomePage
{
    public const string DiscordUrl = M3Support.DiscordInvite;
    public const string GitHubUrl = "https://github.com/FFXIV-CombatReborn/BossmodReborn";

    private const float LogoSize = 56f;
    private const float FeatureMinWidth = 310f;

    private readonly record struct Feature(string Title, FontAwesomeIcon Icon, string Page, string Action, string[] Points);

    private readonly DirectoryInfo? _replayDir;
    private readonly Action<string> _navigate;
    private readonly Feature[] _features;
    private readonly float[] _featureHeights;

    public HomePage(DirectoryInfo? replayDir, Action<string> navigate)
    {
        _replayDir = replayDir;
        _navigate = navigate;
        _features =
        [
            new(Loc.N("Radar"), FontAwesomeIcon.Bullseye, nameof(BossModuleConfig), Loc.N("Radar settings"),
            [
                Loc.N("An on-screen mini-map of the arena showing players, bosses, imminent AOEs and other mechanics."),
                Loc.N("Shows whether an incoming AOE will clip you, so you don't need to remember what every ability does."),
                Loc.N("Works in every fight listed under Supported fights."),
            ]),
            new(Loc.N("Presets"), FontAwesomeIcon.LayerGroup, SettingsWindow.PresetsPage, Loc.N("Edit presets"),
            [
                Loc.N("Override automovement's settings with movement and targeting modules."),
                Loc.N("Other plugins can create and select presets over IPC."),
            ]),
            new(Loc.N("Cooldown planner"), FontAwesomeIcon.CalendarAlt, SettingsWindow.FightsPage, Loc.N("Supported fights"),
            [
                Loc.N("Creates cooldown plans for supported bosses."),
                Loc.N("Uses the abilities you choose at the moments you choose. Rotation Solver Reborn can press the planned actions instead of BossMod."),
            ]),
            new(Loc.N("Automovement"), FontAwesomeIcon.Robot, nameof(AI.AIConfig), Loc.N("Automovement settings"),
            [
                Loc.N("Moves your character to the safe spots that a fight module shows on the radar."),
                Loc.N("Positional only mode just moves you to your target's flank or rear and ignores mechanics."),
                Loc.N("Shouldn't be used when playing with players you don't know."),
            ]),
            new(Loc.N("Replays"), FontAwesomeIcon.Film, nameof(ReplayManagementConfig), Loc.N("Replay settings"),
            [
                Loc.N("Used to create fight modules, analyse problems with them and make cooldown plans."),
                Loc.N("When asking for help, include a replay. Replays contain your character's name unless anonymised."),
                Loc.N("Turn on the replay management window or automatic recording in Replays."),
            ]),
        ];
        _featureHeights = new float[_features.Length];
    }

    public void Draw()
    {
        DrawHero();
        DrawSectionTitle(Loc.T("Features"));
        DrawFeatures();
        DrawResources();
    }

    private static void DrawHero()
    {
        var s = M3.Scheme;
        using var card = M3Card.Begin("home_hero", style: M3CardStyle.Elevated);

        var logoSize = LogoSize * M3.Scale;
        var origin = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new(logoSize));
        M3Brand.DrawLogo(ImGui.GetWindowDrawList(), origin, logoSize);
        ImGui.SameLine(0f, M3.Space3);

        float titleHeight;
        using (ImRaii.PushFont(M3.TitleLarge))
        {
            titleHeight = ImGui.GetTextLineHeight();
        }
        var blockHeight = titleHeight + M3.Space1 + ImGui.GetFrameHeight();
        ImGui.SetCursorScreenPos(new(ImGui.GetCursorScreenPos().X, origin.Y + MathF.Max(0f, (logoSize - blockHeight) * 0.5f)));
        using (ImRaii.Group())
        {
            using (ImRaii.PushFont(M3.TitleLarge))
            using (ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(s.Primary)))
            {
                ImGui.TextUnformatted("BossMod Reborn");
            }

            ImGui.Dummy(new(0f, M3.Space1 - ImGui.GetStyle().ItemSpacing.Y));
            M3Widgets.Pill("##home_version", M3Brand.Version, s.Primary, FontAwesomeIcon.InfoCircle);
            ImGui.SameLine(0f, M3.Space1);
            M3Widgets.Pill("##home_fork", Loc.T("Fork of BossMod (VBM)"), s.Tertiary, FontAwesomeIcon.CodeBranch);
        }

        ImGui.SetCursorScreenPos(new(origin.X, MathF.Max(origin.Y + logoSize, ImGui.GetCursorScreenPos().Y)));
        ImGui.Dummy(new(0f, M3.Space2));
        M3Text.Draw(Loc.T("BossMod Reborn (BMR) provides fight radars, automovement, and cooldown planning. Each feature can be turned on and off on its own, and support is available on the Combat Reborn Discord."), M3TextStyle.Muted, true);

        ImGui.Dummy(new(0f, M3.Space2));
        var flow = new M3Flow();
        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Comments, "Discord"));
        M3Support.DiscordButton("##home_discord");
        flow.Next(M3Support.KofiButtonWidth);
        M3Support.KofiButton("##home_kofi");

        ImGui.Dummy(new(0f, M3.Space2));
        M3Widgets.Banner("##home_fork_warning", Loc.T("Only ask for support on the Combat Reborn Discord, and don't load VBM and BMR at the same time. Running both is untested and unsupported."),
            M3Severity.Warning, FontAwesomeIcon.ExclamationTriangle);
    }

    private static void DrawSectionTitle(string title)
    {
        ImGui.Dummy(new(0f, M3.Space1));
        using (ImRaii.PushFont(M3.TitleMedium))
        using (ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(M3.Scheme.OnSurface)))
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + M3.Space1);
            ImGui.TextUnformatted(title);
        }
        ImGui.Dummy(new(0f, M3.Space1 - ImGui.GetStyle().ItemSpacing.Y));
    }

    private void DrawFeatures()
    {
        var columns = Math.Clamp((int)(ImGui.GetContentRegionAvail().X / (FeatureMinWidth * M3.Scale)), 1, 2);
        using var table = ImRaii.Table("##home_features", columns, ImGuiTableFlags.SizingStretchSame);
        if (!table)
        {
            return;
        }

        for (var row = 0; row < _features.Length; row += columns)
        {
            var end = Math.Min(row + columns, _features.Length);
            var rowHeight = 0f;
            for (var i = row; i < end; ++i)
            {
                rowHeight = MathF.Max(rowHeight, _featureHeights[i]);
            }

            ImGui.TableNextRow();
            for (var i = row; i < end; ++i)
            {
                ImGui.TableNextColumn();
                DrawFeature(i, rowHeight);
            }
        }
    }

    private void DrawFeature(int index, float rowHeight)
    {
        ref readonly var feature = ref _features[index];
        var accent = M3.AccentFor(index);
        using var card = M3Card.Begin($"home_feature_{index}", Loc.T(feature.Title), feature.Icon, accent);

        var top = ImGui.GetCursorPosY();
        foreach (var point in feature.Points)
        {
            M3Text.Bullet(Loc.T(point), M3TextStyle.Muted, dot: accent);
        }

        var height = ImGui.GetCursorPosY() - top;
        _featureHeights[index] = height;
        if (rowHeight > height)
        {
            ImGui.SetCursorPosY(top + rowHeight);
        }

        ImGui.Dummy(new(0f, M3.Space1));
        if (M3Widgets.Button($"##home_open_{index}", Loc.T(feature.Action), M3ButtonStyle.Tonal, FontAwesomeIcon.ArrowRight))
        {
            _navigate(feature.Page);
        }
    }

    private void DrawResources()
    {
        using var card = M3Card.Begin("home_resources", Loc.T("Resources"), FontAwesomeIcon.Link, M3.Scheme.Secondary);
        var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);
        var error = "";

        if (M3List.Item("##home_github", "GitHub", Loc.T("Source code, releases and issue tracker"), leadingIcon: FontAwesomeIcon.CodeBranch, trailingIcon: FontAwesomeIcon.ExternalLinkAlt, width: width))
        {
            error = OpenLink(GitHubUrl);
        }

        if (M3List.Item("##home_replays", Loc.T("Replay folder"), _replayDir?.FullName ?? Loc.T("No replay folder is set"), leadingIcon: FontAwesomeIcon.FolderOpen, trailingIcon: FontAwesomeIcon.ExternalLinkAlt,
            enabled: _replayDir != null, width: width, tooltip: _replayDir?.FullName))
        {
            error = OpenDirectory(_replayDir!);
        }

        if (error.Length > 0)
        {
            M3Snackbar.Show(error, severity: M3Severity.Error);
        }
    }

    public static string OpenLink(string link)
    {
        try
        {
            Process.Start(new ProcessStartInfo(link) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening link {link}: {e}");
            return Loc.F("Failed to open link '{0}', open it manually in the browser.", link);
        }
    }

    private static string OpenDirectory(DirectoryInfo dir)
    {
        if (!dir.Exists)
        {
            return Loc.F("Directory '{0}' not found.", dir);
        }

        try
        {
            Process.Start(new ProcessStartInfo(dir.FullName) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening directory {dir}: {e}");
            return Loc.F("Failed to open folder '{0}', open it manually.", dir);
        }
    }
}

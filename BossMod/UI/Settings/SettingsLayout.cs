using BossMod.AI;
using BossMod.Autorotation;
using BossMod.ClassShared;
using BossMod.Pathfinding;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal static class SettingsLayout
{
    public static readonly Action<ConfigNode, UITree, WorldState> NoCustom = static (_, _, _) => { };

    public sealed record class Node
    {
        public string? Name { get; init; }
        public FontAwesomeIcon Icon { get; init; }
        public string? Description { get; init; }
        public string[] Tags { get; init; } = [];
        public (M3Severity Severity, FontAwesomeIcon Icon, string Text)? Notice { get; init; }
        public Dictionary<string, Field> Fields { get; init; } = [];
        public Action<ConfigNode, UITree, WorldState>? Custom { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionLead { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionExtras { get; init; }
    }

    public sealed record class Field(M3ColorChoice[]? Choices = null);

    internal static readonly M3ColorChoice[] AccentChoices = M3Appearance.AccentPresets("Teal", M3ColorMath.FromRgb(0x5BA7B7));

    private const string AIMovementSection = "Automovement";
    private const string AIFollowingSection = "Following";
    private const string AIPresetSection = "Presets";

    public static Node? For(Type type) => _nodes.GetValueOrDefault(type);

    private static readonly Dictionary<Type, Node> _nodes = new()
    {
        [typeof(InterfaceConfig)] = new()
        {
            Name = Loc.N("Appearance"),
            Icon = FontAwesomeIcon.Palette,
            Description = Loc.N("Accent color, sizes, spacing, animations and layout"),
            Tags = ["interface", "theme", "accent", "scale", "size", "material", "animation", "motion", "window", "opacity", "blur"],
            Fields = new() { [nameof(InterfaceConfig.AccentColor)] = new(Choices: AccentChoices) },
        },

        [typeof(BossModuleConfig)] = new()
        {
            Name = Loc.N("Radar and hints"),
            Icon = FontAwesomeIcon.Bullseye,
            Description = Loc.N("The radar window, the hints shown with it, and what boss modules are allowed to do"),
            Tags = ["boss modules and radar", "radar", "hints", "arena", "3d"],

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "Radar window" && M3Widgets.RowButton($"{Loc.T("Radar window position")}###recenter", Loc.T("Recenter"),
                    Loc.T("Moves the radar window back to the middle of the screen. Also available as /bmr radar reset."), icon: FontAwesomeIcon.Crosshairs))
                {
                    Service.BossModWindow?.RecenterWindow();
                }
                else if (section == "Hints")
                {
                    var config = (BossModuleConfig)node;
                    ImGui.TextUnformatted(Loc.T("Hint preview"));
                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.TextColor11)))
                    {
                        UIText.DrawHint(Loc.T("Raidwide damage incoming"), config);
                    }

                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.Danger)))
                    {
                        UIText.DrawHint(Loc.T("Move out of the AoE!"), config);
                    }

                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.Safe)))
                    {
                        UIText.DrawHint(Loc.T("In a safe spot"), config);
                    }
                }
            },
        },

        [typeof(ModuleConfig)] = new()
        {
            Name = Loc.N("Encounter settings"),
            Icon = FontAwesomeIcon.SlidersH,
            Description = Loc.N("Strategies, assignments and hints for individual fights"),
            Tags = ["encounter-specific settings", "strategy"],
            Notice = (M3Severity.Info, FontAwesomeIcon.InfoCircle, Loc.N("Strategies and hints for individual encounters. The same settings open from the cog button next to each fight in Supported fights.")),
        },

        [typeof(PartyRolesConfig)] = new()
        {
            Name = Loc.N("Party roles"),
            Icon = FontAwesomeIcon.Users,
            Description = Loc.N("Which party member plays which role, for encounter strategies that need it"),
            Tags = ["party roles assignment", "mt", "ot", "h1", "h2"],
            Custom = static (node, _, ws) => PartyRolesPanel.Draw((PartyRolesConfig)node, ws),
        },

        [typeof(ColorConfig)] = new()
        {
            Name = Loc.N("Colors"),
            Icon = FontAwesomeIcon.Palette,
            Description = Loc.N("Colors used on the radar, in the cooldown planner and in debug views. Every color can be reset to its default"),
            Tags = ["color scheme", "colour"],
        },

        [typeof(ActionTweaksConfig)] = new()
        {
            Icon = FontAwesomeIcon.Wrench,
            Description = Loc.N("Changes to how actions are queued, targeted and executed, whether you press them or BossMod does (cooldown plans, automovement)"),

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "Targeting")
                {
                    SmartTargetingRow((ActionTweaksConfig)node);
                }
            },
        },

        [typeof(SmartRotationConfig)] = new() { Icon = FontAwesomeIcon.Compass },
        [typeof(OutOfCombatActionsConfig)] = new()
        {
            Icon = FontAwesomeIcon.Walking,
        },
        [typeof(SharedActionsConfig)] = new() { Icon = FontAwesomeIcon.ExchangeAlt },

        [typeof(AIConfig)] = new()
        {
            Icon = FontAwesomeIcon.Robot,
            Description = Loc.N("The automovement that follows a party member, moves to the safe spots the boss modules find, or only handles positionals"),
            Tags = ["ai", "follow", "positional", "movement"],
            SectionLead = static (_, section, _, _) =>
            {
                if (AIManager.Instance is not { } ai)
                {
                    return;
                }

                if (section == AIMovementSection)
                {
                    AIControls.EnabledRow(ai, true);
                }
                else if (section == AIFollowingSection && Service.Config.Get<AIConfig>().MovementMode != AIMovementMode.Full)
                {
                    M3Widgets.Banner("##ai_following_off", Loc.T("Following is off while Movement is set to Positional only."), M3Severity.Info, FontAwesomeIcon.InfoCircle);
                    ImGui.Dummy(new(0f, M3.Space1));
                }
                else if (section == AIPresetSection)
                {
                    AIControls.PresetRow(ai, Loc.T("When set, the preset's movement and targeting modules override the settings on this page. Leave it on None to use these settings."));
                }
            },
        },

        [typeof(PlannerConfig)] = new()
        {
            Name = Loc.N("Cooldown planner"),
            Icon = FontAwesomeIcon.CalendarAlt,
            Description = Loc.N("When cooldown plans run, pause and resume"),
            Tags = ["plan", "planner", "cooldown"],
        },

        [typeof(ZoneModuleConfig)] = new()
        {
            Name = Loc.N("Duty automation"),
            Icon = FontAwesomeIcon.Route,
            Description = Loc.N("Zone modules that can play through quest battles and solo duties"),
            Tags = ["full duty automation", "zone", "quest"],
        },

        [typeof(ReplayManagementConfig)] = new()
        {
            Icon = FontAwesomeIcon.Film,
            Description = Loc.N("Recording fights for bug reports, module development and cooldown planning"),
            Tags = ["record", "log", "upload"],
            SectionExtras = static (_, section, _, _) =>
            {
                if (section == "Upload")
                {
                    Service.ReplayUploader?.Draw();
                }
            },
        },

        [typeof(DeveloperConfig)] = new()
        {
            Name = Loc.N("Developer"),
            Icon = FontAwesomeIcon.Code,
            Description = Loc.N("Settings for people working on BossMod Reborn itself"),
            Tags = ["developer settings", "obstacle", "replay library", "download", "packets", "dump"],
            SectionExtras = static (_, section, _, _) =>
            {
                if (section == "Replay library")
                {
                    Service.ReplayLibrary?.Draw();
                }
            },
        },
    };

    private static void SmartTargetingRow(ActionTweaksConfig config)
    {
        var rsrEnabled = ActionTweaksConfig.IsRSREnabled();
        var supporting = Loc.T("If the usual (mouseover/primary) target is not valid for an action, select the next best target automatically (e.g. co-tank for Shirk).");
        var row = M3SettingRow.Begin(Loc.T("Smart ability targeting"), rsrEnabled ? Loc.F("{0}\nHas no effect right now: Rotation Solver Reborn is loaded.", supporting) : Loc.F("{0}\nOnly works while custom queueing for manually pressed actions is on, and has no effect while Rotation Solver Reborn is loaded.", supporting),
            M3Widgets.SwitchSize(), rsrEnabled ? M3.Scheme.Error : null);
        ImGui.SetCursorScreenPos(row.ControlPosition);
        if (M3Widgets.Switch("##SmartTargeting", ref config.SmartTargeting))
        {
            config.Modified.Fire();
        }
        M3SettingRow.End(row);
    }
}

using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal sealed partial class SettingsWindow
{
    private static readonly (string, string)[] _autorotationCommands =
    [
        ( "ar clear", Loc.N("Clear the preset and resume a suspended cooldown plan.") ),
        ( "ar disable", Loc.N("Suspend the cooldown plan.") ),
        ( "ar set Preset", Loc.N("Set the preset and turn automovement on.") ),
        ( "ar toggle Preset", Loc.N("Set the preset unless it's already active; clear it otherwise.") ),
        ( "ar ui", Loc.N("Toggle the cooldown plan window.") ),
    ];

    private static readonly (string, string)[] _availableOtherCommands =
    [
        ( "", Loc.N("Opens this window.") ),
        ( "restorerotation", Loc.N("Toggle restore character orientation after action use setting.") ),
        ( "resetcolors", Loc.N("Resets all colors to their default values.") ),
        ( "d", Loc.N("Opens the debug menu.") ),
        ( "r", Loc.N("Opens the replay menu.") ),
        ( "r on/off", Loc.N("Starts/stops recording a replay.") ),
        ( "gc", Loc.N("Forces a garbage collection.") ),
        ( "radar", Loc.N("Toggles radar display.") ),
        ( "radar on/off", Loc.N("Sets radar display to on or off.") ),
        ( "radar reset", Loc.N("Moves the radar window back to the middle of the screen.") ),
        ( "cfg", Loc.N("Lists all configs; /bmr cfg <config> <field> <value> changes a setting.") )
    ];

    private static void DrawCommands()
    {
        DrawCommandCard("cmd_general", Loc.T("General"), FontAwesomeIcon.Terminal, "/bmr", _availableOtherCommands, 0);
        DrawCommandCard("cmd_ai", Loc.T("Automovement"), FontAwesomeIcon.Robot, "/bmrai", AI.AICommands.Help, 1);
        DrawCommandCard("cmd_ar", Loc.T("Presets and plans"), FontAwesomeIcon.Bolt, "/bmr", _autorotationCommands, 2);
    }

    private static void DrawCommandCard(string id, string title, FontAwesomeIcon icon, string prefix, (string, string)[] commands, int index)
    {
        using var card = M3Card.Begin(id, title, icon, M3.AccentFor(index), subtitle: Loc.F("Start with {0}", prefix));
        using var scope = ImRaii.PushId(id);
        var button = M3Widgets.IconButtonSize;
        foreach (var (args, description) in commands)
        {
            var command = args.Length > 0 ? $"{prefix} {args}" : prefix;
            M3RowInfo row;
            using (ImRaii.PushFont(M3.Mono))
            {
                row = M3SettingRow.Begin(command, Loc.T(description), new(button, button), M3.Scheme.Primary);
            }
            ImGui.SetCursorScreenPos(row.ControlPosition);
            _ = M3Widgets.CopyIconButton($"##{command}", command, snackbar: Loc.F("Copied {0}", command));
            M3SettingRow.End(row);
        }
    }
}

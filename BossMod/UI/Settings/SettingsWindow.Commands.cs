using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal sealed partial class SettingsWindow
{
    private static readonly (string, string)[] _autorotationCommands =
    [
        ( "ar clear", "Clear the preset and resume a suspended cooldown plan." ),
        ( "ar disable", "Suspend the cooldown plan." ),
        ( "ar set Preset", "Set the preset and turn automovement on." ),
        ( "ar toggle Preset", "Set the preset unless it's already active; clear it otherwise." ),
        ( "ar ui", "Toggle the cooldown plan window." ),
    ];

    private static readonly (string, string)[] _availableOtherCommands =
    [
        ( "", "Opens this window." ),
        ( "restorerotation", "Toggle restore character orientation after action use setting." ),
        ( "resetcolors", "Resets all colors to their default values." ),
        ( "d", "Opens the debug menu." ),
        ( "r", "Opens the replay menu." ),
        ( "r on/off", "Starts/stops recording a replay." ),
        ( "gc", "Forces a garbage collection." ),
        ( "radar", "Toggles radar display." ),
        ( "radar on/off", "Sets radar display to on or off." ),
        ( "radar reset", "Moves the radar window back to the middle of the screen." ),
        ( "cfg", "Lists all configs; /bmr cfg <config> <field> <value> changes a setting." )
    ];

    private static void DrawCommands()
    {
        DrawCommandCard("cmd_general", "General", FontAwesomeIcon.Terminal, "/bmr", _availableOtherCommands, 0);
        DrawCommandCard("cmd_ai", "Automovement", FontAwesomeIcon.Robot, "/bmrai", AI.AICommands.Help, 1);
        DrawCommandCard("cmd_ar", "Presets and plans", FontAwesomeIcon.Bolt, "/bmr", _autorotationCommands, 2);
    }

    private static void DrawCommandCard(string id, string title, FontAwesomeIcon icon, string prefix, (string, string)[] commands, int index)
    {
        using var card = M3Card.Begin(id, title, icon, M3.AccentFor(index), subtitle: $"Start with {prefix}");
        using var scope = ImRaii.PushId(id);
        var button = M3Widgets.IconButtonSize;
        foreach (var (args, description) in commands)
        {
            var command = args.Length > 0 ? $"{prefix} {args}" : prefix;
            M3RowInfo row;
            using (ImRaii.PushFont(M3.Mono))
            {
                row = M3SettingRow.Begin(command, description, new(button, button), M3.Scheme.Primary);
            }
            ImGui.SetCursorScreenPos(row.ControlPosition);
            _ = M3Widgets.CopyIconButton($"##{command}", command, snackbar: $"Copied {command}");
            M3SettingRow.End(row);
        }
    }
}

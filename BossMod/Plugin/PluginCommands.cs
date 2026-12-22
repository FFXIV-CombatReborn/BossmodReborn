using BossMod.Autorotation;

namespace BossMod;

sealed class PluginCommands : IDisposable
{
    private readonly Action<string> openSettings;
    private readonly MainDebugWindow debugWindow;
    private readonly ReplayManagementWindow replayWindow;
    private readonly PlanWindow planWindow;
    private readonly AI.AIManager ai;
    private readonly PlanManager planner;

    public PluginCommands(Action<string> openSettings, MainDebugWindow debugWindow, ReplayManagementWindow replayWindow, PlanWindow planWindow, AI.AIManager ai, PlanManager planner)
    {
        this.openSettings = openSettings;
        this.debugWindow = debugWindow;
        this.replayWindow = replayWindow;
        this.planWindow = planWindow;
        this.ai = ai;
        this.planner = planner;
        Service.CommandManager.AddHandler("/bmr", new Dalamud.Game.Command.CommandInfo(OnCommand) { HelpMessage = "Show boss mod settings UI" });
    }

    public void Dispose() => Service.CommandManager.RemoveHandler("/bmr");

    private void OnCommand(string cmd, string args)
    {
        Service.Log($"OnCommand: {cmd} {args}");
        var split = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (split.Length == 0)
        {
            openSettings("");
            return;
        }

        switch (split[0].ToUpperInvariant())
        {
            case "D":
                debugWindow.IsOpen = true;
                debugWindow.BringToFront();
                break;
            case "CFG":
                var cfgArgs = args.TrimStart();
                cfgArgs = cfgArgs.Length > 3 ? cfgArgs[3..].Trim() : "";
                var output = split.Length > 1 && !ConfigCommand.IsVerb(split[1])
                    ? Service.Config.ConsoleCommand(new ArraySegment<string>(split, 1, split.Length - 1))
                    : ConfigCommand.Run(Service.Config, cfgArgs);
                foreach (var msg in output)
                {
                    Service.ChatGui.Print(msg);
                }

                break;
            case "GC":
                Plugin.GarbageCollection();
                break;
            case "R":
                HandleReplayCommand(split);
                break;
            case "AR":
                ParseAutorotationCommands(split);
                break;
            case "RESETCOLORS":
                ResetColors();
                break;
            case "RESTOREROTATION":
                ToggleRestoreRotation();
                break;
            case "TOGGLEANTICHEAT":
                ToggleAnticheat();
                break;
            case "RADAR":
                ToggleRadar(split);
                break;
        }
    }

    private bool HandleReplayCommand(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            replayWindow.SetVisible(!replayWindow.IsOpen);
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    replayWindow.StartRecording("", true);
                    break;
                case "OFF":
                    replayWindow.StopRecording();
                    break;
                default:
                    Service.ChatGui.Print($"[BMR] Unknown replay command: {messageData[1]}");
                    break;
            }
        }
        return false;
    }

    private static void ResetColors()
    {
        var currentConfig = Service.Config.Get<ColorConfig>();
        var fields = GeneratedConfigMetadata.Get<ColorConfig>().Fields;
        var len = fields.Length;
        for (var i = 0; i < len; ++i)
        {
            var field = fields[i];
            if (field.FieldType == typeof(Color) || field.FieldType == typeof(Color[]))
            {
                Service.Config.Reset(currentConfig, field);
            }
        }

        Service.Log("Colors have been reset to default values.");
    }

    private static bool ToggleAnticheat()
    {
        var config = Service.Config.Get<ActionTweaksConfig>();
        config.ActivateAnticheat = !config.ActivateAnticheat;
        config.Modified.Fire();
        Service.Log($"The animation lock anticheat is now {(config.ActivateAnticheat ? "enabled" : "disabled")}");
        return true;
    }

    private static bool ToggleRestoreRotation()
    {
        var config = Service.Config.Get<ActionTweaksConfig>();
        config.RestoreRotation = !config.RestoreRotation;
        config.Modified.Fire();
        Service.Log($"Restore character orientation after action use is now {(config.RestoreRotation ? "enabled" : "disabled")}");
        return true;
    }

    private void ParseAutorotationCommands(string[] cmd)
    {
        switch (cmd.Length > 1 ? cmd[1].ToUpperInvariant() : "")
        {
            case "CLEAR":
                Service.Log($"Console: clearing preset '{ai.Preset?.Name ?? "<n/a>"}' and resuming plan");
                planner.PlanSuspended = false;
                ai.SetPreset(null, true);
                break;
            case "DISABLE":
                Service.Log("Console: suspending plan");
                planner.PlanSuspended = true;
                break;
            case "SET":
                if (cmd.Length <= 2)
                {
                    Service.Log("Specify an autorotation preset name.");
                }
                else
                {
                    ParseAutorotationSetCommand(cmd[1..], false);
                }

                break;
            case "TOGGLE":
                ParseAutorotationSetCommand(cmd.Length > 2 ? cmd[1..] : [""], true);
                break;
            case "UI":
                planWindow.SetVisible(!planWindow.IsOpen);
                break;
        }
    }

    private void ParseAutorotationSetCommand(string[] presetName, bool toggle)
    {
        if (presetName.Length < 2)
        {
            Service.Log("No valid preset name provided.");
            return;
        }

        var userInput = string.Join(" ", presetName, 1, presetName.Length - 1).Trim();
        if (userInput == "null" || string.IsNullOrWhiteSpace(userInput))
        {
            ai.SetPreset(null, true);
            Service.Log("Cleared the preset.");
            return;
        }

        var preset = ai.FindPreset(userInput);
        if (preset == null)
        {
            Service.ChatGui.PrintError($"Failed to find preset '{userInput}'");
            return;
        }

        var newPreset = toggle && ai.Preset == preset ? null : preset;
        Service.Log($"Console: {(toggle ? "toggle" : "set")} changes preset from '{ai.Preset?.Name ?? "<n/a>"}' to '{newPreset?.Name ?? "<n/a>"}'");
        if (newPreset != null)
        {
            planner.PlanSuspended = false;
        }
        ai.SetPreset(newPreset, true);
    }

    private static bool ToggleRadar(string[] messageData)
    {
        // Use existing config. Having two streams open to one config causes problems.
        var config = MiniArena.Config;

        if (messageData.Length == 1)
        {
            config.EnableRadar = !config.EnableRadar;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    config.EnableRadar = true;
                    break;
                case "OFF":
                    config.EnableRadar = false;
                    break;
                case "RESET":
                    Service.BossModWindow?.RecenterWindow();
                    break;
                default:
                    Service.ChatGui.Print($"[BMR] Unknown radar command: {messageData[1]}");
                    return false;
            }
        }

        config.Modified.Fire();
        Service.Log($"Radar is now {(config.EnableRadar ? "enabled" : "disabled")}");
        return true;
    }
}

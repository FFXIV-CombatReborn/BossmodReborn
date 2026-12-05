using BossMod.Autorotation;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using FFXIVClientStructs.FFXIV.Client.Game.Group;

namespace BossMod.AI;

sealed class AIManager : IDisposable
{
    public static readonly (string, string)[] Commands =
    [
        ("on", "Turns automovement on."),
        ("off", "Turns automovement off."),
        ("toggle", "Turns automovement on or off."),
        ("ui", "Shows or hides the automovement window."),
        ("follow slotX", "Follows the party member in that slot, e.g. follow slot1."),
        ("follow name", "Follows the party member with that name."),
        ("movement", "Switches movement between full and positional only."),
        ("movement full/positional", "Sets movement to full or positional only."),
        ("forbidmovement", "Pauses or resumes movement."),
        ("forbidmovement on/off", "Pauses (on) or resumes (off) movement."),
        ("idlewhilemounted", "Toggles staying idle while mounted."),
        ("idlewhilemounted on/off", "Sets staying idle while mounted on or off."),
        ("followcombat", "Toggles following in combat. Turning it off also stops following during boss fights."),
        ("followcombat on/off", "Sets following in combat on or off. Off also stops following during boss fights."),
        ("followmodule", "Toggles following during boss fights. Turning it on also turns on following in combat."),
        ("followmodule on/off", "Sets following during boss fights on or off. On also turns on following in combat."),
        ("followoutofcombat", "Toggles following out of combat."),
        ("followoutofcombat on/off", "Sets following out of combat on or off."),
        ("followtarget", "Toggles following your target."),
        ("followtarget on/off", "Sets following your target on or off."),
        ("targetmaster", "Toggles focus targeting the followed party member."),
        ("positional X", "Sets the positional: any, flank, rear or front."),
        ("maxdistancetarget X", "Sets the distance to target in yalms. (default = 2.6)"),
        ("maxdistanceslot X", "Sets the follow distance in yalms. (default = 1)"),
        ("mindistance X", "Sets the minimum distance to target in yalms. (default = 0)"),
        ("prefdistance X", "Sets the extra distance from danger zones in yalms. (default = 0)"),
        ("movedelay X", "Sets the reaction delay in seconds. (default = 0)"),
        ("forbidactions", "Toggles whether the AI autorotation preset uses actions."),
        ("forbidactions on/off", "Stops (on) or allows (off) actions from the AI autorotation preset."),
        ("manualtarget", "Toggles manual targeting for the AI autorotation preset."),
        ("manualtarget on/off", "Sets manual targeting for the AI autorotation preset on or off."),
        ("obstaclemaps", "Toggles loading obstacle maps."),
        ("obstaclemaps on/off", "Sets loading obstacle maps on or off."),
        ("setpresetname X", "Sets the AI autorotation preset, e.g. setpresetname vbm default. Use null to clear it."),
    ];

    public static AIManager? Instance;
    public readonly RotationModuleManager Autorot;
    public readonly AIController Controller;
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIManagementWindow _wndAI;
    public int MasterSlot = PartyState.PlayerSlot; // non-zero means corresponding player is master
    public AIBehaviour? Beh;
    public Preset? AiPreset;

    public WorldState WorldState => Autorot.Bossmods.WorldState;
    public float ForceMovementIn => Beh?.ForceMovementIn ?? float.MaxValue;
    public string GetAIPreset => AiPreset?.Name ?? string.Empty;

    public AIManager(RotationModuleManager autorot, ActionManagerEx amex, MovementOverride movement)
    {
        Instance = this;
        _wndAI = new AIManagementWindow(this);
        Autorot = autorot;
        Controller = new(autorot.WorldState, amex, movement);
        Service.CommandManager.AddHandler("/bmrai", new Dalamud.Game.Command.CommandInfo(OnCommand) { HelpMessage = "Toggle AI mode" });
    }

    public void SetAIPreset(Preset? p)
    {
        AiPreset = p;
        _config.AIAutorotPresetName = p?.Name;
        Beh?.AIPreset = p;
    }

    public void Dispose()
    {
        SwitchToIdle();
        _wndAI.Dispose();
        Service.CommandManager.RemoveHandler("/bmrai");
        Instance = null;
    }

    public void Update()
    {
        if (!WorldState.Party.Members[MasterSlot].IsValid() && (Beh != null || MasterSlot != PartyState.PlayerSlot))
        {
            SwitchToIdle();
        }

        if (Beh == null)
        {
            return;
        }

        var player = WorldState.Party.Player();
        var master = WorldState.Party[MasterSlot];
        if (player != null && master != null && !WorldState.Party.Members[PartyState.PlayerSlot].InCutscene)
        {
            _ = Beh.Execute(player, master);
        }
        else
        {
            Controller.Clear();
        }

        Controller.Update(player, Autorot.Hints, WorldState.CurrentTime);
    }

    public void SwitchToIdle()
    {
        Beh?.Dispose();
        Beh = null;
        MasterSlot = PartyState.PlayerSlot;
        Autorot.Preset = null;
        Controller.Clear();
        _wndAI.UpdateTitle();
    }

    public void SwitchToFollow(int masterSlot)
    {
        SwitchToIdle();
        MasterSlot = WorldState.Party[masterSlot]?.Name == null ? 0 : masterSlot;
        var allpresets = Autorot.Database.Presets.AllPresets;
        var count = allpresets.Count;
        Preset? preset = null;
        for (var i = 0; i < count; ++i)
        {
            var p = allpresets[i];
            if (p.Name == _config.AIAutorotPresetName)
            {
                preset = p;
                break;
            }
        }
        Beh = new AIBehaviour(Controller, Autorot, preset);
        _wndAI.UpdateTitle();
    }

    private unsafe int FindPartyMemberSlotFromSender(SeString sender)
    {
        var sources = sender.Payloads.Count != 0 ? sender.Payloads[0] : null;
        if (sources is not PlayerPayload source)
        {
            return -1;
        }

        var group = GroupManager.Instance()->GetGroup();
        var slot = -1;
        for (var i = 0; i < group->MemberCount; ++i)
        {
            if (group->PartyMembers[i].HomeWorld == source.World.RowId && group->PartyMembers[i].NameString == source.PlayerName)
            {
                slot = i;
                break;
            }
        }
        return slot >= 0 ? Array.FindIndex(WorldState.Party.Members, m => m.ContentId == group->PartyMembers[slot].ContentId) : -1;
    }

    private void OnCommand(string cmd, string message)
    {
        var messageData = message.Split(' ');
        if (messageData.Length == 0)
        {
            return;
        }

        var configModified = false;

        switch (messageData[0].ToUpperInvariant())
        {
            case "ON":
                EnableConfig(true);
                break;
            case "OFF":
                EnableConfig(false);
                break;
            case "TOGGLE":
                ToggleConfig();
                break;
            case "TARGETMASTER":
                configModified = ToggleFocusTargetMaster();
                break;
            case "FOLLOW":
                var cfgFollowSlot = _config.FollowSlot;
                HandleFollowCommand(messageData);
                configModified = cfgFollowSlot != _config.FollowSlot;
                break;
            case "UI":
                configModified = ToggleDebugMenu();
                break;
            case "FORBIDACTIONS":
                var cfgForbidActions = _config.ForbidActions;
                ToggleForbidActions(messageData);
                configModified = cfgForbidActions != _config.ForbidActions;
                break;
            case "MOVEMENT":
                var cfgMovementMode = _config.MovementMode;
                HandleMovementModeCommand(messageData);
                configModified = cfgMovementMode != _config.MovementMode;
                break;
            case "FORBIDMOVEMENT":
                var cfgForbidMovement = _config.ForbidMovement;
                ToggleForbidMovement(messageData);
                configModified = cfgForbidMovement != _config.ForbidMovement;
                break;
            case "IDLEWHILEMOUNTED":
                var cfgMountedIdle = _config.ForbidAIMovementMounted;
                ToggleIdleWhileMounted(messageData);
                configModified = cfgMountedIdle != _config.ForbidAIMovementMounted;
                break;
            case "FOLLOWOUTOFCOMBAT":
                var cfgFollowOOC = _config.FollowOutOfCombat;
                ToggleFollowOutOfCombat(messageData);
                configModified = cfgFollowOOC != _config.FollowOutOfCombat;
                break;
            case "FOLLOWCOMBAT":
                var cfgFollowIC = _config.FollowDuringCombat;
                ToggleFollowCombat(messageData);
                configModified = cfgFollowIC != _config.FollowDuringCombat;
                break;
            case "FOLLOWMODULE":
                var cfgFollowM = _config.FollowDuringActiveBossModule;
                ToggleFollowModule(messageData);
                configModified = cfgFollowM != _config.FollowDuringActiveBossModule;
                break;
            case "FOLLOWTARGET":
                var cfgFollowT = _config.FollowTarget;
                ToggleFollowTarget(messageData);
                configModified = cfgFollowT != _config.FollowTarget;
                break;
            case "MANUALTARGET":
                var cfgManualT = _config.ManualTarget;
                ToggleManualTarget(messageData);
                configModified = cfgManualT != _config.ManualTarget;
                break;
            case "OBSTACLEMAPS":
                var cfgOM = _config.DisableObstacleMaps;
                ToggleObstacleMaps(messageData);
                configModified = cfgOM != _config.DisableObstacleMaps;
                break;

            case "POSITIONAL":
                var cfgPositional = _config.DesiredPositional;
                HandlePositionalCommand(messageData);
                configModified = cfgPositional != _config.DesiredPositional;
                break;
            case "MAXDISTANCETARGET":
                var cfgMDT = _config.MaxDistanceToTarget;
                HandleMaxDistanceTargetCommand(messageData);
                configModified = cfgMDT != _config.MaxDistanceToTarget;
                break;
            case "MAXDISTANCESLOT":
                var cfgMDS = _config.MaxDistanceToSlot;
                HandleMaxDistanceSlotCommand(messageData);
                configModified = cfgMDS != _config.MaxDistanceToSlot;
                break;
            case "MINDISTANCE":
                var cfgMinDT = _config.MinDistance;
                HandleMinDistanceCommand(messageData);
                configModified = cfgMinDT != _config.MinDistance;
                break;
            case "PREFDISTANCE":
                var cfgPrefDS = _config.PreferredDistance;
                HandlePrefDistanceCommand(messageData);
                configModified = cfgPrefDS != _config.PreferredDistance;
                break;
            case "MOVEDELAY":
                var cfgMD = _config.MoveDelay;
                HandleMoveDelayCommand(messageData);
                configModified = cfgMD != _config.MoveDelay;
                break;
            case "SETPRESETNAME":
                if (cmd.Length <= 2)
                {
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print("Specify an AI autorotation preset name.");
                    }
                    return;
                }
                else
                {
                    var cfgARPreset = _config.AIAutorotPresetName;
                    ParseAIAutorotationSetCommand(messageData);
                    configModified = cfgARPreset != _config.AIAutorotPresetName;
                }
                break;
            default:
                if (_config.EchoToChat)
                {
                    Service.ChatGui.Print($"[BMRAI] Unknown command: {messageData[0]}");
                }
                return;
        }

        if (configModified)
        {
            _config.Modified.Fire();
        }
    }

    private void EnableConfig(bool enable)
    {
        if (enable)
        {
            SwitchToFollow(_config.FollowSlot);
        }
        else
        {
            SwitchToIdle();
        }
    }

    private void ToggleConfig()
    {
        if (Beh == null)
        {
            SwitchToFollow(_config.FollowSlot);
        }
        else
        {
            SwitchToIdle();
        }
    }

    private bool ToggleFocusTargetMaster()
    {
        _config.FocusTargetMaster = !_config.FocusTargetMaster;
        return true;
    }

    private void ToggleObstacleMaps(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.DisableObstacleMaps = !_config.DisableObstacleMaps;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.DisableObstacleMaps = false;
                    break;
                case "OFF":
                    _config.DisableObstacleMaps = true;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown obstacle map command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Obstacle maps are now {(_config.DisableObstacleMaps ? "disabled" : "enabled")}");
        }
    }

    private void ToggleIdleWhileMounted(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.ForbidAIMovementMounted = !_config.ForbidAIMovementMounted;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.ForbidAIMovementMounted = true;
                    break;
                case "OFF":
                    _config.ForbidAIMovementMounted = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown idle while mounted command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Idle while mounted is now {(_config.ForbidAIMovementMounted ? "enabled" : "disabled")}");
        }
    }

    private void HandleFollowCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing follow target.");
            }
            return;
        }

        if (messageData[1].StartsWith("Slot", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(messageData[1].AsSpan(4), out var slot) && slot >= 1 && slot <= 8)
        {
            SwitchToFollow(slot - 1);
            _config.FollowSlot = slot - 1;
        }
        else
        {
            var sb = new StringBuilder();
            for (var i = 1; i < messageData.Length; ++i)
            {
                if (i > 1)
                {
                    sb.Append(' ');
                }

                sb.Append(messageData[i]);
            }
            var memberIndex = FindPartyMemberByName(sb.ToString());
            if (memberIndex >= 0)
            {
                SwitchToFollow(memberIndex);
                _config.FollowSlot = memberIndex;
            }
            else
                if (_config.EchoToChat)
                {
                    Service.ChatGui.Print($"[BMRAI] Unknown party member: {sb}");
                }
        }
    }

    private bool ToggleDebugMenu()
    {
        _config.DrawUI = !_config.DrawUI;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Automovement window is now {(_config.DrawUI ? "shown" : "hidden")}");
        }
        return true;
    }

    private void ToggleForbidActions(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.ForbidActions = !_config.ForbidActions;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.ForbidActions = true;
                    break;
                case "OFF":
                    _config.ForbidActions = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown forbid actions command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Forbid actions is now {(_config.ForbidActions ? "enabled" : "disabled")}");
        }
    }

    private void HandleMovementModeCommand(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.MovementMode = _config.MovementMode == AIMovementMode.Full ? AIMovementMode.PositionalOnly : AIMovementMode.Full;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "FULL":
                    _config.MovementMode = AIMovementMode.Full;
                    break;
                case "POSITIONAL":
                case "POSITIONALS":
                case "POSITIONALONLY":
                    _config.MovementMode = AIMovementMode.PositionalOnly;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown movement mode: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Movement is now {(_config.MovementMode == AIMovementMode.Full ? "full" : "positional only")}");
        }
    }

    private void ToggleForbidMovement(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.ForbidMovement = !_config.ForbidMovement;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.ForbidMovement = true;
                    break;
                case "OFF":
                    _config.ForbidMovement = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown forbid movement command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Forbid movement is now {(_config.ForbidMovement ? "enabled" : "disabled")}");
        }
    }

    private void ToggleFollowOutOfCombat(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.FollowOutOfCombat = !_config.FollowOutOfCombat;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.FollowOutOfCombat = true;
                    break;
                case "OFF":
                    _config.FollowOutOfCombat = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown follow out of combat command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Follow out of combat is now {(_config.FollowOutOfCombat ? "enabled" : "disabled")}");
        }
    }

    private void ToggleFollowCombat(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            if (_config.FollowDuringCombat)
            {
                _config.FollowDuringCombat = false;
                _config.FollowDuringActiveBossModule = false;
            }
            else
            {
                _config.FollowDuringCombat = true;
            }
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.FollowDuringCombat = true;
                    break;
                case "OFF":
                    _config.FollowDuringCombat = false;
                    _config.FollowDuringActiveBossModule = false;
                    break;
                default:
                    Service.ChatGui.Print($"[BMRAI] Unknown follow during combat command: {messageData[1]}");
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Follow during combat is now {(_config.FollowDuringCombat ? "enabled" : "disabled")}");
            Service.ChatGui.Print($"[BMRAI] Follow during active boss module is now {(_config.FollowDuringActiveBossModule ? "enabled" : "disabled")}");
        }
    }

    private void ToggleFollowModule(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.FollowDuringActiveBossModule = !_config.FollowDuringActiveBossModule;
            if (!_config.FollowDuringCombat)
            {
                _config.FollowDuringCombat = true;
            }
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.FollowDuringActiveBossModule = true;
                    _config.FollowDuringCombat = true;
                    break;
                case "OFF":
                    _config.FollowDuringActiveBossModule = false;
                    break;
                default:
                    Service.ChatGui.Print($"[BMRAI] Unknown follow during active boss module command: {messageData[1]}");
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Follow during active boss module is now {(_config.FollowDuringActiveBossModule ? "enabled" : "disabled")}");
            Service.ChatGui.Print($"[BMRAI] Follow during combat is now {(_config.FollowDuringCombat ? "enabled" : "disabled")}");
        }
    }

    private void ToggleFollowTarget(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.FollowTarget = !_config.FollowTarget;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.FollowTarget = true;
                    break;
                case "OFF":
                    _config.FollowTarget = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown follow target command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Following targets is now {(_config.FollowTarget ? "enabled" : "disabled")}");
        }
    }

    private void ToggleManualTarget(string[] messageData)
    {
        if (messageData.Length == 1)
        {
            _config.ManualTarget = !_config.ManualTarget;
        }
        else
        {
            switch (messageData[1].ToUpperInvariant())
            {
                case "ON":
                    _config.ManualTarget = true;
                    break;
                case "OFF":
                    _config.ManualTarget = false;
                    break;
                default:
                    if (_config.EchoToChat)
                    {
                        Service.ChatGui.Print($"[BMRAI] Unknown manual target command: {messageData[1]}");
                    }
                    return;
            }
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Manual targeting is now {(_config.ManualTarget ? "enabled" : "disabled")}");
        }
    }

    private void HandlePositionalCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing positional type.");
            }
            return;
        }

        var msg = messageData[1];
        switch (msg.ToUpperInvariant())
        {
            case "ANY":
                _config.DesiredPositional = Positional.Any;
                break;
            case "FLANK":
                _config.DesiredPositional = Positional.Flank;
                break;
            case "REAR":
                _config.DesiredPositional = Positional.Rear;
                break;
            case "FRONT":
                _config.DesiredPositional = Positional.Front;
                break;
            default:
                if (_config.EchoToChat)
                {
                    Service.ChatGui.Print($"[BMRAI] Unknown positional: {msg}");
                }
                return;
        }
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Desired positional set to {_config.DesiredPositional}");
        }
    }

    private void HandleMaxDistanceTargetCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing distance value.");
            }
            return;
        }

        if (!float.TryParse(messageData[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var distance))
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Invalid distance value.");
            }
            return;
        }

        _config.MaxDistanceToTarget = distance;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Max distance to target set to {distance.ToString(System.Globalization.CultureInfo.InvariantCulture)}y");
        }
    }

    private void HandleMaxDistanceSlotCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing distance value.");
            }
            return;
        }

        if (!float.TryParse(messageData[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var distance))
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Invalid distance value.");
            }
            return;
        }

        _config.MaxDistanceToSlot = distance;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Max distance to slot set to {distance.ToString(System.Globalization.CultureInfo.InvariantCulture)}y");
        }
    }

    private void HandleMinDistanceCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing distance value.");
            }
            return;
        }

        if (!float.TryParse(messageData[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var distance))
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Invalid distance value.");
            }
            return;
        }

        _config.MinDistance = distance;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Minimum distance to target set to {distance.ToString(System.Globalization.CultureInfo.InvariantCulture)}y");
        }
    }

    private void HandlePrefDistanceCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing distance value.");
            }
            return;
        }

        if (!float.TryParse(messageData[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var distance))
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Invalid distance value.");
            }
            return;
        }

        _config.PreferredDistance = distance;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Extra distance from danger zones set to {distance.ToString(System.Globalization.CultureInfo.InvariantCulture)}y");
        }
    }

    private void HandleMoveDelayCommand(string[] messageData)
    {
        if (messageData.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Missing delay value.");
            }
            return;
        }

        if (!float.TryParse(messageData[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var delay))
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("[BMRAI] Invalid delay value.");
            }
            return;
        }

        _config.MoveDelay = delay;
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print($"[BMRAI] Reaction delay set to {delay.ToString(System.Globalization.CultureInfo.InvariantCulture)}s");
        }
    }

    private int FindPartyMemberByName(string name)
    {
        for (var i = 0; i < 8; ++i)
        {
            var member = Autorot.WorldState.Party[i];
            if (member != null && member.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    private void ParseAIAutorotationSetCommand(string[] presetName)
    {
        if (presetName.Length < 2)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("No valid preset name provided.");
            }
            return;
        }

        var userInput = string.Join(" ", presetName, 1, presetName.Length - 1).Trim();
        if (userInput == "null" || string.IsNullOrWhiteSpace(userInput))
        {
            SetAIPreset(null);
            Autorot.Preset = null;
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print("Disabled AI autorotation preset.");
            }
            return;
        }

        var allpresets = Autorot.Database.Presets.AllPresets;
        var count = allpresets.Count;
        Preset? preset = null;
        for (var i = 0; i < count; ++i)
        {
            var p = allpresets[i];
            if (p.Name.Trim().Equals(userInput, StringComparison.OrdinalIgnoreCase))
            {
                preset = p;
                break;
            }
        }
        preset ??= RotationModuleManager.ForceDisable;

        if (preset != null)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.Print($"Changed preset from '{Beh?.AIPreset?.Name ?? "<n/a>"}' to '{preset?.Name ?? "<n/a>"}'");
            }
            SetAIPreset(preset);
        }
        else if (_config.EchoToChat)
        {
            Service.ChatGui.PrintError($"Failed to find preset '{userInput}'");
        }
    }
}

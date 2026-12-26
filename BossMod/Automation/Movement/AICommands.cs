using System.Globalization;

namespace BossMod.AI;

sealed class AICommands : IDisposable
{
    public static readonly (string, string)[] Help =
    [
        ("on", Loc.N("Turns automovement on.")),
        ("off", Loc.N("Turns automovement off.")),
        ("toggle", Loc.N("Turns automovement on or off.")),
        ("ui", Loc.N("Shows or hides the automovement window.")),
        ("follow slotX", Loc.N("Follows the party member in that slot, e.g. follow slot1.")),
        ("follow name", Loc.N("Follows the party member with that name.")),
        ("movement", Loc.N("Switches movement between full and positional only.")),
        ("movement full/positional", Loc.N("Sets movement to full or positional only.")),
        ("forbidmovement", Loc.N("Pauses or resumes movement.")),
        ("forbidmovement on/off", Loc.N("Pauses (on) or resumes (off) movement.")),
        ("idlewhilemounted", Loc.N("Toggles staying idle while mounted.")),
        ("idlewhilemounted on/off", Loc.N("Sets staying idle while mounted on or off.")),
        ("followcombat", Loc.N("Toggles following in combat. Turning it off also stops following during boss fights.")),
        ("followcombat on/off", Loc.N("Sets following in combat on or off. Off also stops following during boss fights.")),
        ("followmodule", Loc.N("Toggles following during boss fights. Turning it on also turns on following in combat.")),
        ("followmodule on/off", Loc.N("Sets following during boss fights on or off. On also turns on following in combat.")),
        ("followoutofcombat", Loc.N("Toggles following out of combat.")),
        ("followoutofcombat on/off", Loc.N("Sets following out of combat on or off.")),
        ("followtarget", Loc.N("Toggles following your target.")),
        ("followtarget on/off", Loc.N("Sets following your target on or off.")),
        ("targetmaster", Loc.N("Toggles focus targeting the followed party member.")),
        ("positional X", Loc.N("Sets the positional: any, flank, rear or front.")),
        ("maxdistancetarget X", Loc.N("Sets the maximum target distance for your current role in yalms. (default = 2.6)")),
        ("maxdistanceslot X", Loc.N("Sets the follow distance in yalms. (default = 1)")),
        ("mindistance X", Loc.N("Sets the minimum target distance for your current role in yalms. (default = 0)")),
        ("prefdistance X", Loc.N("Sets the extra distance from danger zones in yalms. (default = 0)")),
        ("movedelay X", Loc.N("Sets the reaction delay in seconds. (default = 0)")),
        ("useactions", Loc.N("Toggles whether automovement picks targets and uses actions.")),
        ("useactions on/off", Loc.N("Lets automovement pick targets and use actions (on), or stops it (off).")),
        ("manualtarget", Loc.N("Toggles manual targeting for automovement.")),
        ("manualtarget on/off", Loc.N("Sets manual targeting for automovement on or off.")),
        ("obstaclemaps", Loc.N("Toggles loading obstacle maps.")),
        ("obstaclemaps on/off", Loc.N("Sets loading obstacle maps on or off.")),
        ("neartarget on/off", Loc.N("Sets staying near your target on or off.")),
        ("neartargetrange X", Loc.N("Sets the range to stay within of your target in yalms. (default = 1)")),
        ("alwayspositional on/off", Loc.N("Sets always going to the positional on or off.")),
        ("leylines on/off", Loc.N("Sets staying in Ley Lines on or off.")),
        ("loosefollow on/off", Loc.N("Sets following loosely on or off.")),
        ("picktargets on/off", Loc.N("Sets picking targets on or off.")),
        ("autotarget on/off", Loc.N("Sets automatic targeting on or off.")),
        ("fatehelper on/off", Loc.N("Sets the FATE helper on or off.")),
    ];

    private readonly record struct Toggle(string Name, string Label, Func<AIConfig, bool> Get, Action<AIConfig, bool> Set);
    private readonly record struct Number(string Name, string Label, string Unit, string Kind, Func<AIConfig, Role, float, float> Set);

    private static readonly Toggle[] _toggles =
    [
        new("FORBIDMOVEMENT", "Forbid movement", c => c.ForbidMovement, (c, v) => c.ForbidMovement = v),
        new("IDLEWHILEMOUNTED", "Idle while mounted", c => c.ForbidAIMovementMounted, (c, v) => c.ForbidAIMovementMounted = v),
        new("FOLLOWOUTOFCOMBAT", "Follow out of combat", c => c.FollowOutOfCombat, (c, v) => c.FollowOutOfCombat = v),
        new("FOLLOWCOMBAT", "Follow during combat", c => c.FollowDuringCombat, (c, v) =>
        {
            c.FollowDuringCombat = v;
            if (!v)
            {
                c.FollowDuringActiveBossModule = false;
            }
        }),
        new("FOLLOWMODULE", "Follow during active boss module", c => c.FollowDuringActiveBossModule, (c, v) =>
        {
            c.FollowDuringActiveBossModule = v;
            if (v)
            {
                c.FollowDuringCombat = true;
            }
        }),
        new("FOLLOWTARGET", "Following targets", c => c.FollowTarget, (c, v) => c.FollowTarget = v),
        new("USEACTIONS", "Use actions", c => c.AllowActions, (c, v) => c.AllowActions = v),
        new("FORBIDACTIONS", "Forbid actions", c => !c.AllowActions, (c, v) => c.AllowActions = !v),
        new("MANUALTARGET", "Manual targeting", c => c.ManualTarget2, (c, v) => c.ManualTarget2 = v),
        new("OBSTACLEMAPS", "Obstacle maps", c => c.UseObstacleMaps, (c, v) => c.UseObstacleMaps = v),
        new("NAVREBORN", "NavReborn obstacle avoidance", c => c.UseNavReborn, (c, v) => c.UseNavReborn = v),
        new("NEARTARGET", "Stay near target", c => c.StayNearTarget, (c, v) => c.StayNearTarget = v),
        new("ALWAYSPOSITIONAL", "Always go to the positional", c => c.AlwaysGoToPositional, (c, v) => c.AlwaysGoToPositional = v),
        new("LEYLINES", "Stay in Ley Lines", c => c.StayInLeylines, (c, v) => c.StayInLeylines = v),
        new("LOOSEFOLLOW", "Follow loosely", c => c.LooseFollow, (c, v) => c.LooseFollow = v),
        new("PICKTARGETS", "Pick targets", c => c.PickTargets, (c, v) => c.PickTargets = v),
        new("AUTOTARGET", "Automatic targeting", c => c.AutoTarget, (c, v) => c.AutoTarget = v),
        new("FATEHELPER", "FATE helper", c => c.FateHelper, (c, v) => c.FateHelper = v),
    ];

    private static readonly Number[] _numbers =
    [
        new("MAXDISTANCETARGET", "Max distance to target", "y", "distance", (c, role, v) => SetTargetDistance(c, role, v, false)),
        new("MAXDISTANCESLOT", "Max distance to slot", "y", "distance", (c, _, v) => c.MaxDistanceToSlot = v),
        new("MINDISTANCE", "Minimum distance to target", "y", "distance", (c, role, v) => SetTargetDistance(c, role, v, true)),
        new("PREFDISTANCE", "Extra distance from danger zones", "y", "distance", (c, _, v) => c.PreferredDistance = v),
        new("MOVEDELAY", "Reaction delay", "s", "delay", (c, _, v) => (float)(c.MoveDelay = v)),
        new("NEARTARGETRANGE", "Range to target", "y", "distance", (c, _, v) => c.StayNearTargetRange = Math.Clamp(v, 1f, 30f)),
    ];

    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIManager _ai;

    public AICommands(AIManager ai)
    {
        _ai = ai;
        Service.CommandManager.AddHandler("/bmrai", new Dalamud.Game.Command.CommandInfo(OnCommand) { HelpMessage = "Toggle AI mode" });
    }

    public void Dispose() => Service.CommandManager.RemoveHandler("/bmrai");

    private static void Echo(string message)
    {
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print(message);
        }
    }

    private void OnCommand(string cmd, string message)
    {
        var args = message.Split(' ');
        if (args.Length == 0)
        {
            return;
        }

        var name = args[0].ToUpperInvariant();
        if (Array.FindIndex(_toggles, t => t.Name == name) is var toggleIndex && toggleIndex >= 0)
        {
            Fire(HandleToggle(_toggles[toggleIndex], args));
            return;
        }

        if (Array.FindIndex(_numbers, n => n.Name == name) is var numberIndex && numberIndex >= 0)
        {
            Fire(HandleNumber(_numbers[numberIndex], args));
            return;
        }

        switch (name)
        {
            case "ON":
                _ai.SwitchToFollow(_config.FollowSlot);
                break;
            case "OFF":
                _ai.SwitchToIdle();
                break;
            case "TOGGLE":
                if (_ai.Beh == null)
                {
                    _ai.SwitchToFollow(_config.FollowSlot);
                }
                else
                {
                    _ai.SwitchToIdle();
                }
                break;
            case "TARGETMASTER":
                _config.FocusTargetMaster = !_config.FocusTargetMaster;
                Fire(true);
                break;
            case "UI":
                _config.DrawUI = !_config.DrawUI;
                Echo($"[BMRAI] Automovement window is now {(_config.DrawUI ? "shown" : "hidden")}");
                Fire(true);
                break;
            case "FOLLOW":
                Fire(HandleFollow(args));
                break;
            case "MOVEMENT":
                Fire(HandleMovementMode(args));
                break;
            case "POSITIONAL":
                Fire(HandlePositional(args));
                break;
            default:
                Echo($"[BMRAI] Unknown command: {args[0]}");
                break;
        }
    }

    private static void Fire(bool modified)
    {
        if (modified)
        {
            _config.Modified.Fire();
        }
    }

    private static bool HandleToggle(Toggle toggle, string[] args)
    {
        var before = toggle.Get(_config);
        bool value;
        if (args.Length == 1)
        {
            value = !before;
        }
        else
        {
            switch (args[1].ToUpperInvariant())
            {
                case "ON":
                    value = true;
                    break;
                case "OFF":
                    value = false;
                    break;
                default:
                    Echo($"[BMRAI] Unknown {toggle.Name.ToLowerInvariant()} command: {args[1]}");
                    return false;
            }
        }

        var snapshot = (_config.FollowDuringCombat, _config.FollowDuringActiveBossModule);
        toggle.Set(_config, value);
        Echo($"[BMRAI] {toggle.Label} is now {(toggle.Get(_config) ? "enabled" : "disabled")}");
        return before != toggle.Get(_config) || snapshot != (_config.FollowDuringCombat, _config.FollowDuringActiveBossModule);
    }

    private bool HandleNumber(Number number, string[] args)
    {
        if (args.Length < 2)
        {
            Echo($"[BMRAI] Missing {number.Kind} value.");
            return false;
        }

        if (!float.TryParse(args[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value))
        {
            Echo($"[BMRAI] Invalid {number.Kind} value.");
            return false;
        }

        value = number.Set(_config, _ai.WorldState.Party.Player()?.Role ?? Role.None, value);
        Echo($"[BMRAI] {number.Label} set to {value.ToString(CultureInfo.InvariantCulture)}{number.Unit}");
        return true;
    }

    private static float SetTargetDistance(AIConfig config, Role role, float value, bool minimum)
    {
        var range = config.TargetDistanceFor(role);
        value = minimum ? Math.Clamp(value, 0f, range.Maximum) : Math.Clamp(value, range.Minimum, TargetDistanceRange.Limit);
        config.SetTargetDistance(role, minimum ? range with { Minimum = value } : range with { Maximum = value });
        return value;
    }

    private bool HandleFollow(string[] args)
    {
        if (args.Length < 2)
        {
            Echo("[BMRAI] Missing follow target.");
            return false;
        }

        var before = _config.FollowSlot;
        if (args[1].StartsWith("Slot", StringComparison.OrdinalIgnoreCase) && int.TryParse(args[1].AsSpan(4), out var slot) && slot is >= 1 and <= 8)
        {
            _ai.SwitchToFollow(slot - 1);
            _config.FollowSlot = slot - 1;
            return before != _config.FollowSlot;
        }

        var memberName = string.Join(' ', args, 1, args.Length - 1);
        var memberIndex = FindPartyMemberByName(memberName);
        if (memberIndex < 0)
        {
            Echo($"[BMRAI] Unknown party member: {memberName}");
            return false;
        }

        _ai.SwitchToFollow(memberIndex);
        _config.FollowSlot = memberIndex;
        return before != _config.FollowSlot;
    }

    private static bool HandleMovementMode(string[] args)
    {
        var before = _config.MovementMode;
        if (args.Length == 1)
        {
            _config.MovementMode = _config.MovementMode == AIMovementMode.Full ? AIMovementMode.PositionalOnly : AIMovementMode.Full;
        }
        else
        {
            switch (args[1].ToUpperInvariant())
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
                    Echo($"[BMRAI] Unknown movement mode: {args[1]}");
                    return false;
            }
        }
        Echo($"[BMRAI] Movement is now {(_config.MovementMode == AIMovementMode.Full ? "full" : "positional only")}");
        return before != _config.MovementMode;
    }

    private static bool HandlePositional(string[] args)
    {
        if (args.Length < 2)
        {
            Echo("[BMRAI] Missing positional type.");
            return false;
        }

        Positional? positional = args[1].ToUpperInvariant() switch
        {
            "ANY" => Positional.Any,
            "FLANK" => Positional.Flank,
            "REAR" => Positional.Rear,
            "FRONT" => Positional.Front,
            _ => null
        };
        if (positional == null)
        {
            Echo($"[BMRAI] Unknown positional: {args[1]}");
            return false;
        }

        var before = _config.DesiredPositional;
        _config.DesiredPositional = positional.Value;
        Echo($"[BMRAI] Desired positional set to {_config.DesiredPositional}");
        return before != _config.DesiredPositional;
    }

    private int FindPartyMemberByName(string name)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var member = _ai.WorldState.Party[i];
            if (member != null && member.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }
}

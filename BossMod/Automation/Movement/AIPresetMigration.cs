using BossMod.Autorotation;
using BossMod.Autorotation.MiscAI;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod.AI;

static class AIPresetMigration
{
    public const string PresetField = "PresetName";
    private const string ModulePrefix = "BossMod.Autorotation.MiscAI.";
    private const string MovementOnly = """
        {
          "Name": "Movement Only",
          "Modules": {
            "BossMod.Autorotation.MiscAI.StayCloseToTarget": [],
            "BossMod.Autorotation.MiscAI.StayWithinLeylines": [],
            "BossMod.Autorotation.MiscAI.GoToPositional": [],
            "BossMod.Autorotation.MiscAI.StayCloseToPartyRole": [{ "Track": "range", "Option": "20" }],
            "BossMod.Autorotation.MiscAI.NormalMovement": [{ "Track": "Destination", "Option": "Pathfind" }]
          }
        }
        """;

    public static JsonNode Run(JsonNode node)
    {
        if (node["Values"] is not JsonObject values || !values.TryGetPropertyValue(PresetField, out var preset))
        {
            return node;
        }

        values.Remove(PresetField);
        if (Convert(preset?.GetValueKind() == JsonValueKind.String ? preset.GetValue<string>() : null) is { } converted)
        {
            foreach (var (name, value) in converted)
            {
                values[name] = value?.DeepClone();
            }
        }
        return node;
    }

    public static JsonObject? Convert(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            var converted = FindPreset(name.Trim()) is { } preset ? Convert(preset) : null;
            Service.Log(converted != null ? $"[AI] Moved the preset '{name}' into the automovement settings" : $"[AI] The preset '{name}' no longer exists, so there was nothing to move");
            return converted;
        }
        catch (Exception e)
        {
            ConfigRoot.LogError($"Could not move the preset '{name}' into the automovement settings: {e}");
            return null;
        }
    }

    internal static JsonObject Convert(JsonObject preset)
    {
        JsonObject values = new() { [nameof(AIConfig.PickTargets)] = true };
        JsonArray hotkeys = [];
        if (preset["Modules"] is JsonObject modules)
        {
            foreach (var (type, settings) in modules)
            {
                if (!type.StartsWith(ModulePrefix, StringComparison.Ordinal) || settings is not JsonArray entries)
                {
                    continue;
                }

                var module = type[ModulePrefix.Length..];
                foreach (var (field, value) in Enable(module))
                {
                    values[field] = value;
                }

                var paused = module == nameof(NormalMovement);
                foreach (var entry in entries)
                {
                    if (entry is not JsonObject setting)
                    {
                        continue;
                    }

                    var keys = Text(setting, "Mod");
                    var held = keys.Length > 0 && keys != nameof(AIModifierKeys.None);
                    paused &= held || Text(setting, "Track") != nameof(NormalMovement.Track.Destination);
                    foreach (var (field, value) in Map(module, Text(setting, "Track"), setting, held))
                    {
                        if (held)
                        {
                            hotkeys.Add(new JsonObject
                            {
                                [nameof(AIHotkeyOverride.Keys)] = keys,
                                [nameof(AIHotkeyOverride.Setting)] = field,
                                [nameof(AIHotkeyOverride.Value)] = value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString()
                            });
                        }
                        else
                        {
                            values[field] = value;
                        }
                    }
                }

                if (paused)
                {
                    values[nameof(AIConfig.ForbidMovement)] = true;
                }
            }
        }

        if (hotkeys.Count > 0)
        {
            values[nameof(AIConfig.HotkeyOverrides)] = hotkeys;
        }
        return values;
    }

    private static JsonObject? FindPreset(string name)
    {
        if (name.Equals("Movement Only", StringComparison.OrdinalIgnoreCase))
        {
            return JsonNode.Parse(MovementOnly)!.AsObject();
        }

        var file = Path.Combine(Service.PluginInterface.ConfigDirectory.FullName, "autorot", "presets.db.json");
        if (!File.Exists(file))
        {
            return null;
        }

        var root = JsonNode.Parse(File.ReadAllText(file), documentOptions: new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        if (root?["payload"] is JsonArray presets)
        {
            foreach (var preset in presets)
            {
                if (preset is JsonObject candidate && Text(candidate, "Name").Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }
        }
        return null;
    }

    private static (string Field, JsonNode Value)[] Enable(string module) => module switch
    {
        nameof(AutoTarget) => [(nameof(AIConfig.AutoTarget), true)],
        nameof(FateUtils) => [(nameof(AIConfig.FateHelper), true)],
        nameof(FollowSlot) => [(nameof(AIConfig.LooseFollow), true), (nameof(AIConfig.LooseFollowSlot), 0)],
        nameof(GoToPositional) => [(nameof(AIConfig.AlwaysGoToPositional), true)],
        nameof(NormalMovement) => [(nameof(AIConfig.OverridePlanDefaults), true), (nameof(AIConfig.CastHandling), nameof(AICastHandling.Leeway))],
        nameof(StayCloseToPartyRole) => [(nameof(AIConfig.StayNearRoleRange), 1f)],
        nameof(StayCloseToTarget) => [(nameof(AIConfig.StayNearTarget), true), (nameof(AIConfig.StayNearTargetRange), 1f)],
        nameof(StayWithinLeylines) => [(nameof(AIConfig.StayInLeylines), true)],
        _ => []
    };

    private static (string Field, JsonNode Value)[] Map(string module, string track, JsonObject setting, bool held)
    {
        var option = Text(setting, "Option");
        var enabled = option == "Enabled";
        return (module, track) switch
        {
            (nameof(AutoTarget), "General") => [(nameof(AIConfig.AutoTarget), option != nameof(AutoTarget.GeneralStrategy.Passive))],
            (nameof(AutoTarget), "Retarget") => [(nameof(AIConfig.Retarget), option)],
            (nameof(AutoTarget), "QuestBattle") => [(nameof(AIConfig.TargetQuestBattles), enabled)],
            (nameof(AutoTarget), "DD") => [(nameof(AIConfig.TargetDeepDungeons), enabled)],
            (nameof(AutoTarget), "EE") => [(nameof(AIConfig.TargetUnsynced), enabled)],
            (nameof(AutoTarget), "Hunt") => [(nameof(AIConfig.TargetHunts), enabled)],
            (nameof(AutoTarget), "FATE") => [(nameof(AIConfig.TargetFates), enabled)],
            (nameof(AutoTarget), "TreasureHunt") => [(nameof(AIConfig.TargetTreasureHunts), enabled)],
            (nameof(AutoTarget), "Everything") => [(nameof(AIConfig.TargetEverything), enabled)],
            (nameof(AutoTarget), "CollectFATE") => [(nameof(AIConfig.IgnorePassiveFateMobs), enabled)],
            (nameof(AutoTarget), "Treasure") => [(nameof(AIConfig.OpenTreasure), enabled)],
            (nameof(AutoTarget), "Zodiac") => [(nameof(AIConfig.TargetZodiac), enabled)],
            (nameof(AutoTarget), "Foray") => [(nameof(AIConfig.TargetForays), enabled)],
            (nameof(AutoTarget), "MaxTargets") => [(nameof(AIConfig.MaxPulledTargets), (int)Number(setting, "Value"))],

            (nameof(FateUtils), "Hand-in") => [(nameof(AIConfig.FateHandIn), enabled)],
            (nameof(FateUtils), "Collect") => [(nameof(AIConfig.FateCollect), enabled)],
            (nameof(FateUtils), "Sync") => [(nameof(AIConfig.FateSync), option)],
            (nameof(FateUtils), "Chocobo") => [(nameof(AIConfig.FateChocobo), enabled)],

            (nameof(FollowSlot), nameof(FollowSlot.Strategy.Master)) => [(nameof(AIConfig.LooseFollowSlot), Math.Max(0, (int)Number(setting, "Value")))],

            (nameof(GoToPositional), "Positional") => [(nameof(AIConfig.DesiredPositional), option)],
            (nameof(GoToPositional), "EdgeBuffer") => [(nameof(AIConfig.PositionalEdgeBuffer), option)],

            (nameof(StayCloseToPartyRole), "Role") => [(nameof(AIConfig.StayNearRole), option)],
            (nameof(StayCloseToPartyRole), "range") => [(nameof(AIConfig.StayNearRoleRange), Range(option))],
            (nameof(StayCloseToTarget), "range") => [(nameof(AIConfig.StayNearTargetRange), Range(option))],
            (nameof(StayWithinLeylines), "Goal") => [(nameof(AIConfig.StayInLeylines), enabled)],

            (nameof(NormalMovement), "Destination") => (option, held) switch
            {
                (nameof(NormalMovement.DestinationStrategy.None), _) => [(nameof(AIConfig.ForbidMovement), true)],
                (nameof(NormalMovement.DestinationStrategy.Explicit), false) => [(nameof(AIConfig.MoveToFixedSpot), true), (nameof(AIConfig.FixedSpot), Target(setting))],
                (nameof(NormalMovement.DestinationStrategy.Explicit), true) => [(nameof(AIConfig.ForbidMovement), false), (nameof(AIConfig.MoveToFixedSpot), true), (nameof(AIConfig.FixedSpot), Target(setting))],
                (_, true) => [(nameof(AIConfig.ForbidMovement), false), (nameof(AIConfig.MoveToFixedSpot), false)],
                _ => []
            },
            (nameof(NormalMovement), "Range") => [(nameof(AIConfig.UptimeRange), option), (nameof(AIConfig.UptimeRangeTarget), Target(setting))],
            (nameof(NormalMovement), "Cast") => [(nameof(AIConfig.CastHandling), option == nameof(NormalMovement.CastStrategy.Explicit) ? nameof(AICastHandling.Greedy) : option)],
            (nameof(NormalMovement), "SpecialModes") => [(nameof(AIConfig.IgnoreSpecialModes), option == nameof(NormalMovement.SpecialModesStrategy.Ignore))],
            (nameof(NormalMovement), "ForbiddenZoneCushion") => [(nameof(AIConfig.PreferredDistance), option switch { "Small" => 0.5f, "Medium" => 1.5f, "Large" => 3f, _ => 0f })],
            (nameof(NormalMovement), "DelayMovement") => [(nameof(AIConfig.MoveDelay), Delay(option))],
            (nameof(NormalMovement), "SeparateDodgeDelay") => [(nameof(AIConfig.SeparateDodgeDelay), enabled)],
            (nameof(NormalMovement), "DodgeDelayMovement") => [(nameof(AIConfig.DodgeDelay), Delay(option))],
            _ => []
        };
    }

    private static string Text(JsonObject node, string name) => node[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : "";

    private static double Number(JsonObject node, string name) => node[name] is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? value.GetValue<double>() : 0d;

    private static float Range(string option) => float.TryParse(option, NumberStyles.Float, CultureInfo.InvariantCulture, out var range) ? range : 1f;

    private static double Delay(string option) => option switch
    {
        "Short" => 0.5d,
        "Long" => 1d,
        _ => 0d
    };

    private static JsonObject Target(JsonObject setting) => new()
    {
        [nameof(AITarget.Target)] = Text(setting, "Target") is { Length: > 0 } target ? target : nameof(StrategyTarget.Automatic),
        [nameof(AITarget.Param)] = (int)Number(setting, "TargetParam"),
        [nameof(AITarget.Offset1)] = (float)Number(setting, "Offset1"),
        [nameof(AITarget.Offset2)] = (float)Number(setting, "Offset2")
    };
}

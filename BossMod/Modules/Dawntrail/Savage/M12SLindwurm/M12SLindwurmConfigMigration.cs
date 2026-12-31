using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod.Dawntrail.Savage.M12SLindwurm;

static class M12SLindwurmConfigMigration
{
    private const string FormerP2Config = "BossMod.Dawntrail.Savage.M12S2Lindwurm.M12S2LindwurmConfig";

    public static JsonNode Run(JsonNode node)
    {
        if (node["Values"] is JsonObject values)
        {
            KeepChosenStrats(values);
        }
        return node;
    }

    public static void MergePhases(JsonObject payload)
    {
        var key = typeof(M12SLindwurmConfig).FullName!;
        if (payload[key] is JsonObject current)
        {
            KeepChosenStrats(current);
        }
        if (!payload.TryRemoveNode(FormerP2Config, out var former) || former is not JsonObject values)
        {
            return;
        }

        KeepChosenStrats(values);
        var merged = (payload[key] ??= new JsonObject()).AsObject();
        foreach (var (name, value) in values)
        {
            if (!merged.ContainsKey(name))
            {
                merged[name] = value?.DeepClone();
            }
        }
    }

    private static void KeepChosenStrats(JsonObject values)
    {
        var enabled = values[nameof(M12SLindwurmConfig.UseWTFDIG)]?.GetValueKind() == JsonValueKind.True;
        if (!enabled)
        {
            values.Remove(nameof(M12SLindwurmConfig.UseWTFDIG));
        }

        Keep(nameof(M12SLindwurmConfig.Rep1Strategy), nameof(M12SLindwurmConfig.WTFDIGReplication1Strategy), nameof(M12SLindwurmConfig.Replication1Strategy.CloneRelative));
        Keep(nameof(M12SLindwurmConfig.Rep2Strategy), nameof(M12SLindwurmConfig.WTFDIGReplication2Strategy), nameof(Replication2Strategy.DN));

        void Keep(string from, string to, string unchanged)
        {
            if (values[from] is JsonValue value && value.TryGetValue(out string? chosen) && (enabled || chosen != unchanged) && !values.ContainsKey(to))
            {
                values[to] = chosen;
            }
        }
    }
}

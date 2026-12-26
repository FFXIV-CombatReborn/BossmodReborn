using System.Text.Json.Nodes;

namespace BossMod.Autorotation;

public static class PlanConverter
{
    public static readonly VersionedJSONSchema Schema = BuildSchema();

    private static VersionedJSONSchema BuildSchema()
    {
        var res = new VersionedJSONSchema();
        res.Converters.Add((j, _, _) => // v1: StandardWAR -> VeynVAR rename
        {
            Dictionary<string, string> moduleRenames = new() { ["BossMod.Autorotation.StandardWAR"] = "BossMod.Autorotation.VeynWAR" };
            RenameKeys(j!["Modules"]!.AsObject(), moduleRenames);

            return j;
        });
        return res;
    }

    private static void RenameKeys(JsonObject j, Dictionary<string, string> renames)
    {
        for (int i = 0, cnt = j.Count; i < cnt; ++i)
        {
            var (k, v) = j.GetAt(i);
            if (renames.TryGetValue(k, out var renamed))
            {
                j.RemoveAt(i);
                j.Insert(i, renamed, v);
            }
        }
    }
}

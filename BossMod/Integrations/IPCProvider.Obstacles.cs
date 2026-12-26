using BossMod.Pathfinding;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterObstacles(ObstacleMapManager obstacles)
    {
        Register("ObstacleMap.HasMap", (Vector3 position) => obstacles.Find(position).entry != null);
        Register("ObstacleMap.Generate", (Vector3 centerWorld, float radius, bool writeToFile) =>
            float.IsFinite(centerWorld.X + centerWorld.Y + centerWorld.Z) && float.IsFinite(radius) && radius > 0f && obstacles.GenerateMap(centerWorld, radius, writeToFile, false), true);
        Register("ObstacleMap.GetGenerationStatus", () => obstacles.GenerationStatus);
        Register("ObstacleMap.HasTempMap", obstacles.HasTempMap);
        Register("ObstacleMap.ClearTempMap", obstacles.ClearTempMap, true);
        Register("ObstacleMap.EvaluateTempMapQuality", () => obstacles.EvaluateTempMapQuality() is { } quality ? ToJson(quality) : null);
    }
}

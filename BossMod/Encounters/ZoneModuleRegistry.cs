using System.Collections.Frozen;

namespace BossMod;

// attribute for defining zone module's metadata; it is required by each module to be loaded
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ZoneModuleInfoAttribute(BossModuleInfo.Maturity maturity, uint cfcId, uint territoryID = 0) : Attribute
{
    public BossModuleInfo.Maturity Maturity => maturity;
    public uint CFCID => cfcId;
    public uint TerritoryID => territoryID;
}

public static class ZoneModuleRegistry
{
    public record class Info(Type ModuleType, ZoneModuleInfoAttribute Desc, Func<WorldState, ZoneModule> Factory);

    private static readonly FrozenDictionary<uint, Info> _modulesByCFC;

    static ZoneModuleRegistry()
    {
        Dictionary<uint, Info> byCFC = [];
        GeneratedRegistries.RegisterZoneModules(info =>
        {
            if (!byCFC.TryAdd(info.Desc.CFCID, info))
            {
                Service.Log($"[ZoneModuleRegistry] Two zone modules have same CFCID: {info.ModuleType.FullName} and {byCFC[info.Desc.CFCID].ModuleType.FullName}");
            }
        });
        _modulesByCFC = byCFC.ToFrozenDictionary();
    }

    public static IEnumerable<(uint CFCID, BossModuleInfo.Maturity Maturity)> RegisteredCFCs()
    {
        foreach (var (cfcId, info) in _modulesByCFC)
        {
            if (cfcId != 0)
            {
                yield return (cfcId, info.Desc.Maturity);
            }
        }
    }

    public static ZoneModule? CreateModule(WorldState ws, uint cfcId, BossModuleInfo.Maturity minMaturity) => cfcId != 0 && _modulesByCFC.TryGetValue(cfcId, out var info) && info.Desc.Maturity >= minMaturity && Integrity.Accept(info.ModuleType, info.Factory) ? info.Factory(ws) : null;
}

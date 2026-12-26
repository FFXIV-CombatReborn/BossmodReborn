namespace BossMod;

sealed partial class IPCProvider
{
    private sealed record class ModuleDescription(string Type, uint PrimaryActorOID, BossModuleInfo.Maturity Maturity, BossModuleInfo.Expansion Expansion, BossModuleInfo.Category Category,
        BossModuleInfo.GroupType GroupType, uint GroupID, uint NameID, int PlanLevel, string Contributors, bool Enabled, bool CanLoad);

    private sealed record class LoadedModule(string Type, uint PrimaryActorOID, ulong PrimaryActorID, string PrimaryActorName, bool InProgress, bool Active);

    private void RegisterModules(ZoneModuleManager zonemod)
    {
        Register("HasModuleByDataId", static (uint dataId) => BossModuleRegistry.FindByOID(dataId) != null);
        Register("HasActiveModule", () => _bossmod.ActiveModule?.StateMachine.ActiveState != null);
        Register("ActiveModuleName", () => _bossmod.ActiveModule?.PrimaryActor.Name);
        Register("ActiveModuleType", () => _bossmod.ActiveModule?.GetType().FullName);

        Register("Modules.GetLoaded", () =>
        {
            var modules = _bossmod.LoadedModules;
            List<LoadedModule> result = [with(modules.Count)];
            foreach (var m in modules)
            {
                var actor = m.PrimaryActor;
                result.Add(new(TypeName(m), actor.OID, actor.InstanceID, actor.Name, m.StateMachine.ActiveState != null, m == _bossmod.ActiveModule));
            }
            return ToJson(result);
        });
        Register("Modules.GetInfo", static (uint dataId) => BossModuleRegistry.FindByOID(dataId) is { } info ? ToJson(Describe(info)) : null);
        Register("Modules.GetForDuty", static (uint contentFinderCondition) =>
        {
            List<ModuleDescription> result = [];
            foreach (var info in BossModuleRegistry.OrderedModules)
            {
                if (contentFinderCondition != 0 && info.GroupID == contentFinderCondition && IsDutyGroup(info.GroupType))
                {
                    result.Add(Describe(info));
                }
            }
            return ToJson(result);
        });
        Register("Modules.GetAll", static () =>
        {
            var modules = BossModuleRegistry.OrderedModules;
            List<ModuleDescription> result = [with(modules.Length)];
            foreach (var info in modules)
            {
                result.Add(Describe(info));
            }
            return ToJson(result);
        });
        Register("Modules.IsEnabled", static (uint dataId) => BossModuleRegistry.FindByOID(dataId) != null && BossModuleManager.Config.IsModuleEnabled(dataId));
        Register("Modules.SetEnabled", static (uint dataId, bool enabled) =>
        {
            if (BossModuleRegistry.FindByOID(dataId) == null)
            {
                return false;
            }
            BossModuleManager.Config.SetModuleEnabled(dataId, enabled);
            return true;
        }, true);
        Register("Modules.ActiveZoneModuleType", () => zonemod.ActiveModule?.GetType().FullName);

        TrackModuleEvent("Modules.Loaded", _bossmod.ModuleLoaded);
        TrackModuleEvent("Modules.Unloaded", _bossmod.ModuleUnloaded);
        TrackModuleEvent("Modules.Activated", _bossmod.ModuleActivated);
        TrackModuleEvent("Modules.Deactivated", _bossmod.ModuleDeactivated);

        Register("Crucible.PreferredKinships", CruciblePreferredKinships.Json);
    }

    private void TrackModuleEvent(string name, Event<BossModule> source)
    {
        var send = Event<string, uint>(name);
        Track(source.Subscribe(m => send(TypeName(m), m.PrimaryActor.OID)));
    }

    private static string TypeName(BossModule module) => module.GetType().FullName ?? module.GetType().Name;

    private static ModuleDescription Describe(BossModuleRegistry.Info info)
    {
        var config = BossModuleManager.Config;
        var enabled = config.IsModuleEnabled(info.PrimaryActorOID);
        return new(info.ModuleType.FullName ?? info.ModuleType.Name, info.PrimaryActorOID, info.Maturity, info.Expansion, info.Category, info.GroupType, info.GroupID, info.NameID, info.PlanLevel,
            info.Contributors, enabled, enabled && info.Maturity >= config.MinMaturity);
    }

    private static bool IsDutyGroup(BossModuleInfo.GroupType type) => type is not (BossModuleInfo.GroupType.None or BossModuleInfo.GroupType.ForayFATE or BossModuleInfo.GroupType.Quest
        or BossModuleInfo.GroupType.Fate or BossModuleInfo.GroupType.Hunt or BossModuleInfo.GroupType.GoldSaucer);
}

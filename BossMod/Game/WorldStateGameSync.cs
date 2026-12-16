using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace BossMod;

// utility that updates a world state to correspond to game state
sealed partial class WorldStateGameSync : IDisposable
{
    private const int ObjectTableSize = 819; // should match CS; note that different ranges are used for different purposes - consider splitting?..
    private const uint InvalidEntityId = 0xE0000000;
    private const float Thousandth = 1e-3f;

    private readonly WorldState _ws;
    private readonly ActionManagerEx _amex;
    private readonly DateTime _startTime;
    private readonly long _startQPC;

    // list of actors that are present in the user's enemy list
    private readonly List<ulong> _playerEnmity = [];

    private readonly List<WorldState.Operation> _globalOps = [];
    private readonly Dictionary<ulong, List<WorldState.Operation>> _actorOps = [];
    private readonly Dictionary<ulong, Vector3> _lastCastPositions = []; // unfortunately, game only saves cast location for area-targeted spells
    private struct ActorVisibilityCache
    {
        public Vector3 PlayerPos;
        public Vector3 TargetPos;
        public Visibility Value;
        public long NextCheckMs;
    }

    private readonly Actor?[] _actorsByIndex = new Actor?[ObjectTableSize];
    private readonly ActorNameCacheEntry[] _actorNamesByIndex = new ActorNameCacheEntry[ObjectTableSize];
    private readonly ActorVisibilityCache[] _actorVisibilityCache = new ActorVisibilityCache[ObjectTableSize];

    private bool _needInventoryUpdate = true;
    private bool _hadBozjaHolster;

    private readonly Network.OpcodeMap _opcodeMap = new();
    private readonly Network.PacketInterceptor _interceptor = new();
    private readonly Network.PacketDecoderGame _decoder = new();

    private readonly ConfigListener<Pathfinding.DeveloperConfig> _netConfig;
    private readonly EventSubscriptions _subscriptions;

    private delegate void ProcessPacketActorCastDelegate(uint casterId, Network.ServerIPC.ActorCast* packet);

    private readonly Hook<ProcessPacketActorCastDelegate> _processPacketActorCastHook;

    private delegate void ProcessPacketEffectResultDelegate(uint targetID, byte* packet, byte replaying);
    private readonly Hook<ProcessPacketEffectResultDelegate> _processPacketEffectResultHook;
    private readonly Hook<ProcessPacketEffectResultDelegate> _processPacketEffectResultBasicHook;

    // FIXME: use the CS version instead of manually hooking once it's released
    private delegate void ProcessPacketActorControlDelegate(uint actorID, uint category, uint p1, uint p2, uint p3, uint p4, uint p5, uint p6, uint p7, uint p8, ulong targetID, byte replaying);
    private readonly Hook<ProcessPacketActorControlDelegate> _processPacketActorControlHook;

    private delegate void ProcessPacketNpcYellDelegate(Network.ServerIPC.NpcYell* packet);
    private readonly Hook<ProcessPacketNpcYellDelegate> _processPacketNpcYellHook;

    public delegate void ProcessMapEffectDelegate(void* self, uint index, ushort s1, ushort s2);
    private readonly Hook<ProcessMapEffectDelegate> _processMapEffectHook;

    private delegate void ProcessMapEffectNDelegate(ContentDirector* director, byte* packet);
    private readonly Hook<ProcessMapEffectNDelegate> _processMapEffect1Hook;
    private readonly Hook<ProcessMapEffectNDelegate> _processMapEffect2Hook;
    private readonly Hook<ProcessMapEffectNDelegate> _processMapEffect3Hook;

    private readonly Hook<EventFramework.Delegates.SetDirectorData>? _processLegacyMapEffectHook;

    private delegate void ProcessPacketRSVDataDelegate(byte* packet);
    private readonly Hook<ProcessPacketRSVDataDelegate> _processPacketRSVDataHook;

    private delegate void* ProcessSystemLogMessageDelegate(uint entityId, uint logMessageId, int* args, byte argCount);
    private readonly Hook<ProcessSystemLogMessageDelegate> _processSystemLogMessageHook;

    private delegate void* ProcessPacketFateInfoDelegate(ulong fateId, long startTimestamp, ulong durationSecs);
    private readonly Hook<ProcessPacketFateInfoDelegate> _processPacketFateInfoHook;

    private delegate void ProcessPacketFateTradeDelegate(void* a1, ulong a2);
    private readonly Hook<ProcessPacketFateTradeDelegate> _processPacketFateTradeHook;

    private readonly delegate* unmanaged<ContainerInterface*, float> _calculateMoveSpeedMulti;

    private delegate void InventoryAckDelegate(InventoryManager* mgr, uint a1, void* a2);
    private readonly Hook<InventoryAckDelegate> _inventoryAckHook;

    private delegate void ProcessPacketPlayActionTimelineSync(Network.ServerIPC.PlayActionTimelineSync* data);
    private readonly Hook<ProcessPacketPlayActionTimelineSync> _processPlayActionTimelineSyncHook;

    private readonly Hook<ActionManager.Delegates.GetActionInRangeOrLoS>? _getActionInRangeOrLoSHook;

    public unsafe WorldStateGameSync(WorldState ws, ActionManagerEx amex)
    {
        _ws = ws;
        _amex = amex;
        _startTime = DateTime.Now;
        _startQPC = Framework.Instance()->PerformanceCounterValue;
        _interceptor.ServerIPCReceived += ServerIPCReceived;
        _interceptor.ClientIPCSent += ClientIPCSent;

        _netConfig = Service.Config.GetAndSubscribe<Pathfinding.DeveloperConfig>(config =>
        {
            _interceptor.ActiveRecv = config.RecordServerPackets || config.DumpServerPackets;
            _interceptor.ActiveSend = config.DumpClientPackets;
        });
        _subscriptions = new
        (
            amex.ActionRequestExecuted.Subscribe(OnActionRequested),
            amex.ActionEffectReceived.Subscribe(OnActionEffect)
        );

        _processPacketActorCastHook = Service.Hook.HookFromSignature<ProcessPacketActorCastDelegate>("40 53 57 48 81 EC ?? ?? ?? ?? 48 8B FA 8B D1", ProcessPacketActorCastDetour);
        _processPacketActorCastHook.Enable();
        Service.Log($"[WSG] ProcessPacketActorCast address = 0x{_processPacketActorCastHook.Address:X}");

        _processPacketEffectResultHook = Service.Hook.HookFromSignature<ProcessPacketEffectResultDelegate>("48 8B C4 44 88 40 18 89 48 08", ProcessPacketEffectResultDetour);
        _processPacketEffectResultHook.Enable();
        Service.Log($"[WSG] ProcessPacketEffectResult address = 0x{_processPacketEffectResultHook.Address:X}");

        _processPacketEffectResultBasicHook = Service.Hook.HookFromSignature<ProcessPacketEffectResultDelegate>("40 53 41 54 41 55 48 83 EC 40 83 3D ?? ?? ?? ?? ??", ProcessPacketEffectResultBasicDetour);
        _processPacketEffectResultBasicHook.Enable();
        Service.Log($"[WSG] ProcessPacketEffectResultBasic address = 0x{_processPacketEffectResultBasicHook.Address:X}");

        _processPacketActorControlHook = Service.Hook.HookFromSignature<ProcessPacketActorControlDelegate>("E8 ?? ?? ?? ?? 0F B7 0B 83 E9 64", ProcessPacketActorControlDetour);
        _processPacketActorControlHook.Enable();
        Service.Log($"[WSG] ProcessPacketActorControl address = 0x{_processPacketActorControlHook.Address:X}");

        // alt sig - impl: "45 33 D2 48 8D 41 48"
        _processPacketNpcYellHook = Service.Hook.HookFromSignature<ProcessPacketNpcYellDelegate>("48 83 EC 68 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 ?? 0F 10 41 10", ProcessPacketNpcYellDetour);
        _processPacketNpcYellHook.Enable();
        Service.Log($"[WSG] ProcessPacketNpcYell address = 0x{_processPacketNpcYellHook.Address:X}");

        _processMapEffectHook = Service.Hook.HookFromSignature<ProcessMapEffectDelegate>("48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 8B FA 41 0F B7 E8", ProcessMapEffectDetour);
        _processMapEffectHook.Enable();
        Service.Log($"[WSG] ProcessMapEffect address = 0x{_processMapEffectHook.Address:X}");

        var mapEffectAddrs = Service.SigScanner.ScanAllText("40 55 41 57 48 83 EC ?? 48 83 B9");
        if (mapEffectAddrs.Length != 3)
        {
            throw new InvalidOperationException($"expected 3 matches for multi-MapEffect handlers, but got {mapEffectAddrs.Length}");
        }

        _processMapEffect1Hook = Service.Hook.HookFromAddress<ProcessMapEffectNDelegate>(mapEffectAddrs[0], ProcessMapEffect1Detour);
        _processMapEffect1Hook.Enable();
        _processMapEffect2Hook = Service.Hook.HookFromAddress<ProcessMapEffectNDelegate>(mapEffectAddrs[1], ProcessMapEffect2Detour);
        _processMapEffect2Hook.Enable();
        _processMapEffect3Hook = Service.Hook.HookFromAddress<ProcessMapEffectNDelegate>(mapEffectAddrs[2], ProcessMapEffect3Detour);
        _processMapEffect3Hook.Enable();
        Service.Log($"[WSG] ProcessMapEffectN addresses = 0x{_processMapEffect1Hook.Address:X}, 0x{_processMapEffect2Hook.Address:X}, 0x{_processMapEffect3Hook.Address:X}");

        _processPacketRSVDataHook = Service.Hook.HookFromSignature<ProcessPacketRSVDataDelegate>("44 8B 09 4C 8D 41 34", ProcessPacketRSVDataDetour);
        _processPacketRSVDataHook.Enable();
        Service.Log($"[WSG] ProcessPacketRSVData address = 0x{_processPacketRSVDataHook.Address:X}");

        _processSystemLogMessageHook = Service.Hook.HookFromSignature<ProcessSystemLogMessageDelegate>("E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 0F B6 47 28", ProcessSystemLogMessageDetour);
        _processSystemLogMessageHook.Enable();
        Service.Log($"[WSG] ProcessSystemLogMessage address = 0x{_processSystemLogMessageHook.Address:X}");

        _processPacketFateInfoHook = Service.Hook.HookFromSignature<ProcessPacketFateInfoDelegate>("E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 0F B7 4F 10 48 8D 57 12 41 B8", ProcessPacketFateInfoDetour);
        _processPacketFateInfoHook.Enable();
        Service.Log($"[WSG] ProcessPacketFateInfo address = 0x{_processPacketFateInfoHook.Address:X}");

        _processPacketFateTradeHook = Service.Hook.HookFromSignature<ProcessPacketFateTradeDelegate>("48 89 5C 24 ?? 57 48 83 EC 20 48 8B DA 0F B7 F9", ProcessPacketFateTradeDetour);
        _processPacketFateTradeHook.Enable();
        Service.Log($"[WSG] ProcessPacketFateTrade address = 0x{_processPacketFateTradeHook.Address:X}");

        _calculateMoveSpeedMulti = (delegate* unmanaged<ContainerInterface*, float>)Service.SigScanner.ScanText("E8 ?? ?? ?? ?? 44 0F 28 D8 45 0F 57 D2");
        Service.Log($"[WSG] CalculateMovementSpeedMultiplier address = 0x{(nint)_calculateMoveSpeedMulti:X}");

        var legacyMapEffectAddr = EventFramework.Addresses.SetDirectorData.Value;
        if (legacyMapEffectAddr != 0)
        {
            _processLegacyMapEffectHook = Service.Hook.HookFromAddress<EventFramework.Delegates.SetDirectorData>(legacyMapEffectAddr, ProcessLegacyMapEffectDetour);
            _processLegacyMapEffectHook.Enable();
            Service.Log($"[WSG] LegacyMapEffect address = {_processLegacyMapEffectHook.Address:X}");
        }
        else
        {
            Service.Log("[WSG] LegacyMapEffect address is null — hook skipped (CS may need updating for this client)");
        }

        _inventoryAckHook = Service.Hook.HookFromSignature<InventoryAckDelegate>("48 89 5C 24 ?? 57 48 83 EC 30 48 8B 05 ?? ?? ?? ?? 48 8B D9 41 0F B6 50 ??", InventoryAckDetour);
        _inventoryAckHook.Enable();
        Service.Log($"[WSG] InventoryAck address = {_inventoryAckHook.Address:X}");

        _processPlayActionTimelineSyncHook = Service.Hook.HookFromSignature<ProcessPacketPlayActionTimelineSync>("48 8B D1 48 8D 0D ?? ?? ?? ?? E9 ?? ?? ?? ?? CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC 40 53 56", ProcessPlayActionTimelineSyncDetour);
        _processPlayActionTimelineSyncHook.Enable();
        Service.Log($"[WSG] ProcessPlayActionTimelineSync address = {_processPlayActionTimelineSyncHook.Address:X}");

        var getActionInRangeOrLoSAddr = (nint)ActionManager.MemberFunctionPointers.GetActionInRangeOrLoS;
        if (getActionInRangeOrLoSAddr != 0)
        {
            _getActionInRangeOrLoSHook = Service.Hook.HookFromAddress<ActionManager.Delegates.GetActionInRangeOrLoS>(getActionInRangeOrLoSAddr, GetActionInRangeOrLoSDetour);
            _getActionInRangeOrLoSHook.Enable();
            Service.Log($"[WSG] GetActionInRangeOrLoS address = 0x{_getActionInRangeOrLoSHook.Address:X}");
        }
        else
        {
            Service.Log("[WSG] GetActionInRangeOrLoS address is null — hook skipped (CS may need updating for this client)");
        }
    }

    public void Dispose()
    {
        _processPlayActionTimelineSyncHook.Dispose();
        _inventoryAckHook.Dispose();
        _processLegacyMapEffectHook?.Dispose();
        _processMapEffect1Hook.Dispose();
        _processMapEffect2Hook.Dispose();
        _processMapEffect3Hook.Dispose();
        _processPacketActorCastHook.Dispose();
        _processPacketEffectResultBasicHook.Dispose();
        _processPacketEffectResultHook.Dispose();
        _processPacketActorControlHook.Dispose();
        _processPacketNpcYellHook.Dispose();
        _processMapEffectHook.Dispose();
        _processPacketRSVDataHook.Dispose();
        _processSystemLogMessageHook.Dispose();
        _processPacketFateTradeHook.Dispose();
        _processPacketFateInfoHook.Dispose();
        _getActionInRangeOrLoSHook?.Dispose();
        _subscriptions.Dispose();
        _netConfig.Dispose();
        _interceptor.Dispose();
    }

    public unsafe void Update(TimeSpan prevFramePerf)
    {
        var fwk = Framework.Instance();
        _ws.Execute(new WorldState.OpFrameStart
        (
            new(
                _startTime.AddSeconds((double)(fwk->PerformanceCounterValue - _startQPC) / _ws.QPF),
                (ulong)fwk->PerformanceCounterValue,
                fwk->FrameCounter,
                fwk->RealFrameDeltaTime,
                fwk->FrameDeltaTime,
                fwk->GameSpeedMultiplier
            ),
            prevFramePerf,
            GaugeData(),
            Camera.Instance?.CameraAzimuth.Radians() ?? default
        ));
        if (_ws.CurrentZone != Service.ClientState.TerritoryType || _ws.CurrentCFCID != GameMain.Instance()->CurrentContentFinderConditionId)
        {
            _ws.Execute(new WorldState.OpZoneChange((ushort)Service.ClientState.TerritoryType, GameMain.Instance()->CurrentContentFinderConditionId));
            Array.Clear(_actorVisibilityCache);
            _lastCastPositions.Clear();
        }

        var isPVP = GameMain.IsInPvPArea();
        if (_ws.IsPvPArea != isPVP)
        {
            _ws.Execute(new WorldState.OpPvPArea(isPVP));
        }

        var scramble = Network.IDScramble.Get();
        if (_ws.Network.IDScramble != scramble)
        {
            _ws.Execute(new NetworkState.OpIDScramble(scramble));
        }

        var count = _globalOps.Count;
        for (var i = 0; i < count; ++i)
        {
            _ws.Execute(_globalOps[i]);
        }
        _globalOps.Clear();

        _playerEnmity.Clear();
        var uiState = UIState.Instance();
        ref var haters = ref uiState->Hater;
        var countHaters = haters.HaterCount;
        for (var i = 0; i < countHaters; ++i)
        {
            _playerEnmity.Add(haters.Haters[i].EntityId);
        }

        UpdateWaymarks();
        UpdateActors();
        UpdateParty();
        UpdateClient();
        UpdateDeepDungeon();
    }
}

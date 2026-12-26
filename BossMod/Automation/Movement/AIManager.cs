using BossMod.Autorotation;

namespace BossMod.AI;

sealed class AIManager : IDisposable
{
    public static AIManager? Instance;
    public readonly WorldState WorldState;
    public readonly AIController Controller;
    private readonly AIHints _hints;
    private readonly BossModuleManager _bossmods;
    private readonly AutomovementHost _host;
    private readonly AICommands _commands;
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIManagementWindow _wndAI;
    private readonly AISettings _settings = new();
    private readonly AutomovementModules _modules;
    private readonly ActionManagerEx _amex;
    private readonly MovementOverride _movement;
    public int MasterSlot = PartyState.PlayerSlot; // non-zero means corresponding player is master
    public AIBehaviour? Beh;

    public float ForceMovementIn => Beh?.ForceMovementIn ?? float.MaxValue;

    public AIManager(WorldState ws, AIHints hints, BossModuleManager bossmods, PlanManager planner, ActionManagerEx amex, MovementOverride movement)
    {
        Instance = this;
        WorldState = ws;
        _hints = hints;
        _bossmods = bossmods;
        _amex = amex;
        _movement = movement;
        _wndAI = new AIManagementWindow(this);
        _host = new(ws, hints, bossmods, () => Beh != null && (_modules?.WantsLoSFix ?? false));
        _modules = new(_host, planner, _settings);
        Controller = new(ws, amex, movement);
        _commands = new(this);
    }

    public void Dispose()
    {
        SwitchToIdle();
        _modules.Dispose();
        _settings.Dispose();
        _host.Dispose();
        _wndAI.Dispose();
        _commands.Dispose();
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
        ModuleMovement movement = default;
        _settings.Update();
        var config = _settings.Current;
        if (player != null && master != null && !WorldState.Party.Members[PartyState.PlayerSlot].InCutscene)
        {
            var allowTargeting = config.AllowActions && !Beh.AfkMode && !(config.ForbidAIMovementMounted && player.MountId != default);
            movement = _modules.Execute(allowTargeting, _amex.AnimationLockDelayEstimate, _movement.IsMoving());
            Beh.Execute(player, master, movement);
        }
        else
        {
            Controller.Clear();
        }

        Controller.Update(player, _hints, WorldState.CurrentTime, movement.Cast, movement.CastExpireIn);
    }

    public void SwitchToIdle()
    {
        Beh?.Dispose();
        Beh = null;
        MasterSlot = PartyState.PlayerSlot;
        _modules.Clear();
        Controller.Clear();
        _wndAI.UpdateTitle();
    }

    public void SwitchToFollow(int masterSlot)
    {
        SwitchToIdle();
        MasterSlot = WorldState.Party[masterSlot]?.Name == null ? 0 : masterSlot;
        Beh = new AIBehaviour(Controller, WorldState, _hints, _bossmods, _settings);
        _wndAI.UpdateTitle();
    }
}

using BossMod.Autorotation;

namespace BossMod.AI;

sealed class AIManager : IDisposable
{
    public static AIManager? Instance;
    public readonly PresetDatabase Presets;
    public readonly WorldState WorldState;
    public readonly AIController Controller;
    private readonly AIHints _hints;
    private readonly BossModuleManager _bossmods;
    private readonly AutomovementHost _host;
    private readonly AICommands _commands;
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIManagementWindow _wndAI;
    private readonly AIPresetModules _presetModules;
    private readonly ActionManagerEx _amex;
    private readonly MovementOverride _movement;
    private readonly EventSubscription _presetModified;
    private bool _enabledByPreset;
    public int MasterSlot = PartyState.PlayerSlot; // non-zero means corresponding player is master
    public AIBehaviour? Beh;
    public Preset? Preset { get; private set; }

    public float ForceMovementIn => Beh?.ForceMovementIn ?? float.MaxValue;
    public string GetAIPreset => Preset?.Name ?? string.Empty;

    public AIManager(WorldState ws, AIHints hints, BossModuleManager bossmods, PresetDatabase presets, PlanManager planner, ActionManagerEx amex, MovementOverride movement)
    {
        Instance = this;
        WorldState = ws;
        Presets = presets;
        _hints = hints;
        _bossmods = bossmods;
        _amex = amex;
        _movement = movement;
        _wndAI = new AIManagementWindow(this);
        _host = new(ws, hints, bossmods, () => Beh != null && (_presetModules?.WantsLoSFix ?? false));
        _presetModules = new(_host, planner);
        Controller = new(ws, amex, movement);
        Preset = FindPreset(_config.PresetName);
        _presetModified = presets.PresetModified.Subscribe(OnPresetModified);
        _commands = new(this);
    }

    public void SetAIPreset(Preset? p) => SetPreset(p, false);

    public void SetPreset(Preset? p, bool toggleAutomovement)
    {
        Preset = p;
        _config.PresetName = p?.Name;
        if (!toggleAutomovement)
        {
            return;
        }

        if (p != null && Beh == null)
        {
            SwitchToFollow(_config.FollowSlot);
            _enabledByPreset = true;
        }
        else if (p == null && _enabledByPreset && Beh != null)
        {
            SwitchToIdle();
        }
    }

    public Preset? FindPreset(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmed = name.Trim();
        var allpresets = Presets.AllPresets;
        var count = allpresets.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = allpresets[i];
            if (p.Name.Trim().Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }
        }
        return null;
    }

    private void OnPresetModified(Preset? prev, Preset? curr)
    {
        if (prev != null && prev == Preset)
        {
            Preset = curr;
            _config.PresetName = curr?.Name;
        }
    }

    public void Dispose()
    {
        SwitchToIdle();
        _presetModified.Dispose();
        _presetModules.Dispose();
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
        PresetMovement movement = default;
        if (player != null && master != null && !WorldState.Party.Members[PartyState.PlayerSlot].InCutscene)
        {
            var allowTargeting = _config.AllowActions && !Beh.AfkMode && !(_config.ForbidAIMovementMounted && player.MountId != default);
            movement = _presetModules.Execute(Preset, allowTargeting, _amex.AnimationLockDelayEstimate, _movement.IsMoving());
            Beh.Execute(player, master, Preset != null, movement);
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
        _enabledByPreset = false;
        _presetModules.Clear();
        Controller.Clear();
        _wndAI.UpdateTitle();
    }

    public void SwitchToFollow(int masterSlot)
    {
        SwitchToIdle();
        MasterSlot = WorldState.Party[masterSlot]?.Name == null ? 0 : masterSlot;
        Beh = new AIBehaviour(Controller, WorldState, _hints, _bossmods);
        _wndAI.UpdateTitle();
    }
}

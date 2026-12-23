namespace BossMod;

// manager that handles automatic party role assignment when entering duties
public sealed class PartyRolesManager : IDisposable
{
    private readonly WorldState _ws;
    private readonly PartyRolesConfig _config;
    private readonly EventSubscriptions _subscriptions;
    private ushort _lastZone;
    private ushort _lastCFC;
    private bool _pendingAutoAssign;
    private DateTime _autoAssignDeadline;
    private DateTime _lateJoinDeadline;
    private readonly Dictionary<ulong, PartyRolesConfig.Assignment> _assigned = [];
    private readonly Dictionary<ulong, PartyRolesConfig.Assignment> _manual = [];

    public PartyRolesManager(WorldState ws)
    {
        _ws = ws;
        _config = Service.Config.Get<PartyRolesConfig>();
        _lastZone = ws.CurrentZone;
        _lastCFC = ws.CurrentCFCID;

        _subscriptions = new(
            ws.CurrentZoneChanged.Subscribe(OnZoneChanged)
        );
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
    }

    public void Update()
    {
        if (!_pendingAutoAssign && _lateJoinDeadline == default)
        {
            return;
        }

        if (!_config.AutoAssignOnDutyEnter)
        {
            Cancel();
            return;
        }

        if (_ws.Party.Player() == null)
        {
            return;
        }

        if (!_pendingAutoAssign)
        {
            if (_ws.CurrentTime >= _lateJoinDeadline)
            {
                _lateJoinDeadline = default;
            }
            else if (HaveLateMember())
            {
                Service.Log($"[PartyRoles] Party member loaded late, updating roles");
                AssignRoles();
            }
            return;
        }

        if (_autoAssignDeadline == default)
        {
            _autoAssignDeadline = _ws.CurrentTime.AddSeconds(5d);
        }

        // check if we've exceeded the deadline
        if (_ws.CurrentTime >= _autoAssignDeadline)
        {
            Service.Log($"[PartyRoles] Auto-assign timeout reached, assigning with current party state");
            FinishPending();
            return;
        }

        // check if all party members have valid actors
        var allValid = true;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            ref var m = ref _ws.Party.Members[i];
            if (m.IsValid() && m.ContentId != default)
            {
                var actor = _ws.Party[i];
                if (actor == null)
                {
                    allValid = false;
                    break;
                }
            }
        }

        if (allValid)
        {
            Service.Log($"[PartyRoles] All party members valid, auto-assigning roles");
            FinishPending();
        }
    }

    private void Cancel()
    {
        _pendingAutoAssign = false;
        _lateJoinDeadline = default;
        _assigned.Clear();
        _manual.Clear();
    }

    private void FinishPending()
    {
        _pendingAutoAssign = false;
        _lateJoinDeadline = _ws.CurrentTime.AddSeconds(60d);
        AssignRoles();
    }

    private bool HaveLateMember()
    {
        var found = false;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var contentId = _ws.Party.Members[i].ContentId;
            if (contentId == default)
            {
                continue;
            }

            var known = _assigned.ContainsKey(contentId);
            var loaded = _ws.Party[i] != null;
            if (known && !loaded)
            {
                return false;
            }
            found |= !known && loaded;
        }
        return found;
    }

    private void AssignRoles()
    {
        foreach (var (contentId, role) in _assigned)
        {
            if (_config[contentId] != role)
            {
                _manual[contentId] = _config[contentId];
            }
        }

        _config.AutoAssignRoles(_ws.Party);

        var restored = false;
        foreach (var (contentId, role) in _manual)
        {
            var automatic = _config[contentId];
            if (automatic == role || !IsLoaded(contentId))
            {
                continue;
            }

            for (var i = 0; i < PartyState.MaxPartySize && role != PartyRolesConfig.Assignment.Unassigned; ++i)
            {
                var other = _ws.Party.Members[i].ContentId;
                if (other != default && other != contentId && _config[other] == role)
                {
                    _config.Assignments[other] = automatic;
                }
            }
            _config.Assignments[contentId] = role;
            restored = true;
        }
        if (restored)
        {
            _config.Modified.Fire();
        }

        _assigned.Clear();
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var contentId = _ws.Party.Members[i].ContentId;
            if (contentId != default && _ws.Party[i] != null)
            {
                _assigned[contentId] = _config[contentId];
            }
        }
    }

    private bool IsLoaded(ulong contentId)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (_ws.Party.Members[i].ContentId == contentId && _ws.Party[i] != null)
            {
                return true;
            }
        }
        return false;
    }

    private void OnZoneChanged(WorldState.OpZoneChange op)
    {
        if (op.CFCID == 0)
        {
            Cancel();
        }
        else if (_config.AutoAssignOnDutyEnter && _lastCFC != op.CFCID && _lastZone != 0)
        {
            Service.Log($"[PartyRoles] Entering duty, scheduling auto-assign roles");
            Cancel();
            _pendingAutoAssign = true;
            _autoAssignDeadline = default;
        }

        _lastZone = op.Zone;
        _lastCFC = op.CFCID;
    }
}

namespace BossMod.Endwalker.Ultimate.DSW2;

// Track from Wroth's cast, before debuffs and signs arrive. Keep original slots
// after a death; only move an unpaired survivor to replace a lost stack partner.
sealed class P6WrothAssignments(BossModule module) : BossComponent(module)
{
    private readonly DSW2Config _config = Service.Config.Get<DSW2Config>();
    private readonly Dictionary<ulong, int> _kinds = [];
    private readonly Dictionary<ulong, int> _priority = [];
    private readonly Dictionary<ulong, int> _slots = [];
    private readonly Dictionary<ulong, int> _markedSlots = [];
    private readonly HashSet<ulong> _wasDead = [];
    private readonly ulong[] _initialSigns = InitialSigns(module.WorldState.Waymarks);
    private readonly List<Actor> _stacks = new(2);
    private readonly List<Actor> _free = new(2);
    private readonly HashSet<ulong> _occupied = [];
    private bool _ready, _freshSigns;
    public bool Recovery { get; private set; }
    public bool MissingRoles { get; private set; }
    public bool IncompleteSigns { get; private set; }

    public int Slot(Actor actor) => _slots.GetValueOrDefault(actor.InstanceID, -1);

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SpreadingFlames)
            _kinds[actor.InstanceID] = 1;
        else if (status.ID == (uint)SID.EntangledFlames)
            _kinds[actor.InstanceID] = 2;
    }

    public override void Update()
    {
        if (!_config.P6WrothNaurAssignments)
            return;

        var ordered = Raid.WithoutSlot(true, true, true);
        foreach (var (slot, rank) in _config.P6WrothPriority.Resolve(Raid))
            if (Raid[slot] is { } actor)
                _priority[actor.InstanceID] = rank;
        foreach (var p in ordered)
        {
            if (!_priority.ContainsKey(p.InstanceID))
            {
                MissingRoles = true;
                return;
            }
        }
        MissingRoles = false;

        var hadDeaths = false;
        foreach (var p in ordered)
        {
            if (p.IsDead)
                _wasDead.Add(p.InstanceID);
            hadDeaths |= _wasDead.Contains(p.InstanceID);
        }
        if (!_ready)
        {
            var spreads = 0;
            var stacks = 0;
            foreach (var kind in _kinds.Values)
            {
                if (kind == 1)
                    ++spreads;
                else if (kind == 2)
                    ++stacks;
            }
            _ready = spreads == 4 && stacks == 2;
        }
        // Incomplete data is still usable at the final cast, but label recovery.
        if (!_ready && _kinds.Count == 0)
            return;
        Recovery = !_ready || ordered.Length != 8 || hadDeaths;
        SortByPriority(ordered);
        AssignSlots(ordered);

        IncompleteSigns = false;
        if (_config.P6WrothRespectSigns)
        {
            var signs = WorldState.Waymarks;
            for (var i = 0; !_freshSigns && i < _initialSigns.Length; ++i)
            {
                var id = signs[(Sign)i];
                _freshSigns = id != 0 && id != _initialSigns[i];
            }
            if (_freshSigns)
                ApplySigns(signs, ordered);
            foreach (var (id, slot) in _markedSlots)
                _slots[id] = slot;
        }

        RecoverStacks(ordered);
    }

    private void SortByPriority(Actor[] party)
    {
        // Keep party order for equal priorities.
        for (var i = 1; i < party.Length; ++i)
        {
            var actor = party[i];
            var rank = _priority[actor.InstanceID];
            var j = i;
            while (j > 0 && _priority[party[j - 1].InstanceID] > rank)
            {
                party[j] = party[j - 1];
                --j;
            }
            party[j] = actor;
        }
    }

    private void AssignSlots(Actor[] ordered)
    {
        _slots.Clear();
        var spread = 0;
        var stack = 4;
        var partner = 4;
        foreach (var p in ordered)
        {
            switch (_kinds.GetValueOrDefault(p.InstanceID))
            {
                case 1 when spread < 4:
                    _slots[p.InstanceID] = spread++;
                    break;
                case 2 when stack < 6:
                    _slots[p.InstanceID] = stack++;
                    break;
                case 0 when partner < 6:
                    _slots[p.InstanceID] = partner++;
                    break;
            }
        }
    }

    private void RecoverStacks(Actor[] ordered)
    {
        _stacks.Clear();
        _free.Clear();
        _occupied.Clear();
        foreach (var p in ordered)
        {
            if (p.IsDead)
                continue;
            var kind = _kinds.GetValueOrDefault(p.InstanceID);
            if (p.FindStatus(SID.EntangledFlames) != null)
            {
                if (kind == 2)
                    _stacks.Add(p);
            }
            else if ((kind == 0 || _wasDead.Contains(p.InstanceID)) && p.FindStatus(SID.SpreadingFlames) == null)
                _free.Add(p);
        }

        // Reserve both surviving pairs before filling either missing slot.
        foreach (var stack in _stacks)
            if (Partner(stack) is { } partner)
                _occupied.Add(partner.InstanceID);
        foreach (var stack in _stacks)
        {
            if (Partner(stack) != null)
                continue;
            foreach (var replacement in _free)
            {
                if (!_occupied.Add(replacement.InstanceID))
                    continue;
                _slots[replacement.InstanceID] = Slot(stack);
                break;
            }
        }
    }

    private Actor? Partner(Actor stack)
    {
        foreach (var p in _free)
            if (Slot(p) == Slot(stack))
                return p;
        return null;
    }

    private static ulong[] InitialSigns(WaymarkState signs)
    {
        var initial = new ulong[(int)Sign.Ignore2 + 1];
        for (var i = 0; i < initial.Length; ++i)
            initial[i] = signs[(Sign)i];
        return initial;
    }

    private void ApplySigns(WaymarkState signs, Actor[] ordered)
    {
        // A player with conflicting supported signs falls back to role priority.
        ulong Mark(Sign sign)
        {
            var id = signs[sign];
            if (id == 0)
                return 0;
            ReadOnlySpan<Sign> supported = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Bind1, Sign.Bind2, Sign.Ignore1, Sign.Ignore2];
            foreach (var other in supported)
                if (other != sign && signs[other] == id)
                    return 0;
            foreach (var p in ordered)
                if (p.InstanceID == id)
                    return id;
            return 0;
        }

        Span<ulong> marked = [0, 0, 0, 0];
        var hasMarkedSpread = false;
        for (var i = 0; i < marked.Length; ++i)
        {
            var id = Mark((Sign)i);
            if (id != 0 && _kinds.GetValueOrDefault(id) == 1)
            {
                _slots[id] = i;
                marked[i] = id;
                hasMarkedSpread = true;
            }
        }
        if (hasMarkedSpread)
        {
            var next = 0;
            foreach (var p in ordered)
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    continue;
                if (!marked.Contains(p.InstanceID))
                {
                    while (next < marked.Length && marked[next] != 0)
                        ++next;
                    if (next < marked.Length)
                        _slots[p.InstanceID] = next++;
                }
                _markedSlots[p.InstanceID] = Slot(p);
            }
        }

        var b1 = Mark(Sign.Bind1);
        var b2 = Mark(Sign.Bind2);
        var s1 = Mark(Sign.Ignore1);
        var s2 = Mark(Sign.Ignore2);
        bool Same(ulong a, ulong b) => a != 0 && b != 0 && _kinds.GetValueOrDefault(a) == _kinds.GetValueOrDefault(b);
        bool Pair(ulong a, ulong b) => a != 0 && b != 0 && _kinds.GetValueOrDefault(a) + _kinds.GetValueOrDefault(b) == 2 && !Same(a, b);
        var assigned = true;
        if (Same(b1, b2) && Pair(b1, s1) && Pair(b2, s2))
        {
            _slots[b1] = _slots[s1] = 5;
            _slots[b2] = _slots[s2] = 4;
        }
        else if (Same(b1, s1) && Pair(b1, b2) && Pair(s1, s2))
        {
            _slots[b1] = _slots[b2] = 5;
            _slots[s1] = _slots[s2] = 4;
        }
        else if (Pair(b1, s1) && b2 == 0 && s2 == 0)
        {
            foreach (var p in ordered)
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    _slots[p.InstanceID] = 4;
            _slots[b1] = _slots[s1] = 5;
        }
        else if ((Same(b1, b2) && s1 == 0 && s2 == 0 && _kinds.GetValueOrDefault(b1) != 1)
            || (Same(s1, s2) && b1 == 0 && b2 == 0 && _kinds.GetValueOrDefault(s1) != 1))
        {
            _slots[b1 != 0 ? b1 : s1] = 5;
            _slots[b2 != 0 ? b2 : s2] = 4;
        }
        else
        {
            assigned = false;
            IncompleteSigns = signs[Sign.Bind1] != 0 || signs[Sign.Bind2] != 0 || signs[Sign.Ignore1] != 0 || signs[Sign.Ignore2] != 0;
        }
        if (assigned)
            foreach (var p in ordered)
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    _markedSlots[p.InstanceID] = Slot(p);
    }
}

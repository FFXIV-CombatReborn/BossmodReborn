namespace BossMod.Endwalker.Ultimate.DSW2;

// Track from Wroth's cast, before debuffs and signs arrive. Keep original slots
// after a death; only move an unpaired survivor to replace a lost stack partner.
sealed class P6WrothAssignments(BossModule module) : BossComponent(module)
{
    private static readonly int[] SupportedSigns = [0, 1, 2, 3, 5, 6, 8, 9];
    private static readonly int[] PairSigns = [5, 6, 8, 9];
    private static readonly int[] KindOrder = [1, 2, 0];

    private readonly DSW2Config _config = Service.Config.Get<DSW2Config>();
    private readonly Dictionary<ulong, int> _kinds = [];
    private readonly Dictionary<ulong, int> _priority = [];
    private readonly Dictionary<ulong, int> _slots = [];
    private readonly Dictionary<ulong, int> _markedSlots = [];
    private readonly HashSet<ulong> _wasDead = [];
    private readonly ulong[] _initialSigns = ReadSigns(module.WorldState);
    private bool _ready, _freshSigns;
    public bool Recovery { get; private set; }
    public bool MissingRoles { get; private set; }
    public bool IncompleteSigns { get; private set; }

    public int Slot(Actor actor) => _slots.GetValueOrDefault(actor.InstanceID, -1);

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SpreadingFlames)
        {
            _kinds[actor.InstanceID] = 1;
        }
        else if (status.ID == (uint)SID.EntangledFlames)
        {
            _kinds[actor.InstanceID] = 2;
        }
    }

    public override void Update()
    {
        if (!_config.P6WrothNaurAssignments)
        {
            return;
        }

        var party = Raid.WithoutSlot(true, true, true);
        foreach (var (slot, rank) in _config.P6WrothPriority.Resolve(Raid))
        {
            if (Raid[slot] is { } actor)
            {
                _priority[actor.InstanceID] = rank;
            }
        }

        MissingRoles = false;
        foreach (var p in party)
        {
            if (!_priority.ContainsKey(p.InstanceID))
            {
                MissingRoles = true;
            }
        }

        if (MissingRoles)
        {
            return;
        }

        foreach (var p in party)
        {
            if (p.IsDead)
            {
                _wasDead.Add(p.InstanceID);
            }
        }

        int spreads = 0, entangled = 0;
        foreach (var k in _kinds.Values)
        {
            if (k == 1)
            {
                ++spreads;
            }
            else if (k == 2)
            {
                ++entangled;
            }
        }
        _ready |= spreads == 4 && entangled == 2;
        // Incomplete data is still usable at the final cast, but label recovery.
        if (!_ready && _kinds.Count == 0)
        {
            return;
        }

        Recovery = !_ready || party.Length != 8;
        foreach (var p in party)
        {
            if (p.IsDead || _wasDead.Contains(p.InstanceID))
            {
                Recovery = true;
            }
        }

        var ordered = OrderByPriority(party);
        _slots.Clear();
        foreach (var kind in KindOrder)
        {
            var index = kind == 1 ? 0 : 4;
            var remaining = kind == 1 ? 4 : 2;
            foreach (var p in ordered)
            {
                if (remaining == 0)
                {
                    break;
                }

                if (_kinds.GetValueOrDefault(p.InstanceID) != kind)
                {
                    continue;
                }

                _slots[p.InstanceID] = index++;
                --remaining;
            }
        }

        IncompleteSigns = false;
        if (_config.P6WrothRespectSigns)
        {
            var signs = ReadSigns(WorldState);
            for (var i = 0; i < signs.Length; ++i)
            {
                if (signs[i] != 0 && signs[i] != _initialSigns[i])
                {
                    _freshSigns = true;
                }
            }

            if (_freshSigns)
            {
                ApplySigns(signs, ordered);
            }

            foreach (var (id, slot) in _markedSlots)
            {
                _slots[id] = slot;
            }
        }

        List<Actor> stacks = [];
        List<Actor> free = [];
        foreach (var p in ordered)
        {
            if (p.IsDead)
            {
                continue;
            }

            var kind = _kinds.GetValueOrDefault(p.InstanceID);
            var hasEntangled = p.FindStatus(SID.EntangledFlames) != null;
            if (kind == 2 && hasEntangled)
            {
                stacks.Add(p);
            }

            if (!hasEntangled && p.FindStatus(SID.SpreadingFlames) == null && (kind == 0 || _wasDead.Contains(p.InstanceID)))
            {
                free.Add(p);
            }
        }
        HashSet<ulong> occupied = [];
        foreach (var stack in stacks)
        {
            if (FindBySlot(free, Slot(stack)) is { } partner)
            {
                occupied.Add(partner.InstanceID);
            }
        }

        foreach (var stack in stacks)
        {
            if (FindBySlot(free, Slot(stack)) != null)
            {
                continue;
            }

            foreach (var replacement in free)
            {
                if (occupied.Contains(replacement.InstanceID))
                {
                    continue;
                }

                _slots[replacement.InstanceID] = Slot(stack);
                occupied.Add(replacement.InstanceID);
                break;
            }
        }
    }

    private static ulong[] ReadSigns(WorldState ws)
    {
        var signs = new ulong[10];
        for (var i = 0; i < signs.Length; ++i)
        {
            signs[i] = ws.Waymarks[(Sign)i];
        }

        return signs;
    }

    private Actor[] OrderByPriority(Actor[] party)
    {
        var indices = new int[party.Length];
        for (var i = 0; i < indices.Length; ++i)
        {
            indices[i] = i;
        }

        Array.Sort(indices, (a, b) =>
        {
            var cmp = _priority[party[a].InstanceID].CompareTo(_priority[party[b].InstanceID]);
            return cmp != 0 ? cmp : a.CompareTo(b);
        });
        var ordered = new Actor[party.Length];
        for (var i = 0; i < indices.Length; ++i)
        {
            ordered[i] = party[indices[i]];
        }

        return ordered;
    }

    private Actor? FindBySlot(List<Actor> actors, int slot)
    {
        foreach (var p in actors)
        {
            if (Slot(p) == slot)
            {
                return p;
            }
        }

        return null;
    }

    private void ApplySigns(ulong[] signs, Actor[] ordered)
    {
        // A player with conflicting supported signs falls back to role priority.
        ulong Mark(int i)
        {
            if (signs[i] == 0)
            {
                return 0;
            }

            var inParty = false;
            foreach (var p in ordered)
            {
                if (p.InstanceID == signs[i])
                {
                    inParty = true;
                }
            }

            if (!inParty)
            {
                return 0;
            }

            var count = 0;
            foreach (var j in SupportedSigns)
            {
                if (signs[j] == signs[i])
                {
                    ++count;
                }
            }

            return count == 1 ? signs[i] : 0;
        }
        HashSet<int> used = [];
        HashSet<ulong> marked = [];
        for (var i = 0; i < 4; ++i)
        {
            if (Mark(i) is var id && id != 0 && _kinds.GetValueOrDefault(id) == 1)
            {
                _slots[id] = i;
                marked.Add(id);
                used.Add(i);
            }
        }

        if (marked.Count != 0)
        {
            var unused = new Queue<int>();
            for (var i = 0; i < 4; ++i)
            {
                if (!used.Contains(i))
                {
                    unused.Enqueue(i);
                }
            }

            foreach (var p in ordered)
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) == 1 && !marked.Contains(p.InstanceID) && unused.TryDequeue(out var slot))
                {
                    _slots[p.InstanceID] = slot;
                }
            }

            foreach (var p in ordered)
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) == 1)
                {
                    _markedSlots[p.InstanceID] = Slot(p);
                }
            }
        }

        var b1 = Mark(5);
        var b2 = Mark(6);
        var s1 = Mark(8);
        var s2 = Mark(9);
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
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                {
                    _slots[p.InstanceID] = 4;
                }
            }

            _slots[b1] = _slots[s1] = 5;
        }
        else if (Same(b1, b2) && s1 == 0 && s2 == 0 && _kinds.GetValueOrDefault(b1) != 1
            || Same(s1, s2) && b1 == 0 && b2 == 0 && _kinds.GetValueOrDefault(s1) != 1)
        {
            _slots[b1 != 0 ? b1 : s1] = 5;
            _slots[b2 != 0 ? b2 : s2] = 4;
        }
        else
        {
            assigned = false;
            foreach (var i in PairSigns)
            {
                if (signs[i] != 0)
                {
                    IncompleteSigns = true;
                }
            }
        }
        if (assigned)
        {
            foreach (var p in ordered)
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                {
                    _markedSlots[p.InstanceID] = Slot(p);
                }
            }
        }
    }
}

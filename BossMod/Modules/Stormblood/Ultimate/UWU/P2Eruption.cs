namespace BossMod.Stormblood.Ultimate.UWU;

// eruptions are baited by the players furthest from ifrit (excluding searing wind targets); first cast picks the closest baiters, they then get 3 more each
// casts are 3s long and 2s apart (overlapping)
abstract class P2Eruption(BossModule module, int numTargets) : Components.SimpleAOEs(module, (uint)AID.EruptionAOE, 8f)
{
    public int NumCastsStarted;
    public BitMask Targets;
    private readonly int _numTargets = numTargets;
    private readonly List<(int, Actor)> _sorted = new(PartyState.MaxPartySize);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Targets[pcSlot])
        {
            Arena.AddCircleUnfilled(pc.Position, 8f, Colors.Danger);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == (uint)AID.EruptionAOE)
        {
            if (NumCastsStarted < _numTargets)
            {
                if (NumCastsStarted == 0)
                {
                    Targets.Reset();
                }
                var baiterSlot = ClosestNonTarget(spell.LocXZ);
                if (baiterSlot >= 0)
                {
                    Targets.Set(baiterSlot);
                }
            }
            if (++NumCastsStarted >= _numTargets * 4)
            {
                Targets.Reset();
            }
        }
    }

    public override void Update()
    {
        if (NumCastsStarted != 0 || ((UWU)Module).Ifrit() is not { } source)
        {
            return;
        }

        // predict baiters: furthest players without searing wind
        var party = Raid.WithSlot();
        party.SortedByRange(source.Position, _sorted);
        Targets.Reset();
        var found = 0;
        for (var i = _sorted.Count - 1; i >= 0 && found < _numTargets; --i)
        {
            var (slot, p) = _sorted[i];
            if (p.FindStatus((uint)SID.SearingWind) == null)
            {
                Targets.Set(slot);
                ++found;
            }
        }
    }

    private int ClosestNonTarget(WPos origin)
    {
        var res = -1;
        var minDistSq = float.MaxValue;
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (Targets[slot])
            {
                continue;
            }
            var distSq = (p.Position - origin).LengthSq();
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                res = slot;
            }
        }
        return res;
    }

    protected void AddPrecisePosition(Actor actor, AIHints hints, WPos dest, DateTime activation = default)
        => hints.AddForbiddenZone(new SDPrecisePosition(dest, new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), activation);
}

// nails: two baiters (ranged > healer > melee, excluding fetters and searing wind targets) walk eruptions along the edge away from the nail cluster
sealed class P2Eruption1 : P2Eruption
{
    private readonly List<Actor> _baitersPriorityOrder = [];
    private bool _fetters;
    private bool _howl;

    private static readonly PartyRolesConfig.Assignment[] _assignmentPriority = [PartyRolesConfig.Assignment.R1, PartyRolesConfig.Assignment.R2, PartyRolesConfig.Assignment.H1,
        PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.M1, PartyRolesConfig.Assignment.M2, PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.MT];

    public P2Eruption1(BossModule module) : base(module, 2)
    {
        var assignments = Service.Config.Get<PartyRolesConfig>().AssignmentsPerSlot(Raid);
        if (assignments.Length != 0)
        {
            for (var i = 0; i < _assignmentPriority.Length; ++i)
            {
                var slot = Array.IndexOf(assignments, _assignmentPriority[i]);
                if (slot >= 0 && Raid[slot] is { } p)
                {
                    _baitersPriorityOrder.Add(p);
                }
            }
            return;
        }

        _baitersPriorityOrder.AddRange(Raid.WithoutSlot());
        _baitersPriorityOrder.Sort(static (a, b) =>
        {
            var c = RolePriority(a.Role).CompareTo(RolePriority(b.Role));
            return c != 0 ? c : a.InstanceID.CompareTo(b.InstanceID);
        });
    }

    private static int RolePriority(Role role) => role switch
    {
        Role.Ranged => 0,
        Role.Healer => 1,
        Role.Melee => 2,
        _ => 3,
    };

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.InfernalFetters)
        {
            _fetters = true;
            _baitersPriorityOrder.Remove(actor);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == (uint)AID.InfernoHowl)
        {
            _howl = true;
            var count = _baitersPriorityOrder.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_baitersPriorityOrder[i].InstanceID == spell.TargetID)
                {
                    _baitersPriorityOrder.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (!_fetters || !_howl || Module.FindComponent<P2Nails>() is not { } nails)
        {
            return;
        }

        var myOrder = _baitersPriorityOrder.IndexOf(actor);
        if (myOrder is < 0 or > 1)
        {
            return;
        }

        var sign = myOrder == 0 ? -1f : 1f;
        var start = nails.RelativeNorth + (sign * 67.5f).Degrees();
        var mid = Arena.Center + start.ToDirection() * 12f;
        var dir = (start + (90f * -sign).Degrees()).ToDirection();
        var myStart = mid - dir * 12.5f;
        var myEnd = mid + dir * 12.5f;

        var progress = NumCastsStarted switch
        {
            < 2 => 0f,
            < 4 => 0.33f,
            < 6 => 0.67f,
            < 8 => 1f,
            _ => -1f
        };

        if (progress >= 0f)
        {
            AddPrecisePosition(actor, hints, WPos.Lerp(myStart, myEnd, progress));
        }
    }
}

// second set: ranged dps bait along the edge, starting 135 degrees from relative north
sealed class P2Eruption2(BossModule module) : P2Eruption(module, 2)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2) || NumCastsStarted >= 8)
        {
            return;
        }

        if (Module.FindComponent<BossPositioning>() is not { DesiredRotation: { } relNorth })
        {
            return;
        }

        var desiredOffset = (relNorth - (135f - 30f * (NumCastsStarted / 2)).Degrees()).ToDirection() * 18f;
        AddPrecisePosition(actor, hints, Arena.Center + desiredOffset);
    }
}

sealed class P2Eruption3(BossModule module) : P2Eruption(module, 2)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (NumCastsStarted != 0 || assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2) || ((UWU)Module).Ifrit() is not { } ifrit)
        {
            return;
        }

        var away = Arena.Center - ifrit.Position;
        if (away.LengthSq() < 4f)
        {
            if (Module.FindComponent<BossPositioning>() is not { DesiredRotation: { } rot })
            {
                return;
            }
            away = -rot.ToDirection();
        }
        var spot = Arena.Center + away.Normalized().Rotate((assignment == PartyRolesConfig.Assignment.R1 ? 20f : -20f).Degrees()) * 17f;
        hints.AddForbiddenZone(new SDInvertedCircle(spot, 2f), WorldState.FutureTime(3d));
    }
}

sealed class P4Eruption(BossModule module) : P2Eruption(module, 2)
{
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (NumCastsStarted != 0)
        {
            return;
        }

        // baiters take the eruptions south
        var baiter = _config.UltimaEruptionBaiters == UWUConfig.EruptionBaiters.R1R2
            ? assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2
            : assignment is PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R1;
        if (baiter)
        {
            hints.AddForbiddenZone(new SDCircle(new(100f, 80.5f), 20f));
        }
    }
}

// suppression: three baiters walk eruptions along a fixed path, everyone else hides behind tanks
sealed class P5Eruption(BossModule module) : P2Eruption(module, 3)
{
    private bool _mistralSongDone;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.MistralSongAdds)
        {
            _mistralSongDone = true;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (_mistralSongDone || actor.Role == Role.Tank || NumCastsStarted == 0)
        {
            return;
        }

        if (Targets[slot])
        {
            WPos dest = NumCastsStarted switch
            {
                <= 3 => new(95f, 95f),
                <= 6 => new(101.5f, 100f),
                <= 9 => new(107f, 106.5f),
                _ => new(101f, 97f)
            };
            hints.AddForbiddenZone(new SDPrecisePosition(dest, new(0f, 1f), 0.5f, actor.Position, 0.1f));
        }
        else
        {
            hints.AddForbiddenZone(new SDInvertedCircle(new(91f, 111f), 1f));
        }
    }
}

sealed class P5Eruption2(BossModule module) : P2Eruption(module, 2);

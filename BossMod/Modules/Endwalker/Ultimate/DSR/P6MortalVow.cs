namespace BossMod.Endwalker.Ultimate.DSR;

sealed class P6MortalVow : Components.UniformStackSpread
{
    public int Progress; // 0 before application, N before Nth pass
    public bool HasVow => _vow != null;
    private readonly DSRConfig _config = Service.Config.Get<DSRConfig>();
    private Actor? _vow;
    private Actor? _target;
    private DateTime _vowExpiration;
    private readonly DateTime[] _atonementExpiration = new DateTime[PartyState.MaxPartySize];

    public P6MortalVow(BossModule module) : base(module, 5f, 5f, 2, 2, false)
    {
        // prepare for initial application on random DD
        AddSpreads(Array.FindAll(Raid.WithoutSlot(true, true, true), p => p.Class.IsDD()), WorldState.FutureTime(7.2d));
    }

    public void ShowNextPass()
    {
        if (_vow == null)
        {
            return;
        }

        _target = DetermineNextPassTarget();
        var forbidden = _target != null ? Raid.WithSlot(true, true, true).Exclude(_target).Mask() : Raid.WithSlot(true, true, true).WhereSlot(i => _atonementExpiration[i] >= _vowExpiration).Mask();
        AddStack(_vow, _vowExpiration, forbidden);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!IsStackTarget(actor) && PassUnassigned(slot))
        {
            hints.Add("Take the vow only if it's your turn!", false);
            return;
        }

        base.AddHints(slot, actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!PassUnassigned(slot))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        if (_vow != null && _target != null && (actor == _vow || actor == _target))
        {
            movementHints.Add(actor.Position, (actor == _vow ? _target : _vow).Position, Colors.Safe);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (_vow != null && _target != null && (pc == _vow || pc == _target))
        {
            Arena.ZoneCircleOutline(Arena.Center, 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.MortalVow:
                _vow = actor;
                _vowExpiration = status.ExpireAt;
                break;
            case (uint)SID.MortalAtonement:
                var slot = Raid.FindSlot(actor.InstanceID);
                if (slot >= 0)
                {
                    _atonementExpiration[slot] = status.ExpireAt;
                }

                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.MortalVow:
                if (_vow == actor)
                {
                    _vow = null;
                }

                break;
            case (uint)SID.MortalAtonement:
                var slot = Raid.FindSlot(actor.InstanceID);
                if (slot >= 0)
                {
                    _atonementExpiration[slot] = default;
                }

                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.MortalVowApply or (uint)AID.MortalVowPass)
        {
            ++Progress;
            Spreads.Clear();
            Stacks.Clear();
            _target = null;
        }
    }

    private bool PassUnassigned(int slot) => _target == null && Stacks.Count != 0 && !Stacks.Ref(0).ForbiddenPlayers[slot];

    private Actor? DetermineNextPassTarget()
    {
        if (_config.P6MortalVowOrder == DSRConfig.P6MortalVow.None)
        {
            return null;
        }

        var assignments = Service.Config.Get<PartyRolesConfig>().SlotsPerAssignment(Raid);
        if (assignments.Length == 0)
        {
            return null; // if assignments are unset, we can't define pass priority
        }

        var role = Progress switch
        {
            1 => PartyRolesConfig.Assignment.MT,
            2 => PartyRolesConfig.Assignment.OT,
            3 => CanPassVowTo(assignments, PartyRolesConfig.Assignment.M1) ? PartyRolesConfig.Assignment.M1 : PartyRolesConfig.Assignment.M2,
            4 => _config.P6MortalVowOrder == DSRConfig.P6MortalVow.TanksMeleeR1 ? PartyRolesConfig.Assignment.R1 : PartyRolesConfig.Assignment.R2,
            _ => PartyRolesConfig.Assignment.Unassigned
        };
        return role != PartyRolesConfig.Assignment.Unassigned && CanPassVowTo(assignments, role) ? Raid[assignments[(int)role]] : null;
    }

    private bool CanPassVowTo(int[] assignments, PartyRolesConfig.Assignment role) => _atonementExpiration[assignments[(int)role]] < _vowExpiration;
}

using BossMod.Autorotation;

namespace BossMod.Stormblood.Ultimate.UWU;

sealed class LimitBreaks : BossComponent
{
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _casterPending;
    private bool _healerPending;
    private bool _meleePending;
    private bool _tankPending;

    public LimitBreaks(BossModule module) : base(module)
    {
        KeepOnPhaseChange = true;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.AutoLimitBreaks || actor.IsDead || WorldState.Party.LimitBreakLevel < 3 || LimitBreak3(actor.Class) is not { } lb)
        {
            return;
        }

        var category = actor.Class.GetClassCategory();
        switch (category)
        {
            case ClassCategory.Tank when _tankPending && IsTankUser(slot, assignment):
                Push(hints, lb, actor, default);
                break;
            case ClassCategory.Caster when _casterPending && IsBeyondLimitsUser(slot, actor, category, 1):
                Push(hints, lb, null, Arena.Center.ToVec3(actor.PosRot.Y));
                break;
            case ClassCategory.Healer when _healerPending && IsBeyondLimitsUser(slot, actor, category, 0):
                Push(hints, lb, actor, default);
                break;
            case ClassCategory.Melee when _meleePending && IsBeyondLimitsUser(slot, actor, category, 2) && ((UWU)Module).Lahabrea() is { IsTargetable: true, IsDead: false } lahabrea:
                Push(hints, lb, lahabrea, default);
                break;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.MagitekBit)
        {
            _casterPending = true;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Dark:
                _meleePending = true;
                _healerPending = false;
                break;
            case (uint)AID.Ultima:
                _tankPending = true;
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ultima)
        {
            _tankPending = false;
        }
        else if (spell.Action.ID == (uint)AID.Dark)
        {
            _meleePending = false;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Blight)
        {
            _healerPending = true;
            _casterPending = false;
            return;
        }

        if (Raid.FindSlot(caster.InstanceID) < 0 || LimitBreak3(caster.Class) is not { } lb || spell.Action != lb)
        {
            return;
        }

        switch (caster.Class.GetClassCategory())
        {
            case ClassCategory.Tank:
                _tankPending = false;
                break;
            case ClassCategory.Caster:
                _casterPending = false;
                break;
            case ClassCategory.Healer:
                _healerPending = false;
                break;
            case ClassCategory.Melee:
                _meleePending = false;
                break;
        }
    }

    private static void Push(AIHints hints, ActionID lb, Actor? target, Vector3 targetPos)
        => hints.ActionsToExecute.Push(lb, target, ActionQueue.Priority.VeryHigh, castTime: ActionDefinitions.Instance[lb]?.CastTime ?? default, targetPos: targetPos);

    private bool IsTankUser(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (assignment == PartyRolesConfig.Assignment.MT)
        {
            return true;
        }
        var assignments = _roles.AssignmentsPerSlot(Raid);
        if (assignments.Length != 0)
        {
            return false;
        }
        var party = Raid.WithSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].Item2.Role == Role.Tank)
            {
                return party[i].Item1 == slot;
            }
        }
        return false;
    }

    private bool IsBeyondLimitsUser(int slot, Actor actor, ClassCategory category, int puddle)
    {
        if (actor.FindStatus((uint)SID.BeyondLimits) != null)
        {
            return true;
        }

        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p.Class.GetClassCategory() == category && p.FindStatus((uint)SID.BeyondLimits) != null)
            {
                return false;
            }
        }

        var assignments = _config.BeyondLimitsAssignment(Raid).Resolve(Raid);
        for (var i = 0; i < assignments.Count; ++i)
        {
            if (assignments[i].group == puddle)
            {
                return assignments[i].slot == slot;
            }
        }
        return false;
    }

    private static ActionID? LimitBreak3(Class cls) => cls switch
    {
        Class.PLD or Class.GLA => ClassPLDUtility.IDLimitBreak3,
        Class.WAR or Class.MRD => ClassWARUtility.IDLimitBreak3,
        Class.DRK => ClassDRKUtility.IDLimitBreak3,
        Class.GNB => ClassGNBUtility.IDLimitBreak3,
        Class.WHM or Class.CNJ => ClassWHMUtility.IDLimitBreak3,
        Class.SCH => ClassSCHUtility.IDLimitBreak3,
        Class.AST => ClassASTUtility.IDLimitBreak3,
        Class.SGE => ClassSGEUtility.IDLimitBreak3,
        Class.MNK or Class.PGL => ClassMNKUtility.IDLimitBreak3,
        Class.DRG or Class.LNC => ClassDRGUtility.IDLimitBreak3,
        Class.NIN or Class.ROG => ClassNINUtility.IDLimitBreak3,
        Class.SAM => ClassSAMUtility.IDLimitBreak3,
        Class.RPR => ClassRPRUtility.IDLimitBreak3,
        Class.VPR => ClassVPRUtility.IDLimitBreak3,
        Class.BLM or Class.THM => ClassBLMUtility.IDLimitBreak3,
        Class.SMN or Class.ACN => ClassSMNUtility.IDLimitBreak3,
        Class.RDM => ClassRDMUtility.IDLimitBreak3,
        Class.PCT => ClassPCTUtility.IDLimitBreak3,
        _ => null
    };
}

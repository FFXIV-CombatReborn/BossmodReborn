namespace BossMod.RealmReborn.Raid.T05Twintania;

// P4 mechanics
class P4Twisters(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _twisters = module.Enemies((uint)OID.Twister);
    private readonly List<WPos> _predictedPositions = [];
    private readonly List<Actor> _activeTwisters = [];

    // note: returns a shared buffer, which is overwritten by the next access
    private List<Actor> ActiveTwisters
    {
        get
        {
            _activeTwisters.Clear();
            foreach (var a in _twisters)
            {
                if (a.EventState != 7)
                {
                    _activeTwisters.Add(a);
                }
            }

            return _activeTwisters;
        }
    }

    private const float PredictBeforeCastFinish = 0; // 0.5f
    private const float PredictAvoidRadius = 2; // 5
    private const float TwisterCushion = 1; // 1

    public override void Update()
    {
        if (_predictedPositions.Count == 0 && (Module.PrimaryActor.CastInfo?.IsSpell(AID.Twister) ?? false) && Module.PrimaryActor.CastInfo.NPCRemainingTime <= PredictBeforeCastFinish)
        {
            foreach (var a in Raid.WithoutSlot(false, true, true))
            {
                _predictedPositions.Add(a.Position);
            }
        }
        if (_twisters.Count > 0)
        {
            _predictedPositions.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Module.PrimaryActor.CastInfo?.IsSpell(AID.Twister) ?? false)
        {
            hints.Add("Move!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var p in _predictedPositions)
        {
            hints.AddForbiddenZone(new SDCircle(p, PredictAvoidRadius), Module.CastFinishAt(Module.PrimaryActor.CastInfo));
        }

        foreach (var t in ActiveTwisters)
        {
            hints.AddForbiddenZone(new SDCircle(t.Position, t.HitboxRadius + TwisterCushion));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var twister in ActiveTwisters)
        {
            Arena.ZoneCircleOutline(twister.Position, twister.HitboxRadius, Colors.Danger);
        }
    }
}

class P4Dreadknights(BossModule module) : BossComponent(module)
{
    private Actor? _target;
    private readonly List<Actor> _dreadknights = module.Enemies((uint)OID.Dreadknight);
    private readonly List<Actor> _activeDreadknights = [];

    // note: returns a shared buffer, which is overwritten by the next access
    public List<Actor> ActiveDreadknights
    {
        get
        {
            _activeDreadknights.Clear();
            foreach (var a in _dreadknights)
            {
                if (!a.IsDead)
                {
                    _activeDreadknights.Add(a);
                }
            }

            return _activeDreadknights;
        }
    }

    public override void Update()
    {
        if (ActiveDreadknights.Count == 0)
        {
            _target = null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_target == null)
        {
            // until target is selected, stay away from any dreadknights
            foreach (var dk in ActiveDreadknights)
            {
                hints.AddForbiddenZone(new SDCircle(dk.Position, 15));
            }
        }
        else
        {
            // stun/slow dreadknight if possible
            foreach (var dk in ActiveDreadknights)
            {
                hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.LegGraze), dk, ActionQueue.Priority.High);
                hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.LowBlow), dk, ActionQueue.Priority.High);
                hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.LegSweep), dk, ActionQueue.Priority.High);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var a in ActiveDreadknights)
        {
            Arena.Actor(a);
            if (_target != null)
            {
                Arena.AddLine(a.Position, _target.Position, Colors.Danger);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if ((AID)spell.Action.ID == AID.UnwovenWill)
        {
            _target = WorldState.Actors.Find(spell.MainTargetID);
        }
    }
}

class P4AI(BossModule module) : BossComponent(module)
{
    private readonly DeathSentence? _deathSentence = module.FindComponent<DeathSentence>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var e in hints.PotentialTargets)
        {
            switch ((OID)e.Actor.OID)
            {
                case OID.Boss:
                    e.Priority = 1;
                    e.DesiredPosition = new(-7, -15);
                    e.DesiredRotation = 180.Degrees();
                    break;
                case OID.Dreadknight:
                    e.Priority = assignment != _deathSentence?.TankRole ? 2 : 0; // for current mt it is not worth switching to dreadknight, since it risks plummeting raid
                    e.ShouldBeTanked = false;
                    break;
            }
        }
    }
}

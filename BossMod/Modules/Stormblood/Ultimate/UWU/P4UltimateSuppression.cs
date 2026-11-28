namespace BossMod.Stormblood.Ultimate.UWU;

// ultimate suppression: fixed party positions for eruptions > mistral song > feathers > landslide, with light pillar baiters spreading away
sealed class P4UltimateSuppression : BossComponent
{
    private bool _razorsActive;
    private BitMask _eruptions;
    private BitMask _lightPillars;
    private int _numLightPillars;
    private int _numEruptions;
    private State _currentState = State.Start;

    private enum State
    {
        Start,
        EruptionToMistral,
        MistralToFeather,
        FeatherToLandslide,
        Landslide
    }

    public P4UltimateSuppression(BossModule module) : base(module)
    {
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Role != Role.Tank)
            {
                _lightPillars.Set(slot);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.EruptionAOE:
                if (_currentState == State.Start)
                {
                    ++_currentState;
                }
                if (++_numEruptions >= 6)
                {
                    _razorsActive = true;
                }
                break;
            case (uint)AID.LandslideBoss:
                if (_currentState == State.FeatherToLandslide)
                {
                    ++_currentState;
                }
                break;
            case (uint)AID.LightPillarAOE:
                if (++_numLightPillars >= 6)
                {
                    _lightPillars.Reset();
                }
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MistralSongAdds && _currentState == State.EruptionToMistral)
        {
            ++_currentState;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MistralSong)
        {
            var slot = Raid.FindSlot(targetID);
            if (slot >= 0)
            {
                _lightPillars.Clear(slot);
            }
            if (_lightPillars.NumSetBits() == 4 && Module.FindComponent<P5Eruption>() is { } eruption)
            {
                _eruptions = eruption.Targets;
                _lightPillars &= ~_eruptions;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (((UWU)Module).Ultima() is { IsTargetable: true })
        {
            if (actor.Role != Role.Tank)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(new WPos(86f, 86f), 12f, 0.2f));
            }
            return;
        }

        if (_razorsActive)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 15f));
        }

        switch (_currentState)
        {
            case State.Start:
                if (assignment == PartyRolesConfig.Assignment.MT)
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(94f, 108f), 1f));
                }
                else if (assignment == PartyRolesConfig.Assignment.OT)
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(96f, 108f), 1f));
                }
                else
                {
                    // non-tanks spread along the south-west edge, ordered by instance id
                    var myOrder = NonTankOrder(actor);
                    if (myOrder >= 0)
                    {
                        var myAngle = -(125f + 5f * myOrder).Degrees();
                        hints.AddForbiddenZone(new SDPrecisePosition(Arena.Center + myAngle.ToDirection() * 18f, new(0f, 1f), 0.5f, actor.Position, 0.1f));
                    }
                }
                break;

            case State.MistralToFeather:
                // light pillar players spread away
                if (_lightPillars[slot])
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(92.5f, 109.5f), 1f));
                }
                else if (!_eruptions[slot])
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(95.5f, 107.5f), 1f));
                }
                break;

            case State.FeatherToLandslide:
                if (_lightPillars[slot] && _numLightPillars < 3)
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(97f, 92f), 1f), DateTime.MaxValue);
                    hints.AddForbiddenZone(new SDHalfPlane(Arena.Center, (-135f).Degrees().ToDirection()));
                }
                else
                {
                    hints.GoalZones.Add(AIHints.GoalProximity(new WPos(106.7f, 100f), 10f, 1f));
                }
                break;
        }
    }

    public override void Update()
    {
        if (_currentState == State.MistralToFeather && Module.FindComponent<P1FeatherRain>() is { CastsPredicted: true })
        {
            ++_currentState;
        }
    }

    private int NonTankOrder(Actor actor)
    {
        if (actor.Role == Role.Tank)
        {
            return -1;
        }
        var assignments = Service.Config.Get<PartyRolesConfig>().AssignmentsPerSlot(Raid);
        var slot = Raid.FindSlot(actor.InstanceID);
        if (assignments.Length != 0 && slot >= 0 && assignments[slot] is var assignment && assignment is not (PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT))
        {
            return (int)assignment - (int)PartyRolesConfig.Assignment.H1;
        }
        var order = 0;
        var party = Raid.WithoutSlot(true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            if (p.Role != Role.Tank && p.InstanceID < actor.InstanceID)
            {
                ++order;
            }
        }
        return order;
    }
}

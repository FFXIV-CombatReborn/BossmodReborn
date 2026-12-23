namespace BossMod.Dawntrail.Ultimate.FRU;

sealed class P1PowderMarkTrailBuster(BossModule module) : Components.SingleTargetCast(module, (uint)AID.PowderMarkTrail);

sealed class P1PowderMarkTrail(BossModule module) : Components.GenericBaitAway(module, (uint)AID.BurnMark, centerAtTarget: true)
{
    public bool AllowTankStacking;
    private Actor? _target;
    private Actor? _closest;
    private DateTime _activation;

    private static readonly AOEShapeCircle _shape = new(10);
    private const float _avoidBaitDistance = 13;

    public override void Update()
    {
        CurrentBaits.Clear();
        _closest = null;
        if (_target != null)
        {
            var party = Raid.WithoutSlot(false, true, true);
            var bestDistSq = float.MaxValue;
            for (var i = 0; i < party.Length; ++i)
            {
                var p = party[i];
                if (p == _target)
                {
                    continue;
                }

                var distSq = (p.Position - _target.Position).LengthSq();
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    _closest = p;
                }
            }
        }
        if (_target != null)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, _target, _shape, _activation));
        }

        if (_closest != null)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, _closest, _shape, _activation));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == null || _closest == null)
        {
            return; // no baits active
        }

        if (actor.Role == Role.Tank)
        {
            if (actor != _closest && actor != _target)
            {
                hints.Add("Get closer to co-tank!");
            }
            else
            {
                var party = Raid.WithoutSlot(false, true, true);
                for (var i = 0; i < party.Length; ++i)
                {
                    var p = party[i];
                    if (p != actor && p.Position.InCircle(actor.Position, _shape.Radius) && (!AllowTankStacking || p.Role != Role.Tank))
                    {
                        hints.Add("Bait away from raid!");
                        break;
                    }
                }
            }
        }
        else if (actor == _closest || actor.Position.InCircle(_target.Position, _shape.Radius) || actor.Position.InCircle(_closest.Position, _shape.Radius))
        {
            hints.Add("GTFO from tanks!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddBaits(hints, Module, this, AIHints.PredictedDamageType.Tankbuster);
        if (_target == null || WorldState.FutureTime(2) < _activation)
        {
            return; // start micro adjusts only when activation is imminent; before that we have other components providing coarse positioning
        }

        var isTank = actor.Role == Role.Tank;
        var party = Raid.WithoutSlot(false, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p == actor)
            {
                continue;
            }

            var otherTank = p.Role == Role.Tank;
            if (isTank && otherTank)
            {
                // tanks should stay near but not too near other tank
                if (!AllowTankStacking)
                {
                    hints.AddForbiddenZone(_shape.Distance(p.Position, default), _activation);
                }

                hints.AddForbiddenZone(new SDInvertedCircle(p.Position, _avoidBaitDistance), _activation);
            }
            else if (isTank != otherTank)
            {
                // tanks should avoid non-tanks and vice versa
                hints.AddForbiddenZone(new SDCircle(p.Position, _avoidBaitDistance), _activation);
            }
            // else: non-tanks don't care about non-tanks
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.PowderMarkTrail)
        {
            _target = actor;
            _activation = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _target = null;
        }
    }
}

namespace BossMod.Shadowbringers.Extreme.Ex4RubyWeapon;

sealed class Ravensflight(BossModule module) : Components.GenericAOEs(module, default, "Dodge the charge!")
{
    private readonly record struct Arrow(WPos Position, Angle Rotation, uint OID);

    private readonly List<Arrow> _arrows = [];
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _nextCharge;
    private float _clawOffset;
    private AOEInstance? _cast;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var activation = _nextCharge;
        for (var i = 0; i < _arrows.Count; ++i)
        {
            var arrow = _arrows[i];
            var direction = arrow.Rotation.ToDirection();
            var length = i + 1 < _arrows.Count
                ? direction.Dot(_arrows[i + 1].Position - arrow.Position)
                : -2f * direction.Dot(arrow.Position - Arena.Center);
            if (i == 0 && _cast is { } cast)
            {
                _aoes.Add(cast);
            }
            else if (length > 1f)
            {
                var origin = arrow.Position + new WDir(direction.Z, -direction.X) * _clawOffset;
                _aoes.Add(new(new AOEShapeRect(length, _clawOffset != 0f ? 15f : 10f), origin, arrow.Rotation, activation, risky: i == 0));
            }

            if (i + 1 < _arrows.Count)
            {
                activation = activation.AddSeconds(ChargeDelay(_arrows[i + 1].OID));
            }
        }
        if (_arrows.Count == 0 && _cast is { } unmarked)
        {
            _aoes.Add(unmarked);
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (_nextCharge != default && state == 0x00010002 && actor.OID is >= (uint)OID.RavensflightArrow and <= (uint)OID.RavensflightQuicksand)
        {
            _arrows.Add(new(actor.Position, actor.Rotation, actor.OID));
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor != Module.PrimaryActor || _nextCharge == default)
        {
            return;
        }

        _clawOffset = modelState switch
        {
            5 => -8f,
            6 => 8f,
            _ => _clawOffset
        };
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ravensflight)
        {
            Clear();
            _nextCharge = Module.CastFinishAt(spell, 0.8d);
        }
        else if (IsCharge(spell.Action.ID))
        {
            var length = spell.Action.ID is (uint)AID.RavensflightShort or (uint)AID.RavensflightShortClawLeft or (uint)AID.RavensflightShortClawRight ? 20f : 40f;
            var width = spell.Action.ID <= (uint)AID.RavensflightShort ? 10f : 15f;
            _cast = new(new AOEShapeRect(length, width), spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (!IsCharge(spell.Action.ID))
        {
            return;
        }

        ++NumCasts;
        _cast = null;
        var resolved = _arrows.FindIndex(arrow => arrow.Position.InCircle(caster.Position, 2f));
        if (resolved >= 0)
        {
            _arrows.RemoveRange(0, resolved + 1);
        }

        if (_arrows.Count > 0)
        {
            _nextCharge = WorldState.FutureTime(ChargeDelay(_arrows[0].OID));
        }
        else
        {
            Clear();
        }
    }

    public override void Update()
    {
        if (_cast is { } cast && cast.Activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            _cast = null;
        }

        if (_nextCharge != default && _nextCharge.AddSeconds(2d) < WorldState.CurrentTime)
        {
            Clear();
        }
    }

    private static bool IsCharge(uint action) => action is >= (uint)AID.RavensflightLong and <= (uint)AID.RavensflightShortClawRight;

    private static double ChargeDelay(uint oid) => oid switch
    {
        (uint)OID.RavensflightClaw => 6d,
        (uint)OID.RavensflightQuicksand => 3.6d,
        _ => 1d
    };

    private void Clear()
    {
        _arrows.Clear();
        _nextCharge = default;
        _cast = null;
        _clawOffset = default;
    }
}

namespace BossMod.Stormblood.Ultimate.UWU;

// when a woken primal drops to 1hp it leaves a 'beyond limits' puddle; one designated player soaks it, everyone else stays away
sealed class BeyondLimits : Components.GenericAOEs
{
    private int _soaker = -1;
    private WPos? _position;
    private int _numBlockingCasts; // puddle should not be soaked while feather rain / weight of the land puddles are going off
    private readonly int[] _soakOrder = [-1, -1, -1];

    private static readonly AOEShapeCircle _shapeAvoid = new(1f);
    private static readonly AOEShapeCircle _shapeSoak = new(1f, true);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];

    public BeyondLimits(BossModule module) : base(module)
    {
        KeepOnPhaseChange = true;
        var assignments = Service.Config.Get<UWUConfig>().BeyondLimitsAssignment(Raid).Resolve(Raid);
        var count = assignments.Count;
        for (var i = 0; i < count; ++i)
        {
            var (slot, group) = assignments[i];
            if (group >= 0)
            {
                _soakOrder[group] = slot;
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_position is not { } pos || _numBlockingCasts > 0)
        {
            return [];
        }
        _aoe[0] = slot == _soaker ? new(_shapeSoak, pos, color: Colors.SafeFromAOE) : new(_shapeAvoid, pos);
        return _aoe;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_position is { } pos && _numBlockingCasts == 0 && slot == _soaker)
        {
            hints.Add("Soak beyond limits puddle!", !actor.Position.InCircle(pos, 1f));
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x1E39 && actor.HPMP.CurHP == 1u && actor.FindStatus((uint)SID.Woken) != null)
        {
            var group = actor.OID switch
            {
                (uint)OID.Garuda => 0,
                (uint)OID.Ifrit => 1,
                (uint)OID.Titan => 2,
                _ => -1
            };
            if (group >= 0)
            {
                _position = actor.Position;
                _soaker = _soakOrder[group];
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.BeyondLimits)
        {
            _position = actor.Position;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FeatherRain or (uint)AID.WeightOfTheLandAOE)
        {
            ++_numBlockingCasts;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FeatherRain or (uint)AID.WeightOfTheLandAOE && _numBlockingCasts > 0)
        {
            --_numBlockingCasts;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BeyondLimits)
        {
            _soaker = -1;
            _position = null;
        }
    }
}

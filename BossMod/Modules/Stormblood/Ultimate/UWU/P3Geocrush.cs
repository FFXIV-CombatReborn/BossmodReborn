namespace BossMod.Stormblood.Ultimate.UWU;

sealed class P3Geocrush1(BossModule module) : Components.ProximityAOEs(module, (uint)AID.Geocrush1, 18f);

// TODO: add prediction after PATE xxx - need non-interpolated actor rotation for that...
sealed class P3Geocrush2(BossModule module) : Components.GenericAOEs(module, (uint)AID.Geocrush2)
{
    private Actor? _caster;

    //private static WDir[] _possibleOffsets = { new(14, 0), new(0, 14), new(-14, 0), new(0, -14) };
    private readonly AOEShapeCircle _shapeCrush = new(24f);

    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_caster != null)
        {
            _oneAOEInstance[0] = new(_shapeCrush, _caster.Position, _caster.CastInfo!.Rotation, Module.CastFinishAt(_caster.CastInfo));
            return _oneAOEInstance;
        }
        return [];
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_caster?.CastInfo is { } cast)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), Module.CastFinishAt(cast));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _caster = caster;
            Arena.Bounds = new ArenaBoundsCircle(NumCasts == 0 ? 16f : 12f);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _caster = null;
        }
    }

    //public override void Update()
    //{
    //    if (_caster == null || _caster.CastInfo != null)
    //        return;

    //    // TODO: find a way to get non-interpolated actor rotation...
    //    if (_prevPredictedAngle == _caster.Rotation && ++_numFramesStill > 2)
    //    {
    //        var dir = _caster.Rotation.ToDirection();
    //        _predictedPos = Arena.Center + _possibleOffsets.MinBy(o =>
    //        {
    //            var off = Arena.Center + o - _caster.Position;
    //            var proj = off.Dot(dir);
    //            return proj > 0 ? (off - proj * dir).LengthSq() : float.MaxValue;
    //        });
    //    }
    //    else
    //    {
    //        _prevPredictedAngle = _caster.Rotation; // retry on next frame
    //        _numFramesStill = 0;
    //    }
    //}
}

// boulders bury on spawn around the arena after proximity; the last remaining one becomes a bomb that is soaked later
sealed class P3GeocrushBury(BossModule module) : Components.GenericAOEs(module, (uint)AID.Bury)
{
    private readonly List<AOEInstance> _predicted = new(6);
    private static readonly AOEShapeCircle _shape = new(4.3f);

    public WPos? LastBoulder;

    // assuming proximity is true north
    private static readonly WDir[] _bombOffsets = [new(-5f, 5f), new(5f, 5f), new(-5f, 12f), new(5f, 12f), new(-11f, 11f), new(11f, 11f)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_predicted);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Bury:
                var pos = caster.Position;
                for (var i = _predicted.Count - 1; i >= 0; --i)
                {
                    if (_predicted[i].Origin.AlmostEqual(pos, 1f))
                    {
                        _predicted.RemoveAt(i);
                    }
                }
                if (_predicted.Count == 1)
                {
                    ref var last = ref CollectionsMarshal.AsSpan(_predicted)[0];
                    LastBoulder = last.Origin;
                    last.Activation = WorldState.FutureTime(8d);
                    last.Risky = false;
                }
                break;
            case (uint)AID.Burst:
                if (_predicted.Count == 1)
                {
                    CollectionsMarshal.AsSpan(_predicted)[0].Risky = true;
                }
                break;
            case (uint)AID.Geocrush2:
                var toN = (caster.Position - Arena.Center).ToAngle() - 180f.Degrees();
                var activation = WorldState.FutureTime(5.5d);
                for (var i = 0; i < _bombOffsets.Length; ++i)
                {
                    _predicted.Add(new(_shape, Arena.Center + _bombOffsets[i].Rotate(toN), default, activation));
                }
                break;
        }
    }
}

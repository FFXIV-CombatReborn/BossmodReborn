namespace BossMod.Stormblood.Ultimate.UWU;

// predict puddles under all players until actual casts start
sealed class P1FeatherRain : Components.GenericAOEs
{
    private readonly List<WPos> _predicted = [with(8)];
    private readonly List<AOEInstance> _aoes = [with(8)];
    private DateTime _activation;

    private static readonly AOEShapeCircle _shape = new(3f);

    public P1FeatherRain(BossModule module) : base(module, (uint)AID.FeatherRain)
    {
        KeepOnPhaseChange = true;
        var helpers = module.Enemies((uint)OID.Helper);
        var count = helpers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (helpers[i].CastInfo is { } cast && cast.Action.ID == WatchedAction)
            {
                _aoes.Add(new(_shape, cast.LocXZ, default, Module.CastFinishAt(cast)));
            }
        }
    }

    public bool CastsPredicted => _predicted.Count > 0;
    public bool CastsActive => _aoes.Count > 0;

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var predictedCount = _predicted.Count;
        var aoesCount = _aoes.Count;
        var totalCount = predictedCount + aoesCount;

        if (totalCount == 0)
        {
            return [];
        }

        var aoesLen = totalCount;
        if (_aoesBuffer.Length < aoesLen)
        {
            _aoesBuffer = new AOEInstance[aoesLen];
        }

        var aoes = _aoesBuffer;
        var index = 0;

        for (var i = 0; i < predictedCount; ++i)
        {
            var p = _predicted[i];
            aoes[index++] = new(_shape, p, default, _activation);
        }

        for (var i = 0; i < aoesCount; ++i)
        {
            aoes[index++] = _aoes[i];
        }

        return aoes.AsSpan(0, aoesLen);
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x1E3A && actor.OID is (uint)OID.Garuda or (uint)OID.GarudaSister)
        {
            _predicted.Clear();
            var party = Raid.WithoutSlot(false, true, true);
            var len = party.Length;
            for (var i = 0; i < len; ++i)
            {
                _predicted.Add(party[i].Position);
            }

            _activation = WorldState.FutureTime(2.5d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _predicted.Clear();
            _aoes.Add(new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.RemoveAt(0);
        }
    }
}

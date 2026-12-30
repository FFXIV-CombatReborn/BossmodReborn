namespace BossMod.Endwalker.Ultimate.DSR;

sealed class P1ShiningBladeKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.FaithUnmoving, 16f)
{
    private readonly WDir _dirToAdelphel = module.PrimaryActor.Position - module.Center; // we don't want to be knocked near adelphel
    private readonly List<Actor> _tears = module.Enemies((uint)OID.AetherialTear); // we don't want to be knocked into them

    private const float _tearRadius = 9f; // TODO: verify

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var movements = CalculateMovements(slot, actor);
        var count = movements.Count;
        if (count == 0)
        {
            return;
        }

        for (var i = 0; i < count; ++i)
        {
            var e = movements[i];
            if (!Arena.InBounds(e.to))
            {
                hints.Add("About to be knocked into wall!");
            }

            if (_tears.AnyInRadius(e.to, _tearRadius))
            {
                hints.Add("About to be knocked into tear!");
            }

            if (_dirToAdelphel.Dot(e.to - Arena.Center) > 0)
            {
                hints.Add("Aim away from boss!");
            }
        }
    }

    // TODO: consider moving that to a separate component?
    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var count = _tears.Count;
        if (count == 0)
        {
            return;
        }

        for (var i = 0; i < count; ++i)
        {
            Arena.ZoneCircle(_tears[i].Position, _tearRadius, Colors.AOE);
        }
    }
}

sealed class P1ShiningBladeFlares(BossModule module) : Components.GenericAOEs(module, (uint)AID.BrightFlare, "GTFO from explosion!")
{
    private readonly List<(WDir offset, DateTime activation)> _flares = []; // [0] = initial boss offset from center, [2] = first charge offset, [5] = second charge offset, [7] = third charge offset, [10] = fourth charge offset == [0]

    private static readonly AOEShapeCircle _shape = new(9);
    private static readonly double[] _explosionDelays = [2.4d, 2.7d, 3d, 3.5d, 3.8d, 4.2d, 4.5d, 4.9d, 5.6d, 6d, 6.3d];

    public bool Done => NumCasts > 0 && _flares.Count == 0f;

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _flares.Count;
        if (count == 0)
        {
            return [];
        }

        var max = count > 7 ? 7 : count;
        var aoesLen = max;
        if (_aoesBuffer.Length < aoesLen)
        {
            _aoesBuffer = new AOEInstance[aoesLen];
        }

        var aoes = _aoesBuffer;

        for (var i = 0; i < max; ++i)
        {
            var (offset, activation) = _flares[i];
            aoes[i] = new(_shape, (Arena.Center + offset).Quantized(), activation: activation);
        }

        return aoes.AsSpan(0, aoesLen);
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor.OID != (uint)OID.SerAdelphel || id != 0x1E43 || _flares.Count > 0)
        {
            return;
        }

        // add first flare at boss position; we can't determine direction yet
        var bossOffset = actor.Position - Arena.Center;
        if (!Utils.AlmostEqual(bossOffset.LengthSq(), Arena.Bounds.Radius * Arena.Bounds.Radius, 1f))
        {
            ReportError("Unexpected boss position");
        }

        _flares.Add((bossOffset, WorldState.FutureTime(10.6d)));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.ShiningBladeP1 && _flares.Count <= 1)
        {
            var startOffset = caster.Position - Arena.Center;
            var endOffset = spell.TargetXZ - Arena.Center;
            _flares.Clear();
            AddFlare(startOffset);
            AddShortFlares(startOffset, endOffset);
            AddLongFlares(endOffset, -endOffset);
            AddShortFlares(-endOffset, -startOffset);
            AddLongFlares(-startOffset, startOffset);
        }
    }

    private void AddShortFlares(WDir startOffset, WDir endOffset)
    {
        AddFlare((startOffset + endOffset) * 0.5f);
        AddFlare(endOffset);
    }

    private void AddLongFlares(WDir startOffset, WDir endOffset)
    {
        const float frac = 7.5f / 22f;
        AddFlare(startOffset * frac);
        AddFlare(endOffset * frac);
        AddFlare(endOffset);
    }

    private void AddFlare(WDir offset) => _flares.Add((offset, WorldState.FutureTime(_explosionDelays[_flares.Count])));

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _flares.RemoveAt(0);
        }
    }
}

sealed class P1ShiningBladeExecution(BossModule module) : Components.CastCounter(module, (uint)AID.Execution)
{
    private Actor? _target;
    private readonly DateTime _activation = module.WorldState.FutureTime(7.9d);

    private const float _executionRadius = 5f;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == actor)
        {
            if (Raid.WithoutSlot(false, true, true).AnyInRadiusExcluding(_target, _executionRadius))
            {
                hints.Add("GTFO from raid!");
            }
        }
        else if (_target != null)
        {
            if (actor.Position.InCircle(_target.Position, _executionRadius))
            {
                hints.Add("GTFO from tank!");
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_target == null)
        {
            return;
        }

        hints.AddPredictedDamage(BitMask.Build(Raid.FindSlot(_target.InstanceID)), _activation, AIHints.PredictedDamageType.Tankbuster);
        if (_target != actor)
        {
            hints.AddForbiddenZone(new SDCircle(_target.Position, _executionRadius), _activation);
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        return player == _target ? PlayerPriority.Danger : PlayerPriority.Irrelevant;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_target != null)
        {
            Arena.ZoneCircleOutline(_target.Position, _executionRadius);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ShiningBladeP1:
                _target = WorldState.Actors.Find(Module.PrimaryActor.TargetID);
                break;
            case (uint)AID.Execution:
                _target = null;
                ++NumCasts;
                break;
        }
    }
}

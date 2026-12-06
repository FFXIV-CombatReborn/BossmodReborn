namespace BossMod.Stormblood.Ultimate.UWU;

// three rock throw targets line up in configured priority order along titan's axis, then get freed by the landslides
sealed class P3Gaols(BossModule module) : Components.GenericAOEs(module)
{
    public enum State { None, TargetSelection, Fetters, Done }
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    public State CurState;
    private BitMask _targets;
    private readonly List<Actor> _targetsOrdered = new(3);
    private readonly List<(int slot, int group)> _orderBuffer = new(3);
    private int _numLandslides;
    private DateTime _fettersAt;

    private static readonly AOEShapeCircle _freefireShape = new(6f);

    private readonly List<AOEInstance> _aoes = new(3);
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (CurState != State.Fetters || _targets[slot])
        {
            return [];
        }

        _aoes.Clear();
        var party = Raid.WithSlot(true, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, target) = party[i];
            if (_targets[s])
            {
                _aoes.Add(new(_freefireShape, target.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (CurState == State.TargetSelection && _targetsOrdered.Count != 0)
        {
            var hintBuilder = new StringBuilder("Gaols: ");
            var count = _targetsOrdered.Count;
            for (var i = 0; i < count; ++i)
            {
                if (i > 0)
                {
                    hintBuilder.Append(" > ");
                }
                hintBuilder.Append(_targetsOrdered[i].Name);
            }
            hints.Add(hintBuilder.ToString());
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (_targetsOrdered.Count != 3 || CurState != State.TargetSelection || ((UWU)Module).Titan() is not { } titan)
        {
            return;
        }

        var myOrder = _targetsOrdered.IndexOf(actor);
        if (myOrder < 0)
        {
            return;
        }

        // closest target stands between titan and the center, the others line up behind
        var toBoss = (titan.Position - Arena.Center).Normalized();
        var pos = Arena.Center + toBoss * (6.7f * (1 - myOrder));

        hints.GoalZones.Add(AIHints.GoalProximity(pos, 10f, 10f));
        if (_numLandslides == 0)
        {
            hints.AddForbiddenZone(new SDInvertedRect(pos, toBoss.OrthoR(), 5f, 5f, 3f), _fettersAt);
        }
        else
        {
            hints.AddForbiddenZone(new SDPrecisePosition(pos, new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), _fettersAt);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (CurState == State.TargetSelection)
        {
            var party = Raid.WithSlot();
            var len = party.Length;
            for (var i = 0; i < len; ++i)
            {
                var (s, p) = party[i];
                if (_targets[s])
                {
                    Arena.AddCircleUnfilled(p.Position, 6f, Colors.Danger);
                }
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Fetters)
        {
            if (CurState == State.TargetSelection)
            {
                CurState = State.Fetters;
                _targets = default; // note that if target dies, fetters is applied to random player
            }
            SetTarget(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch (spell.Action.ID)
        {
            case (uint)AID.RockThrowBoss:
            case (uint)AID.RockThrowHelper:
                CurState = State.TargetSelection;
                _fettersAt = WorldState.FutureTime(4.8d);
                SetTarget(Raid.FindSlot(spell.MainTargetID));
                break;
            case (uint)AID.FreefireGaol:
                var closestSlot = -1;
                var minDistSq = float.MaxValue;
                var party = Raid.WithSlot(true, true, true);
                var len = party.Length;
                for (var i = 0; i < len; ++i)
                {
                    var (s, p) = party[i];
                    if (_targets[s] && (p.Position - caster.Position).LengthSq() is var distSq && distSq < minDistSq)
                    {
                        minDistSq = distSq;
                        closestSlot = s;
                    }
                }
                if (closestSlot >= 0)
                {
                    _targets.Clear(closestSlot);
                    if (_targets.None())
                    {
                        CurState = State.Done;
                    }
                }
                break;
            case (uint)AID.LandslideBoss:
            case (uint)AID.LandslideHelper:
                ++_numLandslides;
                break;
        }
    }

    public override void Update()
    {
        if (!_config.P3GaolsUseSigns || CurState != State.TargetSelection || _targets.NumSetBits() != 3)
        {
            return;
        }

        Span<int> slots = stackalloc int[3];
        for (var i = 0; i < 3; ++i)
        {
            var target = WorldState.Waymarks[(Sign)i];
            var slot = target != 0 ? Raid.FindSlot(target) : -1;
            if (slot < 0 || !_targets[slot] || Raid[slot] == null)
            {
                return;
            }
            slots[i] = slot;
        }

        _targetsOrdered.Clear();
        for (var i = 0; i < 3; ++i)
        {
            _targetsOrdered.Add(Raid[slots[i]]!);
        }
    }

    private void SetTarget(int slot)
    {
        if (slot < 0)
        {
            return;
        }
        _targets.Set(slot);

        // order targets by configured priority; stays empty (no hints) if priorities are not configured
        _targetsOrdered.Clear();
        _orderBuffer.Clear();
        var priorities = _config.P3GaolPriorities.Resolve(Raid);
        var count = priorities.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_targets[priorities[i].slot])
            {
                _orderBuffer.Add(priorities[i]);
            }
        }
        _orderBuffer.Sort(static (a, b) => a.group.CompareTo(b.group));
        var countOrdered = _orderBuffer.Count;
        for (var i = 0; i < countOrdered; ++i)
        {
            if (Raid[_orderBuffer[i].slot] is { } p)
            {
                _targetsOrdered.Add(p);
            }
        }
    }
}

// destroyed gaols leave sludge voidzones
sealed class P3Sludge(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.FreefireGaol, GetVoidzones, 0.9d)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.GaolSludge);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class P3SingleGaol(BossModule module) : Components.Adds(module, (uint)OID.GraniteGaol, 1, true);

sealed class P3GraniteImpact(BossModule module) : Components.CastHint(module, (uint)AID.GraniteImpactShort, "Break the rock!", true);

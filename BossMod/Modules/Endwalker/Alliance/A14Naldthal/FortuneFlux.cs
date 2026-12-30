namespace BossMod.Endwalker.Alliance.A14Naldthal;

sealed class FortuneFluxOrder(BossModule module) : BossComponent(module)
{
    public enum Mechanic { None, AOE, Knockback }

    public List<(WPos source, Mechanic mechanic, DateTime activation)> Mechanics = [with(3)];
    public int NumComplete;
    private Actor? _currentTethered;
    private Mechanic _currentMechanic;
    private DateTime activation;

    public void Reset()
    {
        Mechanics.Clear();
        NumComplete = 0;
        _currentTethered = null;
        _currentMechanic = Mechanic.None;
        activation = default;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var orderBuilder = new StringBuilder();
        var count = Mechanics.Count;
        for (var i = NumComplete; i < count; ++i)
        {
            if (i > NumComplete)
            {
                orderBuilder.Append(" > ");
            }
            orderBuilder.Append(Mechanics[i].mechanic);
        }

        var order = orderBuilder.ToString();
        if (order.Length != 0)
        {
            hints.Add($"Order: {order}");
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.FiredUp)
        {
            _currentTethered = source;
            TryAdd();
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FiredUp1AOE:
                ResetIfResolved();
                _currentMechanic = Mechanic.AOE;
                TryAdd();
                break;
            case (uint)AID.FiredUp2AOE:
            case (uint)AID.FiredUp3AOE:
                _currentMechanic = Mechanic.AOE;
                TryAdd();
                break;
            case (uint)AID.FiredUp1Knockback:
                ResetIfResolved();
                _currentMechanic = Mechanic.Knockback;
                TryAdd();
                break;
            case (uint)AID.FiredUp2Knockback:
            case (uint)AID.FiredUp3Knockback:
                _currentMechanic = Mechanic.Knockback;
                TryAdd();
                break;
            case (uint)AID.FortuneFluxAOE1:
                UpdateActivation(0, Mechanic.AOE, spell);
                break;
            case (uint)AID.FortuneFluxAOE2:
                UpdateActivation(1, Mechanic.AOE, spell);
                break;
            case (uint)AID.FortuneFluxAOE3:
                UpdateActivation(2, Mechanic.AOE, spell);
                break;
            case (uint)AID.FortuneFluxKnockback1:
                UpdateActivation(0, Mechanic.Knockback, spell);
                break;
            case (uint)AID.FortuneFluxKnockback2:
                UpdateActivation(1, Mechanic.Knockback, spell);
                break;
            case (uint)AID.FortuneFluxKnockback3:
                UpdateActivation(2, Mechanic.Knockback, spell);
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FortuneFluxAOE1 or (uint)AID.FortuneFluxAOE2 or (uint)AID.FortuneFluxAOE3 or (uint)AID.FortuneFluxKnockback1
            or (uint)AID.FortuneFluxKnockback2 or (uint)AID.FortuneFluxKnockback3)
        {
            ++NumComplete;
        }
    }

    private void ResetIfResolved()
    {
        if (NumComplete != 0 && NumComplete >= Mechanics.Count)
        {
            var tethered = _currentTethered;
            Reset();
            _currentTethered = tethered;
        }
    }

    private void TryAdd()
    {
        if (_currentTethered != null && _currentMechanic != Mechanic.None)
        {
            if (activation == default)
            {
                activation = WorldState.FutureTime(100d);
            }
            Mechanics.Add((_currentTethered.Position, _currentMechanic, activation));
            _currentTethered = null;
            _currentMechanic = Mechanic.None;
        }
    }

    private void UpdateActivation(int order, Mechanic mechanic, ActorCastInfo spell)
    {
        if (order >= Mechanics.Count)
        {
            ReportError($"Unexpected mechanic #{order}, only {Mechanics.Count} in list");
            return;
        }

        ref var m = ref Mechanics.AsSpan()[order];
        if (m.mechanic != mechanic)
        {
            ReportError($"Unexpected mechanic #{order}: started {mechanic}, expected {m.mechanic}");
            m.mechanic = mechanic;
        }

        if (!m.source.AlmostEqual(spell.LocXZ, 0.5f))
        {
            ReportError($"Unexpected mechanic #{order} position: started {spell.LocXZ}, expected {m.source}");
            m.source = spell.LocXZ;
        }

        if (m.activation != activation)
        {
            ReportError($"Several cast-start for #{order}");
        }
        m.activation = Module.CastFinishAt(spell);
    }
}

sealed class FortuneFluxAOE(BossModule module) : Components.GenericAOEs(module)
{
    private readonly FortuneFluxOrder? _order = module.FindComponent<FortuneFluxOrder>();
    private FortuneFluxKnockback? _knockback;

    private readonly AOEShapeCircle _shape = new(20f);

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {

        if (_order == null || _order.Mechanics.Count <= _order.NumComplete)
        {
            return [];
        }

        var count = _order.Mechanics.Count;
        var validCount = 0;
        for (var i = _order.NumComplete; i < count; ++i)
        {
            if (_order.Mechanics[i].mechanic == FortuneFluxOrder.Mechanic.AOE)
            {
                ++validCount;
            }
        }

        if (validCount == 0)
        {
            return [];
        }

        var aoesLen = validCount;
        if (_aoesBuffer.Length < aoesLen)
        {
            _aoesBuffer = new AOEInstance[aoesLen];
        }

        var aoes = _aoesBuffer;
        var index = 0;
        var risky = true;
        _knockback ??= Module.FindComponent<FortuneFluxKnockback>();

        for (var i = _order.NumComplete; i < count; ++i)
        {
            var m = _order.Mechanics[i];
            if (m.mechanic == FortuneFluxOrder.Mechanic.AOE)
            {
                aoes[index++] = new(_shape, m.source, default, m.activation, risky: risky);
            }
            else if (_knockback?.IsImmune(slot, m.activation) != true)
            {
                risky = false;
            }
        }
        return aoes.AsSpan(0, aoesLen);
    }
}

sealed class FortuneFluxKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private readonly FortuneFluxOrder? _order = module.FindComponent<FortuneFluxOrder>();

    private Knockback[] _sourcesBuffer = [];
    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_order == null || _order.Mechanics.Count <= _order.NumComplete)
        {
            return [];
        }

        var mechanics = _order.Mechanics;
        var countM = mechanics.Count;

        var count = 0;

        for (var i = _order.NumComplete; i < countM; ++i)
        {
            if (mechanics[i].mechanic == FortuneFluxOrder.Mechanic.Knockback)
            {
                ++count;
            }
        }

        if (count == 0)
        {
            return [];
        }

        var sourcesLen = count;
        if (_sourcesBuffer.Length < sourcesLen)
        {
            _sourcesBuffer = new Knockback[sourcesLen];
        }

        var sources = _sourcesBuffer;
        var index = 0;

        for (var i = _order.NumComplete; i < countM; ++i)
        {
            var m = _order.Mechanics[i];
            if (m.mechanic == FortuneFluxOrder.Mechanic.Knockback)
            {
                sources[index++] = new(m.source, 30f, m.activation);
            }
        }

        return sources.AsSpan(0, sourcesLen);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_order == null || _order.Mechanics.Count <= _order.NumComplete)
        {
            return;
        }

        var mechanics = CollectionsMarshal.AsSpan(_order.Mechanics);
        var len = mechanics.Length;
        for (var i = _order.NumComplete; i < len; ++i)
        {
            ref readonly var m = ref mechanics[i];
            if (m.mechanic != FortuneFluxOrder.Mechanic.Knockback || IsImmune(slot, m.activation))
            {
                continue;
            }

            var center = Arena.Center;
            ShapeDistance zone = new SDKnockbackInCircleAwayFromOrigin(center, m.source, 30f, 28f);
            if (i + 1 < len)
            {
                ref readonly var next = ref mechanics[i + 1];
                if (next.mechanic == FortuneFluxOrder.Mechanic.AOE)
                {
                    zone = new SDKnockbackInCircleAwayFromOriginPlusAOECircles(center, m.source, 30f, 28f, [next.source], 21f, 1);
                }
                else if (!IsImmune(slot, next.activation))
                {
                    zone = new SDKnockbackInCircleAwayFromOriginMulti2(center, [new(m.source, 30f), new(next.source, 30f)], 30f, 28f);
                }
            }
            hints.AddForbiddenZone(zone, m.activation);
            return;
        }
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (!Arena.InBounds(pos))
        {
            return true;
        }

        if (_order == null)
        {
            return false;
        }

        var mechanics = CollectionsMarshal.AsSpan(_order.Mechanics);
        var len = mechanics.Length;
        var afterKnockback = false;
        for (var i = _order.NumComplete; i < len; ++i)
        {
            ref readonly var m = ref mechanics[i];
            if (m.mechanic == FortuneFluxOrder.Mechanic.Knockback)
            {
                afterKnockback = true;
            }
            else if (afterKnockback && pos.InCircle(m.source, 20f))
            {
                return true;
            }
        }
        return false;
    }
}

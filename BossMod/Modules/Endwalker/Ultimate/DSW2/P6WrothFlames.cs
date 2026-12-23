namespace BossMod.Endwalker.Ultimate.DSW2;

sealed class P6WrothFlames : Components.GenericAOEs
{
    private readonly List<AOEInstance> _aoes = []; // cauterize, then flame blasts
    private WPos _startingSpot;
    private readonly DSW2 bossmodule;

    private readonly AOEShapeRect _shapeCauterize = new(80f, 11f);
    private readonly AOEShapeCross _shapeBlast = new(44f, 3f);

    public bool ShowStartingSpot => _startingSpot.X != 0 && _startingSpot.Z != 0 && NumCasts == 0;

    // assume it is activated when hraesvelgr is already in place; could rely on PATE 1E43 instead
    public P6WrothFlames(BossModule module) : base(module)
    {
        bossmodule = (DSW2)module;
        if (bossmodule._HraesvelgrP6 is Actor hraesvelgr)
        {
            _aoes.Add(new(_shapeCauterize, hraesvelgr.Position.Quantized(), hraesvelgr.Rotation, WorldState.FutureTime(8.1d)));
            _startingSpot = new(hraesvelgr.PosRot.X < 95f ? 120f : 80f, _startingSpot.Z); // assume nidhogg is at 78, prefer uptime if possible
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = (NumCasts > 0) ? 3 : 4;
        return _aoes.Count > count ? _aoes.AsSpan()[..count] : CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        if (ShowStartingSpot)
        {
            movementHints.Add(actor.Position, _startingSpot, Colors.Safe);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (ShowStartingSpot)
        {
            Arena.ZoneCircleOutline(_startingSpot, 1f, Colors.Safe);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.ScarletPrice)
        {
            if (_aoes.Count == 4)
            {
                _startingSpot = new(_startingSpot.X, actor.PosRot.Z < Arena.Center.Z ? 120f : 80f);
            }

            _aoes.Add(new(_shapeBlast, actor.Position.Quantized(), default, WorldState.FutureTime(_aoes.Count < 4 ? 11.3d : 11.8d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.CauterizeH or (uint)AID.FlameBlast)
        {
            ++NumCasts;
            if (_aoes.Count > 0)
            {
                _aoes.RemoveAt(0);
            }
        }
    }
}

sealed class P6AkhMorn(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.AkhMornFirst, 6f, 8, 8)
{
    public override void OnCastFinished(Actor caster, ActorCastInfo spell) { } // do not clear stacks on first cast

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AkhMornFirst or (uint)AID.AkhMornRest)
        {
            if (++NumFinishedStacks >= 4)
            {
                Stacks.Clear();
            }
            else
            {
                foreach (ref var s in Stacks.AsSpan())
                {
                    s.Activation = WorldState.FutureTime(1.6d);
                }
            }
        }
    }
}

sealed class P6AkhMornVoidzone(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.VoidzoneAhkMorn);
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

sealed class P6SpreadingEntangledFlames(BossModule module) : Components.UniformStackSpread(module, 4f, 5f, 2)
{
    private readonly DSW2Config _config = Service.Config.Get<DSW2Config>();
    private readonly P6WrothAssignments? _assignments = module.FindComponent<P6WrothAssignments>();
    private readonly P6HotWingTail? _wingTail = module.FindComponent<P6HotWingTail>();
    private readonly bool _voidzonesNorth = SumOffsetZ(module) < 0;
    private bool? _tail;

    private static float SumOffsetZ(BossModule module)
    {
        var sum = 0f;
        foreach (var z in module.Enemies((uint)OID.VoidzoneAhkMorn))
        {
            sum += z.PosRot.Z - module.Center.Z;
        }

        return sum;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.HotTail or (uint)AID.HotTailAOE)
        {
            _tail = true;
        }
        else if (spell.Action.ID is (uint)AID.HotWing or (uint)AID.HotWingAOE)
        {
            _tail = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (!_config.P6WrothNaurAssignments || _assignments == null)
        {
            return;
        }

        if (_assignments.MissingRoles)
        {
            hints.Add("Set party roles for Wroth assignments!");
        }
        else if (_assignments.Recovery)
        {
            hints.Add("Wroth recovery: check surviving stack partners!");
        }

        if (_assignments.IncompleteSigns)
        {
            hints.Add("Incomplete pair markers: using role priority!");
        }
    }

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        foreach (var p in SafeSpots(actor))
        {
            movementHints.Add(actor.Position, p, Colors.Safe);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        foreach (var p in SafeSpots(pc))
        {
            Arena.ZoneCircleOutline(p, 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.SpreadingFlames:
                AddSpread(actor, status.ExpireAt);
                break;
            case (uint)SID.EntangledFlames:
                AddStack(actor, status.ExpireAt);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SpreadingFlames:
                Spreads.Clear();
                break;
            case (uint)AID.EntangledFlames:
                Stacks.Clear();
                break;
        }
    }

    // note: this assumes standard positions (spreads = black debuffs = under black dragon nidhogg, etc)
    private WPos[] SafeSpots(Actor actor)
    {
        if (_config.P6WrothNaurAssignments)
        {
            // Keep the final row after Hot Wing/Tail resolves. NumAOEs falls to
            // zero before the debuffs explode and cannot identify the pattern.
            if (_tail == null || _assignments == null || _assignments.MissingRoles || !Active)
            {
                return [];
            }

            var assigned = _assignments.Slot(actor);
            ReadOnlySpan<float> positions = [-19f, -12f, -5f, 2f, 10f, 18f];
            return assigned is >= 0 and < 6
                ? [Arena.Center + new WDir(positions[assigned], _tail.Value ? (_voidzonesNorth ? 15f : -15f) : 0)]
                : [];
        }
        if (_wingTail == null)
        {
            return [];
        }

        var x = Arena.Center.X;
        var z = Arena.Center.Z + (_wingTail.NumAOEs != 1 ? default : _voidzonesNorth ? 10f : -10f);
        if (IsSpreadTarget(actor))
        {
            return
            [
                new(x - 18f, z),
                new(x - 12f, z),
                new(x - 6f, z),
                new(x, z)
            ];
        }
        else
        {
            return
            [
                new(x + 9f, z),
                new(x + 18f, z)
            ];
        }
    }
}

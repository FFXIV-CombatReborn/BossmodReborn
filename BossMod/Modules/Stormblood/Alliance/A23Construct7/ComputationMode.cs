namespace BossMod.Stormblood.Alliance.A23Construct7;

sealed class ComputationMode(BossModule module) : Components.GenericAOEs(module)
{
    private const float TowerRadius = 5.5f, SafeTowerRadius = 4.5f;
    private bool _active;
    private (int mod, DateTime deadline)? _pred;
    private readonly int[] _hpBoost = new int[PartyState.MaxAllianceSize];
    private readonly List<AOEInstance> _aoes = [with(4)];

    private static readonly (int value, WPos position)[] _towers =
    [
        (1, new(782.5f, -137f)),
        (2, new(794f, -137f)),
        (3, new(806f, -137f)),
        (4, new(817.5f, -137f))
    ];
    private static readonly AOEShapeCircle _tower = new(TowerRadius);
    private static readonly AOEShapeCustom[] _outsideTowers = BuildOutsideTowers();
    private static readonly SDInvertedUnion[] _insideTowers = BuildInsideTowers();

    private static AOEShapeCustom[] BuildOutsideTowers()
    {
        var center = A23Construct7.MainCenter;
        var shapes = new AOEShapeCustom[16];
        for (var mask = 1; mask < 16; ++mask)
        {
            List<Shape> holes = [with(4)];
            for (var i = 0; i < 4; ++i)
            {
                if ((mask & (1 << i)) != 0)
                {
                    holes.Add(new Circle(_towers[i].position, TowerRadius));
                }
            }
            shapes[mask] = new(center, [new Square(center, 30f)], holes);
        }
        return shapes;
    }

    private static SDInvertedUnion[] BuildInsideTowers()
    {
        var zones = new SDInvertedUnion[16];
        for (var mask = 1; mask < 16; ++mask)
        {
            List<ShapeDistance> circles = [with(4)];
            for (var i = 0; i < 4; ++i)
            {
                if ((mask & (1 << i)) != 0)
                {
                    circles.Add(new SDCircle(_towers[i].position, SafeTowerRadius));
                }
            }
            zones[mask] = new([.. circles]);
        }
        return zones;
    }

    private int SafeTowers(int slot, Actor actor)
    {
        var mask = 0;
        for (var i = 0; i < 4; ++i)
        {
            if (Ok(slot, actor, _towers[i].value))
            {
                mask |= 1 << i;
            }
        }
        return mask;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_pred is not var (_, deadline) || !Applies(slot, actor))
        {
            return [];
        }

        _aoes.Clear();
        if (Ok(slot, actor, 0))
        {
            for (var i = 0; i < 4; ++i)
            {
                _aoes.Add(new(_tower, _towers[i].position, default, deadline));
            }
        }
        else if (SafeTowers(slot, actor) is var mask && mask != 0)
        {
            var center = A23Construct7.MainCenter;
            _aoes.Add(new(_outsideTowers[mask], center, default, deadline, shapeDistance: _insideTowers[mask]));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        base.DrawArenaBackground(pcSlot, pc);
        if (!_active && _pred == null)
        {
            return;
        }

        var safe = Applies(pcSlot, pc) && !Ok(pcSlot, pc, 0) ? SafeTowers(pcSlot, pc) : 0;
        for (var i = 0; i < 4; ++i)
        {
            var position = _towers[i].position;
            if ((safe & (1 << i)) != 0)
            {
                Arena.ZoneCircle(position, TowerRadius, Colors.SafeFromAOE);
            }

            Arena.ZoneCircleOutline(position, TowerRadius, Colors.Border);
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != 0x1EA1A1u || !actor.Position.InCircle(new(800f, -137f), 2f))
        {
            return;
        }

        if (state == 0x00010002u)
        {
            _active = true;
        }
        else if (state == 0x00040008u)
        {
            _active = false;
            Array.Clear(_hpBoost);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var id = status.ID switch
        {
            (uint)SID.HPBoost1 => 1,
            (uint)SID.HPBoost2 => 2,
            (uint)SID.HPBoost3 => 3,
            (uint)SID.HPBoost4 => 4,
            _ => 0
        };
        if (id > 0 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _hpBoost.Length)
        {
            _hpBoost[slot] = id;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.HPBoost1 or (uint)SID.HPBoost2 or (uint)SID.HPBoost3 or (uint)SID.HPBoost4 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _hpBoost.Length)
        {
            _hpBoost[slot] = 0;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var mod = spell.Action.ID switch
        {
            (uint)AID.DivideByThree => 3,
            (uint)AID.DivideByFour => 4,
            (uint)AID.DivideByFive => 5,
            (uint)AID.Indivisible => 1,
            _ => 0
        };
        if (mod != 0)
        {
            _pred = (mod, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DivideByFour or (uint)AID.DivideByThree or (uint)AID.DivideByFive or (uint)AID.Indivisible)
        {
            _pred = null;
        }
    }

    private bool Applies(int slot, Actor actor) => _pred != null && slot >= 0 && slot < _hpBoost.Length && actor.HPMP.MaxHP - (uint)_hpBoost[slot] < 10u;

    private bool Ok(int slot, Actor actor, int towerValue)
    {
        if (_pred is not var (mod, _) || slot < 0 || slot >= _hpBoost.Length)
        {
            return false;
        }

        var hp = actor.HPMP.MaxHP - (uint)_hpBoost[slot] + (uint)towerValue;
        return mod switch
        {
            1 => hp is 2 or 3 or 5 or 7 or 11 or 13,
            _ => hp % mod == 0
        };
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Applies(slot, actor))
        {
            return;
        }

        if (!Ok(slot, actor, _hpBoost[slot]))
        {
            hints.Add(Ok(slot, actor, 0) ? "Move out of math circles!" : "Move into safe math circle!");
        }
    }
}

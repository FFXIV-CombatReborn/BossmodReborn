namespace BossMod.Stormblood.Alliance.A23Construct7;

sealed class ComputationMode(BossModule module) : BossComponent(module)
{
    private bool _active;
    private (int mod, DateTime deadline)? _pred;
    private readonly int[] _hpBoost = new int[PartyState.MaxAllianceSize];
    private readonly List<ShapeDistance> _zones = new(4);

    private static readonly (int value, WPos position)[] _towers =
    [
        (1, new(782.5f, -137f)),
        (2, new(794f, -137f)),
        (3, new(806f, -137f)),
        (4, new(817.5f, -137f))
    ];

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (!_active)
            return;
        var safeOutside = Ok(pcSlot, pc, 0);
        foreach (var (value, position) in _towers)
            Arena.ZoneCircleOutline(position, 5.5f, Ok(pcSlot, pc, value) && !safeOutside ? Colors.Safe : Colors.Border);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != 0x1EA1A1u || !actor.Position.InCircle(new(800f, -137f), 2f))
            return;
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
        if (id > 0 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
            _hpBoost[slot] = id;
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.HPBoost1 or (uint)SID.HPBoost2 or (uint)SID.HPBoost3 or (uint)SID.HPBoost4 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
            _hpBoost[slot] = 0;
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
            _pred = (mod, Module.CastFinishAt(spell));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DivideByFour or (uint)AID.DivideByThree or (uint)AID.DivideByFive or (uint)AID.Indivisible)
            _pred = null;
    }

    private bool Ok(int slot, Actor actor, int towerValue)
    {
        if (_pred is not var (mod, _) || slot < 0 || slot >= _hpBoost.Length)
            return false;
        var hp = actor.HPMP.MaxHP - (uint)_hpBoost[slot] + (uint)towerValue;
        return mod switch
        {
            1 => hp is 2 or 3 or 5 or 7 or 11 or 13,
            _ => hp % mod == 0
        };
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_pred == null || slot < 0 || slot >= _hpBoost.Length)
            return;
        if (!Ok(slot, actor, _hpBoost[slot]))
            hints.Add(Ok(slot, actor, 0) ? "Move out of math circles!" : "Move into safe math circle!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_pred is not var (_, deadline))
            return;
        _zones.Clear();
        var safeOutside = Ok(slot, actor, 0);
        foreach (var (value, position) in _towers)
        {
            if (Ok(slot, actor, value) != safeOutside)
                _zones.Add(new SDCircle(position, safeOutside ? 5.5f : 4.5f));
        }
        if (_zones.Count == 0)
            return;
        if (safeOutside)
            hints.AddForbiddenZone(new SDUnion([.. _zones]), deadline);
        else
            hints.AddForbiddenZone(new SDInvertedUnion([.. _zones]), deadline);
    }
}

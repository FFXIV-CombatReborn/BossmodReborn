namespace BossMod.Endwalker.Alliance.A22AlthykNymeia;

sealed class Hydrostasis(BossModule module) : Components.GenericKnockback(module)
{
    private readonly List<Knockback> _sources = [];

    public bool Active => _sources.Count == 3 || NumCasts > 0;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => Active ? CollectionsMarshal.AsSpan(_sources) : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.HydrostasisAOE1 or (uint)AID.HydrostasisAOE2 or (uint)AID.HydrostasisAOE3 or (uint)AID.HydrostasisAOEDelayed)
        {
            AddSource(caster.Position, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.HydrostasisAOE1 or (uint)AID.HydrostasisAOE2 or (uint)AID.HydrostasisAOE3 or (uint)AID.HydrostasisAOE0 or (uint)AID.HydrostasisAOEDelayed)
        {
            ++NumCasts;
            if (_sources.Count > 0)
            {
                _sources.RemoveAt(0);
            }
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.HydrostasisQuick)
        {
            AddSource(source.Position, WorldState.FutureTime(12d));
        }
    }

    private WPos? NextSpot(int slot)
    {
        var count = _sources.Count;
        if (!Active || count == 0 || IsImmune(slot, _sources[0].Activation))
        {
            return null;
        }

        var origin = _sources[0].Origin;
        var target = count > 1 ? _sources[1].Origin : Arena.Center;
        var toTarget = target - origin;
        var dist = toTarget.Length();
        var offset = count > 1 ? Math.Clamp(dist - 30f, 1f, 6f) : 3f;
        return origin + offset * toTarget.Normalized();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (NextSpot(slot) is { } spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 2f), _sources[0].Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (NextSpot(pcSlot) is { } spot)
        {
            Arena.ZoneCircleOutline(spot, 2f, Colors.Safe);
        }
    }

    private void AddSource(WPos pos, DateTime activation)
    {
        _sources.Add(new(pos, 28f, activation));
        _sources.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
    }
}

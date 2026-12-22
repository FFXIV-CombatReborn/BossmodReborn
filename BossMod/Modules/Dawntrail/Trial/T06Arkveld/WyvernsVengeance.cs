namespace BossMod.Dawntrail.Trial.T06Arkveld;

sealed class WyvernsVengeance(BossModule module) : Components.Exaflare(module, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WyvernsVengeance)
        {
            Lines.Add(new(caster.Position, 8f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 1.55d, 3, 3));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id is not ((uint)AID.WyvernsVengeance or (uint)AID.WyvernsVengeance1))
        {
            return;
        }
        var pos = id == (uint)AID.WyvernsVengeance ? caster.Position : spell.TargetXZ;
        var count = Lines.Count;
        for (var i = 0; i < count; ++i)
        {
            var line = Lines[i];
            if (line.Next.AlmostEqual(pos, 1f))
            {
                ++NumCasts;
                AdvanceLine(line, pos);
                if (line.ExplosionsLeft <= 0)
                {
                    Lines.RemoveAt(i);
                }
                return;
            }
        }
    }
}

sealed class WyvernsWeal(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect rect = new(60f, 3f);
    private readonly List<AOEInstance> _aoes = [with(18)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        aoes[0].Color = Colors.Danger;
        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id is not ((uint)AID.WyvernsWeal1 or (uint)AID.WyvernsWeal3))
        {
            return;
        }
        _aoes.Clear();
        var sign = id == (uint)AID.WyvernsWeal1 ? -1f : 1f;
        var origin = spell.LocXZ;
        var rot = spell.Rotation;
        var act = Module.CastFinishAt(spell);
        _aoes.Add(new(rect, origin, rot, act));
        rot += (sign * 11f).Degrees();
        act = act.AddSeconds(0.47d);
        _aoes.Add(new(rect, origin, rot, act));
        for (var i = 0; i < 16; ++i)
        {
            rot += (sign * 6f).Degrees();
            act = act.AddSeconds(0.48d);
            _aoes.Add(new(rect, origin, rot, act));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.WyvernsWeal1 or (uint)AID.WyvernsWeal2 or (uint)AID.WyvernsWeal3)
        {
            ++NumCasts;
            if (_aoes.Count != 0)
            {
                _aoes.RemoveAt(0);
            }
        }
    }
}

namespace BossMod.Heavensward.Extreme.Ex4Sephirot;

sealed class EinSof(BossModule module) : Components.GenericAOEs(module, (uint)AID.EinSofAOE)
{
    private readonly List<(Actor actor, DateTime start)> _active = [];
    private static readonly AOEShapeCircle[] _shapes = CreateShapes();

    private static AOEShapeCircle[] CreateShapes()
    {
        var shapes = new AOEShapeCircle[18];
        for (var i = 0; i < 18; ++i)
        {
            shapes[i] = new(1.5f + 0.5f * i);
        }
        return shapes;
    }

    public bool Active => _active.Count > 0;

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _active.Count;
        if (count == 0)
        {
            return [];
        }

        var aoesLen = count;
        if (_aoesBuffer.Length < aoesLen)
        {
            _aoesBuffer = new AOEInstance[aoesLen];
        }

        var aoes = _aoesBuffer;
        var now = WorldState.CurrentTime;
        for (var i = 0; i < count; ++i)
        {
            var (orb, start) = _active[i];
            var radius = Math.Clamp((float)(now - start).TotalSeconds - 1.5f, 1.5f, 10f);
            aoes[i] = new(_shapes[(int)MathF.Ceiling((radius - 1.5f) * 2f)], orb.Position);
        }
        return aoes.AsSpan(0, aoesLen);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        switch (state)
        {
            case 0x00040008u:
                if (_active.FindIndex(a => a.actor == actor) < 0)
                {
                    _active.Add((actor, WorldState.CurrentTime));
                }
                break;
            case 0x00010200u:
                var count = _active.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_active[i].actor == actor)
                    {
                        _active.RemoveAt(i);
                        break;
                    }
                }
                break;
        }
    }
}

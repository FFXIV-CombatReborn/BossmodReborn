namespace BossMod.Shadowbringers.Extreme.Ex4RubyWeapon;

sealed class RubySphereSpread(BossModule module) : Components.UniformStackSpread(module, 0f, 4f)
{
    private DateTime _lastWave;
    private int _waves;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.RubySphere && Spreads.TrueForAll(spread => spread.Target != actor))
        {
            AddSpread(actor, WorldState.FutureTime(5.1d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.RubySphere || Spreads.Count == 0 || WorldState.CurrentTime < _lastWave.AddSeconds(1))
        {
            return;
        }

        _lastWave = WorldState.CurrentTime;
        if (++_waves == 3)
        {
            Clear();
            return;
        }

        foreach (ref var spread in CollectionsMarshal.AsSpan(Spreads))
        {
            spread.Activation = WorldState.FutureTime(3d);
        }
    }

    public override void Update()
    {
        if (Spreads.Count != 0 && Spreads[0].Activation.AddSeconds(1.5d) < WorldState.CurrentTime)
        {
            Clear();
        }
    }

    private void Clear()
    {
        Spreads.Clear();
        _waves = 0;
    }
}

sealed class RubySphereMines(BossModule module) : Components.VoidzoneAtCastTarget(module, 2.5f, (uint)AID.RubySphere, AliveSpheres, 0.9d)
{
    private static readonly AOEShapeCircle _burst = new(6f);
    private readonly List<AOEInstance> _aoes = [];

    private static IEnumerable<Actor> AliveSpheres(BossModule module) => Components.Voidzone.AliveActors(module, (uint)OID.RubySphere);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        foreach (ref readonly var aoe in base.ActiveAOEs(slot, actor))
        {
            _aoes.Add(aoe);
        }

        var party = Raid.WithoutSlot(false, true, true);
        foreach (var sphere in Module.Enemies((uint)OID.RubySphere))
        {
            if (sphere.IsDead)
            {
                continue;
            }

            foreach (var player in party)
            {
                if (player.Position.InCircle(sphere.Position, Shape.Radius))
                {
                    _aoes.Add(new(_burst, sphere.Position));
                    break;
                }
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void Update()
    {
        base.Update();
        _predictedByEvent.RemoveAll(prediction => prediction.time.AddSeconds(1.5d) < WorldState.CurrentTime);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.RubySphereBurst)
        {
            _predictedByEvent.RemoveAll(prediction => prediction.pos.InCircle(caster.Position, 0.5f));
        }
    }
}

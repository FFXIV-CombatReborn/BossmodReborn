namespace BossMod.Stormblood.Raid.O1NAlteRoite;

sealed class FireOrbs(BossModule module) : Components.GenericAOEs(module)
{
    public struct Orb(Actor actor, DateTime explosion)
    {
        public readonly Actor Actor = actor;
        public DateTime Explosion = explosion;
        public WPos? Destination;
        public readonly WPos Position => Destination ?? Actor.Position;
    }

    private static readonly AOEShapeCircle circle = new(8f);
    private const float PushDistance = 12f;
    private const float MaxOrbRadius = 19.66f;
    private const double WarningTime = 5d;
    public readonly List<Orb> Orbs = [];
    private readonly List<AOEInstance> _aoes = [];
    private BreathWingKB? _breathWing;
    private DownburstKB? _downburst;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var deadline = WorldState.FutureTime(WarningTime);
        var orbs = CollectionsMarshal.AsSpan(Orbs);
        for (var i = 0; i < orbs.Length; ++i)
        {
            ref readonly var orb = ref orbs[i];
            if (!orb.Actor.IsDead && (orb.Destination != null || orb.Explosion <= deadline))
            {
                _aoes.Add(new(circle, orb.Position.Quantized(), default, orb.Explosion, risky: !KnockedBackBefore(slot, orb.Explosion)));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    private bool KnockedBackBefore(int slot, DateTime explosion)
    {
        _breathWing ??= Module.FindComponent<BreathWingKB>();
        _downburst ??= Module.FindComponent<DownburstKB>();
        return KnockedBackBefore(_breathWing, slot, explosion) || KnockedBackBefore(_downburst, slot, explosion);
    }

    private static bool KnockedBackBefore(OrbAwareKnockback? kb, int slot, DateTime explosion)
        => kb?.Source is Components.GenericKnockback.Knockback source && source.Activation < explosion && !kb.IsImmune(slot, source.Activation);

    public bool DangerousAt(WPos pos, DateTime before)
    {
        var orbs = CollectionsMarshal.AsSpan(Orbs);
        for (var i = 0; i < orbs.Length; ++i)
        {
            ref readonly var orb = ref orbs[i];
            if (!orb.Actor.IsDead && orb.Explosion <= before && pos.InCircle(orb.Position, 8f))
            {
                return true;
            }
        }
        return false;
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.BallOfFire)
        {
            Orbs.Add(new(actor, WorldState.FutureTime(17d)));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.BallOfFire)
        {
            var count = Orbs.Count;
            for (var i = 0; i < count; ++i)
            {
                if (Orbs[i].Actor == actor)
                {
                    Orbs.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Burn:
            case (uint)AID.Burn1:
                var orbs = CollectionsMarshal.AsSpan(Orbs);
                for (var i = 0; i < orbs.Length; ++i)
                {
                    ref var orb = ref orbs[i];
                    if (orb.Actor == caster)
                    {
                        orb.Explosion = Module.CastFinishAt(spell);
                        orb.Destination = null;
                        return;
                    }
                }
                break;
            case (uint)AID.BreathWing:
                PredictPush(spell.Rotation.ToDirection(), Module.CastFinishAt(spell, 1.1d));
                break;
            case (uint)AID.Downburst:
                PredictPush(default, Module.CastFinishAt(spell, 1.1d));
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Burn or (uint)AID.Burn1)
        {
            OnActorDestroyed(caster);
        }
    }

    public override void Update()
    {
        var orbs = CollectionsMarshal.AsSpan(Orbs);
        for (var i = 0; i < orbs.Length; ++i)
        {
            ref var orb = ref orbs[i];
            if (orb.Destination is WPos dest && orb.Actor.Position.AlmostEqual(dest, 0.5f))
            {
                orb.Destination = null;
            }
        }
    }

    private void PredictPush(WDir direction, DateTime pushAt)
    {
        var center = Arena.Center;
        var orbs = CollectionsMarshal.AsSpan(Orbs);
        for (var i = 0; i < orbs.Length; ++i)
        {
            ref var orb = ref orbs[i];
            if (orb.Explosion <= pushAt.AddSeconds(1.5d) || orb.Actor.CastInfo != null)
            {
                continue;
            }
            var pos = orb.Actor.Position;
            var dir = direction;
            if (dir == default)
            {
                var offset = pos - center;
                if (offset.LengthSq() < 0.01f)
                {
                    continue;
                }
                dir = offset.Normalized();
            }
            orb.Destination = Push(pos, dir, center);
        }
    }

    private static WPos Push(WPos from, WDir dir, WPos center)
    {
        var to = from + PushDistance * dir;
        if ((to - center).LengthSq() <= MaxOrbRadius * MaxOrbRadius)
        {
            return to;
        }
        var f = from - center;
        var b = f.Dot(dir);
        var c = f.LengthSq() - MaxOrbRadius * MaxOrbRadius;
        var t = -b + MathF.Sqrt(Math.Max(b * b - c, default));
        return from + Math.Clamp(t, default, PushDistance) * dir;
    }
}

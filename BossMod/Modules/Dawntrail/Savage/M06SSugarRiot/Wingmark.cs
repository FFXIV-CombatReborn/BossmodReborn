namespace BossMod.Dawntrail.Savage.M06SSugarRiot;

sealed class Wingmark(BossModule module) : Components.GenericKnockback(module)
{
    private DateTime activation;
    private BitMask wingmark;
    public BitMask StunStatus;
    private SingleDoubleStyle1? _aoe = module.FindComponent<SingleDoubleStyle1>();
    private readonly Knockback[] _kb = new Knockback[1];
    private readonly M06SSugarRiotConfig _config = Service.Config.Get<M06SSugarRiotConfig>();
    private static readonly WDir[] _corners = [new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f)];

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_config.UseWTFDIG || !wingmark[slot])
        {
            return;
        }
        _aoe ??= Module.FindComponent<SingleDoubleStyle1>();
        if (_aoe == null || _aoe.AOEs.Count == 0)
        {
            return;
        }
        for (var i = 0; i < 4; ++i)
        {
            var corner = Arena.Center + 20f * _corners[i];
            if (!DestinationUnsafe(slot, actor, corner - 3f * _corners[i]) && !DestinationUnsafe(slot, actor, corner - 8f * _corners[i]))
            {
                hints.AddForbiddenZone(new SDCircle(corner, 34f), activation);
                hints.ForbiddenDirections.Add((Angle.FromDirection(corner - actor.Position) + 180f.Degrees(), 178f.Degrees(), activation));
                return;
            }
        }
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (wingmark[slot] && Math.Max(0d, (activation - WorldState.CurrentTime).TotalSeconds) < 8.7d)
        {
            _kb[0] = new(actor.Position, 34f, activation, default, actor.Rotation, Kind.DirForward);
            return _kb;
        }
        return [];
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        _aoe ??= Module.FindComponent<SingleDoubleStyle1>();
        if (_aoe != null)
        {
            var aoes = _aoe.ActiveAOEs(slot, actor);
            var len = aoes.Length;
            for (var i = 0; i < len; ++i)
            {
                ref readonly var aoe = ref aoes[i];
                if (aoe.Check(pos))
                {
                    return true;
                }
            }
        }
        return !Arena.InBounds(pos);
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Wingmark)
        {
            activation = status.ExpireAt;
            wingmark[Raid.FindSlot(actor.InstanceID)] = true;
        }
        else if (status.ID == (uint)SID.Stun)
        {
            StunStatus[Raid.FindSlot(actor.InstanceID)] = true;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Wingmark)
        {
            wingmark[Raid.FindSlot(actor.InstanceID)] = false;
        }
        else if (status.ID == (uint)SID.Stun)
        {
            StunStatus[Raid.FindSlot(actor.InstanceID)] = false;
        }
    }
}

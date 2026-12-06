namespace BossMod.Stormblood.Ultimate.UWU;

// four nails spawn, three of them clustered; the cluster direction becomes 'relative north' for the rest of the phase
sealed class P2Nails(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _nails = new(4);
    private readonly List<Actor> _killOrder = new(4);
    private readonly List<WPos> _killed = new(4);
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    public Angle RelativeNorth;

    public bool Active
    {
        get
        {
            var count = _nails.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_nails[i].IsTargetable)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public WPos? LastNailPosition => _killOrder.Count == 4 ? _killOrder[3].Position : _killed.Count == 4 ? _killed[3] : null;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _nails.Count;
        for (var i = 0; i < count; ++i)
        {
            var n = _nails[i];
            Arena.Actor(n);
            if (!n.IsDead)
            {
                Arena.AddCircleUnfilled(n.Position, n.HitboxRadius, Colors.Object);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_killOrder.Count == 4 && _killed.Count < 4)
        {
            var sb = new StringBuilder("Nail order: ");
            for (var i = 0; i < 4; ++i)
            {
                if (i > 0)
                {
                    sb.Append(" > ");
                }
                sb.Append(DirectionName(_killOrder[i].Position));
            }
            hints.Add(sb.ToString());
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID != (uint)OID.InfernalNail)
        {
            return;
        }

        _nails.Add(actor);
        if (_nails.Count != 4)
        {
            return;
        }

        // centroid of clustered nails (ones that have another nail within 9y)
        var sum = new WDir();
        var numClustered = 0;
        Span<bool> clustered = stackalloc bool[4];
        clustered.Clear();
        for (var i = 0; i < 4; ++i)
        {
            var pos = _nails[i].Position;
            for (var j = 0; j < 4; ++j)
            {
                if (i != j && _nails[j].Position.InCircle(pos, 9f))
                {
                    sum += pos - Arena.Center;
                    ++numClustered;
                    clustered[i] = true;
                    break;
                }
            }
        }
        if (numClustered == 0)
        {
            return;
        }

        _killOrder.Clear();
        if (_config.P2NailOrder == UWUConfig.NailKillOrder.ZNails)
        {
            for (var pass = 0; pass < 2; ++pass)
            {
                for (var cardinal = 0; cardinal < 2; ++cardinal)
                {
                    for (var i = 0; i < 4; ++i)
                    {
                        if (clustered[i] == (pass == 1) && IsCardinal(_nails[i].Position) == (cardinal == 1))
                        {
                            _killOrder.Add(_nails[i]);
                        }
                    }
                }
            }
            if (_killOrder.Count != 4)
            {
                _killOrder.Clear();
            }
        }

        RelativeNorth = Angle.FromDirection(sum / numClustered);
        if (Module.FindComponent<BossPositioning>() is { } positioning)
        {
            positioning.DesiredPosition = Arena.Center + RelativeNorth.ToDirection() * 4f;
            positioning.DesiredRotation = RelativeNorth;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        Actor? next = null;
        var countOrder = _killOrder.Count;
        for (var i = 0; i < countOrder; ++i)
        {
            if (!_killOrder[i].IsDead)
            {
                next = _killOrder[i];
                break;
            }
        }

        var count = _nails.Count;
        for (var i = 0; i < count; ++i)
        {
            var n = _nails[i];
            if (hints.FindEnemy(n) is { } e)
            {
                e.ForbidDOTs = true;
                var stacked = n.FindStatus(1544u)?.Extra >= 2;
                if (countOrder == 0)
                {
                    e.Priority = n.PendingHPRatio > 0.5f || stacked ? 1 : AIHints.Enemy.PriorityForbidden;
                }
                else if (n == next && stacked)
                {
                    e.Priority = 2;
                }
                else
                {
                    e.Priority = n.PendingHPRatio > 0.5f ? 1 : AIHints.Enemy.PriorityForbidden;
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.InfernalSurge)
        {
            _killed.Add(caster.Position);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.InfernalNail)
        {
            _nails.Remove(actor);
        }
    }

    private bool IsCardinal(WPos pos)
    {
        var deg = Math.Abs((pos - Arena.Center).ToAngle().Deg) % 90f;
        return deg < 22.5f || deg > 67.5f;
    }

    private string DirectionName(WPos pos)
    {
        var index = (int)MathF.Round((pos - Arena.Center).ToAngle().Deg / 45f);
        return index switch
        {
            0 => "S",
            1 => "SE",
            2 => "E",
            3 => "NE",
            4 or -4 => "N",
            -3 => "NW",
            -2 => "W",
            -1 => "SW",
            _ => "?"
        };
    }
}

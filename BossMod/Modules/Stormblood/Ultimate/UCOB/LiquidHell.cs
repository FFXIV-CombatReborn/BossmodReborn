namespace BossMod.Stormblood.Ultimate.UCOB;

abstract class LiquidHellBase(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.LiquidHell, GetVoidzones, 1.3d) // 1.8
{
    private readonly List<Actor> _voidzones = module.Enemies((uint)OID.VoidzoneLiquidHell);

    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.VoidzoneLiquidHell);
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

    public int NumSources
    {
        get
        {
            var res = 0;
            var count = _voidzones.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_voidzones[i].EventState != 7)
                {
                    ++res;
                }
            }
            return res;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // we only add hints for spawned fireballs since the activation is so delayed
        // this helps party not kill themselves during blackfire trio, and gives ranged lots of extra room in p1
        var count = _voidzones.Count;
        for (var i = 0; i < count; ++i)
        {
            var z = _voidzones[i];
            if (z.EventState != 7)
            {
                hints.AddForbiddenZone(Shape, z.Position); // activation: spawn.AddSeconds(ActivationDelay)
            }
        }
    }
}

sealed class LiquidHell(BossModule module) : LiquidHellBase(module);

// adds phase: R1 baits the five puddles along a fixed path at the south edge
sealed class P3LiquidHell(BossModule module) : LiquidHellBase(module)
{
    private DateTime _nextCast = module.WorldState.FutureTime(8.2d);
    private readonly List<Actor> _twintania = module.Enemies((uint)OID.Twintania);

    private static readonly WPos[] _fixedBaits = [new(9f, 17f), new(4.5f, 17.8f), new(-0.2f, 18f), new(-4f, 17.3f), new(-7.2f, 15.3f)];

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (assignment == BaiterRole() && _twintania.Count != 0 && NumCasts < 5)
        {
            hints.AddForbiddenZone(new SDPrecisePosition(_fixedBaits[NumCasts], new(0f, 1f), 0.5f, actor.Position, 0.1f), _nextCast);
            return;
        }

        base.AddAIHints(slot, actor, assignment, hints);
    }

    private PartyRolesConfig.Assignment BaiterRole()
    {
        if (!Service.Config.Get<UCOBConfig>().UseNAUR)
        {
            return PartyRolesConfig.Assignment.R1;
        }

        var roles = Service.Config.Get<PartyRolesConfig>().AssignmentsPerSlot(Raid);
        return roles.Length == 0 ? PartyRolesConfig.Assignment.R1 : UCOBNaur.PhysRangedAssignment(Raid, roles);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);

        if (spell.Action.ID == WatchedAction)
        {
            _nextCast = WorldState.FutureTime(1.2d);
        }
        if (NumCasts >= 5)
        {
            _nextCast = default;
        }
    }
}

sealed class P1LiquidHell(BossModule module) : LiquidHellBase(module)
{
    public override bool KeepOnPhaseChange => true;

    public enum BaitMode
    {
        None,
        Proximity,
        Random
    }

    BaitMode Mode;
    DateTime NextCast;
    private readonly PartyRolesConfig _config = Service.Config.Get<PartyRolesConfig>();
    private readonly Hatch _hatch = module.FindComponent<Hatch>()!;
    private P1Fireball? _fireball;
    private readonly List<Actor> _neurolinks = module.Enemies((uint)OID.Neurolink);

    public BitMask Baiters;

    public void Reset(double delay, BaitMode mode)
    {
        Mode = mode;
        NextCast = WorldState.FutureTime(delay);
        NumCasts = 0;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);

        if (spell.Action.ID == WatchedAction)
        {
            NextCast = WorldState.FutureTime(1.2d);

            if (Mode == BaitMode.Random && !Baiters.Any())
            {
                var raid = Raid.WithSlot(false, true, true);
                var len = raid.Length;
                var targetPos = spell.TargetXZ;
                for (var i = 0; i < len; ++i)
                {
                    var p = raid[i];
                    if (p.Item2.Position.InCircle(targetPos, 1f))
                    {
                        Baiters.Set(p.Item1);
                    }
                }
            }
        }

        if (NumCasts >= 5)
        {
            NextCast = default;
            Mode = BaitMode.None;
            Baiters.Reset();
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (Mode == BaitMode.Proximity)
        {
            var assignments = _config.SlotsPerAssignment(Raid);

            if (assignments.Length == 0)
            {
                return;
            }

            bool isBaiter;

            var slotR1 = assignments[(int)PartyRolesConfig.Assignment.R1];
            if (_hatch.IsTarget(slotR1))
            {
                isBaiter = assignment == PartyRolesConfig.Assignment.H1;
            }
            else
            {
                isBaiter = assignment == PartyRolesConfig.Assignment.R1;
            }

            if (isBaiter)
            {
                hints.AddForbiddenZone(new SDCircle(Module.PrimaryActor.Position, 18f), NextCast);
                var center = Arena.Center;
                // encourage baiter to stay on the opposite half of the arena, because it tends to walk itself into a corner otherwise
                hints.AddForbiddenZone(new SDInvertedCone(Module.PrimaryActor.Position, 50f, Module.PrimaryActor.DirectionTo(center).ToAngle(), 45f.Degrees()), DateTime.MaxValue);

                // encourage baiter to stay on arena edge if possible
                hints.GoalZones.Add(p => p.InDonut(center, 18, 22) ? 0.1f : 0);

                // don't drop on neurolinks
                var countN = _neurolinks.Count;
                for (var i = 0; i < countN; ++i)
                {
                    hints.AddForbiddenZone(new SDCircle(_neurolinks[i].Position, 7f), NextCast);
                }
            }
            else
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(Module.PrimaryActor.Position, 16f, 0.1f));
            }
        }

        if (Mode == BaitMode.Random)
        {
            if (NumCasts == 0 && Module.PrimaryActor.TargetID != actor.InstanceID && !_hatch.IsTarget(slot) && assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.MT))
            {
                hints.AddForbiddenZone(new SDCircle(Module.PrimaryActor.Position, 6f), NextCast);
            }
            if (_fireball == null)
            {
                var comp = Module.FindComponent<P1Fireball>();
                if (comp != null)
                {
                    _fireball = comp;
                }
                else
                {
                    return;
                }
            }
            if (Baiters[slot] && _fireball.Destination is var dest && dest != default)
            {
                hints.AddForbiddenZone(new SDInvertedCircle(dest, 11f), NextCast.AddSeconds(1.2d * (4 - NumCasts)));
                hints.AddForbiddenZone(new SDCircle(dest, 7f), NextCast);
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor) => Baiters[playerSlot] ? PlayerPriority.Danger : PlayerPriority.Irrelevant;

    public override void Update()
    {
        base.Update();

        if (Mode == BaitMode.Proximity)
        {
            var origin = Module.PrimaryActor.Position;

            var farthestSlot = -1;
            var farthestDistanceSq = -1f;
            var raid = Raid.WithSlot(false, true, true);
            var len = raid.Length;

            for (var i = 0; i < len; ++i)
            {
                var (slot, actor) = raid[i];
                var distanceSq = (actor.Position - origin).LengthSq();

                if (distanceSq > farthestDistanceSq)
                {
                    farthestDistanceSq = distanceSq;
                    farthestSlot = slot;
                }
            }

            Baiters = farthestSlot >= 0 ? BitMask.Build(farthestSlot) : default;
        }
    }
}

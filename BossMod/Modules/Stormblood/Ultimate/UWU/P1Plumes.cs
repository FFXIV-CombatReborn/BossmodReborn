namespace BossMod.Stormblood.Ultimate.UWU;

// satin plumes apply raidwide sleep after about 21 seconds
sealed class P1Plumes(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor plume, DateTime spawn)> _plumes = [];

    public bool Active
    {
        get
        {
            var count = _plumes.Count;
            for (var i = 0; i < count; ++i)
            {
                var p = _plumes[i].plume;
                if (p.IsTargetable || p.OID == (uint)OID.RazorPlume)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _plumes.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.Actor(_plumes[i].plume);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // main tank just keeps garuda
        if (Module.PrimaryActor.TargetID == actor.InstanceID)
        {
            return;
        }

        var dest = Module.PrimaryActor.Position + new WDir(default, 3f);
        var count = _plumes.Count;
        for (var i = 0; i < count; ++i)
        {
            var (plume, spawn) = _plumes[i];
            if (hints.FindEnemy(plume) is not { } enemy)
            {
                continue;
            }

            enemy.ForbidDOTs = true;
            enemy.DesiredPosition = dest;

            switch (plume.OID)
            {
                case (uint)OID.SpinyPlume:
                    // spiny plume should only be killed by someone who can take the thermal low cleanse; untethered plume is OT's job
                    if (plume.Tether.ID == 0u)
                    {
                        if (assignment != PartyRolesConfig.Assignment.OT)
                        {
                            enemy.Priority = AIHints.Enemy.PriorityForbidden;
                        }
                    }
                    else
                    {
                        enemy.Priority = 0;
                    }

                    if (plume.PendingHPRatio < 0.15f)
                    {
                        var stacks = WorldState.Actors.Find(plume.TargetID)?.FindStatus((uint)SID.ThermalLow, DateTime.MaxValue)?.Extra ?? 0;
                        enemy.Priority = stacks == 2 ? 1 : AIHints.Enemy.PriorityForbidden;
                    }
                    break;
                case (uint)OID.SatinPlume:
                    // prioritize when it is about to cast sleep
                    enemy.Priority = spawn.AddSeconds(20.7d) < WorldState.FutureTime(5d) ? 1 : 0;
                    break;
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.SpinyPlume or (uint)OID.SatinPlume or (uint)OID.RazorPlume)
        {
            _plumes.Add((actor, WorldState.CurrentTime));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        var count = _plumes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_plumes[i].plume == actor)
            {
                _plumes.RemoveAt(i);
                return;
            }
        }
    }
}

// friction stacks should be taken next to the spiny shield bubble, so that party can step in afterwards
sealed class P1Friction(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Friction, 5f, 8)
{
    private readonly List<Actor> _bubbles = module.Enemies((uint)OID.SpinyShield);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_bubbles.Count == 0)
        {
            return;
        }

        var bubble = _bubbles[0].Position;
        var target = bubble + (Arena.Center - bubble).Normalized() * 6f;

        hints.AddForbiddenZone(new SDInvertedCircle(target, 5f), DateTime.MaxValue);

        if (IsStackTarget(actor))
        {
            hints.AddForbiddenZone(new SDInvertedCircle(target, 2f), Stacks[0].Activation);
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

// in at least 1 pull, bubble lasts 23 seconds
// thermal low stacks are cleansed by stepping into the bubble; the configured order decides who cleanses when
// TODO: rewrite to use status gain/lose event, we can occasionally cleanse too early here
sealed class P1SpinyShield : BossComponent
{
    public BitMask Forbidden;
    public DateTime Deadline = DateTime.MaxValue;

    private int _numFrictions;
    private int _numStorm1s;
    private int _numStorm2s;
    private WPos? _pending;
    private Actor? _bubble;
    private DateTime _nextCleanse;
    private int _nextCleanseSlot = -1;
    private readonly int[] _cleanseOrder = [-1, -1, -1];
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    private const float Radius = 6f;

    public P1SpinyShield(BossModule module) : base(module)
    {
        var assignments = _config.P1Friction.Resolve(Raid);
        var count = assignments.Count;
        for (var i = 0; i < count; ++i)
        {
            var (slot, group) = assignments[i];
            if (group >= 0)
            {
                _cleanseOrder[group] = slot;
            }
        }
    }

    private WPos? Bubble => _bubble?.Position ?? _pending;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Bubble is { } e && !Forbidden[pcSlot])
        {
            Arena.AddCircleUnfilled(e, Radius, pc.Position.InCircle(e, Radius) ? Colors.Safe : Colors.Danger, 2f);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (Bubble is { } e && Forbidden[pcSlot])
        {
            Arena.ZoneCircle(e, Radius, Colors.AOE);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Bubble is not { } e)
        {
            return;
        }

        var forbidden = Forbidden[slot];
        if (forbidden == actor.Position.InCircle(e, Radius))
        {
            hints.Add(forbidden ? "GTFO from bubble!" : "Go to bubble!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Bubble is not { } e)
        {
            return;
        }

        if (Forbidden[slot])
        {
            hints.AddForbiddenZone(new SDCircle(e, Radius));
        }
        else
        {
            hints.AddForbiddenZone(new SDInvertedCircle(e, Radius), Deadline);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Gigastorm:
                // gigastorm = spiny plume spawn; everyone with thermal low (probably OT) should stay out
                _pending = caster.Position;
                Forbidden = default;
                var party = Raid.WithSlot();
                var len = party.Length;
                for (var i = 0; i < len; ++i)
                {
                    ref readonly var p = ref party[i];
                    if (p.Item2.FindStatus((uint)SID.ThermalLow, DateTime.MaxValue) != null)
                    {
                        Forbidden.Set(p.Item1);
                    }
                }
                break;
            case (uint)AID.SuperCyclone2:
                ++_numStorm2s;
                if (_numStorm2s == 1)
                {
                    // first cyclone2 cast: predetermined soakers should move back out of the bubble
                    for (var i = 0; i < 3; ++i)
                    {
                        if (_cleanseOrder[i] >= 0)
                        {
                            Forbidden.Set(_cleanseOrder[i]);
                        }
                    }
                }
                else if (_numStorm2s < 3 || _config.P1FastAwaken)
                {
                    _nextCleanse = WorldState.FutureTime(2d);
                    var ix = _numStorm2s - 1;
                    _nextCleanseSlot = ix < 3 ? _cleanseOrder[ix] : -1;
                }
                break;
            case (uint)AID.SuperCyclone1:
                // immediate party cleanse is triggered after friction 1, at this point everyone should step out to keep their next stack
                if (++_numStorm1s == 5)
                {
                    Forbidden = new(0xFF);
                }
                break;
            case (uint)AID.Friction:
                ++_numFrictions;
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        // don't do anything for status gain triggered on OT when component activates
        if (_numFrictions == 0)
        {
            return;
        }

        // friction 2: first cleanse pops as soon as they gain the status; the other two pop on a fixed delay
        if (status.ID == (uint)SID.ThermalLow && status.Extra == 2 && _cleanseOrder[0] >= 0 && Raid.FindSlot(actor.InstanceID) == _cleanseOrder[0])
        {
            Forbidden.Clear(_cleanseOrder[0]);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.SpinyShield)
        {
            _bubble = actor;
            _pending = null;
        }
    }

    public override void Update()
    {
        if (_bubble?.EventState == 7)
        {
            _bubble = null;
        }

        // first target cleanses as soon as whole party is safe
        if (_numFrictions == 0 && Forbidden.NumSetBits() == 1 && AllAllowedHaveThermalHigh())
        {
            Forbidden.Reset();
        }

        if (_nextCleanse != default && WorldState.CurrentTime >= _nextCleanse)
        {
            if (_nextCleanseSlot >= 0)
            {
                Forbidden.Clear(_nextCleanseSlot);
            }
            _nextCleanse = default;
            _nextCleanseSlot = -1;
        }
    }

    private bool AllAllowedHaveThermalHigh()
    {
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var p = ref party[i];
            if (!Forbidden[p.Item1] && p.Item2.FindStatus((uint)SID.ThermalHigh) == null)
            {
                return false;
            }
        }
        return true;
    }
}

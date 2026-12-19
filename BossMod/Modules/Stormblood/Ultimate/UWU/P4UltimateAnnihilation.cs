namespace BossMod.Stormblood.Ultimate.UWU;

// orbs spawn one at a time and have to be soaked (MT soaks all, OT helps with the first two or all of them); rest of the party follows a fixed dodge pattern
sealed class P4UltimateAnnihilation(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _orbs = module.Enemies((uint)OID.Aetheroplasm);
    private int _explosions;
    private WPos _lastOrb;
    private WPos _partyDodgeBasis;
    private bool _stackDone;
    private int _windTarget = -1;
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();

    private const float Radius = 6f;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var orb = _orbs[i];
            if (!orb.IsDead)
            {
                Arena.Actor(orb, Colors.Object, true);
                Arena.AddCircleUnfilled(orb.Position, Radius, Colors.Object);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.WeightOfTheLandAOE:
                if (_stackDone)
                {
                    _partyDodgeBasis = spell.LocXZ;
                }
                break;
            case (uint)AID.InfernoHowl:
                if (_windTarget < 0)
                {
                    _windTarget = Raid.FindSlot(spell.TargetID);
                }
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Aetheroplasm:
                ++_explosions;
                _lastOrb = caster.Position;
                break;
            case (uint)AID.FlamingCrush:
                _stackDone = true;
                break;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_explosions >= 4)
        {
            return;
        }

        var soaking = assignment == PartyRolesConfig.Assignment.MT || (_explosions < 2 || _config.AnnihilationOrbSoaks == UWUConfig.AnnihilationOrbs.Orbs2222) && assignment == PartyRolesConfig.Assignment.OT;

        var orb = _lastOrb;
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_orbs[i].IsDead)
            {
                orb = _orbs[i].Position;
                break;
            }
        }

        switch (assignment)
        {
            // dps with thermal low handles the mesohigh tether; can move early since they won't get in anyone's way
            case PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 when actor.FindStatus((uint)SID.ThermalLow) != null:
                if (_stackDone)
                {
                    if (WorldState.Actors.Find(Module.PrimaryActor.Tether.Target) is { } tetherTarget && tetherTarget != actor)
                    {
                        var toGaruda = tetherTarget.DirectionTo(Module.PrimaryActor);
                        hints.AddForbiddenZone(new SDPrecisePosition(tetherTarget.Position + toGaruda * 3f, new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f));
                    }
                    else
                    {
                        // take tether around C (rect so we can dodge feather rain)
                        hints.AddForbiddenZone(new SDInvertedRect(new WPos(100f, 105f), new WPos(100f, 110f), 1f), DateTime.MaxValue);
                    }
                }
                break;

            // dps have no particular job, dodge north
            case PartyRolesConfig.Assignment.M1:
            case PartyRolesConfig.Assignment.M2:
            case PartyRolesConfig.Assignment.R1:
            case PartyRolesConfig.Assignment.R2:
                if (_partyDodgeBasis != default)
                {
                    hints.AddForbiddenZone(new SDInvertedCircle(new(96f, 84f), 1f), DateTime.MaxValue);
                }
                break;

            // tanks walk into where first orb will spawn
            case PartyRolesConfig.Assignment.MT:
            case PartyRolesConfig.Assignment.OT:
                if (_partyDodgeBasis != default && _lastOrb == default)
                {
                    hints.AddForbiddenZone(new SDInvertedRect(_partyDodgeBasis, new WDir(1f, default), 100f, default, 1f));
                }
                break;

            // healers spread west, then join the dps once searing wind target is known
            case PartyRolesConfig.Assignment.H1:
            case PartyRolesConfig.Assignment.H2:
                if (_partyDodgeBasis != default)
                {
                    if (_windTarget < 0)
                    {
                        hints.AddForbiddenZone(new SDInvertedCircle(new(84f, 100f), 1f), DateTime.MaxValue);
                    }
                    else if (_windTarget != slot)
                    {
                        hints.AddForbiddenZone(new SDInvertedCircle(new(96f, 84f), 1f), DateTime.MaxValue);
                    }
                }
                break;
        }

        if (orb != default)
        {
            if (soaking)
            {
                hints.AddForbiddenZone(new SDPrecisePosition(orb, new(0f, 1f), 0.5f, actor.Position, 0.1f), DateTime.MaxValue);
            }
            else
            {
                hints.AddForbiddenZone(new SDCircle(orb, Radius), WorldState.FutureTime(1d));
            }
        }
    }
}

// ultima's radiant plume summons six boulders in a ring around the center
sealed class P4Bury(BossModule module) : Components.GenericAOEs(module, (uint)AID.Bury)
{
    private readonly List<AOEInstance> _predicted = new(6);
    private static readonly AOEShapeCircle _shape = new(4.3f);
    private static readonly WPos[] _positions = [new(103f, 105f), new(97f, 105f), new(94f, 100f), new(97f, 95f), new(103f, 95f), new(106f, 100f)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_predicted);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.RadiantPlumeUltima)
        {
            var activation = Module.CastFinishAt(spell, 1d);
            for (var i = 0; i < _positions.Length; ++i)
            {
                _predicted.Add(new(_shape, _positions[i], default, activation));
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (_predicted.Count != 0)
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 5f), _predicted[0].Activation);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var pos = caster.Position;
            for (var i = _predicted.Count - 1; i >= 0; --i)
            {
                if (_predicted[i].Origin.AlmostEqual(pos, 1f))
                {
                    _predicted.RemoveAt(i);
                }
            }
            var activation = WorldState.FutureTime(2.1d);
            var predicted = CollectionsMarshal.AsSpan(_predicted);
            for (var i = 0; i < predicted.Length; ++i)
            {
                predicted[i].Activation = activation;
            }
        }
    }
}

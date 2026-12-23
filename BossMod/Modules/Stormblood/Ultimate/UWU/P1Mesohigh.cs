namespace BossMod.Stormblood.Ultimate.UWU;

// mesohigh: tethers from garuda/sisters that explode on the tethered player; tether can be intercepted
abstract class Mesohigh(BossModule module) : Components.CastCounter(module, (uint)AID.Mesohigh)
{
    protected readonly List<Actor> Sisters = module.Enemies((uint)OID.GarudaSister);
    protected DateTime Activation;
    private const float Radius = 3f;

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Mesohigh && Activation == default)
        {
            Activation = WorldState.FutureTime(5.1d);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        BitMask targets = default;
        var count = Sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            AddTarget(Sisters[i], ref targets);
        }
        AddTarget(Module.PrimaryActor, ref targets);

        if (targets.Any())
        {
            hints.AddPredictedDamage(targets, Activation);
        }

        void AddTarget(Actor source, ref BitMask mask)
        {
            if (source.Tether.ID == (uint)TetherID.Mesohigh)
            {
                mask.Set(Raid.FindSlot(source.Tether.Target));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = Sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            DrawTether(Sisters[i]);
        }
        DrawTether(Module.PrimaryActor);
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        var count = Sisters.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Sisters[i].Tether.Target == player.InstanceID)
            {
                return PlayerPriority.Danger;
            }
        }
        return PlayerPriority.Normal;
    }

    private void DrawTether(Actor source)
    {
        if (source.Tether.ID == (uint)TetherID.Mesohigh && WorldState.Actors.Find(source.Tether.Target) is { } target)
        {
            Arena.AddLine(source.Position, target.Position, Colors.Danger);
            Arena.AddCircleUnfilled(target.Position, Radius, Colors.Danger);
        }
    }

    protected static int ThermalLowStacks(Actor a) => a.FindStatus((uint)SID.ThermalLow)?.Extra ?? 0;
}

// P1 adds 2: thermal low 2 tank takes west sister, configured thermal low 1 role takes east sister; everyone else stacks south of garuda
sealed class P1Mesohigh(BossModule module) : Mesohigh(module)
{
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Sisters.Count != 2)
        {
            return;
        }

        Actor? desiredSource = null;
        if (actor.Role == Role.Tank && ThermalLowStacks(actor) == 2)
        {
            desiredSource = Sisters[0].PosRot.X < Sisters[1].PosRot.X ? Sisters[0] : Sisters[1];
        }
        else if (actor == DpsInterceptor())
        {
            desiredSource = Sisters[0].PosRot.X > Sisters[1].PosRot.X ? Sisters[0] : Sisters[1];
        }

        if (desiredSource != null)
        {
            var curTarget = WorldState.Actors.Find(desiredSource.Tether.Target);
            if (curTarget == actor)
            {
                var dest = new WPos(desiredSource.PosRot.X > 100f ? 106f : 94f, 100f);
                hints.AddForbiddenZone(new SDInvertedCircle(dest, 1f), Activation);
            }
            else if (curTarget != null)
            {
                var intercept = WPos.Lerp(desiredSource.Position, curTarget.Position, 0.5f);
                hints.AddForbiddenZone(new SDPrecisePosition(intercept, new(0f, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f));
            }
        }
        else if (Module.PrimaryActor.TargetID != actor.InstanceID)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(new(100f, 103f), 1f), Activation);
        }
    }

    private Actor? DpsInterceptor()
    {
        var assignments = _roles.AssignmentsPerSlot(WorldState.Party);
        var east = _config.MesohighEast(WorldState.Party);
        for (var i = 0; i < assignments.Length; ++i)
        {
            if (assignments[i] == east && Raid[i] is { } preferred && ThermalLowStacks(preferred) == 1)
            {
                return preferred;
            }
        }

        Actor? res = null;
        var party = Raid.WithoutSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            if (p.Class.IsDD() && ThermalLowStacks(p) == 1 && (res == null || p.InstanceID < res.InstanceID))
            {
                res = p;
            }
        }
        return res;
    }
}

// P4/P5: garuda tether only; order selects the strategy for this particular tether
sealed class P4Mesohigh(BossModule module) : Mesohigh(module)
{
    public int Order;
    public bool EnableHints = true;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!EnableHints)
        {
            return;
        }

        var garuda = Module.PrimaryActor;
        var tetherTarget = WorldState.Actors.Find(garuda.Tether.Target);

        // annihilation, second tether: searing wind target grabs the tether 7y away from garuda
        if (Order == 2 && tetherTarget != null && tetherTarget != actor && actor.FindStatus((uint)SID.SearingWind) != null)
        {
            hints.ForbiddenZones.Clear();
            var intercept = garuda.Position + garuda.DirectionTo(tetherTarget) * 7f;
            hints.AddForbiddenZone(new SDPrecisePosition(intercept, new(0f, 1f), 0.5f, actor.Position, 0.1f));
        }

        // suppression: thermal low tank takes the tether and drags it to the center
        if (Order == 3 && tetherTarget != null && actor.Role == Role.Tank && actor.FindStatus((uint)SID.ThermalLow) != null)
        {
            if (tetherTarget == actor)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(Arena.Center + (garuda.Position - Arena.Center).Normalized() * 6f, 3f, 1f));
            }
            else
            {
                var targetToBoss = garuda.Position - tetherTarget.Position;
                var farSide = targetToBoss.Normalized().OrthoR();
                if (tetherTarget.DirectionTo(actor).Dot(farSide) > 0f)
                {
                    farSide = -farSide;
                }
                var src = tetherTarget.Position;
                var inside = new SDCircle(garuda.Position, targetToBoss.Length() - 2f);
                var halfAngle = 90f.Degrees();
                hints.GoalZones.Add(p => inside.Distance(p) <= 0f && p.InCone(src, farSide, halfAngle) ? 1f : 0f);
            }
        }
    }
}

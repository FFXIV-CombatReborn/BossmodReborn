namespace BossMod.Stormblood.Alliance.A23Construct7;

class Destroy1(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Destroy1);
class Destroy2(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Destroy2);
class Accelerate(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Accelerate, 6f, 4);
class Compress1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Compress1, new AOEShapeRect(104.5f, 3.5f));
class Compress2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Compress2, new AOEShapeCross(100, 3.5f));
class Pulverize1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pulverize1, 15f);
class Pulverize2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pulverize2, 12);
class Ignite1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ignite1, new AOEShapeRect(104.2f, 10f));
class Ignite2(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon138, (uint)AID.Ignite2, 10f, 5.0d);
class Lithobrake(BossModule module) : Components.ProximityAOEs(module, (uint)AID.Lithobrake2, 15f);
class Incinerate(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Incinerate1, (uint)AID.Incinerate2, (uint)AID.Incinerate3, (uint)AID.Incinerate4]);
class Subtract(BossModule module) : Components.RaidwideCast(module, (uint)AID.Subtract);
class Ventilate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ventilate, 8f);

class Triboelectricity(BossModule module) : Components.Voidzone(module, 8f, GetCogs)
{
    private static List<Actor> GetCogs(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.LooseCog);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var c = enemies[i];
            if (!c.IsDead && c.EventState != 7)
            {
                active.Add(c);
            }
        }
        return active;
    }
}

class Missiles(BossModule module) : Components.Voidzone(module, 4.3f, GetMissiles, 6f)
{
    private static List<Actor> GetMissiles(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Missile);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var m = enemies[i];
            if (!m.IsDead && m.EventState != 7)
            {
                active.Add(m);
            }
        }
        return active;
    }
}

class AccelerationBomb(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AccelerationBomb && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            var state = new PlayerState(Requirement.Stay, status.ExpireAt);
            SetState(slot, ref state);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AccelerationBomb && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            ClearState(slot);
        }
    }
}

class PolarityTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor a, Actor b)> _tethers = [];
    private const float StretchDistance = 24f;
    private readonly int[] _charge = new int[PartyState.MaxAllianceSize];
    private DateTime _deadline;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Ferrofluid)
        {
            _deadline = Module.CastFinishAt(spell, 2.1d);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var c = status.ID switch
        {
            (uint)SID.PositiveCharge => 1,
            (uint)SID.NegativeCharge => -1,
            _ => 0
        };
        if (c != 0 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _charge.Length)
        {
            _charge[slot] = c;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.PositiveCharge or (uint)SID.NegativeCharge && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _charge.Length)
        {
            _charge[slot] = 0;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Polarity)
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == source && b == target || a == target && b == source)
            {
                return;
            }
        }
        _tethers.Add((source, target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Polarity)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a == source || b == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a.IsDeadOrDestroyed || b.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    private int ChargeOf(Actor actor)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot >= 0 && slot < _charge.Length && _charge[slot] != 0)
        {
            return _charge[slot];
        }

        if (actor.FindStatus((uint)SID.PositiveCharge) != null)
        {
            return 1;
        }

        if (actor.FindStatus((uint)SID.NegativeCharge) != null)
        {
            return -1;
        }

        return 0;
    }

    private (Actor partner, bool stretch)? GetPartner(Actor actor)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a != actor && b != actor)
            {
                continue;
            }

            var partner = a == actor ? b : a;
            var c1 = ChargeOf(a);
            var c2 = ChargeOf(b);
            if (c1 == 0 || c2 == 0)
            {
                return null;
            }

            return (partner, c1 != c2);
        }
        return null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (GetPartner(actor) is not var (partner, stretch))
        {
            return;
        }

        if (stretch)
        {
            hints.Add("Stretch tether away from partner!", actor.Position.InCircle(partner.Position, StretchDistance));
        }
        else
        {
            hints.Add("Stack with tether partner!", !actor.Position.InCircle(partner.Position, 5f));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (GetPartner(actor) is not var (partner, stretch))
        {
            return;
        }

        var deadline = _deadline != default ? _deadline : WorldState.FutureTime(4d);
        if (stretch)
        {
            hints.AddForbiddenZone(new SDCircle(partner.Position, StretchDistance), deadline);
        }
        else
        {
            hints.AddForbiddenZone(new SDInvertedCircle(partner.Position, 5f), deadline);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a != pc && b != pc)
            {
                continue;
            }

            var c1 = ChargeOf(a);
            var c2 = ChargeOf(b);
            var color = Colors.Border;
            if (c1 != 0 && c2 != 0)
            {
                var stretch = c1 != c2;
                var bad = stretch ? a.Position.InCircle(b.Position, StretchDistance) : !a.Position.InCircle(b.Position, 5f);
                color = bad ? Colors.Danger : Colors.Safe;
            }
            Arena.AddLine(a.Position, b.Position, color);
        }
    }
}

class Dispose(BossModule module) : Components.GenericRotatingAOE(module)
{
    private static readonly AOEShapeCone _shape = new(104.2f, 30f.Degrees());
    private bool _firstCastDone;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (Sequences.Count > 0 && _firstCastDone && Sequences[0].Increment == default)
        {
            return default;
        }

        return base.ActiveAOEs(slot, actor);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Dispose1)
        {
            _firstCastDone = false;
            Sequences.Add(new(_shape, spell.LocXZ, spell.Rotation, default, Module.CastFinishAt(spell), 1.2d, 6, maxShownAOEs: 1));
        }
        else if (spell.Action.ID == (uint)AID.Dispose3)
        {
            _firstCastDone = false;
            Sequences.Add(new(_shape, spell.LocXZ, spell.Rotation, default, Module.CastFinishAt(spell), 1.0d, 12, maxShownAOEs: 1));
        }
    }

    public override void Update()
    {
        if (Sequences.Count > 0 && _firstCastDone)
        {
            ref var s = ref Sequences.Ref(0);
            if (s.Increment == default)
            {
                var diff = (Module.PrimaryActor.Rotation - s.Rotation).Normalized();
                if (MathF.Abs(diff.Rad) > 0.05f)
                {
                    s.Increment = diff.Rad > 0f ? 60f.Degrees() : -60f.Degrees();
                    s.Rotation += s.Increment;
                    s.MaxShownAOEs = 2;
                    lastVersion = -1;
                }
            }
        }
        base.Update();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Dispose1 or (uint)AID.Dispose3)
        {
            _firstCastDone = true;
            if (Sequences.Count > 0)
            {
                AdvanceSequence(0, WorldState.CurrentTime);
            }
        }
        else if (spell.Action.ID is (uint)AID.Dispose2 or (uint)AID.Dispose4)
        {
            if (Sequences.Count > 0)
            {
                ref var s = ref Sequences.Ref(0);
                if (s.Increment == default)
                {
                    var diff = (spell.Rotation - s.Rotation).Normalized();
                    s.Increment = diff.Rad > 0f ? 60f.Degrees() : -60f.Degrees();
                    s.Rotation = spell.Rotation;
                    s.MaxShownAOEs = 2;
                }
                AdvanceSequence(0, WorldState.CurrentTime);
            }
        }
    }
}

sealed class Teleporter(BossModule module) : BossComponent(module)
{
    private readonly A23Construct7 bossmod = (A23Construct7)module;

    private bool ShouldTeleport(Actor actor) => bossmod.PlatformCleared && !actor.IsDead && actor.FindStatus((uint)SID.AccelerationBomb) == null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (ShouldTeleport(actor))
        {
            hints.Add("Go to the teleporter!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (ShouldTeleport(actor))
        {
            hints.AddForbiddenZone(new SDInvertedCircle(A23Construct7.TeleporterPosition, 1f));
            hints.GoalZones.Add(AIHints.GoalSingleTarget(A23Construct7.TeleporterPosition, 1f, 10f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (bossmod.PlatformCleared)
        {
            Arena.AddCircleUnfilled(A23Construct7.TeleporterPosition, 1f, Colors.Safe, 2f);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", PrimaryActorOID = (uint)OID.Construct, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 550, NameID = 7237, SortOrder = 3)]
public sealed class A23Construct7(WorldState ws, Actor primary) : BossModule(ws, primary, MainCenter, mainBounds)
{
    public static readonly WPos MainCenter = new(800f, -141f);
    public static readonly WPos TeleporterPosition = new(800f, 800f);
    public static readonly WPos[] PlatformCenters = [new(822.5f, 813f), new(800f, 774f), new(777.5f, 813f)];
    private static readonly uint[] platformAdds = [(uint)OID.Construct711, (uint)OID.Construct712, (uint)OID.Construct713];
    private static readonly ArenaBoundsSquare mainBounds = new(30f);
    private static readonly ArenaBoundsCircle platformBounds = new(15f);
    private static readonly ArenaBoundsCustom[] exitBounds = BuildExitBounds();

    public int Platform = -1;
    public bool PlatformCleared;

    private static ArenaBoundsCustom[] BuildExitBounds()
    {
        var bounds = new ArenaBoundsCustom[3];
        for (var i = 0; i < 3; ++i)
        {
            var platform = PlatformCenters[i];
            bounds[i] = new([new Polygon(platform, 15f, 64), new RectangleSE(platform, TeleporterPosition, 4f), new Polygon(TeleporterPosition, 4f, 32)]);
        }
        return bounds;
    }

    public static int PlatformIndex(WPos pos)
    {
        var best = 0;
        var bestDistSq = float.MaxValue;
        for (var i = 0; i < 3; ++i)
        {
            var distSq = (PlatformCenters[i] - pos).LengthSq();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = i;
            }
        }
        return best;
    }

    protected override void UpdateModule()
    {
        if (Raid.Player() is not Actor player)
        {
            return;
        }

        if (player.Position.Z < 400f)
        {
            Platform = -1;
            PlatformCleared = false;
            ChangeArena(MainCenter, mainBounds);
            return;
        }

        if (Platform < 0)
        {
            Platform = PlatformIndex(player.Position);
        }

        if (!PlatformCleared)
        {
            var adds = Enemies(platformAdds[Platform]);
            var count = adds.Count;
            for (var i = 0; i < count; ++i)
            {
                if (adds[i].IsDead)
                {
                    PlatformCleared = true;
                    break;
                }
            }
        }

        if (PlatformCleared)
        {
            var bounds = exitBounds[Platform];
            ChangeArena(bounds.Center, bounds);
        }
        else
        {
            ChangeArena(PlatformCenters[Platform], platformBounds);
        }
    }

    private void ChangeArena(WPos center, ArenaBounds bounds)
    {
        Arena.Bounds = bounds;
        Arena.Center = center;
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Platform < 0)
        {
            return;
        }

        var platformAdd = platformAdds[Platform];
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            var oid = e.Actor.OID;
            if (oid != platformAdd && oid is (uint)OID.Construct711 or (uint)OID.Construct712 or (uint)OID.Construct713)
            {
                e.Priority = AIHints.Enemy.PriorityUndesirable;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (!PrimaryActor.IsDeadOrDestroyed)
        {
            Arena.Actor(PrimaryActor);
        }

        if (Platform >= 0)
        {
            Arena.Actors(Enemies(platformAdds[Platform]));
        }
    }
}

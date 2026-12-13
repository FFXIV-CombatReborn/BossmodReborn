namespace BossMod.Heavensward.Alliance.A36DiabolosHollow;

class Shadethrust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shadethrust, new AOEShapeRect(43, 2.5f));
class HollowCamisado(BossModule module) : Components.SingleTargetCast(module, (uint)AID.HollowCamisado);
class HollowNightmare(BossModule module) : Components.CastGaze(module, (uint)AID.HollowNightmare);
class HollowOmen1(BossModule module) : Components.RaidwideCast(module, (uint)AID.HollowOmen1);
class HollowOmen2(BossModule module) : Components.RaidwideCast(module, (uint)AID.HollowOmen2);
class EarthShaker(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCone(60f, 15f.Degrees()), (uint)IconID.Icon40, (uint)AID.EarthShaker2, 4.9d);
class PavorInanis(BossModule module) : Components.RaidwideCast(module, (uint)AID.PavorInanis);
class HollowTerror(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HollowTerror, new AOEShapeDonut(5f, 20f));
class HollowNight(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon91, (uint)AID.HollowNight, 8f, 6.1d);

class Blindside(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon93, (uint)AID.Blindside, 6f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == StackAction)
        {
            Stacks.Clear();
            ++NumFinishedStacks;
        }
    }
}
class DoubleEdge(BossModule module) : Components.CastHint(module, (uint)AID.DoubleEdge, "Boss buffs own damage");
class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCall, "Kill Deathgates!", showCastTimeLeft: true);
class DeepFlow(BossModule module) : Components.CastHint(module, (uint)AID.DeepFlow, "Enter Diabolic Gate & kill add!", showCastTimeLeft: true);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Deathgate, (uint)OID.DiabolicGate, (uint)OID.NightHound]);

class HollowNightGaze(BossModule module) : Components.GenericGaze(module, (uint)AID.HollowNight)
{
    private Actor? _target;
    private DateTime _activation;
    private readonly List<Eye> _eyes = [];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor)
    {
        _eyes.Clear();
        if (_target != null && _target != actor)
        {
            _eyes.Add(new(_target.Position, _activation, actorID: _target.InstanceID));
        }

        return CollectionsMarshal.AsSpan(_eyes);
    }

    public override void Update()
    {
        if (_target != null && (_target.IsDead || _target.IsDestroyed || WorldState.CurrentTime > _activation.AddSeconds(1d)))
        {
            _target = null;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Icon91)
        {
            _target = actor;
            _activation = WorldState.FutureTime(6.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _target = null;
            ++NumCasts;
        }
    }
}

class ParticleBeamTowers(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.ParticleBeamTower)
        {
            Towers.Add(new(actor.Position, 5f, 1, 24, activation: WorldState.FutureTime(9.7d), actorID: actor.InstanceID));
        }
        else if (actor.OID == (uint)OID.ParticleBeamTankTower)
        {
            BitMask nonTanks = default;
            var raid = Raid.WithSlot();
            for (var i = 0; i < raid.Length; ++i)
            {
                if (raid[i].Item2.Role != Role.Tank)
                {
                    nonTanks.Set(raid[i].Item1);
                }
            }
            Towers.Add(new(actor.Position, 5f, 1, 24, forbiddenSoakers: nonTanks, activation: WorldState.FutureTime(9.7d), actorID: actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ParticleBeam1 or (uint)AID.ParticleBeam2 or (uint)AID.ParticleBeam3 or (uint)AID.ParticleBeam4)
        {
            Towers.Clear();
        }
    }

    public override void Update()
    {
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            var a = WorldState.Actors.Find(Towers[i].ActorID);
            if (a == null || a.IsDestroyed || a.IsDead || a.EventState == 7)
            {
                Towers.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!EnableHints || Towers.Count == 0)
        {
            return;
        }

        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[slot] && t.IsInside(actor))
            {
                hints.Add("GTFO from tower!");
                return;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!t.ForbiddenSoakers[slot] && t.IsInside(actor))
            {
                hints.Add("Soak the tower!", false);
                return;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!t.ForbiddenSoakers[slot] && t.NumInside(Module) == 0)
            {
                hints.Add("Soak an empty tower!");
                return;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var inAllowedTower = false;
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!t.ForbiddenSoakers[pcSlot] && t.IsInside(pc))
            {
                inAllowedTower = true;
                break;
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[pcSlot])
            {
                continue;
            }

            var safe = t.IsInside(pc) || !inAllowedTower && t.NumInside(Module) == 0;
            t.Shape.Outline(Arena, t.Position, t.Rotation, safe ? Colors.Safe : Colors.Object, 2f);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[pcSlot])
            {
                t.Shape.Draw(Arena, t.Position, t.Rotation);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!EnableHints || Towers.Count == 0)
        {
            return;
        }

        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[slot])
            {
                hints.AddForbiddenZone(t.ShapeDistance ?? t.Shape.Distance(t.Position, t.Rotation), t.Activation);
            }
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!t.ForbiddenSoakers[slot] && t.IsInside(actor))
            {
                hints.AddForbiddenZone(t.InvertedShapeDistance ?? t.Shape.InvertedDistance(t.Position, t.Rotation), t.Activation);
                return;
            }
        }
        var emptyCount = 0;
        var firstActivation = DateTime.MaxValue;
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (!t.ForbiddenSoakers[slot] && t.NumInside(Module) == 0)
            {
                ++emptyCount;
                if (t.Activation < firstActivation)
                {
                    firstActivation = t.Activation;
                }
            }
        }
        if (emptyCount > 0)
        {
            var shapes = new ShapeDistance[emptyCount];
            var idx = 0;
            for (var i = 0; i < towers.Length; ++i)
            {
                ref readonly var t = ref towers[i];
                if (!t.ForbiddenSoakers[slot] && t.NumInside(Module) == 0)
                {
                    shapes[idx++] = new SDCircle(t.Position, 5f);
                }
            }
            hints.AddForbiddenZone(new SDInvertedUnion(shapes), firstActivation);
        }
    }
}

class ShadowsphereOrbs(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(9.5f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var orbs = Module.Enemies((uint)OID.Shadowsphere);
        var act = WorldState.FutureTime(3d);
        for (var i = 0; i < orbs.Count; ++i)
        {
            var orb = orbs[i];
            if (!orb.IsDead && !orb.IsDestroyed)
            {
                _aoes.Add(new(_shape, orb.Position.Quantized(), default, act));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.CriticalGravity)
        {
            ++NumCasts;
        }
    }
}

class Nox(BossModule module) : Components.StandardChasingAOEs(module, 10f, (uint)AID.NoxAOEFirst, (uint)AID.NoxAOERest, 4.5f, 1.0d, 6, true, (uint)IconID.Nox)
{
    public override void Update()
    {
        base.Update();
        var now = WorldState.CurrentTime;
        for (var i = Chasers.Count - 1; i >= 0; --i)
        {
            if (now > Chasers[i].NextActivation.AddSeconds(2.5d))
            {
                Chasers.RemoveAt(i);
            }
        }
        if (Chasers.Count == 0 && Targets.Count > 0 && Activation != default && now > Activation.AddSeconds(5d))
        {
            Targets.Clear();
            TargetsMask = default;
            Activation = default;
            NumCasts = 0;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 220, NameID = 5526, SortOrder = 6)]
public class A36DiabolosHollow(WorldState ws, Actor primary) : BossModule(ws, primary, new(-350, -445), new ArenaBoundsCircle(35))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Deathgate => 3,
                (uint)OID.NightHound or (uint)OID.DiabolicGate => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Deathgate));
        Arena.Actors(Enemies((uint)OID.DiabolicGate));
        Arena.Actors(Enemies((uint)OID.Shadowsphere));
        Arena.Actors(Enemies((uint)OID.NightHound));
    }
}

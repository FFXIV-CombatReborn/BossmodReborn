namespace BossMod.RealmReborn.Alliance.A34CloudofDarkness;

class ZeroFormParticleBeam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ZeroFormParticleBeam, new AOEShapeRect(74, 12));
class ParticleBeam2(BossModule module) : Components.RaidwideCast(module, (uint)AID.ParticleBeam2, "Kill the Hypercharged Clouds!");
sealed class FeintParticleBeamFirst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FeintParticleBeam1, 8f);
sealed class Shadowlurkers(BossModule module) : Components.Adds(module, (uint)OID.Shadowlurker, 2);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.DarkCloud, (uint)OID.DarkStorm], 1);

class FeintParticleBeam(BossModule module) : Components.StandardChasingAOEs(module, 3f, (uint)AID.FeintParticleBeam1, (uint)AID.FeintParticleBeam2, 3f, 0.5d, 17, true, (uint)IconID.FeintParticleBeam)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var chased = false;
        for (var i = 0; i < Chasers.Count; ++i)
        {
            if (Chasers[i].Target == actor)
            {
                chased = true;
                break;
            }
        }
        if (!chased)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p != actor)
            {
                hints.AddForbiddenZone(new SDCircle(p.Position, 4f));
            }
        }
    }
}

sealed class ParticleBeamTowers(BossModule module) : Components.GenericTowers(module, (uint)AID.ParticleBeam1)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Actor1e974e)
        {
            Towers.Add(new(actor.Position, 5f, 1, int.MaxValue, activation: WorldState.FutureTime(10d)));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Actor1e974e)
        {
            RemoveAt(actor.Position);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ParticleBeam1 or (uint)AID.ParticleBeam3)
        {
            ++NumCasts;
            RemoveAt(spell.TargetXZ);
        }
    }

    private void RemoveAt(WPos pos)
    {
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (Towers[i].Position.AlmostEqual(pos, 1f))
            {
                Towers.RemoveAt(i);
            }
        }
    }
}

sealed class HyperchargedClouds(BossModule module) : BossComponent(module)
{
    private const float HexRadius = 8.5f;
    private readonly List<Actor> _active = [];

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is not ((uint)OID.Actor1e9750 or (uint)OID.Actor1e9751 or (uint)OID.Actor1e9752))
        {
            return;
        }

        if (state == 0x00040008u)
        {
            if (!_active.Contains(actor))
            {
                _active.Add(actor);
            }
        }
        else if (state == 0x00010040u)
        {
            _active.Remove(actor);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _active.Remove(actor);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        Actor? closest = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i < _active.Count; ++i)
        {
            var d = (_active[i].Position - actor.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                closest = _active[i];
            }
        }
        if (closest != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(closest.Position, HexRadius, 5f));
        }

        var clouds = Module.Enemies((uint)OID.HyperchargedCloud);
        for (var i = 0; i < clouds.Count; ++i)
        {
            var c = clouds[i];
            if (c.IsTargetable && !c.IsDead && hints.FindEnemy(c) is AIHints.Enemy e)
            {
                e.Priority = 3;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        Span<WPos> pts = stackalloc WPos[6];
        for (var i = 0; i < _active.Count; ++i)
        {
            var center = _active[i].Position;
            for (var j = 0; j < 6; ++j)
            {
                pts[j] = center + HexRadius * (j * 60f).Degrees().ToDirection();
            }

            Arena.AddPolygon(pts, Colors.Safe, 2f);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3240)]
public class A34CloudofDarkness(WorldState ws, Actor primary) : BossModule(ws, primary, new(-300, -400), new ArenaBoundsCircle(30))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.DarkCloud));
        Arena.Actors(Enemies((uint)OID.DarkStorm));
        Arena.Actors(Enemies((uint)OID.HyperchargedCloud));
        Arena.Actors(Enemies((uint)OID.Shadowlurker));
    }
}

namespace BossMod.RealmReborn.Alliance.A13KingBehemoth;

class EclipticMeteor(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.EclipticMeteor, 60f)
{
    private readonly List<Actor> _actorsBuffer = [];

    public override void Update()
    {
        if (ActiveCaster?.CastInfo is ActorCastInfo cast && BlockerActors().Length != Blockers.Count)
        {
            Refresh();
            Safezones.Clear();
            AddSafezone(NextExplosion, cast.Rotation);
        }
    }

    public override ReadOnlySpan<Actor> BlockerActors()
    {
        var boulders = Module.Enemies((uint)OID.Comet);
        var count = boulders.Count;
        if (count == 0)
        {
            return [];
        }

        var actors = _actorsBuffer;
        actors.Clear();
        var boss = Module.PrimaryActor;
        for (var i = 0; i < count; ++i)
        {
            var b = boulders[i];
            if (!b.IsDead && !b.Position.InCircle(boss.Position, boss.HitboxRadius))
            {
                actors.Add(b);
            }
        }
        return CollectionsMarshal.AsSpan(actors);
    }

    protected override float BlockerRadius(Actor blocker) => 1.8f;
}
class SelfDestruct(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDestruct, 8.4f);
sealed class Trounce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Trounce, new AOEShapeCone(108.7f, 30f.Degrees()));
sealed class WildHorn(BossModule module) : Components.Cleave(module, (uint)AID.WildHorn, new AOEShapeCone(18.7f, 60f.Degrees()));
sealed class GrandSword(BossModule module) : Components.Cleave(module, (uint)AID.GrandSword, new AOEShapeCone(15f, 60f.Degrees()), [(uint)OID.IronGiant]);
class CharybdisAOE(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.CharybdisAOE, GetVoidzones, 0.1f)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Charybdis);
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
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 727)]
public class A13KingBehemoth(WorldState ws, Actor primary) : BossModule(ws, primary, new(-110, -380), new ArenaBoundsCircle(35))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.IronGiant));
        Arena.Actors(Enemies((uint)OID.Puroboros));
    }
}

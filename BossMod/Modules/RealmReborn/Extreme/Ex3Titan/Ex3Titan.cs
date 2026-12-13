namespace BossMod.RealmReborn.Extreme.Ex3Titan;

sealed class WeightOfTheLand(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WeightOfTheLandAOE, 6f);
sealed class GaolerVoidzone(BossModule module) : Components.Voidzone(module, 5f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.GaolerVoidzone);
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

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 64u, NameID = 1801u, PlanLevel = 50)]
public sealed class Ex3Titan : BossModule
{
    private readonly List<Actor> _heart;
    public Actor? Heart() => _heart.Count != 0 ? _heart[0] : null;

    public static bool AnyTargetable(List<Actor> actors)
    {
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    public static bool AnyTargetableAlive(List<Actor> actors)
    {
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable && !actors[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }

    public readonly List<Actor> Gaolers;
    public readonly List<Actor> Gaols;
    public readonly List<Actor> Bombs;

    public Ex3Titan(WorldState ws, Actor primary) : base(ws, primary, default, new ArenaBoundsCircle(25f))
    {
        _heart = Enemies((uint)OID.TitansHeart);
        Gaolers = Enemies((uint)OID.GraniteGaoler);
        Gaols = Enemies((uint)OID.GraniteGaol);
        Bombs = Enemies((uint)OID.BombBoulder);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor, allowDeadAndUntargetable: true);
        Arena.Actors(Gaolers);
        Arena.Actors(Gaols, Colors.Object);
        Arena.Actors(Bombs, Colors.Object);
    }
}

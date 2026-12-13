namespace BossMod.RealmReborn.Dungeon.D28SunkenTempleOfQarnHard.D281DamagedAdjudicator;

public enum OID : uint
{
    Boss = 0xCD4, // R=1.350
    SandSphere = 0xCFC, // R=1.000
    RuinsCrawler = 0xCFD, // R=1.300
    HeadOfTheAdjudicator = 0xD16, // R=1.350
    ArmOfTheAdjudicator = 0xD17, // R=1.350
    TailOfTheAdjudicator = 0xD18 // R=1.350
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    AutoAttackAdd = 870, // RuinsCrawler->player, no cast, single-target
    Sandblast = 2897, // Boss->self, no cast, range 8+R ?-degree cone
    DesertStorm = 2898, // Boss->self, 2.0s cast, range 40+R width 4 rect
    DustToDust = 2899, // Boss->player, no cast, single-target
    Subduction = 3032 // SandSphere->self, no cast, range 8+R circle
}

public enum IconID : uint
{
    DustToDust = 22 // player->self
}

public enum SID : uint
{
    SixFulmsUnder = 567, // sinking in a whirlpool, stacks, KO at the bottom
}

sealed class Sandblast(BossModule module) : Components.Cleave(module, (uint)AID.Sandblast, new AOEShapeCone(9.35f, 30f.Degrees()));
sealed class DesertStorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DesertStorm, new AOEShapeRect(41.35f, 2f));
sealed class RuinsCrawler(BossModule module) : Components.Adds(module, (uint)OID.RuinsCrawler, 1);

sealed class DustToDust(BossModule module) : Components.BaitAwayIcon(module, 9f, (uint)IconID.DustToDust, (uint)AID.DustToDust, 2.8d);

sealed class Subduction(BossModule module) : Components.Voidzone(module, 9f, GetSpheres)
{
    private static List<Actor> GetSpheres(BossModule module)
    {
        var spheres = module.Enemies((uint)OID.SandSphere);
        var count = spheres.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!spheres[i].IsDeadOrDestroyed)
            {
                res.Add(spheres[i]);
            }
        }

        return res;
    }
}

sealed class D281DamagedAdjudicatorStates : StateMachineBuilder
{
    public D281DamagedAdjudicatorStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Sandblast>()
            .ActivateOnEnter<DesertStorm>()
            .ActivateOnEnter<RuinsCrawler>()
            .ActivateOnEnter<DustToDust>()
            .ActivateOnEnter<Subduction>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed || module.WorldState.CurrentCFCID != 26;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 26, NameID = 3065)]
public sealed class D281DamagedAdjudicator(WorldState ws, Actor primary) : BossModule(ws, primary, new(-44.5f, -0.75f), new ArenaBoundsCircle(19f));

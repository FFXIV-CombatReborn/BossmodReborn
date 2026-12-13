namespace BossMod.RealmReborn.Alliance.A20Trash1;

public enum OID : uint
{
    YellowDragon = 0xBCC, // R=7.000
    Oceanus = 0xBCB, // R=3.450
    DarkGeneral = 0xBCA, // R=1.500
    Kunoichi = 0xBC9, // R=0.600
    Shinobi = 0xBC8 // R=0.600
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target
    DragonsBreath = 446, // YellowDragon->self, 3.0s cast, range 10+R 120.000-degree cone
    Douse = 2333, // Oceanus->location, 3.0s cast, range 8 circle
    Drench = 2334, // Oceanus->self, no cast, range 10+R ?-degree cone
    PlasmaRelease = 2375 // YellowDragon->self, 2.0s cast, range 30 circle
}

sealed class DragonsBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DragonsBreath, new AOEShapeCone(17f, 60f.Degrees()));
sealed class Douse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Douse, 8f);
sealed class Drench(BossModule module) : Components.Cleave(module, (uint)AID.Drench, new AOEShapeCone(13.45f, 45f.Degrees()), [(uint)OID.Oceanus]);
sealed class PlasmaRelease(BossModule module) : Components.RaidwideCast(module, (uint)AID.PlasmaRelease);

sealed class A20Trash1States : StateMachineBuilder
{
    public A20Trash1States(A20Trash1 module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DragonsBreath>()
            .ActivateOnEnter<Douse>()
            .ActivateOnEnter<Drench>()
            .ActivateOnEnter<PlasmaRelease>()
            .Raw.Update = () =>
            {
                for (var i = 0; i < A20Trash1.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A20Trash1.Pack[i]))
                    {
                        if (!e.IsDead)
                        {
                            return false;
                        }
                    }
                }
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", PrimaryActorOID = (uint)OID.YellowDragon, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2799, SortOrder = 1)]
public sealed class A20Trash1(WorldState ws, Actor primary) : BossModule(ws, primary, new(-1.3f, 40f), new ArenaBoundsRect(16f, 30f))
{
    public static readonly uint[] Pack = [(uint)OID.YellowDragon, (uint)OID.Oceanus, (uint)OID.DarkGeneral, (uint)OID.Kunoichi, (uint)OID.Shinobi];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
    }
}

namespace BossMod.RealmReborn.Alliance.A10Trash3;

public enum OID : uint
{
    CursedEye = 0x962, // R=1.800
    Dira = 0x961 // R=2.000
}

public enum AID : uint
{
    AutoAttack = 1461, // Dira->player, no cast, single-target
    Stone = 970, // CursedEye->player, 1.0s cast, single-target
    SweetSteel = 489, // Dira->self, no cast, range 6+R 120-degree cone
    LevelFivePetrify = 1828, // CursedEye->self, 2.0s cast, range 6+R 90.000-degree cone
    VoidFireII = 1829, // Dira->location, 3.0s cast, range 5 circle
    DarkMist = 1833 // Dira->self, 4.0s cast, range 8+R circle
}

sealed class LevelFivePetrify(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LevelFivePetrify, new AOEShapeCone(7.8f, 45f.Degrees()));
sealed class VoidFireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireII, 5f);
sealed class DarkMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkMist, 10f);
sealed class SweetSteel(BossModule module) : Components.Cleave(module, (uint)AID.SweetSteel, new AOEShapeCone(8f, 60f.Degrees()), [(uint)OID.Dira]);

sealed class A10Trash3States : StateMachineBuilder
{
    public A10Trash3States(A10Trash3 module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<LevelFivePetrify>()
            .ActivateOnEnter<VoidFireII>()
            .ActivateOnEnter<DarkMist>()
            .ActivateOnEnter<SweetSteel>()
            .Raw.Update = () =>
            {
                for (var i = 0; i < A10Trash3.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A10Trash3.Pack[i]))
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

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", PrimaryActorOID = (uint)OID.CursedEye, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 1871, SortOrder = 3)]
public sealed class A10Trash3(WorldState ws, Actor primary) : BossModule(ws, primary, new(-455f, 195f), new ArenaBoundsCircle(40f))
{
    public static readonly uint[] Pack = [(uint)OID.CursedEye, (uint)OID.Dira];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
    }
}

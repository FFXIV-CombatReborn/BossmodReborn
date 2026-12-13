namespace BossMod.RealmReborn.Alliance.A10Trash2;

public enum OID : uint
{
    GreaterDemon = 0x960, // R=2.000
    Valar = 0x95F // R=0.600
}

public enum AID : uint
{
    AutoAttack = 1461, // GreaterDemon->player, no cast, single-target
    DarkOrb = 911, // GreaterDemon->player, no cast, single-target
    Blizzard = 967, // Valar->player, 1.0s cast, single-target
    Condemnation = 1770, // GreaterDemon->self, no cast, range 6+R 90.000-degree cone
    VoidBlizzard = 1830 // Valar->player, 2.5s cast, single-target
}

sealed class Condemnation(BossModule module) : Components.Cleave(module, (uint)AID.Condemnation, new AOEShapeCone(8f, 45f.Degrees()), [(uint)OID.GreaterDemon]);
sealed class VoidBlizzard(BossModule module) : Components.CastInterruptHint(module, (uint)AID.VoidBlizzard);

sealed class A10Trash2States : StateMachineBuilder
{
    public A10Trash2States(A10Trash2 module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Condemnation>()
            .ActivateOnEnter<VoidBlizzard>()
            .Raw.Update = () =>
            {
                for (var i = 0; i < A10Trash2.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A10Trash2.Pack[i]))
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

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", PrimaryActorOID = (uint)OID.GreaterDemon, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 822, SortOrder = 2)]
public sealed class A10Trash2(WorldState ws, Actor primary) : BossModule(ws, primary, new(-450f, 285f), new ArenaBoundsCircle(40f))
{
    public static readonly uint[] Pack = [(uint)OID.GreaterDemon, (uint)OID.Valar];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
    }
}

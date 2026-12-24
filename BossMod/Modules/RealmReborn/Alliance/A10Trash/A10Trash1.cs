namespace BossMod.RealmReborn.Alliance.A10Trash1;

public enum OID : uint
{
    Valefor = 0x95E, // R=5.000
    FireHomunculus = 0x958, // R=1.600
    IceHomunculus = 0x959, // R=1.600
    WindHomunculus = 0x95A, // R=1.600
    EarthHomunculus = 0x95B, // R=1.600
    LightningHomunculus = 0x95C, // R=1.600
    WaterHomunculus = 0x95D // R=1.600
}

public enum AID : uint
{
    AutoAttack = 1461, // Valefor->player, no cast, single-target
    Fire = 966, // FireHomunculus->player, 1.0s cast, single-target
    Blizzard = 967, // IceHomunculus->player, 1.0s cast, single-target
    Thunder = 968, // LightningHomunculus->player, 1.0s cast, single-target
    Aero = 969, // WindHomunculus->player, 1.0s cast, single-target
    Stone = 970, // EarthHomunculus->player, 1.0s cast, single-target
    Water = 971, // WaterHomunculus->player, 1.0s cast, single-target
    RottenBreath = 1790, // Valefor->self, 1.0s cast, range 6+R 120-degree cone
    TheLook = 1791, // Valefor->self, no cast, range 6+R ?-degree cone
    TailDrive = 1792 // 35y 90° cone
}

sealed class RottenBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RottenBreath, new AOEShapeCone(11f, 60f.Degrees()));
sealed class TailDrive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailDrive, new AOEShapeCone(35f, 45f.Degrees()));
sealed class TheLook(BossModule module) : Components.Cleave(module, (uint)AID.TheLook, new AOEShapeCone(11f, 60f.Degrees()), [(uint)OID.Valefor]);

sealed class A10Trash1States : StateMachineBuilder
{
    public A10Trash1States(A10Trash1 module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RottenBreath>()
            .ActivateOnEnter<TailDrive>()
            .ActivateOnEnter<TheLook>()
            .Raw.Update = () =>
            {
                for (var i = 0; i < A10Trash1.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A10Trash1.Pack[i]))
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

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", PrimaryActorOID = (uint)OID.Valefor, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 820, SortOrder = 1)]
public sealed class A10Trash1(WorldState ws, Actor primary) : BossModule(ws, primary, new(-395f, 285f), new ArenaBoundsCircle(45f))
{
    public static readonly uint[] Pack = [(uint)OID.Valefor, (uint)OID.FireHomunculus, (uint)OID.IceHomunculus, (uint)OID.WindHomunculus, (uint)OID.EarthHomunculus,
        (uint)OID.LightningHomunculus, (uint)OID.WaterHomunculus];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
    }
}

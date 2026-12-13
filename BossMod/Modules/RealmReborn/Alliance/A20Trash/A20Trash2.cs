namespace BossMod.RealmReborn.Alliance.A20Trash2;

public enum OID : uint
{
    Acheron = 0xBCE, // R=2.500
    Gomory = 0xBCD, // R=0.900
    GreenDragon = 0xBCF, // R=7.000
    DogasClone = 0xBD0, // R=0.600
    UneisClone = 0xBD6 // R=0.600
}

public enum AID : uint
{
    AutoAttack = 870, // Acheron/GreenDragon->player, no cast, single-target
    Fire = 966, // DogasClone->player, 1.0s cast, single-target
    Aero = 969, // Gomory/UneisClone->player, 1.0s cast, single-target
    GreatDivide = 1725, // Acheron->self, no cast, range 5+R width 8 rect
    Darkness = 1875, // Gomory->self, 1.0s cast, range 6+R ?-degree cone
    Touchdown = 564, // GreenDragon->self, no cast, range 10 circle
    DragonBreath = 2338, // GreenDragon->self, no cast, range 30+R width 8 rect
    Breakga = 2340, // DogasClone->player, 4.0s cast, range 5 circle
    SalivousSnap = 2445 // GreenDragon->player, no cast, single-target
}

sealed class Darkness(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Darkness, new AOEShapeCone(6.9f, 45f.Degrees()));
sealed class GreatDivide(BossModule module) : Components.Cleave(module, (uint)AID.GreatDivide, new AOEShapeRect(7.5f, 4f), [(uint)OID.Acheron]);
sealed class Breakga(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Breakga, 5f);

sealed class Touchdown(BossModule module) : Components.GenericAOEs(module, (uint)AID.Touchdown)
{
    private static readonly AOEInstance[] _aoe = [new(new AOEShapeCircle(10f), new WPos(default, -200f))];
    private readonly List<Actor> _acherons = module.Enemies((uint)OID.Acheron);
    private readonly List<Actor> _gomories = module.Enemies((uint)OID.Gomory);
    private bool _active;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _active ? _aoe : [];

    public override void Update()
    {
        if (NumCasts != 0)
        {
            _active = false;
            return;
        }
        var alive = 0;
        var hp = 0f;
        Count(_acherons, ref alive, ref hp);
        Count(_gomories, ref alive, ref hp);
        _active = alive == 0 || alive == 1 && hp < 0.3f;
    }

    private static void Count(List<Actor> actors, ref int alive, ref float hp)
    {
        var count = actors.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = actors[i];
            if (!a.IsDeadOrDestroyed)
            {
                ++alive;
                hp = a.HPRatio;
            }
        }
    }
}

sealed class A20Trash2States : StateMachineBuilder
{
    public A20Trash2States(A20Trash2 module) : base(module)
    {
        var uneiSeen = false;
        TrivialPhase()
            .ActivateOnEnter<Darkness>()
            .ActivateOnEnter<GreatDivide>()
            .ActivateOnEnter<Breakga>()
            .ActivateOnEnter<Touchdown>()
            .Raw.Update = () =>
            {
                uneiSeen |= module.Enemies((uint)OID.UneisClone).Count != 0;
                if (!uneiSeen)
                {
                    return false;
                }

                for (var i = 0; i < A20Trash2.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A20Trash2.Pack[i]))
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

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", PrimaryActorOID = (uint)OID.Acheron, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2795, SortOrder = 3)]
public sealed class A20Trash2(WorldState ws, Actor primary) : BossModule(ws, primary, A21Scylla.A21Scylla.RoomBounds.Center, A21Scylla.A21Scylla.RoomBounds)
{
    public static readonly uint[] Pack = [(uint)OID.Acheron, (uint)OID.Gomory, (uint)OID.GreenDragon, (uint)OID.DogasClone, (uint)OID.UneisClone];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
    }
}

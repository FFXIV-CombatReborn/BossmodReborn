namespace BossMod.RealmReborn.Dungeon.D18CopperbellMinesHard.D182Gogmagolem;

public enum OID : uint
{
    Boss = 0x94D, // R2.200, x1
    Biggy = 0x94E, // R0.600, x0 (spawn during fight)
    BlastingCap = 0x94F, // R0.600, x0 (spawn during fight)
    ShatteringCap = 0x950, // R1.500, x0 (spawn during fight)
    KindlingSprite = 0x951, // R0.800, x0 (spawn during fight)
    WaymakerBomb = 0xA7B // R0.500, x1
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/Biggy->player, no cast, single-target
    Fire = 966, // KindlingSprite->player, 1.0s cast, single-target
    StoneSkull = 443, // Boss->player, no cast, single-target
    FreneticFlurry = 401, // Biggy->player, no cast, single-target
    Rockslide = 1681, // Boss->self, no cast, range 45+R width 8 rect
    Romp = 399, // Biggy->self, 2.5s cast, range 6+R 90-degree cone
    Plaincracker = 1682, // Boss->self, 1.0s cast, range 6+R circle
    EarthenHeart = 1683, // Boss->location, 2.5s cast, range 6 circle
    SelfDestruct1 = 1684, // ShatteringCap->self, 4.0s cast, range 20 circle
    SelfDestruct2 = 1693, // BlastingCap->self, 2.0s cast, range 6+R circle
    DarkFireIII = 1685, // KindlingSprite->location, no cast, range 5 circle
    Burst = 1691 // WaymakerBomb->location, no cast, range 6 circle
}

public enum IconID : uint
{
    Icon1 = 1, // player
}

public enum SID : uint
{
    Carrying = 404, // player, carrying something: extra 1 a Waymaker Bomb (this fight), 3 a Crystallized Rock (Ouranos)
}

sealed class Rockslide(BossModule module) : Components.Cleave(module, (uint)AID.Rockslide, new AOEShapeRect(47.2f, 4f));
sealed class Romp(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Romp, new AOEShapeCone(6.6f, 45f.Degrees()));
sealed class Plaincracker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Plaincracker, 8.2f);
sealed class EarthenHeart(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthenHeart, 6f);
sealed class SelfDestruct1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDestruct1, 20f);
sealed class SelfDestruct2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDestruct2, 6.6f);

sealed class D182GogmagolemStates : StateMachineBuilder
{
    private bool _biggyAlive;

    public D182GogmagolemStates(BossModule module) : base(module)
    {
        SimplePhase(0, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<Rockslide>()
            .ActivateOnEnter<Romp>()
            .ActivateOnEnter<Plaincracker>()
            .ActivateOnEnter<EarthenHeart>()
            .ActivateOnEnter<SelfDestruct1>()
            .ActivateOnEnter<SelfDestruct2>(), "Gogmagolem & Biggy")
            .Raw.Update = () =>
            {
                var biggy = Module.Enemies((uint)OID.Biggy);
                for (var i = 0; i < biggy.Count; ++i)
                {
                    if (!biggy[i].IsDead)
                    {
                        _biggyAlive = true;
                        return false;
                    }
                }
                return Module.PrimaryActor.IsDeadOrDestroyed && _biggyAlive;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 18, NameID = 2285)]
public sealed class D182Gogmagolem(WorldState ws, Actor primary) : BossModule(ws, primary, _arena.Center, _arena)
{
    private static readonly ArenaBoundsCustom _arena = new([new PolygonCustom([new(31.0f, 86.0f), new(39.5f, 86.0f), new(40.0f, 90.5f), new(38.5f, 92.5f), new(41.0f, 94.5f), new(40.0f, 95.5f), new(40.5f, 99.5f), new(44.0f, 103.0f), new(44.5f, 108.0f), new(45.5f, 109.0f), new(49.5f, 108.5f), new(49.0f, 109.0f), new(50.0f, 110.5f), new(49.0f, 115.0f), new(51.0f, 117.5f), new(51.0f, 119.0f), new(46.5f, 119.0f), new(49.0f, 117.5f), new(47.5f, 115.5f), new(45.0f, 117.5f), new(45.5f, 119.0f), new(43.5f, 120.0f), new(40.0f, 126.5f), new(39.5f, 130.5f), new(40.5f, 133.0f), new(38.0f, 134.0f), new(30.5f, 134.5f), new(24.0f, 125.0f), new(21.5f, 126.0f), new(16.5f, 123.0f), new(16.0f, 123.5f), new(13.5f, 121.5f), new(8.0f, 119.5f), new(4.0f, 116.0f), new(4.0f, 109.5f), new(7.5f, 107.5f), new(7.5f, 105.5f), new(14.0f, 102.0f), new(19.5f, 93.0f), new(20.5f, 93.0f), new(22.0f, 91.0f), new(27.0f, 90.5f)])], AdjustForHitboxOutwards: true);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Biggy));
        Arena.Actors(Enemies((uint)OID.KindlingSprite));
    }
}

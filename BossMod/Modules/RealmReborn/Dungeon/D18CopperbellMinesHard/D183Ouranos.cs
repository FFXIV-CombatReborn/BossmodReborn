namespace BossMod.RealmReborn.Dungeon.D18CopperbellMinesHard.D183Ouranos;

public enum OID : uint
{
    Boss = 0x952, // R3.420, x1
    AbyssWorm1 = 0x953, // R4.500, x0 (spawn during fight)
    AbyssWorm2 = 0x954, // R0.500, x3
    HecatoncheirRocksplitter = 0xA7A, // R1.900, x0 (spawn during fight)
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack1 = 872, // Boss->player, no cast, single-target
    AutoAttack2 = 871, // HecatoncheirRocksplitter->player, no cast, single-target
    TrueThrust = 722, // HecatoncheirRocksplitter->player, no cast, single-target
    SmiteOfRage = 421, // HecatoncheirRocksplitter->self, no cast, single-target
    GrandSlam = 989, // Boss->self, no cast, range 6+R ?-degree cone
    MercurialStrike = 1686, // Boss->self, 3.0s cast, range 6+R circle
    PowerAttack = 1687, // Boss->location, 2.0s cast, range 8 circle
    ImpactRoar = 1688, // Boss->self, 4.0s cast, range 40 circle
    SandPillar = 1689, // AbyssWorm2->location, no cast, range 4 circle
    Earthbreak = 1835, // AbyssWorm1->self, no cast, range 6+R circle
    BottomlessDesert = 1838 // AbyssWorm2->self, no cast, range 65 circle
}

public enum IconID : uint
{
    CrystallizedRock = 1, // player->self
}

public enum SID : uint
{
    Carrying = 404, // none->player, extra=0x3
}

sealed class GrandSlam(BossModule module) : Components.Cleave(module, (uint)AID.GrandSlam, new AOEShapeCone(9.42f, 30f.Degrees()));
sealed class MercurialStrike(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MercurialStrike, 9.42f);
sealed class PowerAttack(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PowerAttack, 8f);
sealed class ImpactRoar(BossModule module) : Components.RaidwideCast(module, (uint)AID.ImpactRoar);

sealed class SandPillar(BossModule module) : Components.GenericAOEs(module, (uint)AID.SandPillar)
{
    private static readonly AOEShapeCircle circle = new(4f);
    private readonly Dictionary<ulong, (WPos last, WPos prev, DateTime time)> _chains = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var now = WorldState.CurrentTime;
        foreach (var c in _chains.Values)
        {
            if ((now - c.time).TotalSeconds > 1.2d)
            {
                continue;
            }
            var next = c.last + (c.last - c.prev);
            _aoes.Add(new(circle, next.Quantized(), default, c.time.AddSeconds(0.6d)));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }
        ++NumCasts;
        var pos = spell.TargetXZ;
        var prev = _chains.TryGetValue(caster.InstanceID, out var c) && (WorldState.CurrentTime - c.time).TotalSeconds < 1.5d ? c.last : pos;
        _chains[caster.InstanceID] = (pos, prev, WorldState.CurrentTime);
    }
}

sealed class D183OuranosStates : StateMachineBuilder
{
    public D183OuranosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GrandSlam>()
            .ActivateOnEnter<MercurialStrike>()
            .ActivateOnEnter<PowerAttack>()
            .ActivateOnEnter<ImpactRoar>()
            .ActivateOnEnter<SandPillar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 18, NameID = 2289)]
public sealed class D183Ouranos(WorldState ws, Actor primary) : BossModule(ws, primary, _arena.Center, _arena)
{
    private static readonly ArenaBoundsCustom _arena = new([new PolygonCustom([new(-109.0f, -29.5f), new(-98.0f, -28.5f), new(-95.0f, -28.0f), new(-94.0f, -25.5f), new(-89.0f, -20.5f), new(-84.5f, -14.0f), new(-77.5f, -9.0f), new(-76.0f, -6.0f), new(-76.5f, -2.5f), new(-75.0f, 0.0f), new(-74.0f, 1.0f), new(-72.5f, 0.0f), new(-70.5f, 1.0f), new(-70.0f, 3.0f), new(-71.5f, 3.0f), new(-72.5f, 4.5f), new(-73.5f, 4.0f), new(-76.5f, 7.0f), new(-76.0f, 9.0f), new(-74.5f, 10.5f), new(-71.0f, 11.5f), new(-70.5f, 13.0f), new(-67.5f, 14.5f), new(-64.5f, 18.0f), new(-62.5f, 18.5f), new(-60.5f, 17.5f), new(-61.0f, 20.0f), new(-57.5f, 23.5f), new(-59.5f, 27.5f), new(-62.0f, 29.0f), new(-61.5f, 30.5f), new(-62.5f, 31.0f), new(-65.0f, 30.0f), new(-67.5f, 31.5f), new(-68.0f, 29.5f), new(-71.0f, 26.5f), new(-73.5f, 25.5f), new(-76.0f, 28.5f), new(-75.0f, 31.0f), new(-79.0f, 30.5f), new(-81.0f, 32.5f), new(-79.0f, 35.5f), new(-74.0f, 36.0f), new(-73.0f, 39.0f), new(-74.0f, 40.0f), new(-76.0f, 39.5f), new(-77.5f, 41.0f), new(-78.0f, 45.0f), new(-78.5f, 44.5f), new(-80.0f, 46.5f), new(-82.5f, 46.0f), new(-86.0f, 49.0f), new(-86.5f, 51.5f), new(-85.5f, 53.5f), new(-86.5f, 53.5f), new(-97.5f, 53.5f), new(-98.5f, 52.0f), new(-97.5f, 50.0f), new(-98.5f, 48.0f), new(-102.0f, 46.0f), new(-101.5f, 41.0f), new(-103.0f, 39.5f), new(-105.5f, 40.0f), new(-105.0f, 38.5f), new(-106.0f, 37.5f), new(-107.5f, 39.0f), new(-110.0f, 39.5f), new(-116.0f, 38.5f), new(-118.0f, 36.5f), new(-119.5f, 38.0f), new(-122.0f, 37.0f), new(-123.0f, 38.0f), new(-123.5f, 37.5f), new(-125.5f, 34.5f), new(-124.0f, 31.0f), new(-123.0f, 32.0f), new(-122.0f, 31.0f), new(-122.0f, 29.0f), new(-123.0f, 28.0f), new(-123.5f, 28.5f), new(-128.0f, 22.5f), new(-127.5f, 16.5f), new(-127.5f, 9.0f), new(-127.5f, 5.5f), new(-132.5f, 3.5f), new(-130.5f, 4.0f), new(-129.5f, 3.0f), new(-132.0f, 1.5f), new(-133.0f, 2.0f), new(-133.5f, 0.5f), new(-129.5f, -5.5f), new(-125.0f, -4.0f), new(-122.5f, -4.5f), new(-117.5f, -8.5f), new(-116.5f, -10.5f), new(-116.5f, -14.0f), new(-115.0f, -16.0f), new(-112.5f, -25.0f)])], AdjustForHitboxOutwards: true);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.HecatoncheirRocksplitter));
    }
}

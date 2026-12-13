namespace BossMod.RealmReborn.Dungeon.D19HaukkeManorHard.D191ManorJester;

public enum OID : uint
{
    Boss = 0x96C, // R=0.750
    ManorSteward = 0x96D, // R=0.900
    ManorButler = 0x96E // R1.500, x1, appears dead late in the fight (195s in, 2026-11-29 MCH run), the next Danse Macabre raises it
}

public enum AID : uint
{
    AutoAttack = 870, // ManorSteward->player, no cast, single-target
    VoidBlizzardIII = 1696, // Boss->player, 3.0s cast, single-target
    VoidBlizzard = 1697, // Boss->player, 2.5s cast, single-target
    Icefall = 1698, // Boss->location, no cast, range 5 circle
    NetherBurst = 1699 // ManorSteward->self, no cast, range 50 circle, every ~22-24s
}

public enum SID : uint
{
    Slow = 9, // Boss->player, extra=0x0
    Frostbite = 285, // none->player, extra=0x0
}

sealed class VoidBlizzardIII(BossModule module) : Components.SingleTargetCast(module, (uint)AID.VoidBlizzardIII);
sealed class VoidBlizzard(BossModule module) : Components.CastInterruptHint(module, (uint)AID.VoidBlizzard);
sealed class Icefall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Icefall, 5f);
sealed class NetherBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.NetherBurst);

sealed class D191ManorJesterStates : StateMachineBuilder
{
    public D191ManorJesterStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidBlizzardIII>()
            .ActivateOnEnter<VoidBlizzard>()
            .ActivateOnEnter<Icefall>()
            .ActivateOnEnter<NetherBurst>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 19, NameID = 426)]
public sealed class D191ManorJester(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public static readonly ArenaBoundsCustom arena = D06Haukke.D061ManorClaviger.D061ManorClaviger.arena;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ManorSteward));
        Arena.Actors(Enemies((uint)OID.ManorButler));
    }
}

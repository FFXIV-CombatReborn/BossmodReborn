namespace BossMod.RealmReborn.Dungeon.D19HaukkeManorHard.D193Halicarnassus;

public enum OID : uint
{
    Boss = 0x973, // R=2.000
    LadyAmandine = 0x974, // R=1.800
    ManorMaidservant = 0x975, // R=1.000
    ManorSentry = 0x976 // R=1.350
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/ManorMaidservant->player, no cast, single-target
    VoidFireIII = 854, // ManorMaidservant->player, 3.0s cast, range 5 circle
    Stone = 970, // ManorSentry->player, 1.0s cast, single-target
    Stoneskin = 1008, // ManorSentry->Boss, 2.5s cast, single-target
    VoidFireII = 1714, // Boss->location, 2.5s cast, range 5 circle
    VoidThunderIII = 1715, // Boss->player, 2.5s cast, single-target
    DarkMist = 1716, // Boss->self, 3.0s cast, range 8+R circle
    VoidFireIV = 1717, // Boss->location, 3.5s cast, range 10 circle
    VoidThunderIV = 1718, // Boss->player, 3.5s cast, single-target
    BeguilingMist = 1719, // Boss->self, 3.2s cast, range 50+R circle
    BloodRain = 1720, // Boss->location, 1.8s cast, range 100 circle
    BloodRain2 = 1721, // Blood Rain, 2.5s base cast, 100y circle
    BloodRain3 = 1722, // Boss->location, 1.8s cast, range 100 circle
    DarkMistAdd = 1724, // LadyAmandine->self, 3.0s cast, range 8+R circle
    FatalAllure = 1762, // Boss->ManorSentry/ManorMaidservant/LadyAmandine, 2.0s cast, single-target
    VoidThunderIIIAdd = 1842 // LadyAmandine->player, 4.0s cast, single-target
}

sealed class VoidFireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireII, 5f);
sealed class VoidFireIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireIII, 5f);
sealed class VoidFireIV(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireIV, 10f);
sealed class DarkMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkMist, 10f);
sealed class DarkMistAdd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkMistAdd, 9.8f);
sealed class VoidThunderIII(BossModule module) : Components.SingleTargetCast(module, (uint)AID.VoidThunderIII);
sealed class VoidThunderIIIInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.VoidThunderIII);
sealed class VoidThunderIIIAdd(BossModule module) : Components.CastInterruptHint(module, (uint)AID.VoidThunderIIIAdd);
sealed class Stoneskin(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Stoneskin);
sealed class BeguilingMist(BossModule module) : Components.RaidwideCast(module, (uint)AID.BeguilingMist, "Raidwide + Seduced");
sealed class BloodRain(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.BloodRain, (uint)AID.BloodRain2, (uint)AID.BloodRain3]);
sealed class FatalAllure(BossModule module) : Components.CastHint(module, (uint)AID.FatalAllure, "Kill adds before absorb");

sealed class D193HalicarnassusStates : StateMachineBuilder
{
    public D193HalicarnassusStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidFireII>()
            .ActivateOnEnter<VoidFireIII>()
            .ActivateOnEnter<VoidFireIV>()
            .ActivateOnEnter<DarkMist>()
            .ActivateOnEnter<DarkMistAdd>()
            .ActivateOnEnter<VoidThunderIII>()
            .ActivateOnEnter<VoidThunderIIIInterrupt>()
            .ActivateOnEnter<VoidThunderIIIAdd>()
            .ActivateOnEnter<Stoneskin>()
            .ActivateOnEnter<BeguilingMist>()
            .ActivateOnEnter<BloodRain>()
            .ActivateOnEnter<FatalAllure>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 19, NameID = 2346)]
public sealed class D193Halicarnassus(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public static readonly ArenaBoundsCustom arena = new([new PolygonCustom([new(20.5f, -3.4f), new(21.4f, -14.6f), new(16.1f, -14.8f), new(5.5f, -14.8f), new(-3.6f, -15.2f),
    new(-16.1f, -13.6f), new(-22.3f, -13.4f), new(-22.3f, -10.5f), new(-20.8f, 19.2f), new(-15f, 18.2f), new(-13.1f, 23.4f), new(8.1f, 23.4f),
    new(8.5f, 21.4f), new(17.2f, 20.5f), new(16.7f, 8.7f), new(20.6f, 3.2f)])]);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = (OID)e.Actor.OID switch
            {
                OID.LadyAmandine or OID.ManorMaidservant or OID.ManorSentry => 2,
                OID.Boss => 1,
                _ => 0
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.LadyAmandine));
        Arena.Actors(Enemies((uint)OID.ManorMaidservant));
        Arena.Actors(Enemies((uint)OID.ManorSentry));
    }
}

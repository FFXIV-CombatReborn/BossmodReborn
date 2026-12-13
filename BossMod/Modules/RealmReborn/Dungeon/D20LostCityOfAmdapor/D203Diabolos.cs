namespace BossMod.RealmReborn.Dungeon.D20LostCityOfAmdapor.D203Diabolos;

public enum OID : uint
{
    Boss = 0xA7C, // R=1.500
    GravityOrb = 0xA8B // R=1.500
}

public enum AID : uint
{
    AutoAttack = 1882, // Boss->players, no cast, range 9+R ?-degree cone
    Camisado = 1883, // Boss->player, no cast, single-target
    Nightmare = 1884, // Boss->self, 4.0s cast, range 50 circle
    Graviball = 1890, // Boss->player, 2.0s cast, single-target
    CriticalGravity = 1891, // GravityOrb->self, no cast, range 8+R circle
    RuinousOmen = 1893, // Boss->self, 14.7s cast, range 50, three stacks of Diabolic Curse unless Voidbound by the doors
    UltimateTerror = 1894, // Boss->self, 4.0s cast, range 20 circle
    NightTerror = 1895 // Boss->location, 3.0s cast, range 8 circle
}

public enum IconID : uint
{
    Graviball = 1 // player->self
}

public enum SID : uint
{
    DiabolicCurse = 424, // Boss->player, extra=0x3/0x4/0x5/0x8/0x1
    Sleep = 423, // Boss->player, extra=0x0
    Terror = 66, // B84->player, extra=0x0
    Voidbound = 468, // B84->player, extra=0x6A1/0xC46/0x1001
}

sealed class Camisado(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Camisado);
sealed class DiabolosCleave(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack, new AOEShapeCone(10.5f, 60f.Degrees()));
sealed class Nightmare(BossModule module) : Components.RaidwideCast(module, (uint)AID.Nightmare, "Raidwide + Sleep (interrupt)");
sealed class NightmareInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Nightmare);
sealed class RuinousOmen(BossModule module) : Components.RaidwideCast(module, (uint)AID.RuinousOmen, "Raidwide, open matching Diabolical Gates");
sealed class UltimateTerror(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UltimateTerror, new AOEShapeDonut(5f, 20f));
sealed class NightTerror(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NightTerror, 8f);
sealed class Graviball(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(8f), (uint)IconID.Graviball, (uint)AID.Graviball, centerAtTarget: true);

sealed class CriticalGravity(BossModule module) : Components.Voidzone(module, 8f, AliveSources)
{
    private static List<Actor> AliveSources(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.GravityOrb);
        var count = enemies.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDeadOrDestroyed)
            {
                res.Add(e);
            }
        }
        return res;
    }
}

sealed class D203DiabolosStates : StateMachineBuilder
{
    public D203DiabolosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Camisado>()
            .ActivateOnEnter<DiabolosCleave>()
            .ActivateOnEnter<Nightmare>()
            .ActivateOnEnter<NightmareInterrupt>()
            .ActivateOnEnter<RuinousOmen>()
            .ActivateOnEnter<UltimateTerror>()
            .ActivateOnEnter<NightTerror>()
            .ActivateOnEnter<Graviball>()
            .ActivateOnEnter<CriticalGravity>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 22, NameID = 2564)]
public sealed class D203Diabolos(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(22.5f));

namespace BossMod.RealmReborn.Dungeon.D28SunkenTempleOfQarnHard.D282SabotenderEmperatriz;

public enum OID : uint
{
    Boss = 0xD14, // R=2.000
    SabotenderSoldado = 0xD11, // R=1.600
    SabotenderCampeador = 0xD12, // R=2.800
    SabotenderGuardia = 0xD13 // R=2.400
}

public enum AID : uint
{
    AutoAttack = 872, // SabotenderSoldado/SabotenderCampeador/SabotenderGuardia/Boss->player, no cast, single-target
    FiveThousandNeedles = 3104, // SabotenderCampeador->self, 4.0s cast, range 8+R circle
    HundredThousandNeedles = 3105, // Boss->self, 20.0s cast, range 40+R circle
    ThreeThousandNeedles = 3106, // Boss->location, 3.0s cast, range 8 circle
    Sabotendash = 3107, // Boss->player, no cast, single-target
    Cactguard = 3112 // SabotenderGuardia->Boss, no cast, single-target
}

sealed class FiveThousandNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FiveThousandNeedles, 10.8f);
sealed class ThreeThousandNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThreeThousandNeedles, 8f);
sealed class HundredThousandNeedles(BossModule module) : Components.CastHint(module, (uint)AID.HundredThousandNeedles, "Enrage unless interrupted by an explosion near the boss!", true);

sealed class SabotenderAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.SabotenderGuardia, (uint)OID.SabotenderCampeador, (uint)OID.SabotenderSoldado], 1)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.SabotenderGuardia => 3,
                (uint)OID.SabotenderCampeador => 2,
                (uint)OID.SabotenderSoldado => 1,
                _ => e.Priority
            };
        }
    }
}

sealed class D282SabotenderEmperatrizStates : StateMachineBuilder
{
    public D282SabotenderEmperatrizStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FiveThousandNeedles>()
            .ActivateOnEnter<ThreeThousandNeedles>()
            .ActivateOnEnter<HundredThousandNeedles>()
            .ActivateOnEnter<SabotenderAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 26, NameID = 3071)]
public sealed class D282SabotenderEmperatriz(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(238f, -19.5f), new(247.5f, -17f), new(253f, -12.5f), new(255.5f, -8.5f), new(255f, 9.5f), new(247.5f, 17f), new(242f, 19f), new(234f, 19f), new(228.5f, 17f), new(223f, 12.5f), new(220.5f, 8.5f), new(221f, -9.5f), new(228.5f, -17f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

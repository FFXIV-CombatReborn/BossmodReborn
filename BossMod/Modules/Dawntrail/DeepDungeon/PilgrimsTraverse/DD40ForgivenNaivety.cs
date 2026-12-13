namespace BossMod.Dawntrail.DeepDungeon.PilgrimsTraverse.DD40ForgivenNaivety;

public enum OID : uint
{
    ForgivenNaivety = 0x460B, // R8.0
    ForgivenAdulation = 0x460C, // R5.0
    ForgivenAdulationHelper = 0x4823, // R1.0
    Helper = 0x233C // R0.500, x34 (spawn during fight), Helper type
}

public enum AID : uint
{
    AutoAttack = 45130, // ForgivenNaivety/ForgivenAdulation->player, no cast, single-target
    Teleport = 42122, // ForgivenNaivety/ForgivenAdulation->location, no cast, single-target

    Visual1 = 42143, // ForgivenNaivety->self, no cast, single-target
    Visual2 = 42127, // ForgivenNaivety/ForgivenAdulation->self, no cast, single-target
    BlownBlessing1 = 42124, // ForgivenNaivety->self, 3.0s cast, single-target
    BlownBlessing2 = 42126, // ForgivenAdulation->self, no cast, single-target
    BlownBlessing3 = 42123, // ForgivenNaivety->self, 3.0s cast, single-target
    BlownBlessing34 = 42125, // ForgivenAdulation->self, no cast, single-target

    ShiningShot = 42129, // Helper/ForgivenAdulationHelper->self, 10.0s cast, range 20 circle
    NearTideVisual = 45121, // ForgivenNaivety->self, 6.2+0,8s cast, single-target
    NearTide = 45169, // Helper->self, 7.0s cast, range 13 circle
    FarTideVisual = 45122, // ForgivenNaivety->self, 6.2+0,8s cast, single-target
    FarTide = 45170, // Helper->self, 7.0s cast, range 8-60 donut

    SaltwaterShot = 42128, // Helper/ForgivenAdulationHelper->self, 10.0s cast, range 40 circle, knockback 21, away from origin
    Chaser1 = 42131, // Helper->location, 3.0s cast, range 5 circle
    Chaser2 = 44047, // Helper->location, 3.0s cast, range 5 circle
    SelfDestructVisual = 43289, // ForgivenAdulation->self, 13.0s cast, single-target
    SelfDestruct = 43290 // ForgivenAdulation->self, no cast, range 40 circle
}

sealed class Chaser(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Chaser1, (uint)AID.Chaser2], 5f);
sealed class NearTide(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NearTide, 13f);
sealed class FarTide(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FarTide, new AOEShapeDonut(8f, 60f));

sealed class ShiningShot : Components.SimpleAOEs
{
    public ShiningShot(BossModule module) : base(module, (uint)AID.ShiningShot, 20f, 2)
    {
        MaxDangerColor = 1;
    }
}

sealed class SaltwaterShot(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SaltwaterShot, 21f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = Casters.Count;
        if (count != 0)
        {
            var casters = CollectionsMarshal.AsSpan(Casters);
            for (var i = 0; i < count; ++i)
            {
                ref readonly var c = ref casters[i];
                var act = c.Activation;
                var center = Arena.Center;
                if (!IsImmune(slot, act))
                {
                    if (count > i + 1)
                    {
                        ref readonly var c2 = ref casters[i + 1];
                        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOriginIntoDirection(center, c.Origin, 21f, 16.5f, (c2.Origin - c.Origin).Normalized(), 15f.Degrees()), act);
                    }
                    else
                    {
                        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOrigin(center, c.Origin, 21f, 16.5f), act);
                    }
                    return;
                }
            }
        }
    }
}

sealed class DD40ForgivenNaivetyStates : StateMachineBuilder
{
    public DD40ForgivenNaivetyStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Chaser>()
            .ActivateOnEnter<NearTide>()
            .ActivateOnEnter<FarTide>()
            .ActivateOnEnter<ShiningShot>()
            .ActivateOnEnter<SaltwaterShot>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, PrimaryActorOID = (uint)OID.ForgivenNaivety, Contributors = "The Combat Reborn Team (Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 1035u, NameID = 13977u)]
public sealed class DD40ForgivenNaivety : BossModule
{
    private static readonly WPos arenaCenter = new(-600f, -300f);

    public DD40ForgivenNaivety(WorldState ws, Actor primary) : base(ws, primary, arenaCenter, new ArenaBoundsCustom([new Polygon(arenaCenter, 16.777f, 64)], MapResolution: 0.5f))
    {
        Adulations = Enemies((uint)OID.ForgivenAdulation);
    }
    public readonly List<Actor> Adulations;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Adulations);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.ForgivenAdulation => 1,
                _ => 0
            };
        }
    }
}

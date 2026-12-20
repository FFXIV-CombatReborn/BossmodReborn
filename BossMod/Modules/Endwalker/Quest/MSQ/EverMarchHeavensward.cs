namespace BossMod.Endwalker.Quest.MSQ.EverMarchHeavensward;

public enum OID : uint
{
    Boss = 0x35CA, // R7.000, x1
    BossClone = 0x35CB, // R7.000, x0 (spawn during fight)
    Comet = 0x35CC, // R1.000, x0 (spawn during fight)
    Knight1 = 0x35CD, // R0.500, x1
    Knight2 = 0x35CE, // R0.500, x1
    Add = 0x341F, // R1.400, x0 (spawn during fight)
    Helper = 0x233C // R0.500, x12
}

public enum AID : uint
{
    AutoAttackBoss = 26620, // Boss->Knight1, no cast, single-target
    AutoAttackAdd = 870, // Add->Knight1/Knight2, no cast, single-target

    LightningStorm = 26892, // Boss->self, 5.0s cast, range 60 circle
    AltarPyre = 26895, // Boss->self, 4.0s cast, single-target
    Burst = 26896, // Comet->self, 6.0s cast, range 10 circle
    HiemalStormVisual = 26897, // Boss->self, 3.0s cast, single-target
    HiemalStorm = 26898, // Helper->player/Knight1/Knight2, 5.0s cast, range 6 circle, spread
    ConvictionVisual = 26899, // Boss->self, 4.0s cast, single-target
    Conviction = 26900, // Helper->self, 7.0s cast, range 5 circle, tower
    EternalConviction = 26901, // Helper->self, no cast, range 60 circle, tower fail
    HeavensGlacierVisual = 26902, // Boss->self, 3.0s cast, single-target
    HeavensGlacier = 26903, // Helper->Knight2, 5.0s cast, range 5 circle, stack
    CauterizeVisual = 26904, // BossClone->self, no cast, single-target
    Cauterize = 26905, // Helper->self, 7.0s cast, range 40 width 16 rect
    Touchdown = 26906, // Boss->self, no cast, range 5 circle, knockback 5, away from source
    HeavenswardVisual = 26907, // Boss->self, 10.0s cast, single-target
    Heavensward = 26908 // Helper->self, 11.0s cast, range 60 circle, knockback 15, away from source
}

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.LightningStorm, (uint)AID.Heavensward]);
sealed class Burst(BossModule module) : Components.SimpleAOEGroupsByTimewindow(module, [(uint)AID.Burst], 10f);
sealed class HiemalStorm(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HiemalStorm, 6f);
sealed class HeavensGlacier(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.HeavensGlacier, 5f, 1);
sealed class Cauterize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cauterize, new AOEShapeRect(40f, 8f));
sealed class Adds(BossModule module) : Components.Adds(module, (uint)OID.Add, 1);

sealed class Conviction(BossModule module) : Components.CastTowers(module, (uint)AID.Conviction, 5f)
{
    private readonly List<Actor> _knights1 = module.Enemies((uint)OID.Knight1);
    private readonly List<Actor> _knights2 = module.Enemies((uint)OID.Knight2);

    public override void Update()
    {
        var count = Towers.Count;
        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < count; ++i)
        {
            ref var t = ref towers[i];
            t.ForbiddenSoakers = Occupied(t, _knights1) || Occupied(t, _knights2) ? new(ulong.MaxValue) : default;
        }
    }

    private static bool Occupied(in Tower tower, List<Actor> knights)
    {
        var count = knights.Count;
        for (var i = 0; i < count; ++i)
        {
            if (tower.IsInside(knights[i]))
            {
                return true;
            }
        }
        return false;
    }
}

sealed class EverMarchHeavenswardStates : StateMachineBuilder
{
    public EverMarchHeavenswardStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<HiemalStorm>()
            .ActivateOnEnter<HeavensGlacier>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<Conviction>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 69667u, NameID = 10337u)]
public sealed class EverMarchHeavensward(WorldState ws, Actor primary) : BossModule(ws, primary, new(default, 4f), new ArenaBoundsSquare(19.5f));

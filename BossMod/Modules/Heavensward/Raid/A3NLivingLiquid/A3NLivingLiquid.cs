namespace BossMod.Heavensward.Raid.A3NLivingLiquid;

public enum OID : uint
{
    Boss = 0x132D, // R1.606-3.500, x1
    Helper = 0x1332, // R0.500, x23
    Shortcut = 0x1E873C, // R0.500, x1, EventObj type
    Actor1e86e0 = 0x1E86E0, // R2.000, x1, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x2, EventObj type
    Actor1e9c4e = 0x1E9C4E, // R2.000, x1, EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R0.500-2.000, x2, EventObj type
    Actor1e9942 = 0x1E9942, // R2.000, x2, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    Actor1e9c4f = 0x1E9C4F, // R2.000, x1, EventObj type
    Actor1e9b97 = 0x1E9B97, // R2.000, x1, EventObj type
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    HydrateCore = 0x1331, // R0.800, x0 (spawn during fight)
    LiquidLimb = 0x132E, // R1.600, x0 (spawn during fight)
    Actor1e9998 = 0x1E9998 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack1 = 4845, // Boss->player, no cast, single-target
    FluidSwing = 4846, // Boss->self, no cast, range 8+R ?-degree cone
    Splash = 4847, // Boss->self, no cast, range 80+R circle
    ProteanWaveBoss = 4848, // Boss->self, 3.0s cast, range 36+R ?-degree cone
    ProteanWave = 4849, // Helper->self, 3.0s cast, range 39+R ?-degree cone
    SluiceVisual = 4850, // Boss->self, 3.0s cast, single-target
    SluiceSpread = 4851, // Helper->players, no cast, range 5 circle
    SluicePuddle = 4852, // Helper->location, 3.0s cast, range 5 circle
    Weaponskill1 = 3880, // HydrateCore->self, no cast, single-target
    Weaponskill2 = 3874, // Boss->self, no cast, single-target
    Hydromorph = 3881, // HydrateCore->self, no cast, single-target
    Weaponskill3 = 4160, // HydrateCore->self, no cast, single-target
    AutoAttack2 = 4859, // Boss->player, no cast, single-target
    FluidStrike = 4861, // Boss->self, no cast, range 10+R ?-degree cone
    WashAway = 4863, // Boss->self, 3.0s cast, range 80+R circle
    AutoAttack3 = 4860, // Boss/LiquidLimb->player, no cast, single-target
    FluidStrikeLimb = 4862, // Boss/LiquidLimb->self, no cast, range 10+R ?-degree cone
    Weaponskill4 = 3876, // Boss->self, no cast, single-target
    Valve = 4854, // Boss->self, no cast, single-target
    Cascade = 4855, // Boss->self, 4.0s cast, range 80+R circle
    FluidSwingHand = 4853, // Boss->self, no cast, range 8+R ?-degree cone
    Ferrofluid = 4858, // Boss->self, 6.0s cast, range 80 ???
    Magnetism = 4871, // Helper->self, no cast, range 80 ???
    Ultramagnetism = 4872, // Helper->self, no cast, range 80 ???
    Repel = 4873
}

public enum SID : uint
{
    Stun = 149, // none->player, extra=0x0
    Paralysis = 216, // none->player, extra=0x0
    Electrocution = 288, // none->player, extra=0x0
    Invincibility = 671, // none->Helper/Boss/LiquidLimb, extra=0x0
    Chiromorph = 767, // none->Boss, extra=0x19
    BluntResistanceDown = 573, // LiquidLimb/Boss->player, extra=0x2/0x4/0x6/0x1/0x3
    Anthropomorph = 766, // none->Boss, extra=0x18
    PositiveCharge = 698, // none->player, extra=0x0
    NegativeCharge = 699, // none->player, extra=0x0
    Dropsy = 289, // none->player, extra=0x0
    Atrophy = 647 // Helper->player, extra=0x0
}

public enum IconID : uint
{
    Sluice = 26, // player->self
    PositiveCharge = 48, // player->self
    NegativeCharge = 49 // player->self
}

public enum TetherID : uint
{
    Ferrofluid = 38 // player->player
}

sealed class FluidSwing(BossModule module) : Components.Cleave(module, (uint)AID.FluidSwing, new AOEShapeCone(11.5f, 45f.Degrees()));
sealed class ProteanWave(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ProteanWaveBoss, (uint)AID.ProteanWave], new AOEShapeCone(39.5f, 15f.Degrees()));
sealed class SluiceSpread(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Sluice, (uint)AID.SluiceSpread, 5f, 6d);
sealed class SluicePuddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SluicePuddle, 5f);
sealed class Cascade(BossModule module) : Components.RaidwideCast(module, (uint)AID.Cascade);
sealed class WashAway(BossModule module) : Components.RaidwideCast(module, (uint)AID.WashAway, "Knockback, stay away from the walls!");

sealed class Ferrofluid(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor A, Actor B)> _pairs = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Ferrofluid && WorldState.Actors.Find(tether.Target) is { } target)
        {
            _pairs.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Ferrofluid)
        {
            return;
        }

        for (var i = _pairs.Count - 1; i >= 0; --i)
        {
            if (_pairs[i].A == source)
            {
                _pairs.RemoveAt(i);
            }
        }
    }

    private static bool Opposite(Actor a, Actor b) => a.FindStatus((uint)SID.PositiveCharge) != null != (b.FindStatus((uint)SID.PositiveCharge) != null);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _pairs[i];
            if (a == actor || b == actor)
            {
                hints.Add(Opposite(a, b) ? "Opposite charges: get away from partner!" : "Same charges: get close to partner!", false);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _pairs[i];
            Arena.AddLine(a.Position, b.Position, Opposite(a, b) ? Colors.Danger : Colors.Safe);
        }
    }
}

sealed class A3NLivingLiquidStates : StateMachineBuilder
{
    public A3NLivingLiquidStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FluidSwing>()
            .ActivateOnEnter<ProteanWave>()
            .ActivateOnEnter<SluiceSpread>()
            .ActivateOnEnter<SluicePuddle>()
            .ActivateOnEnter<Cascade>()
            .ActivateOnEnter<WashAway>()
            .ActivateOnEnter<Ferrofluid>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 114, NameID = 3765, SortOrder = 3)]
public sealed class A3NLivingLiquid(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(34.5f, -97f), new(81.5f, -97f), new(92f, -86.5f), new(92f, -39.5f), new(81.5f, -29f), new(34.5f, -29f), new(24f, -39.5f), new(24f, -86.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.LiquidLimb));
    }
}

namespace BossMod.Heavensward.Dungeon.D18SohmAlHard.D183LavaScorpion;

public enum OID : uint
{
    Boss = 0x1918, // R=3.600
    ScorpionsTail = 0x12AC, // R=1.800
    ScorpionsClaw = 0x1919, // R=1.800
    Helper = 0x19A, // R=0.500
    Lava = 0x1EA260, // R=2.000
    LavaPuddleSmall = 0x1EA261, // R=0.500
    LavaPuddleMedium = 0x1EA262, // R=0.500
    LavaPuddleLarge = 0x1EA263 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/ScorpionsTail->player, no cast, single-target

    FlyingPress = 7230, // spread on cast targets
    VolcanicActivity = 7231, // Helper->location, 3.0s cast, range 4 circle
    DeadlyThrust = 7232, // Boss->player, 4.0s cast, single-target
    RealmShaker = 7233, // Boss->self, 3.0s cast, range 3+R circle
    MoltenSilkDonut = 7234, // Boss->self, 3.0s cast, range 5-10 donut
    MoltenSilkCone1 = 7235, // Boss->self, 3.0s cast, range 8+R 270.000-degree cone
    MoltenSilkCone2 = 7236, // Boss->self, 3.0s cast, range 8+R 270.000-degree cone
    Hiss = 7237, // Boss->self, 3.0s cast, range 0 circle
    Borehole = 7238, // ScorpionsClaw->location, 12.0s cast, single-target
    DeadlyThrustTail = 7240 // ScorpionsTail->player, 3.0s cast, single-target
}

public enum SID : uint
{
    Burns = 284 // none->player, extra=0x0
}

public enum IconID : uint
{
    FlyingPress = 23 // player->self
}

sealed class FlyingPress(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FlyingPress, 6f);
sealed class VolcanicActivity(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VolcanicActivity, 4f);
sealed class DeadlyThrust(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DeadlyThrust);
sealed class DeadlyThrustTail(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DeadlyThrustTail);
sealed class RealmShaker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RealmShaker, 6.6f);
sealed class MoltenSilkDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MoltenSilkDonut, new AOEShapeDonut(5f, 13.6f));
sealed class MoltenSilkCone(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.MoltenSilkCone1, (uint)AID.MoltenSilkCone2], new AOEShapeCone(11.6f, 135f.Degrees()));
sealed class ScorpionsTail(BossModule module) : Components.Adds(module, (uint)OID.ScorpionsTail, 1);

sealed class ScorpionsClaw(BossModule module) : Components.Adds(module, (uint)OID.ScorpionsClaw, 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Scorpion's Claws before Borehole finishes!");
        }
    }
}

sealed class ArenaChange(BossModule module) : BossComponent(module)
{
    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.Lava && state == 0x00020004u && Arena.Bounds != D183LavaScorpion.LavaArena)
        {
            Arena.Bounds = D183LavaScorpion.LavaArena;
            Arena.Center = D183LavaScorpion.LavaArena.Center;
        }
    }
}

sealed class LavaPuddleSmall(BossModule module) : Components.Voidzone(module, 4f, m => GetVoidzones(m, (uint)OID.LavaPuddleSmall))
{
    public static Actor[] GetVoidzones(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }
        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class LavaPuddleMedium(BossModule module) : Components.Voidzone(module, 7f, m => LavaPuddleSmall.GetVoidzones(m, (uint)OID.LavaPuddleMedium));
sealed class LavaPuddleLarge(BossModule module) : Components.Voidzone(module, 10f, m => LavaPuddleSmall.GetVoidzones(m, (uint)OID.LavaPuddleLarge));

sealed class D183LavaScorpionStates : StateMachineBuilder
{
    public D183LavaScorpionStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ArenaChange>()
            .ActivateOnEnter<FlyingPress>()
            .ActivateOnEnter<VolcanicActivity>()
            .ActivateOnEnter<DeadlyThrust>()
            .ActivateOnEnter<DeadlyThrustTail>()
            .ActivateOnEnter<RealmShaker>()
            .ActivateOnEnter<MoltenSilkDonut>()
            .ActivateOnEnter<MoltenSilkCone>()
            .ActivateOnEnter<ScorpionsTail>()
            .ActivateOnEnter<ScorpionsClaw>()
            .ActivateOnEnter<LavaPuddleSmall>()
            .ActivateOnEnter<LavaPuddleMedium>()
            .ActivateOnEnter<LavaPuddleLarge>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 221, NameID = 5531)]
public sealed class D183LavaScorpion(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    // Hella bodged arena shape, but it's better than nothing
    private static readonly WPos[] vertices = [new(131.4f, -278.3f), new(136.9f, -278.3f), new(138.9f, -281.5f), new(143.3f, -284.1f), new(146.9f, -287.3f), new(149.9f, -291f),
        new(152f, -295.1f), new(153.3f, -299.3f), new(153.9f, -305.5f), new(153.6f, -309.5f), new(152f, -315f), new(149.3f, -319.8f), new(147f, -322.6f), new(143f, -326.1f),
        new(138.4f, -328.8f), new(131.4f, -330.7f), new(127.6f, -331f), new(119.7f, -329.8f), new(114f, -326.9f), new(110.5f, -324.1f), new(106f, -318.8f), new(103.8f, -314.4f),
        new(102.4f, -309.5f), new(102.1f, -304.3f), new(102.8f, -299.1f), new(104.5f, -294f), new(107.4f, -289.3f), new(111.1f, -285.4f), new(113.3f, -283.6f), new(120.5f, -279.4f),
        new(123.1f, -278.6f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
    private static readonly WDir[] lavaTileShape = [new(-6.03f, 1.20f), new(-3.97f, 2.52f), new(-3.91f, 4.82f), new(-1.77f, 5.21f),
        new(0.19f, 4.91f), new(2.13f, 5.84f), new(2.98f, 5.20f), new(4.02f, 4.71f), new(4.07f, 3.55f), new(4.69f, 2.33f),
        new(5.93f, 1.42f), new(6.38f, 0.08f), new(4.57f, -2.46f), new(3.97f, -4.86f), new(2.06f, -5.84f), new(-0.57f, -5.28f),
        new(-2.25f, -5.40f), new(-4.07f, -4.57f), new(-4.74f, -2.78f), new(-6.21f, -0.92f)];
    private static readonly (WPos Center, bool Inverted)[] lavaOuterTiles = [(new(121.54f, -289.45f), false), (new(131.55f, -292.93f), false),
        (new(141.55f, -296.41f), true), (new(143.53f, -306.94f), false), (new(135.51f, -313.99f), true), (new(127.48f, -321.04f), false),
        (new(117.48f, -317.56f), true), (new(115.50f, -307.03f), false), (new(113.52f, -296.50f), true)];
    private static Shape[] BuildLavaArena()
    {
        var count = lavaOuterTiles.Length;
        var shapes = new Shape[count + 4];
        var core = new WPos[count];
        for (var i = 0; i < count; ++i)
        {
            var (center, inverted) = lavaOuterTiles[i];
            core[i] = center;
            var verts = new WPos[lavaTileShape.Length];
            for (var j = 0; j < lavaTileShape.Length; ++j)
            {
                verts[j] = inverted ? center - lavaTileShape[j] : center + lavaTileShape[j];
            }
            shapes[i + 1] = new PolygonCustom(verts);
        }
        shapes[0] = new PolygonCustom(core);
        shapes[count + 1] = new Rectangle(new(113.3f, -301.8f), 1.6f, 0.6f);
        shapes[count + 2] = new Rectangle(new(143.7f, -301.7f), 1.6f, 0.6f);
        shapes[count + 3] = new Circle(new(127.2f, -290.5f), 1.2f);
        return shapes;
    }
    public static readonly ArenaBoundsCustom LavaArena = new(BuildLavaArena());
}

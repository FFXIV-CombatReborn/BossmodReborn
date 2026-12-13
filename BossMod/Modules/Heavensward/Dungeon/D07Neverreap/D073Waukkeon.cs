namespace BossMod.Heavensward.Dungeon.D07Neverreap.D073Waukkeon;

public enum OID : uint
{
    Boss = 0xF83, // R=4.375
    DivineWind = 0xF84, // R=1.000
    DivineMist = 0xF85, // R=0.800
    DivineGale = 0x10DB, // R=0.800
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target

    StrongWind1 = 4113,
    StrongWind2 = 4558,
    DeepDepression = 4114, // Boss->self, no cast, single-target
    VacuumWave = 4115, // Helper->self, no cast, range 5 circle
    Turbine = 4116, // Boss->self, 5.0s cast, range 40 circle
    FinRays = 4117, // Boss->self, no cast, range 9+R ?-degree cone
    SeventyFourDegrees = 4118, // Boss->player, no cast, single-target
    Overflow = 4119 // Boss->self, no cast, range 40 circle
}

public enum SID : uint
{
    Tailwind = 678, // none->Boss, extra=0x1/0x2/0x3/0x4/0x5/0x6/0x7/0x8
    Windwall = 679 // Boss->Boss, extra=0x0
}

public enum IconID : uint
{
    SeventyFourDegrees = 1 // player->self
}

sealed class FinRays(BossModule module) : Components.Cleave(module, (uint)AID.FinRays, new AOEShapeCone(13.4f, 60f.Degrees()));
sealed class Turbine(BossModule module) : Components.RaidwideCast(module, (uint)AID.Turbine);

sealed class TurbineKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Turbine, 15f)
{
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (!Arena.InBounds(pos))
        {
            return true;
        }
        var winds = Module.Enemies((uint)OID.DivineWind);
        var count = winds.Count;
        for (var i = 0; i < count; ++i)
        {
            if (pos.InCircle(winds[i].Position, 4f))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count != 0 && !IsImmune(slot, Casters[0].Activation))
        {
            hints.AddForbiddenZone(new SDKnockbackInComplexPolygonAwayFromOrigin(Arena.Center, Casters[0].Origin, 15f, D073Waukkeon.ArenaBounds.Shape), Casters[0].Activation);
        }
    }
}

sealed class DivineWind(BossModule module) : Components.Voidzone(module, 4f, m => m.Enemies((uint)OID.DivineWind), 4f);

sealed class DivineMist(BossModule module) : Components.Adds(module, (uint)OID.DivineMist, 3)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Divine Mist first!");
        }
    }
}

sealed class DivineGale(BossModule module) : Components.Adds(module, (uint)OID.DivineGale, 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Divine Gales to remove Windwall!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Module.PrimaryActor.FindStatus((uint)SID.Windwall) != null)
        {
            hints.SetPriority(Module.PrimaryActor, AIHints.Enemy.PriorityInvincible);
        }
    }
}

sealed class D073WaukkeonStates : StateMachineBuilder
{
    public D073WaukkeonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FinRays>()
            .ActivateOnEnter<Turbine>()
            .ActivateOnEnter<TurbineKnockback>()
            .ActivateOnEnter<DivineWind>()
            .ActivateOnEnter<DivineMist>()
            .ActivateOnEnter<DivineGale>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 33, NameID = 3740)]
public sealed class D073Waukkeon(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    private static readonly WPos[] vertices = [new(172f, -322f), new(179.7f, -323.9f), new(181.4f, -324.8f), new(185.5f, -328.9f), new(187.2f, -329.8f), new(189.2f, -333f),
        new(190.6f, -336.3f), new(190.8f, -340f), new(191.9f, -343.3f), new(191.3f, -345f), new(191.7f, -346.7f), new(188.9f, -351.2f), new(188.8f, -352.8f), new(187.2f, -353.8f),
        new(186.5f, -355.2f), new(180.4f, -359.5f), new(177.7f, -360.7f), new(174.8f, -360.8f), new(173.4f, -361.4f), new(172f, -361f), new(170.5f, -362.7f), new(167.5f, -361.9f),
        new(165f, -360f), new(163.5f, -359.7f), new(160.8f, -358.4f), new(157.3f, -355.3f), new(153.6f, -349.9f), new(152.6f, -346.7f), new(151.2f, -339.4f), new(152.5f, -337.9f),
        new(152.5f, -335.9f), new(154.2f, -332.5f), new(159f, -326.4f), new(160.5f, -325.1f), new(164.2f, -323.6f)];
    public static readonly ArenaBoundsCustom ArenaBounds = new([new PolygonCustom(vertices)]);
}

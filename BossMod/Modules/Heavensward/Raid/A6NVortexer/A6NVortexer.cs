namespace BossMod.Heavensward.Raid.A6NVortexer;

public enum OID : uint
{
    Boss = 0x15D0, // R2.250, x1
    Helper = 0x15D3, // R0.500, x20, mixed types
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x4, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x2, EventObj type
    Actor1e9fc8 = 0x1E9FC8, // R2.000, x1, EventObj type
    Swindler = 0x15CF, // R2.250, x1
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Exit1 = 0x1E9941, // R2.000, x1, EventObj type
    SludgeVoidzone = 0x1E958C, // R0.500, x0 (spawn during fight), EventObj type
    Waterspout = 0x15D2, // R3.200, x0 (spawn during fight)
    IceVoidzone = 0x1E958D, // R0.500, x0 (spawn during fight), EventObj type
    GelidGaol = 0x15D1, // R2.880, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 5920, // Boss->player, no cast, single-target
    BruteForce = 5921, // Boss->player, no cast, single-target
    ElementalJammer = 5659, // Boss->self, 3.0s cast, single-target
    BallisticMissile = 5666, // Boss->self, no cast, single-target
    EarthMissile = 5926, // Helper->location, 3.0s cast, range 5 circle
    SuperCyclone = 5928, // Boss->self, 3.0s cast, range 80+R circle
    CrashingWave = 5924, // Helper->self, no cast, range 8 circle
    IceMissile = 5927, // Helper->player, no cast, range 6 circle
    UltraFlash = 5922, // Boss->self, 8.0s cast, range 80+R circle
}

public enum SID : uint
{
    PhysicalVulnerabilityUp = 657, // Boss->player, extra=0x1/0x2
    CompressedWater = 1023, // Boss->player, extra=0x0
    Sludge = 287, // none->player, extra=0x0
    Leaden = 67, // none->player, extra=0x1E
    Frostbite = 285, // none->player, extra=0x0
}

public enum IconID : uint
{
    CompressedWater = 68, // player->self
    IceMissile = 67, // player->self
}

sealed class EarthMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthMissile, 5f);
sealed class SuperCyclone(BossModule module) : Components.RaidwideCast(module, (uint)AID.SuperCyclone);
sealed class SuperCycloneKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SuperCyclone, 20f, stopAtWall: true);
sealed class CrashingWave(BossModule module) : Components.StackWithIcon(module, (uint)IconID.CompressedWater, (uint)AID.CrashingWave, 8f, 21d, 3)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Stacks.Count != 0 && Stacks.Ref(0).Activation < WorldState.FutureTime(6d))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class IceMissile(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.IceMissile, (uint)AID.IceMissile, 6f, 5.2d)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsSpreadTarget(actor) && Module.Enemies((uint)OID.Waterspout).Count != 0)
        {
            hints.Add("Freeze the waterspout!", false);
        }
    }
}

sealed class UltraFlash(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.UltraFlash, 80f)
{
    public override ReadOnlySpan<Actor> BlockerActors() => CollectionsMarshal.AsSpan(Module.Enemies((uint)OID.GelidGaol));
}

sealed class Sludge(BossModule module) : Components.Voidzone(module, 5f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.SludgeVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class IcePatch(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.IceVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class A6NVortexerStates : StateMachineBuilder
{
    public A6NVortexerStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<EarthMissile>()
            .ActivateOnEnter<SuperCyclone>()
            .ActivateOnEnter<SuperCycloneKnockback>()
            .ActivateOnEnter<CrashingWave>()
            .ActivateOnEnter<IceMissile>()
            .ActivateOnEnter<UltraFlash>()
            .ActivateOnEnter<Sludge>()
            .ActivateOnEnter<IcePatch>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 137, NameID = 4706, SortOrder = 6)]
public sealed class A6NVortexer(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, -312f), new ArenaBoundsCircle(24f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Waterspout), Colors.Object, true);
        Arena.Actors(Enemies((uint)OID.GelidGaol), Colors.Object, true);
    }
}

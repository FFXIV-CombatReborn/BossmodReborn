namespace BossMod.Global.MaskedCarnivale.Stage13.Act2;

public enum OID : uint
{
    Boss = 0x26F8, // R=2.0
    Succubus = 0x26F7, //R=1.0
    Helper = 0x233C // R=0.5
}

public enum AID : uint
{
    Attack = 6497, // Boss/Succubus->player, no cast, single-target

    VoidFireII = 14880, // Boss->location, 3.0s cast, range 5 circle
    VoidAero = 14881, // Boss->self, 3.0s cast, range 40+R width 8 rect
    DarkSabbath = 14951, // Boss->self, 3.0s cast, range 60 circle, gaze
    DarkMist = 14884, // Boss->self, 3.0s cast, range 8+R circle
    CircleOfBlood = 15043, // Boss->self, 3.0s cast, single-target
    CircleOfBlood2 = 14887, // Helper->self, 3.0s cast, range 10-20 donut
    VoidFireIV = 14888, // Boss->location, 4.0s cast, range 10 circle
    VoidFireIV2 = 14886, // Boss->self, no cast, single-target
    VoidFireIV3 = 14889, // Helper->location, 3.0s cast, range 6 circle
    SummonDarkness = 14885, // Boss->self, no cast, single-target, summons succubus add
    BeguilingMist = 15045, // Succubus->self, 7.0s cast, range 50+R circle, interruptable, applies hysteria
    FatalAllure = 14952, // Boss->self, no cast, range 50+R circle, attract, applies terror
    BloodRain = 14882 // Boss->location, 3.0s cast, range 50 circle
}

sealed class VoidFireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireII, 5f);
sealed class VoidFireIVDarkMist(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.VoidFireIV, (uint)AID.DarkMist], 10f);
sealed class VoidFireIV3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireIV3, 6f);
sealed class VoidAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidAero, new AOEShapeRect(42f, 4f));
sealed class DarkSabbath(BossModule module) : Components.CastGaze(module, (uint)AID.DarkSabbath);
sealed class CircleOfBlood(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CircleOfBlood2, new AOEShapeDonut(10f, 20f));
sealed class BeguilingMist(BossModule module) : Components.CastInterruptHint(module, (uint)AID.BeguilingMist);
sealed class BloodRain(BossModule module) : Components.RaidwideCast(module, (uint)AID.BloodRain, "Harmless raidwide unless you failed to kill succubus in time");

sealed class Stage13Act2States : StateMachineBuilder
{
    public Stage13Act2States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidFireII>()
            .ActivateOnEnter<VoidFireIVDarkMist>()
            .ActivateOnEnter<VoidFireIV3>()
            .ActivateOnEnter<VoidAero>()
            .ActivateOnEnter<DarkSabbath>()
            .ActivateOnEnter<CircleOfBlood>()
            .ActivateOnEnter<BeguilingMist>()
            .ActivateOnEnter<BloodRain>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.MaskedCarnivale, GroupID = 623u, NameID = 8107u, SortOrder = 2)]
public sealed class Stage13Act2 : BossModule
{
    public Stage13Act2(WorldState ws, Actor primary) : base(ws, primary, Layouts.ArenaCenter, Layouts.CircleSmall)
    {
        _prePullHints =
        [
            $"{PrimaryActor.Name} will cast various AOEs and summons adds. Interrupt the adds with Flying Sardine and kill them fast. If the add is still alive during the next Black Sabbath, you will be wiped."
        ];
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Succubus), Colors.Object);
    }

    private readonly string[] _prePullHints;

    public override string[] PrePullHints => _prePullHints;
}

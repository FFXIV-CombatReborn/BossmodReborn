namespace BossMod.Heavensward.Raid.A6NSwindler;

public enum OID : uint
{
    Boss = 0x15CF, // R2.250, x1
    Helper = 0x15D3, // R0.500, x10, Helper type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x6, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x3, EventObj type
    Actor1e9fcd = 0x1E9FCD, // R2.000, x1, EventObj type
    Brawler = 0x15CE, // R2.250, x1
    Actor1e9fc8 = 0x1E9FC8, // R2.000, x1, EventObj type
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Exit1 = 0x1E9941, // R2.000, x1, EventObj type
}

public enum AID : uint
{
    AutoAttack = 5914, // Boss->player, no cast, single-target
    MagickedMark = 5915, // Boss->player, no cast, single-target
    Height = 5916, // Boss->self, 5.0s cast, single-target
    HeightError = 5917, // Helper->player, no cast, single-target
    BioArithmeticks = 5919, // Boss->self, 3.0s cast, range 80+R circle
    Enumeration = 5918, // Helper->self, no cast, range 5 ???
}

public enum SID : uint
{
    MagneticLevitation = 1044, // none->player, extra=0x1E
    LowArithmeticks = 1021, // none->player, extra=0x0
    HighArithmeticks = 1022, // none->player, extra=0x0
    VulnerabilityUp = 202, // Helper->player, extra=0x1/0x2
}

public enum IconID : uint
{
    Height = 37, // player->self
    Icon_alex2_robo_ballistick0t = 64, // player->self
    Enumeration = 66, // player->self
}

sealed class BioArithmeticks(BossModule module) : Components.RaidwideCast(module, (uint)AID.BioArithmeticks);
sealed class Enumeration(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Enumeration, (uint)AID.Enumeration, 5f, 5.1d, 3, 3);

sealed class Height(BossModule module) : Components.CastCounter(module, (uint)AID.Height)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.HighArithmeticks) != null)
        {
            hints.Add("Go to low ground!", false);
        }
        else if (actor.FindStatus((uint)SID.LowArithmeticks) != null)
        {
            hints.Add("Go to high ground!", false);
        }
    }
}

sealed class A6NSwindlerStates : StateMachineBuilder
{
    public A6NSwindlerStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BioArithmeticks>()
            .ActivateOnEnter<Enumeration>()
            .ActivateOnEnter<Height>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 137, NameID = 4705, SortOrder = 6)]
public sealed class A6NSwindler(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, -248f), new ArenaBoundsSquare(19f));

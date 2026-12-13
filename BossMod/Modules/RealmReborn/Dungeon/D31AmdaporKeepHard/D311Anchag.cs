namespace BossMod.RealmReborn.Dungeon.D31AmdaporKeepHard.D311Anchag;

public enum OID : uint
{
    Boss = 0xD60, // R=2.520
    ForebodingStatue = 0xD61, // R=2.070
    Helper = 0xD25 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 3164, // Boss->players, no cast, range 8+R ?-degree cone
    Geirrothr = 3165, // Boss->self, no cast, range 6+R ?-degree cone
    HallOfSorrow = 3166, // Boss->location, 3.0s cast, range 8 circle
    Valfodr = 3167, // Boss->player, 3.0s cast, width 6 rect charge
    Yggr = 3168 // Helper->player, no cast, single-target
}

public enum IconID : uint
{
    Yggr = 15 // player->self
}

public enum TetherID : uint
{
    Yggr = 30 // Boss->player
}

sealed class AutoAttack(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack, new AOEShapeCone(10.5f, 60f.Degrees()));
sealed class Geirrothr(BossModule module) : Components.Cleave(module, (uint)AID.Geirrothr, new AOEShapeCone(8.5f, 60f.Degrees()));
sealed class HallOfSorrow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HallOfSorrow, 8f);
sealed class Valfodr(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.Valfodr, 3f);

sealed class Yggr(BossModule module) : BossComponent(module)
{
    private Actor? _target;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Yggr)
        {
            _target = actor;
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor == Module.PrimaryActor && modelState == 0)
        {
            _target = null;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor == _target)
        {
            hints.Add("Break line of sight behind a statue!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_target != null)
        {
            Arena.AddLine(Module.PrimaryActor.Position, _target.Position, Colors.Danger);
        }

        Arena.Actors(Module.Enemies((uint)OID.ForebodingStatue), Colors.Object, true);
    }
}

sealed class D311AnchagStates : StateMachineBuilder
{
    public D311AnchagStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AutoAttack>()
            .ActivateOnEnter<Geirrothr>()
            .ActivateOnEnter<HallOfSorrow>()
            .ActivateOnEnter<Valfodr>()
            .ActivateOnEnter<Yggr>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 29, NameID = 3272)]
public sealed class D311Anchag(WorldState ws, Actor primary) : BossModule(ws, primary, new(-124.2f, -0.25f), new ArenaBoundsSquare(19f));

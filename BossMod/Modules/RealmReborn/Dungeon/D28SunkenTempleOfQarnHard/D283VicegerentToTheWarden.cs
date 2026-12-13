namespace BossMod.RealmReborn.Dungeon.D28SunkenTempleOfQarnHard.D283VicegerentToTheWarden;

public enum OID : uint
{
    Boss = 0xD15, // R=4.600
    MummyFlamen = 0xD3A // R=1.300
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    SmiteOfFury = 3108, // Boss->player, no cast, single-target
    FlurryOfRage = 3109, // Boss->player, no cast, single-target
    LightOfAnathema = 3110, // Boss->self, 2.0s cast, range 40+R width 4 rect
    WhispersOfIre = 3116, // Boss->self, no cast, single-target
    ChainsOfMalison = 3161 // Boss->player, no cast, single-target
}

public enum IconID : uint
{
    ChainsOfMalison = 22 // player->self
}

public enum TetherID : uint
{
    Chain = 26, // Boss->player
}

public enum SID : uint
{
    CurseOfTheMummy = 602, // Boss->player, extra=0x1/0x2/0x3/0x4
    Mummification = 603, // none->player, extra=0x4
}

sealed class LightOfAnathema(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightOfAnathema, new AOEShapeRect(44.6f, 2f));

sealed class MummyFlamen(BossModule module) : Components.Voidzone(module, 1.5f, GetMummies, 4f)
{
    private static List<Actor> GetMummies(BossModule module)
    {
        var mummies = module.Enemies((uint)OID.MummyFlamen);
        var count = mummies.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!mummies[i].IsDeadOrDestroyed)
            {
                res.Add(mummies[i]);
            }
        }

        return res;
    }
}

sealed class ChainsOfMalison(BossModule module) : BossComponent(module)
{
    private BitMask _targets;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.ChainsOfMalison)
        {
            _targets.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChainsOfMalison)
        {
            _targets.Clear(Raid.FindSlot(spell.MainTargetID));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets[slot])
        {
            hints.Add("Getting chained by the boss!", false);
        }
    }
}

sealed class D283VicegerentToTheWardenStates : StateMachineBuilder
{
    public D283VicegerentToTheWardenStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<LightOfAnathema>()
            .ActivateOnEnter<MummyFlamen>()
            .ActivateOnEnter<ChainsOfMalison>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 26, NameID = 3075)]
public sealed class D283VicegerentToTheWarden(WorldState ws, Actor primary) : BossModule(ws, primary, new(115f, 0f), new ArenaBoundsSquare(19f));

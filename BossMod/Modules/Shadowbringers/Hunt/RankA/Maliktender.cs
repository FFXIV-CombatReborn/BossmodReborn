namespace BossMod.Shadowbringers.Hunt.RankA.Maliktender;

public enum OID : uint
{
    Boss = 0x2874, // R=3.06
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    Sabotendance = 18019, // Boss->self, 3.5s cast, range 8 circle, stuns players
    TwentyKNeedles = 18022, // Boss->self, 3.5s cast, range 20 width 8 rect
    NineNineNineKNeedles = 18024, // Boss->self, 3.0s cast, range 20 width 8 rect
    Haste = 18020, // Boss->self, 3.0s cast, buff to self, boss will use 990k needles instead of 20k needles
}

public enum SID : uint
{
    Haste = 1962, // Weaponskill cast time and recast time, spell cast time and recast time, and auto-attack delay are reduced.
    Stun = 149, // Unable to execute actions.
}

class Sabotendance(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Sabotendance, 8f);
class TwentyKNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TwentyKNeedles, new AOEShapeRect(20f, 4f));

class Haste(BossModule module) : BossComponent(module)
{
    private bool HasteB;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Haste)
        {
            HasteB = true;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (HasteB)
        {
            hints.Add("Getting hit by the needle attack will instantly kill you from now on!");
        }
    }
}

class NineNineNineKNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NineNineNineKNeedles, new AOEShapeRect(20f, 4f));

class MaliktenderStates : StateMachineBuilder
{
    public MaliktenderStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Sabotendance>()
            .ActivateOnEnter<TwentyKNeedles>()
            .ActivateOnEnter<NineNineNineKNeedles>()
            .ActivateOnEnter<Haste>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.Hunt, GroupID = (uint)BossModuleInfo.HuntRank.A, NameID = 8901)]
public class Maliktender(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

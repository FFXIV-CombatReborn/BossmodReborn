namespace BossMod.Stormblood.Dungeon.D07KuganeCastle.D071ZuikoMaru;

public enum OID : uint
{
    Boss = 0x1A74, // R=3.200
    HarakiriKosho = 0x1A75 // R=1.120
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    Clearout = 7826, // Boss->self, 3.0s cast, range 8+R 120.000-degree cone
    KenkiRelease = 7827, // Boss->self, 3.0s cast, range 50+R circle
    HelmCrack = 7828, // stack on cast target
    Harakiri1 = 7830, // HarakiriKosho->self, 10.0s cast, range 20 circle
    Harakiri2 = 9465 // HarakiriKosho->self, 10.0s cast, range 20 circle
}

public enum TetherID : uint
{
    HarakiriKosho = 17 // HarakiriKosho->player
}

sealed class Clearout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Clearout, new AOEShapeCone(11.2f, 60f.Degrees()));
sealed class KenkiRelease(BossModule module) : Components.RaidwideCast(module, (uint)AID.KenkiRelease);
sealed class HelmCrack(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.HelmCrack, 6f);
sealed class Harakiri(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Harakiri1, (uint)AID.Harakiri2], 20f);

sealed class HarakiriKosho(BossModule module) : Components.Adds(module, (uint)OID.HarakiriKosho, 1)
{
    private readonly HashSet<ulong> _tethered = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.HarakiriKosho)
        {
            _tethered.Add(tether.Target);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.HarakiriKosho)
        {
            _tethered.Remove(tether.Target);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_tethered.Contains(actor.InstanceID))
        {
            hints.Add("Lead the bomb away from the party!");
        }
    }
}

sealed class D071ZuikoMaruStates : StateMachineBuilder
{
    public D071ZuikoMaruStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Clearout>()
            .ActivateOnEnter<KenkiRelease>()
            .ActivateOnEnter<HelmCrack>()
            .ActivateOnEnter<Harakiri>()
            .ActivateOnEnter<HarakiriKosho>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 262, NameID = 6085)]
public sealed class D071ZuikoMaru(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new(
        [new Polygon(new(-130f, 0f), 19.5f, 64)],
        [new Rectangle(new(-110.26f, 0f), 1f, 10f), new Rectangle(new(-149.75f, 0f), 1f, 10f)]);
}

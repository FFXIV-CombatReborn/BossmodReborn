namespace BossMod.RealmReborn.Trial.T01IfritN;

public enum OID : uint
{
    Boss = 0xCF, // x1
    InfernalNail = 0xD0, // spawn during fight
    Helper = 0x191 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast

    Incinerate = 453, // Boss->self, no cast, range 10+R ?-degree cone cleave
    VulcanBurst = 454, // Boss->self, no cast, range 16+R circle unavoidable aoe with knockback ?
    Eruption = 455, // Boss->self, 2.2s cast, visual
    EruptionAOE = 733, // Helper->location, 3.0s cast, range 8 aoe
    Hellfire = 458, // Boss->self, 2.0s cast, infernal nail 'enrage'
    RadiantPlume = 456, // Boss->self, 2.2s cast, visual
    RadiantPlumeAOE = 734 // Helper->location, 3.0s cast, range 8 aoe
}

class Hints(BossModule module) : BossComponent(module)
{
    private DateTime _nailSpawn;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var nails = Module.Enemies((uint)OID.InfernalNail);
        var nail = nails.Count != 0 ? nails[0] : null;
        if (_nailSpawn == default && nail != null && nail.IsTargetable)
        {
            _nailSpawn = WorldState.CurrentTime;
        }
        if (_nailSpawn != default && nail != null && nail.IsTargetable && !nail.IsDead)
        {
            hints.Add($"Nail enrage in: {Math.Max(35 - (WorldState.CurrentTime - _nailSpawn).TotalSeconds, 0.0f):f1}s");
        }
    }
}

class Incinerate(BossModule module) : Components.Cleave(module, (uint)AID.Incinerate, new AOEShapeCone(16f, 60f.Degrees())); // TODO: verify angle
class Eruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EruptionAOE, 8f);
class RadiantPlume(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadiantPlumeAOE, 8f);
class Nails(BossModule module) : Components.Adds(module, (uint)OID.InfernalNail, 2);

class T01IfritNStates : StateMachineBuilder
{
    public T01IfritNStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Hints>()
            .ActivateOnEnter<Incinerate>()
            .ActivateOnEnter<Eruption>()
            .ActivateOnEnter<RadiantPlume>()
            .ActivateOnEnter<Nails>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 56, NameID = 1185)]
public class T01IfritN(WorldState ws, Actor primary) : BossModule(ws, primary, default, IfritArena)
{
    public static readonly ArenaBoundsCustom IfritArena = new([new Polygon(default, 19.5f, 36)]);
}

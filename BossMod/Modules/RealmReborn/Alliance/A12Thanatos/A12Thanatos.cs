namespace BossMod.RealmReborn.Alliance.A12Thanatos;

class Cloudscourge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cloudscourge, 6);
class VoidFireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireII, 5);
class AstralLight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AstralLight, 6.8f);
sealed class CrepusculeBlade(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrepusculeBlade, new AOEShapeCone(11f, 60f.Degrees()));
sealed class DarkMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkMist, 10f);
sealed class SweetSteel(BossModule module) : Components.Cleave(module, (uint)AID.SweetSteel, new AOEShapeCone(8f, 60f.Degrees()), [(uint)OID.Nemesis]);
sealed class CrepusculeInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CrepusculeBlade);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Nemesis, (uint)OID.Sandman]);

sealed class AstralRealignment(BossModule module) : Components.GenericInvincible(module)
{
    private BitMask _playerStates;
    private readonly Actor[] _boss = [module.PrimaryActor];

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor) => _playerStates[slot] ? [] : _boss;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_playerStates[slot] && hints.FindEnemy(Module.PrimaryActor) is AIHints.Enemy e)
        {
            e.Priority = 5;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AstralRealignment)
        {
            _playerStates.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AstralRealignment)
        {
            _playerStates.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 710)]
public class A12Thanatos(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Circle(new(440f, 280f), 30f), new Rectangle(new(470f, 280f), 15f, 6.5f)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.MagicPot), Colors.Object);
        Arena.Actors(Enemies((uint)OID.Nemesis));
        Arena.Actors(Enemies((uint)OID.Sandman));
    }
}

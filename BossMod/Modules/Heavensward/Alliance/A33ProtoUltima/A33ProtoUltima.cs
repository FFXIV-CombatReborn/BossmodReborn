namespace BossMod.Heavensward.Alliance.A33ProtoUltima;

class AetherialPool(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AetherialPool, 40, kind: Kind.TowardsOrigin, stopAtWall: true);
class AetherochemicalFlare(BossModule module) : Components.RaidwideCast(module, (uint)AID.AetherochemicalFlare);
class Supernova1(BossModule module) : Components.RaidwideCast(module, (uint)AID.Supernova1);

abstract class AetherochemicalLaser(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(71, 4));
class AetherochemicalLaser1(BossModule module) : AetherochemicalLaser(module, (uint)AID.AetherochemicalLaser1);
class AetherochemicalLaser2(BossModule module) : AetherochemicalLaser(module, (uint)AID.AetherochemicalLaser2);
class AetherochemicalLaser3(BossModule module) : AetherochemicalLaser(module, (uint)AID.AetherochemicalLaser3);

class CitadelBuster2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CitadelBuster2, new AOEShapeRect(65.5f, 5));
class FlareStar(BossModule module) : Components.ProximityAOEs(module, (uint)AID.FlareStar, 15f);
class Rotoswipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rotoswipe, new AOEShapeCone(11, 60.Degrees()));
class WreckingBall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WreckingBall, 8);
class DiffractiveLaser(BossModule module) : Components.Cleave(module, (uint)AID.DiffractiveLaser, new AOEShapeCone(18f, 45f.Degrees()));
class DiffractiveLaser2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser2, new AOEShapeCone(20.6f, 30f.Degrees()));
class IntegratedAetheromodulator(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IntegratedAetheromodulator, new AOEShapeDonut(12f, 15.6f));
class LightPillar2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightPillar2, 3f);
class AetherBend(BossModule module) : Components.GenericAOEs(module, (uint)AID.AetherBend)
{
    private static readonly AOEShapeCircle circle = new(14f);
    private readonly DateTime _activation = module.WorldState.FutureTime(7.2d);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (NumCasts != 0)
        {
            return [];
        }

        _aoe[0] = new(circle, Module.PrimaryActor.Position, default, _activation);
        return _aoe;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
        }
    }
}
class Touchdown(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(12f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.CitadelBuster1:
                _aoe = [new(circle, Arena.Center, default, WorldState.FutureTime(8.1d))];
                break;
            case (uint)AID.Touchdown:
                _aoe = [];
                break;
        }
    }
}

class SupernovaEnrage(BossModule module) : Components.CastHint(module, (uint)AID.SupernovaEnrage, "Kill Aether Collectors!", showCastTimeLeft: true);
class CenterStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon62, (uint)AID.UnknownWeaponskill4, 8f, 5.6d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == StackAction)
        {
            Stacks.Clear();
            ++NumFinishedStacks;
        }
    }
}
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.AllaganDreadnaught, (uint)OID.AetherCollector, (uint)OID.ProtoBit]);

class AetherCollectorTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, ulong targetId)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether12)
        {
            _tethers.Add((source, tether.Target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether12)
        {
            for (var i = _tethers.Count - 1; i >= 0; --i)
            {
                if (_tethers[i].source == source)
                {
                    _tethers.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var src = _tethers[i].source;
            if (src.IsDead || src.IsDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_tethers.Count > 0)
        {
            hints.Add("Kill tethered Aether Collectors!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _tethers.Count; ++i)
        {
            var (src, targetId) = _tethers[i];
            if (WorldState.Actors.Find(targetId) is Actor target)
            {
                Arena.AddLine(src.Position, target.Position);
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 220, NameID = 3780, SortOrder = 3)]
public class A33ProtoUltima(WorldState ws, Actor primary) : BossModule(ws, primary, new(-350, -50), new ArenaBoundsCircle(30))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.AetherCollector => 3,
                (uint)OID.AllaganDreadnaught or (uint)OID.ProtoBit => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.AllaganDreadnaught));
        Arena.Actors(Enemies((uint)OID.AetherCollector));
    }
}

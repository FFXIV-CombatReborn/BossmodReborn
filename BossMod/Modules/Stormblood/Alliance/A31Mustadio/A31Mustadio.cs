namespace BossMod.Stormblood.Alliance.A31Mustadio;

class EnergyBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.EnergyBurst);
class ArmShot(BossModule module) : Components.SingleTargetCast(module, (uint)AID.ArmShot);
class LegShot(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.LegShotVoidzone);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

abstract class Handgonne(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeCone(30f, 105f.Degrees()));
class LeftHandgonne(BossModule module) : Handgonne(module, (uint)AID.LeftHandgonne);
class RightHandgonne(BossModule module) : Handgonne(module, (uint)AID.RightHandgonne);

class MaintenanceTethers(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _compress = new(104.55f, 7.5f);
    private static readonly AOEShapeRect _satellite = new(15f, 15f, 15f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether86)
        {
            _aoes.Add(new(_compress, source.Position, source.Rotation, WorldState.FutureTime(14.6d), actorID: source.InstanceID));
        }
        else if (tether.ID == (uint)TetherID.Tether88)
        {
            _aoes.Add(new(_satellite, source.Position, source.Rotation, WorldState.FutureTime(14.6d), actorID: source.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Compress or (uint)AID.SatelliteBeam)
        {
            RemoveByActor(caster.InstanceID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Compress or (uint)AID.SatelliteBeam)
        {
            RemoveByActor(caster.InstanceID);
        }
    }

    private void RemoveByActor(ulong instanceID)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == instanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

class SatelliteBeam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SatelliteBeam, new AOEShapeRect(30f, 15f));
class Compress(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Compress, new AOEShapeRect(104.55f, 7.5f));
class BallisticSpread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.BallisticImpact1, 6f);
class LastTestament(BossModule module) : Components.CastWeakpoint(module, (uint)AID.LastTestament, new AOEShapeRect(100f, 30f), default, (uint)SID.BackUnseen, (uint)SID.LeftUnseen, (uint)SID.RightUnseen);

sealed class Searchlight(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(5f);
    private readonly List<AOEInstance> _aoes = [with(6)];
    private readonly List<Actor> _reticles = [with(6)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var count = _reticles.Count;
        if (count == 0)
        {
            return;
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        for (var i = 0; i < count; ++i)
        {
            aoes[i].Origin = _reticles[i].Position;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Mustadio1)
        {
            _reticles.Add(actor);
            _aoes.Add(new(circle, actor.Position, default, WorldState.FutureTime(8d), actorID: actor.InstanceID));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Mustadio1)
        {
            var index = _reticles.IndexOf(actor);
            if (index >= 0)
            {
                _reticles.RemoveAt(index);
                _aoes.RemoveAt(index);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Searchlight2)
        {
            _reticles.Clear();
            _aoes.Clear();
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 636, NameID = 7915, SortOrder = 1)]
public class A31Mustadio(WorldState ws, Actor primary) : BossModule(ws, primary, new(600, 290), new ArenaBoundsSquare(30, 45.Degrees()));

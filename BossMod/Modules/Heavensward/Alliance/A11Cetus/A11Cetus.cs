namespace BossMod.Heavensward.Alliance.A11Cetus;

class ElectricSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricSwipe, new AOEShapeCone(25f, 30f.Degrees()));
class BodySlam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BodySlam, 10f);
class Immersion(BossModule module) : Components.RaidwideCast(module, (uint)AID.Immersion);
class ElectricWhorl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricWhorl, new AOEShapeDonut(7f, 60f));
class ExpulsionAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Expulsion, 14f);
class ExpulsionKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Expulsion, 18f, shape: new AOEShapeCircle(14f), stopAtWall: true);
class BiteAndRun(BossModule module) : Components.ChargeAOEs(module, (uint)AID.BiteAndRun, 2.5f);
class Hydrocannon(BossModule module) : Components.Cleave(module, (uint)AID.Hydrocannon, new AOEShapeRect(30f, 3f), activeWhileCasting: false);

class WaterPuddle(BossModule module) : Components.Voidzone(module, 4f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.WaterPuddle);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (e.EventState != 7)
            {
                active.Add(e);
            }
        }
        return active;
    }
}

class HydrobombBait(BossModule module) : Components.GenericBaitAway(module)
{
    private static readonly AOEShapeRect _shape = new(50f, 10f);

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Icon20)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, actor, _shape, WorldState.FutureTime(6.2f)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Hydrobomb)
        {
            CurrentBaits.Clear();
        }
    }

    public override void Update()
    {
        if (CurrentBaits.Count > 0 && WorldState.CurrentTime > CurrentBaits[0].Activation.AddSeconds(2d))
        {
            CurrentBaits.Clear();
        }
    }
}

class HydrobombAOE(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private int _count;
    private WPos _firstPos;
    private static readonly AOEShapeCircle _shape = new(10f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_aoes.Count > 0 && WorldState.CurrentTime > _aoes[^1].Activation.AddSeconds(2d))
        {
            _aoes.Clear();
            _count = 0;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Icon20)
        {
            _count = 0;
            _aoes.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Hydrobomb)
        {
            if (_count == 0)
            {
                _firstPos = caster.Position;
                var dir = Module.PrimaryActor.Rotation.ToDirection();
                for (var i = 1; i <= 5; ++i)
                {
                    _aoes.Add(new(_shape, (caster.Position + i * 8f * dir).Quantized(), default, WorldState.FutureTime(i * 1.6f)));
                }
            }
            else if (_count == 1)
            {
                _aoes.Clear();
                var delta = caster.Position - _firstPos;
                var dir = delta.LengthSq() > 0.01f ? delta.Normalized() : Module.PrimaryActor.Rotation.ToDirection();
                for (var i = 1; i <= 4; ++i)
                {
                    _aoes.Add(new(_shape, (caster.Position + i * 8f * dir).Quantized(), default, WorldState.FutureTime(i * 1.6f)));
                }
            }
            else if (_aoes.Count > 0)
            {
                _aoes.RemoveAt(0);
            }

            ++_count;
            if (_count >= 6)
            {
                _count = 0;
                _aoes.Clear();
            }
        }
    }
}

class HydrosphereTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, ulong targetId)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether3)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_tethers[i].source == source)
            {
                _tethers[i] = (source, tether.Target);
                return;
            }
        }
        _tethers.Add((source, tether.Target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether3)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            if (_tethers[i].source == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (s, targetId) = _tethers[i];
            if (s.IsDeadOrDestroyed || WorldState.Actors.Find(targetId) is { } tid && tid.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (s, targetId) = _tethers[i];
            if (WorldState.Actors.Find(targetId) is { } t)
            {
                Arena.AddLine(s.Position, t.Position, Colors.Danger);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_tethers.Count > 0)
        {
            hints.Add("Kill tethered Hydrospheres!");
        }
    }
}

class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Hydrocore, (uint)OID.Hydrosphere, (uint)OID.Hybodus, (uint)OID.HybodusPup]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 120, NameID = 4613, SortOrder = 1)]
public class A11Cetus(WorldState ws, Actor primary) : BossModule(ws, primary, new(-288, 0), new ArenaBoundsCircle(30))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.HybodusPup));
        Arena.Actors(Enemies((uint)OID.Hybodus));
        Arena.Actors(Enemies((uint)OID.Hydrosphere));
        Arena.Actors(Enemies((uint)OID.Hydrocore));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Hydrosphere => 2,
                (uint)OID.Hydrocore or (uint)OID.Hybodus or (uint)OID.HybodusPup => 1,
                _ => 0
            };
        }
    }
}

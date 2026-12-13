namespace BossMod.Heavensward.Alliance.A12IrminsulSawtooth;

class WhiteBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteBreath, new AOEShapeCone(28f, 60f.Degrees()));
class MeanThrash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MeanThrash, new AOEShapeCone(12f, 60f.Degrees()));
class MeanThrashKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.MeanThrash, 10f, shape: new AOEShapeCone(12f, 60f.Degrees()), stopAtWall: true);
class SawtoothCleave(BossModule module) : Components.Cleave(module, (uint)AID.Attack2, new AOEShapeCone(12f, 60f.Degrees()), [(uint)OID.Sawtooth]);
class Rootstorm(BossModule module) : Components.RaidwideCast(module, (uint)AID.Rootstorm);
class Ambush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ambush, 9f);
class MucusBomb(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon60, (uint)AID.MucusBomb, 12f, 3.7f);
class Adds(BossModule module) : Components.Adds(module, (uint)OID.ArkKed);

class MucusBombTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor a, Actor b)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether44 || WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == source && b == target || a == target && b == source)
            {
                return;
            }
        }
        _tethers.Add((source, target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether44)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a == source || b == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a.IsDeadOrDestroyed || b.IsDeadOrDestroyed)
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
            var (a, b) = _tethers[i];
            if (a == pc || b == pc)
            {
                Arena.AddLine(a.Position, b.Position, Colors.Danger);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == actor || b == actor)
            {
                hints.Add("Stretch tether to break Seized!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var deadline = WorldState.FutureTime(3d);
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == actor)
            {
                hints.AddForbiddenZone(new SDCircle(b.Position, 12f), deadline);
            }
            else if (b == actor)
            {
                hints.AddForbiddenZone(new SDCircle(a.Position, 12f), deadline);
            }
        }
    }
}

class ResistanceHint(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var target = WorldState.Actors.Find(actor.TargetID);
        if (target == null || target.OID is not ((uint)OID.Irminsul or (uint)OID.Sawtooth))
        {
            return;
        }

        if (target.FindStatus((uint)SID.Invincibility2) != null)
        {
            hints.Add("Target is invincible - switch target!");
        }
        else if (actor.ClassCategory == ClassCategory.PhysRanged && target.FindStatus((uint)SID.RangedResistance) != null)
        {
            hints.Add("Target resists ranged - switch target!");
        }
        else if (actor.ClassCategory is ClassCategory.Caster or ClassCategory.Healer && target.FindStatus((uint)SID.MagicResistance) != null)
        {
            hints.Add("Target resists magic - switch target!");
        }
    }
}

class MucusSpray(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeDonut _shape = new(8f, 20f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MucusSpray1)
        {
            _aoes.Add(new(_shape, caster.Position.Quantized(), default, Module.CastFinishAt(spell, 2.2f)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MucusSpray2)
        {
            _aoes.Clear();
        }
    }
}

class ShockwaveStomp(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.ShockwaveStomp, 70f)
{
    private readonly List<Actor> _actorsBuffer = [];
    public override ReadOnlySpan<Actor> BlockerActors()
    {
        var boulders = Module.Enemies((uint)OID.Irminsul);
        var count = boulders.Count;
        if (count == 0)
        {
            return [];
        }

        var actors = _actorsBuffer;
        actors.Clear();
        for (var i = 0; i < count; ++i)
        {
            var b = boulders[i];
            if (!b.IsDead)
            {
                actors.Add(b);
            }
        }
        return CollectionsMarshal.AsSpan(actors);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", PrimaryActorOID = (uint)OID.Irminsul, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 120, NameID = 4623, SortOrder = 2)]
public class A12IrminsulSawtooth(WorldState ws, Actor primary) : BossModule(ws, primary, new(0, 130), arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Donut(new(default, 130f), 8f, 39.5f)]);
    private Actor? _sawtooth;

    public Actor? Irminsul() => PrimaryActor;
    public Actor? Sawtooth() => _sawtooth;

    protected override void UpdateModule()
    {
        _sawtooth ??= GetActor((uint)OID.Sawtooth);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actor(_sawtooth);
        Arena.Actors(Enemies((uint)OID.ArkKed));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.FindStatus((uint)SID.Invincibility2) != null)
            {
                e.Priority = AIHints.Enemy.PriorityInvincible;
            }
            else if (actor.ClassCategory == ClassCategory.PhysRanged && e.Actor.FindStatus((uint)SID.RangedResistance) != null)
            {
                e.Priority = AIHints.Enemy.PriorityInvincible;
            }
            else if (actor.ClassCategory is ClassCategory.Caster or ClassCategory.Healer && e.Actor.FindStatus((uint)SID.MagicResistance) != null)
            {
                e.Priority = AIHints.Enemy.PriorityInvincible;
            }
            else if (e.Actor.OID == (uint)OID.ArkKed)
            {
                e.Priority = 2;
            }
            else
            {
                e.Priority = 1;
            }
        }
    }
}

namespace BossMod.Stormblood.Extreme.Ex3Shinryu;

class EarthenFury(BossModule module) : Components.RaidwideCast(module, (uint)AID.EarthenFury, "Raidwide, tiles crack");
class EarthenFurySmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthenFurySmash, new AOEShapeRect(20f, 10f));
class Hellfire(BossModule module) : Components.RaidwideCast(module, (uint)AID.Hellfire, "Raidwide, stand in water");
class JudgmentBolt(BossModule module) : Components.RaidwideCast(module, (uint)AID.JudgmentBolt, "Raidwide, get out of water");
class DiamondDust(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiamondDust, "Raidwide, thin ice after");
class IceStorm(BossModule module) : Components.RaidwideCastsDelay(module, [(uint)AID.IceStormVisual, (uint)AID.IceStormVisualP3], [(uint)AID.IceStorm], 0.7d);
class DarkMatter(BossModule module) : Components.RaidwideCast(module, (uint)AID.DarkMatter, "Raidwide, floor breaks");
class Protostar(BossModule module) : Components.RaidwideCast(module, (uint)AID.Protostar);
class TailSpit(BossModule module) : Components.RaidwideCast(module, (uint)AID.TailSpit);
class Enrage(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.TidalWaveEnrage, (uint)AID.JudgmentBoltEnrage, (uint)AID.HellfireEnrage], "Enrage");

abstract class ArmsLengthKnockback(BossModule module, uint aid, float distance, Components.GenericKnockback.Kind kind = Components.GenericKnockback.Kind.AwayFromOrigin) : Components.SimpleKnockbacks(module, aid, distance, kind: kind)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (Casters.Count != 0)
        {
            var left = (Casters.Ref(0).Activation - WorldState.CurrentTime).TotalSeconds;
            hints.Add(left > 2d ? $"Arm's length at 2s ({left:f1}s)" : "ARM'S LENGTH NOW", left <= 2d);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref readonly var c = ref Casters.Ref(0);
        if (IsImmune(slot, c.Activation))
        {
            return;
        }
        if (c.Kind == Kind.DirForward)
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBSquareFixedDirection(Arena.Center, c.Distance * c.Direction.ToDirection(), 28f), c.Activation);
        }
        else
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBSquareAwayFromOrigin(Arena.Center, c.Origin, c.Distance, 28f), c.Activation);
        }
    }
}
class TidalWave(BossModule module) : ArmsLengthKnockback(module, (uint)AID.TidalWave, 35f, Kind.DirForward);
class AerialBlast(BossModule module) : ArmsLengthKnockback(module, (uint)AID.AerialBlast, 15f);
class SuperCyclone(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SuperCyclone, 5f);

class Levinbolt(BossModule module) : Components.UniformStackSpread(module, 0f, 5f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.LevinboltVisual)
        {
            AddSpreads(Raid.WithoutSlot(), Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Levinbolt)
        {
            Spreads.Clear();
        }
    }
}
class LevinboltAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LevinboltAOE, 5f);
class Hypernova(BossModule module) : Components.CastHint(module, (uint)AID.HypernovaVisual, "Stack together");
class IcicleAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Icicle]);
class Spikesicle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spikesicle, new AOEShapeRect(64.5f, 5f), 3);
class SpikesicleKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Spikesicle, 10f, shape: new AOEShapeRect(64.5f, 5f), kind: Kind.DirForward, maxCasts: 3);

class IcicleImpact(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.IcicleImpact)
        {
            _aoes.Add(new(new AOEShapeCircle(6f), caster.Position.Quantized(), default, WorldState.CurrentTime));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Spikesicle)
        {
            _aoes.RemoveAll(a => a.Origin == caster.Position.Quantized());
        }
    }
}

class AkhMorn(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.AkhMorn, 4f);
class EarthBreath(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCone(80f, 30f.Degrees()), (uint)IconID.Earthshaker, (uint)AID.EarthBreathAOE, 5.6d);
class Dragonfist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DragonfistAOE, 16f);
class GyreCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GyreCharge, new AOEShapeRect(100f, 30f));
class BurningChains(BossModule module) : Components.StretchTetherSingle(module, (uint)TetherID.BurningChains, 15f, null, (uint)AID.BurningChains);
class TailSlap(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.TailSlap1, (uint)AID.TailSlap2], new AOEShapeRect(40f, 10f));
class ThinIce(BossModule module) : Components.ThinIce(module, 30f, stopAtWall: false)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Mask[slot])
        {
            hints.Add("DO NOT MOVE UNLESS H2 TETHER");
        }
    }
}

class Dragonflight(BossModule module) : Components.CastHint(module, (uint)AID.Dragonflight, "Heal Reiryu to full before the cast ends")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var r in Module.Enemies((uint)OID.Reiryu))
        {
            if (hints.FindEnemy(r) is { } e)
            {
                e.Priority = AIHints.Enemy.PriorityForbidden;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc) => Arena.Actors(Module.Enemies((uint)OID.Reiryu), Colors.Vulnerable);
}

class TailMarker(BossModule module) : BossComponent(module)
{
    private Actor? _target;
    private DateTime _snapshot;

    private static (string name, float forward, float right) Drop(Actor actor) => actor.Role switch
    {
        Role.Tank => ("back left", -20f, -20f),
        Role.Healer => ("back right", -20f, 20f),
        _ => ("front left", 20f, -20f)
    };

    private WPos? DropTile()
    {
        var toBoss = Module.PrimaryActor.Position - Arena.Center;
        if (_target == null || toBoss.LengthSq() < 100f)
        {
            return null;
        }

        var fwd = toBoss.Normalized();
        var (_, f, r) = Drop(_target);
        return Arena.Center + fwd * f + fwd.OrthoR() * r;
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.TailMarker)
        {
            _target = actor;
            _snapshot = WorldState.FutureTime(9d);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Tail)
        {
            _target = null;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == null)
        {
            return;
        }

        var left = Math.Max(0d, (_snapshot - WorldState.CurrentTime).TotalSeconds);
        var (name, _, _) = Drop(_target);
        if (actor == _target)
        {
            hints.Add($"TAIL MARKER: drop at {name} ({left:f0}s)");
        }
        else
        {
            hints.Add($"Tail on {_target.Name}: stay off {name} tile", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor == _target && DropTile() is { } tile)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(tile, 6f, 2f));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_target != null && DropTile() is { } tile)
        {
            Arena.ZoneRect(tile, new WDir(0f, 1f), 10f, 10f, 10f, pc == _target ? Colors.SafeFromAOE : Colors.AOE);
        }
    }
}

class Cocoons(BossModule module) : Components.AddsMulti(module, [(uint)OID.Cocoon, (uint)OID.MassiveCocoon]);
class DragonAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Ginryu, (uint)OID.Hakkinryu], 1);
class MeteorImpact(BossModule module) : Components.ProximityAOEs(module, (uint)AID.MeteorImpact, 10f);
class MeteorImpact2(BossModule module) : Components.ProximityAOEs(module, (uint)AID.MeteorImpact2, 10f);
class Touchdown(BossModule module) : Components.ProximityAOEs(module, (uint)AID.TouchdownAOE, 14f);
class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 4f);
class BlazingTrail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlazingTrail, new AOEShapeRect(15f, 5.5f));
class SpikedTail(BossModule module) : Components.SingleTargetCast(module, (uint)AID.SpikedTail);
class DeathSentence(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DeathSentence);

class CocoonSpread(BossModule module) : Components.UniformStackSpread(module, 0f, 5f)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.CocoonSpread)
        {
            AddSpread(actor, WorldState.FutureTime(8d));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MeteorImpact2)
        {
            Spreads.Clear();
        }
    }

    public override void Update()
    {
        base.Update();
        Spreads.RemoveAll(s => s.Activation < WorldState.CurrentTime);
    }
}

class TeraSlash(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TeraSlash);
class AtomicRay(BossModule module) : Components.StackWithIcon(module, (uint)IconID.AtomicRay, (uint)AID.AtomicRay, 6f, 5.7d, 2, 2, 4)
{
    public override void Update()
    {
        base.Update();
        Stacks.RemoveAll(s => s.Activation.AddSeconds(1d) < WorldState.CurrentTime);
    }
}
class AetherialRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AetherialRay, new AOEShapeRect(100f, 1.5f));
class Wormwail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wormwail, new AOEShapeDonut(10f, 50f));
class BenightingBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BenightingBreath, new AOEShapeCone(50f, 45f.Degrees()));

class ArenaChanges(BossModule module) : BossComponent(module)
{
    private int _arena = -1;
    private bool _p3;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DarkMatter)
        {
            _p3 = false;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Shatter)
        {
            _p3 = true;
        }
    }

    public override void Update()
    {
        var arena = Module.PrimaryActor.PosRot.Y < 0f ? 0 : _p3 ? 2 : 1;
        if (arena == _arena)
        {
            return;
        }

        _arena = arena;
        switch (arena)
        {
            case 0:
                Arena.Center = default;
                Arena.Bounds = new ArenaBoundsSquare(30f, mapResolution: 0.3f);
                break;
            case 1:
                Arena.Center = new(0f, -70f);
                Arena.Bounds = new ArenaBoundsSquare(30f);
                break;
            default:
                Arena.Center = default;
                Arena.Bounds = new ArenaBoundsSquare(40f);
                break;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 278, NameID = 5640, PlanLevel = 70)]
public class Ex3Shinryu(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(30f, mapResolution: 0.3f));

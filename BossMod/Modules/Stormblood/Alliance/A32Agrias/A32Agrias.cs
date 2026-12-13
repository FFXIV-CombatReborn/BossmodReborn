namespace BossMod.Stormblood.Alliance.A32Agrias;

class DivineLight(BossModule module) : Components.RaidwideCast(module, (uint)AID.DivineLight);
class CleansingStrike(BossModule module) : Components.CastHint(module, (uint)AID.CleansingStrike, "One alliance gets teleported with Doom, kill all souls!");
class HeavenlyJudgment(BossModule module) : Components.RaidwideCast(module, (uint)AID.HeavenlyJudgment2);
class JudgmentBlade(BossModule module) : Components.RaidwideCast(module, (uint)AID.JudgmentBlade, "Raidwide + knockback, block it with Heavenly Shield");
class ThunderSlash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderSlash, new AOEShapeCone(60f, 45f.Degrees()));
class NorthswainsStrikeEphemeralKnight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NorthswainsStrikeEphemeralKnight, new AOEShapeRect(60f, 3f));
class CleansingFlameSpread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.CleansingFlameSpread, 6f);
sealed class HallowedBolt(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(15f);
    private static readonly AOEShapeDonut donut = new(15f, 30f);
    private readonly List<AOEInstance> _aoes = [with(4)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var deadline = aoes[0].Activation.AddSeconds(1d);
        var hasLater = aoes[count - 1].Activation > deadline;
        for (var i = 0; i < count; ++i)
        {
            ref var aoe = ref aoes[i];
            var first = aoe.Activation <= deadline;
            aoe.Color = first && hasLater ? Colors.Danger : default;
            aoe.Risky = first;
        }
        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id is (uint)AID.HallowedBoltAOE or (uint)AID.HallowedBoltDonut)
        {
            AOEShape shape = id == (uint)AID.HallowedBoltAOE ? circle : donut;
            var loc = spell.LocXZ;
            var activation = Module.CastFinishAt(spell);
            var count = _aoes.Count;
            var aoes = CollectionsMarshal.AsSpan(_aoes);
            for (var i = 0; i < count; ++i)
            {
                ref var aoe = ref aoes[i];
                if (aoe.Shape == shape && aoe.Origin.AlmostEqual(loc, 1f))
                {
                    aoe.Activation = activation;
                    _aoes.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    return;
                }
            }
            _aoes.Add(new(shape, loc, default, activation));
            _aoes.Add(new(shape == circle ? donut : circle, loc, default, activation.AddSeconds(4.6d)));
            _aoes.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id is (uint)AID.HallowedBoltAOE or (uint)AID.HallowedBoltDonut)
        {
            AOEShape shape = id == (uint)AID.HallowedBoltAOE ? circle : donut;
            var pos = caster.Position;
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                var aoe = _aoes[i];
                if (aoe.Shape == shape && aoe.Origin.AlmostEqual(pos, 1f))
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
        }
    }
}
class DivineRuination(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(60f, 3f), (uint)TetherID.Tether2, (uint)AID.DivineRuination2, activationDelay: 8d)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (IsBaitTarget(actor) && (actor.FindStatus((uint)SID.Shieldbearer) == null || actor.FindStatus((uint)SID.HeavenlyShield) != null))
        {
            return;
        }

        base.AddAIHints(slot, actor, assignment, hints);
    }
}
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.SwordKnight, (uint)OID.ShieldKnight, (uint)OID.EmblazonedShield, (uint)OID.Halidom]);

class MortalBlow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MortalBlow, 30f)
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => actor.FindStatus((uint)SID.HeavenlyShield) != null ? [] : base.ActiveAOEs(slot, actor);
}

sealed class HeavenlyShield(BossModule module) : BossComponent(module)
{
    private const float PillarRadius = 2.5f;
    private static readonly WPos[] _pillars = [new(589.39f, -43.39f), new(610.61f, -64.61f)];
    private readonly List<(Actor source, DateTime activation, float range)> _threats = [];
    private readonly List<Actor> _ruinationTargets = [];
    private Actor? _ruinationSource;
    private DateTime _ruinationActivation;
    private bool _pillarsActive;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.BearerPillar || !actor.Position.InCircle(_pillars[0], 1f) && !actor.Position.InCircle(_pillars[1], 1f))
        {
            return;
        }

        if (state == 0x00010002u)
        {
            _pillarsActive = true;
        }
        else if (state == 0x00040008u)
        {
            _pillarsActive = false;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.JudgmentBlade:
                _threats.Add((caster, Module.CastFinishAt(spell), float.MaxValue));
                break;
            case (uint)AID.MortalBlow:
                _threats.Add((caster, Module.CastFinishAt(spell), 31f));
                break;
            case (uint)AID.DivineRuination1:
                _ruinationSource = caster;
                _ruinationActivation = Module.CastFinishAt(spell, 0.1d);
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.JudgmentBlade or (uint)AID.MortalBlow)
        {
            for (var i = _threats.Count - 1; i >= 0; --i)
            {
                if (_threats[i].source == caster)
                {
                    _threats.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        if (_ruinationSource != null && WorldState.CurrentTime > _ruinationActivation.AddSeconds(1d))
        {
            _ruinationSource = null;
            _ruinationTargets.Clear();
            _ruinationActivation = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DivineRuination2)
        {
            _ruinationSource = null;
            _ruinationTargets.Clear();
            _ruinationActivation = default;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether2)
        {
            if (!_ruinationTargets.Contains(source))
            {
                _ruinationTargets.Add(source);
            }

            _ruinationSource ??= WorldState.Actors.Find(tether.Target);
            if (_ruinationActivation == default)
            {
                _ruinationActivation = WorldState.FutureTime(8.1d);
            }
        }
    }

    private (Actor source, DateTime activation)? NextThreat(Actor actor)
    {
        (Actor source, DateTime activation)? best = null;
        var count = _threats.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, activation, range) = _threats[i];
            if ((range == float.MaxValue || actor.Position.InCircle(source.Position, range)) && (best == null || activation < best.Value.activation))
            {
                best = (source, activation);
            }
        }
        if (_ruinationSource != null && _ruinationTargets.Contains(actor) && (best == null || _ruinationActivation < best.Value.activation))
        {
            best = (_ruinationSource, _ruinationActivation);
        }

        return best;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (NextThreat(actor) == null)
        {
            return;
        }

        if (actor.FindStatus((uint)SID.Shieldbearer) == null)
        {
            hints.Add("Get Shieldbearer from a gold pillar!");
        }
        else if (actor.FindStatus((uint)SID.HeavenlyShield) == null)
        {
            hints.Add("Face the attack and use Heavenly Shield!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (NextThreat(actor) is not var (source, activation))
        {
            return;
        }

        if (actor.FindStatus((uint)SID.Shieldbearer) == null)
        {
            if (_pillarsActive)
            {
                hints.AddForbiddenZone(new SDInvertedUnion([new SDCircle(_pillars[0], PillarRadius), new SDCircle(_pillars[1], PillarRadius)]), activation.AddSeconds(-2.5d));
            }

            return;
        }
        var dir = Angle.FromDirection(source.Position - actor.Position);
        hints.ForbiddenDirections.Add((dir + 180f.Degrees(), 135f.Degrees(), activation));
        if (actor.FindStatus((uint)SID.HeavenlyShield) != null)
        {
            hints.AddSpecialMode(AIHints.SpecialMode.Pyretic, WorldState.CurrentTime, activation);
        }
        else if (activation <= WorldState.FutureTime(2.5d))
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(AID.HeavenlyShield), actor, ActionQueue.Priority.High, facingAngle: dir);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_pillarsActive || pc.FindStatus((uint)SID.Shieldbearer) != null || NextThreat(pc) == null)
        {
            return;
        }

        for (var i = 0; i < 2; ++i)
        {
            Arena.AddCircleUnfilled(_pillars[i], PillarRadius, Colors.Safe);
        }
    }
}

sealed class HeavenlySword(BossModule module) : BossComponent(module)
{
    private const float SwordRange = 6f;
    private static readonly WPos[] _pillars = [new(610.61f, -43.39f), new(589.39f, -64.61f)];
    private static readonly uint[] _targets = [(uint)OID.Halidom, (uint)OID.EmblazonedShield];
    private bool _pillarsActive;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.BearerPillar || !actor.Position.InCircle(_pillars[0], 1f) && !actor.Position.InCircle(_pillars[1], 1f))
        {
            return;
        }

        if (state == 0x00010002u)
        {
            _pillarsActive = true;
        }
        else if (state == 0x00040008u)
        {
            _pillarsActive = false;
        }
    }

    private Actor? NearestTarget(Actor actor)
    {
        Actor? best = null;
        var bestDistSq = float.MaxValue;
        for (var i = 0; i < _targets.Length; ++i)
        {
            var enemies = Module.Enemies(_targets[i]);
            var count = enemies.Count;
            for (var j = 0; j < count; ++j)
            {
                var e = enemies[j];
                if (e.IsDead || !e.IsTargetable)
                {
                    continue;
                }

                var distSq = (e.Position - actor.Position).LengthSq();
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = e;
                }
            }
        }
        return best;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Swordbearer) != null && NearestTarget(actor) != null)
        {
            hints.Add("Use Heavenly Sword on the traps and shields!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Fetters) != null || NearestTarget(actor) is not Actor target)
        {
            return;
        }

        if (actor.FindStatus((uint)SID.Swordbearer) == null)
        {
            if (_pillarsActive)
            {
                var pillar = actor.Position.InCircle(_pillars[0], (actor.Position - _pillars[1]).Length()) ? _pillars[0] : _pillars[1];
                hints.GoalZones.Add(AIHints.GoalSingleTarget(pillar, 2f, 2f));
            }
            return;
        }
        var reach = target.HitboxRadius + SwordRange - 1f;
        hints.GoalZones.Add(AIHints.GoalSingleTarget(target.Position, reach, 5f));
        if (actor.Position.InCircle(target.Position, reach + 0.5f))
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(AID.HeavenlySword), actor, ActionQueue.Priority.High, facingAngle: Angle.FromDirection(target.Position - actor.Position));
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 636, NameID = 7916, SortOrder = 2)]
public class A32Agrias(WorldState ws, Actor primary) : BossModule(ws, primary, new(600, -54), new ArenaBoundsCircle(30));

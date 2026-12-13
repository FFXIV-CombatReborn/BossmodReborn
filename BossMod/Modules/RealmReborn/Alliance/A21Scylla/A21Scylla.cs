namespace BossMod.RealmReborn.Alliance.A21Scylla;

class Topple(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Topple, new AOEShapeCircle(6.75f));
class SearingChain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SearingChain, new AOEShapeRect(61, 2));
class InfiniteAnguish(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InfiniteAnguish, new AOEShapeDonut(6, 12));
class AncientFlare(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientFlare);
sealed class Staves(BossModule module) : Components.AddsPointless(module, (uint)OID.StaffOfEldering);

sealed class Unholy(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Unholy)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction && NumCasts is 2 or 3)
        {
            Activation = WorldState.FutureTime(NumCasts == 2 ? 18.1d : 15.2d);
        }
    }
}

sealed class Firewalker(BossModule module) : Components.Cleave(module, (uint)AID.Firewalker, new AOEShapeCone(8.75f, 45f.Degrees()))
{
    private const double Warning = 3d;
    private static readonly double[] _delays = [36.4d, 31.4d, 40.3d];

    private bool Due => NextExpected != default && WorldState.CurrentTime >= NextExpected.AddSeconds(-Warning);

    public override void Update()
    {
        if (NextExpected == default)
        {
            NextExpected = WorldState.FutureTime(_delays[0]);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            NextExpected = WorldState.FutureTime(_delays[Math.Min(NumCasts, _delays.Length - 1)]);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Due)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Due)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Due)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class Puddles(BossModule module) : BossComponent(module)
{
    private const float Radius = 5f;
    private readonly List<Actor> _puddles = module.Enemies((uint)OID.Puddle);
    private readonly List<Actor> _active = [];
    private DateTime _flare;

    private List<Actor> Active()
    {
        _active.Clear();
        for (var i = 0; i < _puddles.Count; ++i)
        {
            var p = _puddles[i];
            if (!p.IsDestroyed && p.EventState != 7)
            {
                _active.Add(p);
            }
        }
        return _active;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AncientFlare)
        {
            _flare = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AncientFlare)
        {
            _flare = default;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_flare == default)
        {
            return;
        }

        var puddles = Active();
        if (puddles.Count == 0)
        {
            return;
        }

        var inside = false;
        for (var i = 0; i < puddles.Count; ++i)
        {
            if (actor.Position.InCircle(puddles[i].Position, Radius))
            {
                inside = true;
                break;
            }
        }
        hints.Add("Stand in a puddle!", !inside);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_flare == default)
        {
            return;
        }

        var puddles = Active();
        var count = puddles.Count;
        if (count == 0)
        {
            return;
        }

        var zones = new ShapeDistance[count];
        for (var i = 0; i < count; ++i)
        {
            zones[i] = new SDInvertedCircle(puddles[i].Position, Radius);
        }

        hints.AddForbiddenZone(new SDIntersection(zones), _flare);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_flare == default)
        {
            return;
        }

        var puddles = Active();
        for (var i = 0; i < puddles.Count; ++i)
        {
            Arena.ZoneCircle(puddles[i].Position, Radius, Colors.SafeFromAOE);
        }
    }
}

sealed class Souls(BossModule module) : BossComponent(module)
{
    private static readonly WPos[] _drainSpots = [A21Scylla.ArenaCenter + 27.5f * default(Angle).ToDirection(), A21Scylla.ArenaCenter + 27.5f * 120f.Degrees().ToDirection(),
        A21Scylla.ArenaCenter + 27.5f * 240f.Degrees().ToDirection()];
    private const float DrainRadius = 2.5f;
    private const float SmolderRadius = 4f;
    private const float ShiverRadius = 3f;
    private const double ShudderDelay = 24.6d;

    private readonly List<(Actor Soul, uint Kind, Actor Target, DateTime Explosion)> _souls = [];
    private readonly List<Actor> _frozen = [];

    private List<Actor> Frozen()
    {
        _frozen.Clear();
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p.FindStatus((uint)SID.DeepFreeze) != null)
            {
                _frozen.Add(p);
            }
        }
        return _frozen;
    }

    private static WPos ClosestDrainSpot(WPos pos)
    {
        var best = _drainSpots[0];
        var bestDist = (best - pos).LengthSq();
        for (var i = 1; i < _drainSpots.Length; ++i)
        {
            var d = (_drainSpots[i] - pos).LengthSq();
            if (d < bestDist)
            {
                best = _drainSpots[i];
                bestDist = d;
            }
        }
        return best;
    }

    private static Actor? Closest(List<Actor> actors, WPos pos)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i < actors.Count; ++i)
        {
            var d = (actors[i].Position - pos).LengthSq();
            if (d < bestDist)
            {
                best = actors[i];
                bestDist = d;
            }
        }
        return best;
    }

    private int IndexOf(Actor soul)
    {
        for (var i = 0; i < _souls.Count; ++i)
        {
            if (_souls[i].Soul == soul)
            {
                return i;
            }
        }
        return -1;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is not ((uint)TetherID.FireTether or (uint)TetherID.AetherTether or (uint)TetherID.IceTether) || WorldState.Actors.Find(tether.Target) is not Actor target)
        {
            return;
        }

        var index = IndexOf(source);
        var explosion = index >= 0 ? _souls[index].Explosion : WorldState.FutureTime(ShudderDelay);
        if (index >= 0)
        {
            _souls.RemoveAt(index);
        }

        _souls.Add((source, tether.ID, target, explosion));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        var index = IndexOf(source);
        if (index >= 0)
        {
            _souls.RemoveAt(index);
        }
    }

    public override void Update()
    {
        for (var i = _souls.Count - 1; i >= 0; --i)
        {
            var soul = _souls[i].Soul;
            if (soul.IsDestroyed || soul.IsDead)
            {
                _souls.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var frozen = Frozen();
        var nearFire = false;
        for (var i = 0; i < _souls.Count; ++i)
        {
            var s = _souls[i];
            if (s.Target == actor)
            {
                hints.Add(s.Kind switch
                {
                    (uint)TetherID.AetherTether => $"Drag the purple soul into a drain spot! ({Math.Max((s.Explosion - WorldState.CurrentTime).TotalSeconds, 0d):f0}s)",
                    (uint)TetherID.IceTether => "Kite the ice soul!",
                    _ => frozen.Count != 0 ? "Bring the fire soul to a frozen player!" : "Kite the fire soul away from the raid!"
                });
            }
            else if (s.Kind == (uint)TetherID.FireTether && actor.Position.InCircle(s.Soul.Position, SmolderRadius))
            {
                nearFire = true;
            }
        }
        if (nearFire && actor.FindStatus((uint)SID.DeepFreeze) == null)
        {
            hints.Add("GTFO from fire soul!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var frozen = Frozen();
        var isFrozen = actor.FindStatus((uint)SID.DeepFreeze) != null;
        DateTime shudder = default;
        for (var i = 0; i < _souls.Count; ++i)
        {
            var s = _souls[i];
            if (s.Kind == (uint)TetherID.AetherTether && (shudder == default || s.Explosion < shudder))
            {
                shudder = s.Explosion;
            }

            if (s.Target == actor)
            {
                switch (s.Kind)
                {
                    case (uint)TetherID.AetherTether:
                        hints.GoalZones.Add(AIHints.GoalSingleTarget(ClosestDrainSpot(actor.Position), DrainRadius, 5f));
                        break;
                    case (uint)TetherID.IceTether:
                        hints.AddForbiddenZone(new SDCircle(s.Soul.Position, ShiverRadius));
                        break;
                    case (uint)TetherID.FireTether:
                        if (Closest(frozen, actor.Position) is Actor f)
                        {
                            hints.GoalZones.Add(AIHints.GoalSingleTarget(f.Position, 1f, 5f));
                        }

                        break;
                }
            }
            else if (s.Kind == (uint)TetherID.FireTether && !isFrozen)
            {
                hints.AddForbiddenZone(new SDCircle(s.Soul.Position, SmolderRadius));
            }
        }
        if (shudder != default && (shudder - WorldState.CurrentTime).TotalSeconds < 5d)
        {
            hints.AddPredictedDamage(Raid.WithSlot().Mask(), shudder);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var dragging = false;
        for (var i = 0; i < _souls.Count; ++i)
        {
            var s = _souls[i];
            if (s.Kind == (uint)TetherID.FireTether && s.Target != pc)
            {
                Arena.ZoneCircle(s.Soul.Position, SmolderRadius, Colors.AOE);
            }
            else if (s.Kind == (uint)TetherID.AetherTether && s.Target == pc)
            {
                dragging = true;
            }
        }
        if (dragging)
        {
            for (var i = 0; i < _drainSpots.Length; ++i)
            {
                Arena.ZoneCircle(_drainSpots[i], DrainRadius, Colors.SafeFromAOE);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _souls.Count; ++i)
        {
            var s = _souls[i];
            Arena.Actor(s.Soul, s.Kind == (uint)TetherID.FireTether ? Colors.Danger : Colors.Object, true);
            if (s.Target != pc)
            {
                continue;
            }

            Arena.AddLine(s.Soul.Position, pc.Position, Colors.Danger);
            if (s.Kind == (uint)TetherID.AetherTether)
            {
                Arena.AddCircleUnfilled(ClosestDrainSpot(pc.Position), DrainRadius, Colors.Safe, 2f);
            }
            else if (s.Kind == (uint)TetherID.FireTether)
            {
                var frozen = Frozen();
                for (var j = 0; j < frozen.Count; ++j)
                {
                    Arena.AddCircleUnfilled(frozen[j].Position, 1f, Colors.Safe);
                }
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2809)]
public class A21Scylla(WorldState ws, Actor primary) : BossModule(ws, primary, RoomBounds.Center, RoomBounds)
{
    public static readonly WPos ArenaCenter = new(default, -192f);
    public static readonly ArenaBoundsCustom RoomBounds = new([new PolygonCustom([new(-15f, -228f), new(16.5f, -227.5f), new(27.5f, -220f), new(35.5f, -208.5f),
        new(38f, -201f), new(39f, -193.5f), new(38.5f, -185.5f), new(36f, -177f), new(31.5f, -169f), new(25f, -162f), new(20f, -158.5f), new(15f, -156.5f),
        new(8.5f, -154f), new(-8.5f, -154f), new(-18f, -157.5f), new(-25f, -162f), new(-30f, -167f), new(-36f, -177f), new(-38.5f, -185.5f), new(-39f, -193.5f),
        new(-38f, -201f), new(-35.5f, -208.5f), new(-27.5f, -220f), new(-19.5f, -226f)])], AdjustForHitboxOutwards: true);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.StaffOfEldering));
    }
}

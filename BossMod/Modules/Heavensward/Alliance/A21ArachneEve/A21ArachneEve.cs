namespace BossMod.Heavensward.Alliance.A21ArachneEve;

class DarkSpike(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DarkSpike);
class SilkenSpray(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SilkenSpray, new AOEShapeCone(24.5f, 30f.Degrees()));
class ShadowBurst(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.ShadowBurst, 8f, 8, 24);
class SpiderThread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.SpiderThread, 6);
sealed class Pitfall(BossModule module) : Components.ProximityAOEs(module, (uint)AID.Pitfall1, 20f);
class FrondAffeared(BossModule module) : Components.CastGaze(module, (uint)AID.FrondAffeared);
class Silkscreen(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Silkscreen, new AOEShapeRect(18.6f, 2f));
class Implosion(BossModule module) : Components.RaidwideCast(module, (uint)AID.Implosion);
class EmergeRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.Unknown);
class StickyWicket(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon60, (uint)AID.StickyWicket2, 12f, 3.8f)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.StickyWicket2)
        {
            ++NumFinishedSpreads;
            var count = Spreads.Count;
            if (count > 0)
            {
                var bestIdx = 0;
                var bestDistSq = (Spreads[0].Target.Position - spell.TargetXZ).LengthSq();
                for (var i = 1; i < count; ++i)
                {
                    var d = (Spreads[i].Target.Position - spell.TargetXZ).LengthSq();
                    if (d < bestDistSq)
                    {
                        bestDistSq = d;
                        bestIdx = i;
                    }
                }
                Spreads.RemoveAt(bestIdx);
            }
        }
    }
}
class StickyWicketChains(BossModule module) : Components.Chains(module, (uint)TetherID.Tether44, (uint)AID.StickyWicket2);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Keyknot, (uint)OID.Webmaiden, (uint)OID.SpittingSpider, (uint)OID.SkitteringSpider, (uint)OID.DeepEarthAether, (uint)OID.EarthAether]);

class SpiderThreadTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, ulong targetId)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether49)
        {
            _tethers.Add((source, tether.Target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether49)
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

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SpiderThread)
        {
            for (var i = _tethers.Count - 1; i >= 0; --i)
            {
                if (_tethers[i].source == caster)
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

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (actor.InstanceID == _tethers[i].targetId)
            {
                hints.Add("Spread from Skittering Spider tether!");
                break;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (src, targetId) = _tethers[i];
            if (WorldState.Actors.Find(targetId) is Actor target)
            {
                Arena.AddLine(src.Position, target.Position);
            }
        }
    }
}

class EarthAetherOrbs(BossModule module) : BossComponent(module)
{
    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var orbs = Module.Enemies((uint)OID.EarthAether);
        var count = orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = orbs[i];
            if (!e.IsDead && !e.IsDestroyed)
            {
                Arena.AddCircleUnfilled(e.Position, 2.5f, Colors.Object);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (actor.PosRot.Y <= 10f)
        {
            return;
        }

        var orbs = Module.Enemies((uint)OID.EarthAether);
        var count = orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = orbs[i];
            if (!e.IsDead && !e.IsDestroyed)
            {
                hints.Add("Intercept Earth Aether orbs!");
                break;
            }
        }
    }
}

class ArachneWeb(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon23, (uint)AID.ArachneWeb, 6f, 5.2f)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ArachneWeb)
        {
            ++NumFinishedSpreads;
            var count = Spreads.Count;
            if (count > 0)
            {
                var bestIdx = 0;
                var bestDistSq = (Spreads[0].Target.Position - spell.TargetXZ).LengthSq();
                for (var i = 1; i < count; ++i)
                {
                    var d = (Spreads[i].Target.Position - spell.TargetXZ).LengthSq();
                    if (d < bestDistSq)
                    {
                        bestDistSq = d;
                        bestIdx = i;
                    }
                }
                Spreads.RemoveAt(bestIdx);
            }
        }
    }
}

class BilePuddle(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.BilePuddle);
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

class WebPuddle(BossModule module) : Components.PersistentInvertibleVoidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.WebPuddle);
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

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.TheWidowsKiss && InvertResolveAt == default)
        {
            InvertResolveAt = WorldState.FutureTime(10.5d);
        }
        else if (spell.Action.ID is (uint)AID.Pitfall2 or (uint)AID.TheWidowsEmbrace)
        {
            InvertResolveAt = default;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 168, NameID = 4871, SortOrder = 1)]
public sealed class A21ArachneEve : BossModule
{
    public A21ArachneEve(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private A21ArachneEve(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    public static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(16f, -55f), 29.1f, 96)],
        [new Rectangle(new(16f, -84.5f), 22.9f, 1.25f), new Rectangle(new(16f, -25.6f), 22.9f, 1.25f)]);
        return (arena.Center, arena);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Keyknot => 3,
                (uint)OID.Webmaiden or (uint)OID.SpittingSpider or (uint)OID.SkitteringSpider or (uint)OID.DeepEarthAether => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Keyknot));
        Arena.Actors(Enemies((uint)OID.Webmaiden));
        Arena.Actors(Enemies((uint)OID.SpittingSpider));
        Arena.Actors(Enemies((uint)OID.SkitteringSpider));
        Arena.Actors(Enemies((uint)OID.EarthAether));
        Arena.Actors(Enemies((uint)OID.DeepEarthAether));
    }
}

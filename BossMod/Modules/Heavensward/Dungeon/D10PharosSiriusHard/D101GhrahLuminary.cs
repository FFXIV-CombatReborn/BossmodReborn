namespace BossMod.Heavensward.Dungeon.D10PharosSiriusHard.D101GhrahLuminary;

public enum OID : uint
{
    Boss = 0x143C, // R=2.300
    CorruptionTargeting = 0x143A, // R=1.000
    CorruptionTransformed = 0x143B, // R=1.000
    CorruptionSpider = 0x143D, // R=1.000
    CorruptionRaptor = 0x143E, // R=1.000
    SiriusScreamer = 0x1440, // R=0.600
    Spider = 0x143F, // R=1.500
    Helper = 0xD25, // R=0.500
    PoisonPuddle = 0x1E9E17 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/CorruptionTransformed->player, no cast, single-target

    VorpalBlade = 5307, // Boss->self, no cast, range 6+R ?-degree cone
    VorpalBladeAdd = 5312, // CorruptionTransformed->self, 3.0s cast, range 6+R 120.000-degree cone
    LuminousLancetVisual = 5308, // Boss->self, 3.0s cast, single-target
    LuminousLancet = 5309, // Helper->location, 3.0s cast, range 6 circle
    DamnationDive = 5310, // CorruptionRaptor->self, 3.0s cast, range 6+R width 4 rect
    Targeting = 5305, // CorruptionTargeting->self, 10.0s cast, single-target
    AethericMimicry = 5306, // Aetheric Mimicry, single-target
    LuminousLaceration = 5311 // CorruptionTransformed->player, no cast, single-target
}

public enum SID : uint
{
    Prey = 958, // Marked as prey. Any enemy you wander near will become marked in your stead.
    VulnerabilityUp = 714 // Gobwalker->player, extra=0x1/0x2
}

public enum TetherID : uint
{
    Corruption = 16, // CorruptionTransformed->Boss
    Targeting = 45
}

sealed class VorpalBlade(BossModule module) : Components.Cleave(module, (uint)AID.VorpalBlade, new AOEShapeCone(8.3f, 60f.Degrees()));
sealed class VorpalBladeAdd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VorpalBladeAdd, new AOEShapeCone(7f, 60f.Degrees()));
sealed class LuminousLancet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LuminousLancet, 6f);
sealed class DamnationDive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DamnationDive, new AOEShapeRect(7f, 2f));
sealed class CorruptionTransformed(BossModule module) : Components.Adds(module, (uint)OID.CorruptionTransformed, 3);
sealed class CorruptionAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.CorruptionSpider, (uint)OID.CorruptionRaptor], 2);

sealed class PoisonPuddle(BossModule module) : Components.Voidzone(module, 3f, GetPuddles)
{
    private static List<Actor> GetPuddles(BossModule m)
    {
        var puddles = m.Enemies((uint)OID.PoisonPuddle);
        var count = puddles.Count;
        var result = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var p = puddles[i];
            if (p.EventState != 7)
            {
                result.Add(p);
            }
        }
        return result;
    }
}

sealed class Prey(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _screamers = module.Enemies((uint)OID.SiriusScreamer);
    private readonly List<Actor> _spiders = module.Enemies((uint)OID.Spider);
    private readonly Dictionary<ulong, ulong> _tethers = [];

    private bool IsAlreadyTargeted(Actor mob) => mob.FindStatus((uint)SID.Prey) != null || _tethers.ContainsValue(mob.InstanceID);

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Targeting)
        {
            _tethers[source.InstanceID] = tether.Target;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Targeting)
        {
            _tethers.Remove(source.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        _tethers.Remove(actor.InstanceID);
    }

    private Actor? NearestMob(Actor actor)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        foreach (var list in new[] { _screamers, _spiders })
        {
            var count = list.Count;
            for (var i = 0; i < count; ++i)
            {
                var m = list[i];
                if (m.IsDead || IsAlreadyTargeted(m))
                {
                    continue;
                }
                var d = (m.Position - actor.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = m;
                }
            }
        }
        return best;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Prey) != null)
        {
            hints.Add("Pass Prey to a circling mob before Targeting finishes!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Prey) != null && NearestMob(actor) is Actor mob)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(mob.Position, 1.5f, 10f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (pc.FindStatus((uint)SID.Prey) != null)
        {
            foreach (var list in new[] { _screamers, _spiders })
            {
                var count = list.Count;
                for (var i = 0; i < count; ++i)
                {
                    var m = list[i];
                    if (!m.IsDead && !IsAlreadyTargeted(m))
                    {
                        Arena.Actor(m, Colors.Safe, true);
                        Arena.AddCircleUnfilled(m.Position, m.HitboxRadius + 0.5f, Colors.Safe);
                    }
                }
            }
        }
    }
}

sealed class D101GhrahLuminaryStates : StateMachineBuilder
{
    public D101GhrahLuminaryStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VorpalBlade>()
            .ActivateOnEnter<VorpalBladeAdd>()
            .ActivateOnEnter<LuminousLancet>()
            .ActivateOnEnter<DamnationDive>()
            .ActivateOnEnter<CorruptionTransformed>()
            .ActivateOnEnter<CorruptionAdds>()
            .ActivateOnEnter<PoisonPuddle>()
            .ActivateOnEnter<Prey>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 40, NameID = 4567)]
public sealed class D101GhrahLuminary(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    public static readonly ArenaBoundsCustom ArenaBounds = new([new Polygon(default, 21.32f, 64)], [new Rectangle(new(20.74f, 0f), 1f, 7.25f)]);
}

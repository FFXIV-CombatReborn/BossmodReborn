namespace BossMod.Heavensward.Dungeon.D10PharosSiriusHard.D101GhrahLuminary;

public enum OID : uint
{
    Boss = 0x143C,
    CorruptionTargeting = 0x143A,
    CorruptionTransformed = 0x143B,
    CorruptionSpider = 0x143D,
    CorruptionRaptor = 0x143E,
    SiriusScreamer = 0x1440,
    Spider = 0x143F,
    Helper = 0xD25,
    PoisonPuddle = 0x1E9E17
}

public enum AID : uint
{
    AutoAttack = 870,

    VorpalBlade = 5307,
    VorpalBladeAdd = 5312,
    LuminousLancetVisual = 5308,
    LuminousLancet = 5309,
    DamnationDive = 5310,
    Targeting = 5305,
    AethericMimicry = 5306,
    LuminousLaceration = 5311
}

public enum SID : uint
{
    Prey = 958,
    VulnerabilityUp = 714
}

public enum TetherID : uint
{
    Corruption = 16,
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

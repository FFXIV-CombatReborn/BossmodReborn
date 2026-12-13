namespace BossMod.Heavensward.Dungeon.D10PharosSiriusHard.D102BeGu;

public enum OID : uint
{
    Boss = 0x1441, // R=1.500
    CorruptedGel = 0x1445, // R=1.000
    Furnaceman = 0x1444, // R=0.900
    AlchemyEngine = 0x1443, // R=2.000
    Helper = 0xD25, // R=0.500
    Plume = 0x1E9E23 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/CorruptedGel->player, no cast, single-target

    StripMine = 5317, // Boss->location, 5.0s cast, range 50 circle
    Corrupture = 5318, // CorruptedGel->self, 3.0s cast, range 50 circle
    Frack = 5319, // Boss->self, no cast, range 5+R width 4 rect
    Batter = 5320, // Boss->self, 3.0s cast, range 6+R circle
    LooseScrewVisual = 5315, // Boss->E0F, 3.0s cast, width 6 rect charge
    LooseScrew = 5400, // Helper->self, no cast, range 50+R width 6 rect
    TitansAnger = 5314, // Furnaceman->location, 3.0s cast, range 3 circle
    ShockingCounter = 5338 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    ShockingCounter = 948, // Countering all attacks with lightning damage.
    DamageUp = 443 // Damage dealt is increased.
}

public enum TetherID : uint
{
    CorruptedGel = 17, // CorruptedGel->player
    AlchemyEngine = 6 // AlchemyEngine->Boss
}

sealed class StripMine(BossModule module) : Components.ProximityAOEs(module, (uint)AID.StripMine, 15f);
sealed class Corrupture(BossModule module) : Components.RaidwideCast(module, (uint)AID.Corrupture);
sealed class Frack(BossModule module) : Components.Cleave(module, (uint)AID.Frack, new AOEShapeRect(6.5f, 2f));
sealed class Batter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Batter, 7.5f);
sealed class LooseScrew(BossModule module) : Components.GenericAOEs(module, (uint)AID.LooseScrew)
{
    private AOEInstance[] _aoe = [];
    private static readonly AOEShapeRect rect = new(50.5f, 3f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.LooseScrewVisual)
        {
            _aoe = [new(rect, caster.Position.Quantized(), spell.Rotation, Module.CastFinishAt(spell, 0.1d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}
sealed class TitansAnger(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TitansAnger, 3f);
sealed class CorruptedGel(BossModule module) : Components.Adds(module, (uint)OID.CorruptedGel, 1);
sealed class Furnaceman(BossModule module) : Components.Adds(module, (uint)OID.Furnaceman, 2);

sealed class AlchemyEngine(BossModule module) : Components.Adds(module, (uint)OID.AlchemyEngine, 3)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Destroy the Alchemy Engines!");
        }
    }
}

sealed class ShockingCounter(BossModule module) : BossComponent(module)
{
    private bool Active => Module.PrimaryActor.FindStatus((uint)SID.ShockingCounter) != null;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Active)
        {
            hints.Add("Don't attack Be Gu during Shocking Counter!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Active)
        {
            hints.SetPriority(Module.PrimaryActor, AIHints.Enemy.PriorityForbidden);
        }
    }
}

sealed class Plumes(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _plumes = module.Enemies((uint)OID.Plume);
    private readonly List<Actor> _gels = module.Enemies((uint)OID.CorruptedGel);
    private readonly HashSet<ulong> _tethered = [];

    private bool HasGel(Actor actor)
    {
        if (_tethered.Contains(actor.InstanceID))
        {
            return true;
        }
        var count = _gels.Count;
        for (var i = 0; i < count; ++i)
        {
            var g = _gels[i];
            if (!g.IsDeadOrDestroyed && g.TargetID == actor.InstanceID)
            {
                return true;
            }
        }
        return false;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.CorruptedGel)
        {
            _tethered.Add(tether.Target);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.CorruptedGel)
        {
            _tethered.Remove(tether.Target);
        }
    }

    private Actor? NearestPlume(Actor actor)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        var count = _plumes.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = _plumes[i];
            if (p.EventState == 7)
            {
                continue;
            }
            var d = (p.Position - actor.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (HasGel(actor) && NearestPlume(actor) != null)
        {
            hints.Add("Bring the gel to a plume and kill it there!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (HasGel(actor) && NearestPlume(actor) is Actor plume)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(plume.Position, 2f, 5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _plumes.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = _plumes[i];
            if (p.EventState != 7)
            {
                Arena.AddCircleUnfilled(p.Position, 2f, Colors.Object);
            }
        }
    }
}

sealed class D102BeGuStates : StateMachineBuilder
{
    public D102BeGuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<StripMine>()
            .ActivateOnEnter<Corrupture>()
            .ActivateOnEnter<Frack>()
            .ActivateOnEnter<Batter>()
            .ActivateOnEnter<LooseScrew>()
            .ActivateOnEnter<TitansAnger>()
            .ActivateOnEnter<CorruptedGel>()
            .ActivateOnEnter<Furnaceman>()
            .ActivateOnEnter<AlchemyEngine>()
            .ActivateOnEnter<ShockingCounter>()
            .ActivateOnEnter<Plumes>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 40, NameID = 4571)]
public sealed class D102BeGu(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(42f, -35.9f), new(48.9f, -37.1f), new(52.1f, -38.6f), new(55f, -40.6f), new(57.4f, -43f), new(59.5f, -45.9f), new(61f, -49.1f),
        new(61.8f, -52.5f), new(61.5f, -61.2f), new(59.5f, -66.1f), new(57.5f, -69f), new(55f, -71.5f), new(50.5f, -74.3f), new(47.2f, -75.5f), new(42f, -76.2f), new(38.5f, -75.9f),
        new(33.5f, -74.3f), new(29f, -71.4f), new(26.6f, -69f), new(24.6f, -66.1f), new(22.4f, -61.3f), new(22.3f, -52.5f), new(22.4f, -50.7f), new(24.6f, -46f), new(26.6f, -43.1f),
        new(29.1f, -40.6f), new(35.1f, -37.1f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

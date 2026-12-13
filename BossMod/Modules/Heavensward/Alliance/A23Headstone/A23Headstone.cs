namespace BossMod.Heavensward.Alliance.A23Headstone;

class TremblingEpigraph(BossModule module) : Components.RaidwideCast(module, (uint)AID.TremblingEpigraph);
class FlaringEpigraph(BossModule module) : Components.RaidwideCast(module, (uint)AID.FlaringEpigraph);
class BigBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.BigBurst);
class Epigraph(BossModule module) : Components.Cleave(module, (uint)AID.Epigraph, new AOEShapeRect(100f, 4f), activeWhileCasting: false);
class TailSlap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSlap, new AOEShapeCone(12f, 60f.Degrees()));
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.VoidFire, (uint)OID.Parthenope]);

class FlaringEpigraphShield(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _unpressedPads = [];
    private WPos? _domePos;
    private DateTime _resolveAt;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlaringEpigraph)
        {
            _resolveAt = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlaringEpigraph)
        {
            _resolveAt = default;
            _domePos = null;
            _unpressedPads.Clear();
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        switch (actor.OID)
        {
            case (uint)OID.ButtonNW:
            case (uint)OID.ButtonMid:
            case (uint)OID.ButtonSE:
                if (state == 0x00040008 && !_unpressedPads.Contains(actor))
                {
                    _unpressedPads.Add(actor);
                }
                else if (state is 0x00200040 or 0x01000200)
                {
                    _unpressedPads.Remove(actor);
                }

                break;
            case (uint)OID.ProtectiveDome:
                if (state == 0x00100020)
                {
                    _domePos = actor.Position;
                    _unpressedPads.Clear();
                }
                else if (state == 0x00040008)
                {
                    _domePos = null;
                }
                break;
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_domePos is WPos dome)
        {
            Arena.ZoneCircle(dome, 9f, Colors.SafeFromAOE);
        }
        else
        {
            var count = _unpressedPads.Count;
            for (var i = 0; i < count; ++i)
            {
                Arena.ZoneCircle(_unpressedPads[i].Position, 2f, Colors.SafeFromAOE);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_domePos is WPos dome)
        {
            Arena.AddCircleUnfilled(dome, 9f, Colors.Safe);
        }
        else
        {
            var count = _unpressedPads.Count;
            for (var i = 0; i < count; ++i)
            {
                Arena.AddCircleUnfilled(_unpressedPads[i].Position, 2f, Colors.Safe);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_domePos is WPos dome)
        {
            var inside = actor.FindStatus((uint)SID.VulnerabilityDown) != null || actor.Position.InCircle(dome, 9f);
            hints.Add(inside ? "Stay inside protective barrier" : "Stand inside protective barrier!", !inside);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_domePos == null && _unpressedPads.Count > 0)
        {
            hints.Add("Stand on glowing pads to activate barrier!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_domePos is WPos dome)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(dome, 8.5f), _resolveAt != default ? _resolveAt : WorldState.FutureTime(10d));
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 168, NameID = 4868, SortOrder = 3)]
public sealed class A23Headstone : BossModule
{
    public A23Headstone(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private A23Headstone(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var am60 = -60f.Degrees();
        var arena = new ArenaBoundsCustom([new Polygon(new(-184.52202f, 197.28719f), 16f, 32, am60),
        new Polygon(new(-168.522f, 225f), 20f, 32, am60), new Polygon(new(-152.522f, 252.7128f), 16f, 32, am60)],
        [new Rectangle(new(-185.9566f, 235.09061f), 9f, 0.75f, am60), new Rectangle(new(-150.99809f, 214.88989f), 9f, 0.75f, am60)], AdjustForHitboxInwards: true);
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
                (uint)OID.VoidFire => 3,
                (uint)OID.Parthenope => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Parthenope));
        Arena.Actors(Enemies((uint)OID.VoidFire));
    }
}

namespace BossMod.Heavensward.Dungeon.D12LostCityOfAmdaporHard.D121Achamoth;

public enum OID : uint
{
    Boss = 0x14CF,
    WhisperOfExistence = 0x1510,
    ToxicSquama = 0x14D0,
    PollenPuddle = 0x1E9F40
}

public enum AID : uint
{
    AutoAttack = 872,

    Proboscis = 5572,
    NeuroSquama = 5573,
    PsychoSquama = 5574,
    ToxicSquamaVisual = 5575,
    Dissipate = 5576,
    Enthrallment = 5571
}

public enum SID : uint
{
    VulnerabilityUp = 714,
    Heavy = 240
}

public enum IconID : uint
{
    ToxicSquama = 1
}

public enum TetherID : uint
{
    ToxicSquama = 17
}

sealed class NeuroSquama(BossModule module) : Components.RaidwideCast(module, (uint)AID.NeuroSquama);
sealed class Enthrallment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Enthrallment, new AOEShapeCone(30.5f, 45f.Degrees()));
sealed class PsychoSquama(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PsychoSquama, new AOEShapeCone(33.6f, 45f.Degrees()));

sealed class NeuroSquamaFacing(BossModule module) : Components.CastCounter(module, (uint)AID.NeuroSquama)
{
    private DateTime _activation;
    private static readonly Angle a90 = 90f.Degrees();

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_activation != default)
        {
            hints.Add("Face a wall so your ghost's cone points outward!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default)
        {
            hints.ForbiddenDirections.Add((Angle.FromDirection(Arena.Center - actor.Position), a90, _activation));
        }
    }
}

sealed class ToxicCloud(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _clouds = module.Enemies((uint)OID.ToxicSquama);
    private readonly Dictionary<ulong, ulong> _targets = [];
    private const float Radius = 6f;

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ToxicSquama)
        {
            _targets[source.InstanceID] = tether.Target;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ToxicSquama)
        {
            _targets.Remove(source.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _targets.Remove(actor.InstanceID);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _clouds.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _clouds[i];
            if (!c.IsDead && _targets.TryGetValue(c.InstanceID, out var target) && target == actor.InstanceID)
            {
                hints.Add("Kite the toxic cloud away!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _clouds.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _clouds[i];
            if (c.IsDead)
            {
                continue;
            }
            var chased = _targets.TryGetValue(c.InstanceID, out var t) && t == actor.InstanceID;
            hints.AddForbiddenZone(new SDCircle(c.Position, chased ? Radius + 4f : Radius + 0.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _clouds.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _clouds[i];
            if (!c.IsDead)
            {
                Arena.Actor(c, Colors.Object, true);
                Arena.AddCircleUnfilled(c.Position, Radius, Colors.Danger);
                if (_targets.TryGetValue(c.InstanceID, out var targetId) && WorldState.Actors.Find(targetId) is { } target)
                {
                    Arena.AddLine(c.Position, target.Position, Colors.Danger);
                }
            }
        }
    }
}

sealed class PollenPuddle(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.PollenPuddle);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }
        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class D121AchamothStates : StateMachineBuilder
{
    public D121AchamothStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<NeuroSquama>()
            .ActivateOnEnter<NeuroSquamaFacing>()
            .ActivateOnEnter<Enthrallment>()
            .ActivateOnEnter<PsychoSquama>()
            .ActivateOnEnter<ToxicCloud>()
            .ActivateOnEnter<PollenPuddle>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 140, NameID = 4744)]
public sealed class D121Achamoth(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-220f, -259.5f), new(-212.7f, -260.9f), new(-205.1f, -266.1f), new(-201f, -272.2f), new(-200.7f, -286.2f), new(-201.1f, -287.9f),
        new(-206.1f, -294.9f), new(-211.8f, -298.7f), new(-220f, -300.5f), new(-228.2f, -298.7f), new(-233.9f, -294.9f), new(-235.1f, -293.6f), new(-238.9f, -287.9f), new(-239.1f, -274f),
        new(-239f, -272.2f), new(-234.9f, -266.1f), new(-233.5f, -264.9f), new(-227.3f, -260.9f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}

namespace BossMod.Endwalker.Raid.P10NPandaemonium;

public enum OID : uint
{
    Boss = 0x3F19, // R35.000, x1
    Helper = 0x233C, // R0.500, x23, Helper type
    PillarJail = 0x3F1A, // R1.000, x8, imprisonment pillars
    PillarCannon = 0x3F1B, // R1.000, x8, cannonspawn pillars
    WebPoint = 0x3F1C, // R0.200, x6, fixed points the webs join
    ActorFF38D = 0xFF38D, // R0.500, x1, EventNpc type
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Actor1EA1A1 = 0x1EA1A1, // R2.000, x1, EventObj type
}

public enum AID : uint
{
    Silkspit = 33369, // Boss->self, 3.0s cast, single-target
    SilkspitAOE = 33370, // Helper->player, no cast, range 7 circle spread, binds the target
    EntanglingWebPoint = 33371, // Helper->location, 3.5s cast, range 10 circle
    EntanglingWebPlayer = 33372, // Helper->location, 3.5s cast, range 5 circle
    PandaemoniacPillars = 33373, // Boss->self, 5.5+1.2s cast, single-target
    Bury = 33374, // PillarJail/PillarCannon->self, no cast, single-target
    BuryAOE = 33375, // Helper->self, 6.7s cast, range 2 circle, tower to stand in
    UnmitigatedExplosion = 33376, // Helper->self, no cast, range 70 circle, empty bury tower
    Imprisonment = 33377, // PillarJail->self, no cast, single-target
    ImprisonmentAOE = 33378, // Helper->self, 4.0s cast, range 4 circle
    Cannonspawn = 33379, // PillarCannon->self, no cast, single-target
    CannonspawnAOE = 33380, // Helper->self, 4.0s cast, range 3-7 donut
    PandaemoniacRayVisual = 33381, // Boss->self, 6.0+0.2s cast, single-target
    PandaemoniacRay = 33382, // Helper->self, 6.2s cast, range 30 width 50 rect
    Touchdown = 33384, // Boss->self, 10.0+1.0s cast, single-target
    TouchdownAOE = 33385, // Helper->self, 11.0s cast, range 4 circle (+16 area-of-influence-up, P10S)
    HarrowingHell = 33386, // Boss->self, 5.0+0.8s cast, single-target
    HarrowingHellAOE1 = 33387, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE2 = 33388, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE3 = 33389, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE4 = 33390, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellKnockback = 33391, // Helper->self, 3.9s cast, range 60 width 60 rect, knockback 25 forward
    PartedPlumes = 33392, // Boss->self, 3.0s cast, single-target
    PartedPlumesAOE = 33393, // Helper->self, 4.0s cast, range 50 20-degree cone
    WickedStep = 33394, // Boss->self, 6.0+1.1s cast, single-target
    WickedStepAOE1 = 33395, // Helper->self, 7.1s cast, range 4 circle, tank tower
    WickedStepAOE2 = 33396, // Helper->self, 9.5s cast, range 4 circle, tank tower
    WickedStepUnmitigatedExplosion = 33397, // Helper->self, 1.0s cast, range 70 circle, empty tank tower
    PandaemoniacMeltdown = 33398, // Boss->self, 5.5+0.6s cast, single-target
    PandaemoniacMeltdownAOE = 33399, // Helper->self, no cast, range 50 width 6 rect, line stack
    SoulGrasp = 33400, // Boss->self, 5.0+0.6s cast, single-target
    SoulGraspAOE = 33401, // Helper->players, no cast, range 4 circle, shared tankbuster x4
    AutoAttack = 33402, // Boss->player, no cast, single-target
    Ultima = 33403, // Boss->location, 5.0s cast, range 50 circle
    HarrowingHellAOE5 = 34485, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE6 = 34486, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE7 = 34487, // Helper->self, no cast, range 60 width 60 rect
    HarrowingHellAOE8 = 34488, // Helper->self, no cast, range 60 width 60 rect
    EntanglingWeb = 34593, // Boss->self, 3.0s cast, single-target
    PandaemoniacMeltdownTargetSelect = 34722, // Helper->player, no cast, single-target
}

public enum SID : uint
{
    Bind = 2518, // Helper->player, from silkspit or a web
    BindingSoulSnare = 3547, // none->player, stacks while held in a web
    Heavy = 1595, // crossing a web line, which also breaks it
    ConcentratedPoison = 3692, // standing off the platforms
}

public enum IconID : uint
{
    Silkspit = 462, // player
    SoulGrasp = 467, // player
}

public enum TetherID : uint
{
    Silkspit = 57, // player->player
    Web = 226, // WebPoint->WebPoint/player
}

sealed class EntanglingWebPoint(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EntanglingWebPoint, 10);
sealed class EntanglingWebPlayer(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EntanglingWebPlayer, 5);
sealed class Bury(BossModule module) : Components.CastTowers(module, (uint)AID.BuryAOE, 2, 1, 2);
sealed class Imprisonment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ImprisonmentAOE, 4);
sealed class Cannonspawn(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CannonspawnAOE, new AOEShapeDonut(3, 7));
sealed class PandaemoniacRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PandaemoniacRay, new AOEShapeRect(30, 25));
sealed class Touchdown(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TouchdownAOE, 20);
sealed class HarrowingHell(BossModule module) : Components.CastCounter(module, (uint)AID.HarrowingHellKnockback)
{
    private bool _active;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_active)
        {
            hints.Add("8x raidwide, then knockback");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HarrowingHell)
        {
            _active = true;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HarrowingHellKnockback)
        {
            ++NumCasts;
            _active = false;
        }
    }
}
sealed class HarrowingHellKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.HarrowingHellKnockback, 25f, ignoreImmunes: true, kind: Kind.DirForward)
{
    private readonly RelSimplifiedComplexPolygon _poly = Platforms.Build(false, false).Shape.Offset(-0.5f);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count != 0)
        {
            ref readonly var c = ref Casters.Ref(0);
            hints.AddForbiddenZone(new SDKnockbackInComplexPolygonFixedDirection(Arena.Center, 25f * c.Direction.ToDirection(), _poly), c.Activation);
        }
    }
}
sealed class PandaemoniacMeltdown(BossModule module) : Components.LineStack(module, aidMarker: (uint)AID.PandaemoniacMeltdownTargetSelect, (uint)AID.PandaemoniacMeltdownAOE, 6.2d, 50f, 3f);
sealed class SoulGrasp(BossModule module) : Components.IconSharedTankbuster(module, (uint)IconID.SoulGrasp, (uint)AID.SoulGraspAOE, 4, 5.8f)
{
    private int _hits;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);
        if (iconID == (uint)IconID.SoulGrasp)
        {
            _hits = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        ++NumCasts;
        if (++_hits >= 4)
        {
            Source = Target = null;
        }
        else
        {
            Activation = WorldState.FutureTime(1.6f);
        }
    }
}
sealed class Ultima(BossModule module) : Components.RaidwideCast(module, (uint)AID.Ultima);

sealed class PartedPlumes(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PartedPlumesAOE, new AOEShapeCone(50, 10.Degrees()), 6);

sealed class PartedPlumesVoidzone(BossModule module) : Components.GenericAOEs(module, default, "GTFO from voidzone!")
{
    private static readonly AOEShapeCircle _shape = new(8);
    private bool _active;

    private readonly List<AOEInstance> _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoesBuffer.Clear();
        if (_active)
        {
            _aoesBuffer.Add(new(_shape, new WPos(100, 100)));
        }

        return CollectionsMarshal.AsSpan(_aoesBuffer);
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index == 4 && state is 0x00020001 or 0x00080004)
        {
            _active = state == 0x00020001;
        }
    }
}

sealed class WickedStep(BossModule module) : Components.GenericTowers(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.WickedStepAOE1 or (uint)AID.WickedStepAOE2)
        {
            var activation = Module.CastFinishAt(spell);
            for (var i = 0; i < Towers.Count; ++i)
            {
                if (Towers[i].Activation < activation)
                {
                    activation = Towers[i].Activation;
                }
            }
            for (var i = 0; i < Towers.Count; ++i)
            {
                if (Towers[i].Activation > activation)
                {
                    Towers[i] = Towers[i] with { Activation = activation };
                }
            }

            Towers.Add(new(caster.Position, 4, 1, 1, Raid.WithSlot().WhereActor(a => a.Role != Role.Tank).Mask(), activation));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.WickedStepAOE1 or (uint)AID.WickedStepAOE2)
        {
            ++NumCasts;
            Towers.RemoveAll(t => t.Position.AlmostEqual(caster.Position, 1));
        }
    }
}

sealed class Silkspit(BossModule module) : Components.UniformStackSpread(module, 0, 7)
{
    private readonly List<Actor> _points = module.Enemies((uint)OID.WebPoint);

    private bool AnyPointInRadius(WPos pos)
    {
        for (var i = 0; i < _points.Count; ++i)
        {
            if (_points[i].Position.InCircle(pos, SpreadRadius))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsSpreadTarget(actor) && AnyPointInRadius(actor.Position))
        {
            hints.Add("GTFO from web points!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (IsSpreadTarget(actor))
        {
            foreach (var p in _points)
            {
                hints.AddForbiddenZone(new SDCircle(p.Position, SpreadRadius));
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        base.DrawArenaBackground(pcSlot, pc);
        Arena.Actors(_points, Colors.Object, true);
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Silkspit)
        {
            AddSpread(actor, WorldState.FutureTime(10.1f));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.SilkspitAOE)
        {
            Spreads.Clear();
        }
    }
}

sealed class WebLines(BossModule module) : Components.GenericAOEs(module, default, "Don't cross the web!")
{
    private readonly List<(Actor from, Actor to)> _webs = [];

    private static bool HoldsPlayer((Actor from, Actor to) w) => w.from.Type == ActorType.Player || w.to.Type == ActorType.Player;
    private static WPos Mid((Actor from, Actor to) w) => w.from.Position + (w.to.Position - w.from.Position) * 0.5f;
    private bool Held(Actor actor)
    {
        for (var i = 0; i < _webs.Count; ++i)
        {
            var w = _webs[i];
            if (HoldsPlayer(w) && (w.from == actor || w.to == actor))
            {
                return true;
            }
        }
        return false;
    }

    private Actor? FirstHeld()
    {
        for (var i = 0; i < _webs.Count; ++i)
        {
            var w = _webs[i];
            if (HoldsPlayer(w))
            {
                return w.from.Type == ActorType.Player ? w.from : w.to;
            }
        }
        return null;
    }

    private readonly List<AOEInstance> _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoesBuffer.Clear();
        foreach (var w in _webs)
        {
            if (HoldsPlayer(w) || w.from == actor || w.to == actor)
            {
                continue;
            }

            var dir = w.to.Position - w.from.Position;
            _aoesBuffer.Add(new(new AOEShapeRect(dir.Length(), 0.5f), w.from.Position, Angle.FromDirection(dir)));
        }
        return CollectionsMarshal.AsSpan(_aoesBuffer);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (Held(actor))
        {
            hints.Add("Wait for someone to break your web", false);
        }
        else if (FirstHeld() is { } held)
        {
            hints.Add($"Run through the web to free {held.Name}", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Held(actor) || actor.FindStatus((uint)SID.Heavy) != null)
        {
            return;
        }

        foreach (var w in _webs)
        {
            if (!HoldsPlayer(w))
            {
                continue;
            }

            var mid = Mid(w);
            Actor? nearest = null;
            var bestDistSq = float.MaxValue;
            var party = Raid.WithoutSlot();
            for (var i = 0; i < party.Length; ++i)
            {
                var p = party[i];
                if (p.IsDead || Held(p) || p.FindStatus((uint)SID.Heavy) != null)
                {
                    continue;
                }

                var distSq = (p.Position - mid).LengthSq();
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    nearest = p;
                }
            }
            if (nearest == actor)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(mid, 30, 0.5f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var w in _webs)
        {
            if (HoldsPlayer(w))
            {
                Arena.AddLine(w.from.Position, w.to.Position, Colors.Safe, 2);
            }
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Web && WorldState.Actors.Find(tether.Target) is var target && target != null)
        {
            _webs.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Web)
        {
            _webs.RemoveAll(w => w.from == source);
        }
    }
}

sealed class Platforms(BossModule module) : BossComponent(module)
{
    private bool _left;
    private bool _right;

    // same platforms and bridges as the savage arena, so reuse its shapes
    public static ArenaBoundsCustom Build(bool left, bool right) => (left, right) switch
    {
        (false, false) => Savage.P10SPandaemonium.P10SPandaemonium.GetDefaultArena(),
        (true, false) => Savage.P10SPandaemonium.P10SPandaemonium.GetArenaL(),
        (false, true) => Savage.P10SPandaemonium.P10SPandaemonium.GetArenaR(),
        _ => Savage.P10SPandaemonium.P10SPandaemonium.GetArenaLR()
    };

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is not (2 or 3) || state is not (0x00020001 or 0x00080004))
        {
            return;
        }

        if (index == 2)
        {
            _right = state == 0x00020001;
        }
        else
        {
            _left = state == 0x00020001;
        }

        Arena.Bounds = Build(_left, _right);
    }
}

sealed class P10NPandaemoniumStates : StateMachineBuilder
{
    public P10NPandaemoniumStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<EntanglingWebPoint>()
            .ActivateOnEnter<EntanglingWebPlayer>()
            .ActivateOnEnter<Bury>()
            .ActivateOnEnter<Imprisonment>()
            .ActivateOnEnter<Cannonspawn>()
            .ActivateOnEnter<PandaemoniacRay>()
            .ActivateOnEnter<Touchdown>()
            .ActivateOnEnter<HarrowingHell>()
            .ActivateOnEnter<HarrowingHellKnockback>()
            .ActivateOnEnter<PandaemoniacMeltdown>()
            .ActivateOnEnter<SoulGrasp>()
            .ActivateOnEnter<Ultima>()
            .ActivateOnEnter<PartedPlumes>()
            .ActivateOnEnter<PartedPlumesVoidzone>()
            .ActivateOnEnter<WickedStep>()
            .ActivateOnEnter<Silkspit>()
            .ActivateOnEnter<WebLines>()
            .ActivateOnEnter<Platforms>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 938, NameID = 12354)]
public sealed class P10NPandaemonium(WorldState ws, Actor primary) : BossModule(ws, primary, new(100, 92.5f), Platforms.Build(false, false));

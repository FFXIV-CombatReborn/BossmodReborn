namespace BossMod.Heavensward.Trial.T01Ravana;

public enum OID : uint
{
    Boss = 0xEB4, // R3.500
    MoonGana = 0xEB6, // R1.000
    SpiritGana = 0xEB8, // R0.600
    RavanasWill = 0xEBA, // R1.000
    Chandrahas = 0xEBC, // R0.700
    IronGate = 0x10A1, // R7.000
    HelperA = 0x1201, // R3.500
    HelperB = 0x1335, // R3.500
    Helper = 0x13D2, // R0.500
    FireFloorCross = 0x1E9991 // R0.500, EventObj; clears the burning Slaughter floor
}

public enum AID : uint
{
    AutoAttack = 5093, // Boss->player, no cast, single-target
    DragonflyAvatar = 3712, // Boss->self, no cast, single-target
    ScorpionAvatar = 3713, // Boss->self, no cast, single-target
    BeetleAvatar = 3714, // Boss->self, no cast, single-target
    BlindingBlade = 3715, // Boss->self, no cast, range 7 ~90-degree cone
    TheSeeingTail = 3716, // Boss->self, 1.2s cast, single-target
    TheSeeingWing = 3717, // Boss->self, 1.2s cast, single-target
    Revengeance = 3718, // Helper->self, no cast, single-target
    PreludeToSlaughterCast = 3719, // Boss->self, 14.7s cast, range 15 circle
    PreludeToSlaughterVisual = 3720, // Boss->self, 2.7s cast, single-target
    PreludeToSlaughterRect = 3721, // Helper->self, no cast, range 40 width 8 rect
    PreludeToSlaughterCircle = 3722, // Boss->self, 2.7s cast, range 6-20 donut
    SlaughterCast = 3723, // Boss->self, 15.7s cast, range 40 270-degree cone
    SlaughterVisual = 3724, // Boss->self, 2.7s cast, single-target
    SlaughterRect = 3725, // Helper->self, 3.7s cast, range 44 width 8 rect
    SlaughterCircle = 3726, // HelperA->self, no cast, range 12 circle
    Tapasya = 3727, // Boss->self, no cast, range 9 ~120-degree cone
    TapasyaFollowUp = 3728, // Helper->self, no cast, range 12 ~120-degree cone
    AtmaLinga = 3729, // Boss->self, no cast, single-target
    FallingLaughter = 3730, // MoonGana/SpiritGana->self, 9.7s cast, single-target
    BloodyFuller = 3731, // Boss->self, 4.7s cast, range 100 circle
    ChandrahasSpawn = 3732, // Chandrahas->self, no cast, single-target
    LaughingMoon = 3734, // HelperA->self, no cast, raidwide
    ChandrahasFinale = 3735, // HelperB->self, no cast, raidwide
    TheRoseOfConviction = 3736, // Boss->self, no cast, single-target
    TheRoseOfConquest = 3737, // RavanasWill->self, no cast, range 6 circle
    PillarsOfHeaven = 3738, // Boss->self, 2.7s cast, range 40 circle
    Surpanakha = 3739, // Boss->self, no cast, range 40 ~130-degree cone
    TheRoseOfHate = 3740, // Boss->self, 2.7s cast, range 40 width 8 rect
    SwiftSlaughter = 3741, // Boss->self, 16.7s cast, single-target
    SwiftSlaughterDash = 3742, // Boss/HelperA->location, no cast, range ~20 width 6 rect
    SwiftSlaughterVisual = 4769, // Boss->self, 2.7s cast, range 20
    SwiftSlaughterAOE = 4770, // Boss->self, 3.7s cast, range 15 circle
    BladesOfCarnageAndLiberation = 4986, // Boss->self, no cast, single-target, visual
    FireAdd = 5015, // MoonGana->player, 0.7s cast, single-target
    BlizzardAdd = 5016, // SpiritGana->player, 0.7s cast, single-target
    SlaughterCross = 5052, // Helper->self, 3.7s cast, range 40 width 8 rect
    PreludeCircleRepeat = 5059, // Helper->self, 2.7s cast, range 6-20 donut
    SlaughterCircleRepeat = 5066 // Helper->self, 2.7s cast, range 6-20 donut
}

public enum IconID : uint
{
    Surpanakha = 41, // player
    Slaughter = 57, // player
    SwiftSlaughter1 = 50, // player
    SwiftSlaughter2 = 51, // player
    SwiftSlaughter3 = 52, // player
    SwiftSlaughter4 = 53 // player
}

public enum TetherID : uint
{
    Will = 17 // RavanasWill->player
}

public enum SID : uint
{
    Invincibility = 325, // Invulnerable to all damage.
    DirectionalParry = 680 // Parry rate is increased for all attacks from a certain direction.
}

sealed class PreludeToSlaughterCast(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PreludeToSlaughterCast, 15f);
sealed class PreludeToSlaughterCircle(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.PreludeToSlaughterCircle, (uint)AID.PreludeCircleRepeat, (uint)AID.SlaughterCircleRepeat], new AOEShapeDonut(6f, 20f));

sealed class PreludeToSlaughterRect(BossModule module) : Components.GenericAOEs(module, (uint)AID.PreludeToSlaughterRect)
{
    private static readonly AOEShapeRect _shape = new(40f, 4f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.PreludeToSlaughterVisual)
        {
            return;
        }

        var helpers = Module.Enemies((uint)OID.Helper);
        var center = Arena.Center;
        var activation = Module.CastFinishAt(spell, 1.2d);
        for (var i = 0; i < helpers.Count; ++i)
        {
            var h = helpers[i];
            if ((h.Position - center).LengthSq() > 225f)
            {
                _aoes.Add(new(_shape, h.Position, h.Rotation, activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.Clear();
        }
    }
}

sealed class SlaughterRect(BossModule module) : Components.GenericAOEs(module, (uint)AID.SlaughterRect)
{
    private static readonly AOEShapeRect _shape = new(44f, 4f);
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _burnEnd;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        if (_burnEnd != default && WorldState.CurrentTime > _burnEnd)
        {
            _aoes.Clear();
            _burnEnd = default;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.Add(new(_shape, caster.Position, spell.Rotation, Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        ++NumCasts;
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        for (var i = 0; i < aoes.Length; ++i)
        {
            aoes[i].Activation = default;
        }

        _burnEnd = WorldState.FutureTime(10d);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.FireFloorCross && state == 0x00010002u)
        {
            _aoes.Clear();
            _burnEnd = default;
        }
    }
}

sealed class SlaughterCross(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SlaughterCross, new AOEShapeRect(40f, 4f));
sealed class SlaughterCast(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SlaughterCast, new AOEShapeCone(40f, 135f.Degrees()));
sealed class TheRoseOfHate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheRoseOfHate, new AOEShapeRect(40f, 4f));
sealed class BloodyFuller(BossModule module) : Components.RaidwideCast(module, (uint)AID.BloodyFuller);
sealed class PillarsOfHeaven(BossModule module) : Components.RaidwideCast(module, (uint)AID.PillarsOfHeaven);

sealed class PillarsOfHeavenKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.PillarsOfHeaven, 20f)
{
    private static readonly Angle GateHalfWidth = 20f.Degrees();
    private readonly List<WPos> _openGates = [];

    public override void Update()
    {
        var gates = Module.Enemies((uint)OID.IronGate);
        for (var i = 0; i < gates.Count; ++i)
        {
            var g = gates[i];
            if (g.IsDead && !_openGates.Contains(g.Position))
            {
                _openGates.Add(g.Position);
            }
        }
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        var center = Arena.Center;
        if ((pos - center).LengthSq() <= 19.5f * 19.5f)
        {
            return false;
        }

        for (var i = 0; i < _openGates.Count; ++i)
        {
            if (pos.InCone(center, Angle.FromDirection(_openGates[i] - center), GateHalfWidth))
            {
                return true;
            }
        }
        return false;
    }
}

sealed class SwiftSlaughter(BossModule module) : Components.CastHint(module, (uint)AID.SwiftSlaughter, "Spread for charges, then go in, then out", true);

sealed class SwiftSlaughterCharges(BossModule module) : Components.GenericAOEs(module, (uint)AID.SwiftSlaughterDash)
{
    private const float Length = 20f;
    private const float HalfWidth = 3f;
    private static readonly AOEShapeRect _shape = new(Length, HalfWidth);
    private readonly List<(Actor Target, DateTime Activation, int Order)> _charges = [];
    private readonly List<AOEInstance> _aoes = [];

    private AOEInstance Charge((Actor Target, DateTime Activation, int Order) c)
        => new(_shape, Arena.Center, Angle.FromDirection(c.Target.Position - Arena.Center), c.Activation);

    private int IndexOf(Actor actor)
    {
        for (var i = 0; i < _charges.Count; ++i)
        {
            if (_charges[i].Target == actor)
            {
                return i;
            }
        }
        return -1;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        for (var i = 0; i < _charges.Count; ++i)
        {
            var c = _charges[i];
            if (c.Target != actor)
            {
                _aoes.Add(Charge(c));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        var own = IndexOf(actor);
        if (own < 0)
        {
            return;
        }

        var charge = Charge(_charges[own]);
        var hitsOthers = false;
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p != actor && charge.Check(p.Position))
            {
                hitsOthers = true;
                break;
            }
        }
        hints.Add($"Charge #{_charges[own].Order}: go to the edge, away from the raid!", hitsOthers);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var own = IndexOf(actor);
        if (own < 0)
        {
            return;
        }

        var center = Arena.Center;
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p == actor)
            {
                continue;
            }

            var off = p.Position - center;
            var dist = MathF.Max(off.Length(), HalfWidth + 0.5f);
            hints.AddForbiddenZone(new SDCone(center, Length, Angle.FromDirection(off), MathF.Asin((HalfWidth + 0.5f) / dist).Radians()), _charges[own].Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (IndexOf(pc) >= 0)
        {
            Arena.AddRect(Arena.Center, (pc.Position - Arena.Center).Normalized(), Length, default, HalfWidth, Colors.Danger);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID is >= (uint)IconID.SwiftSlaughter1 and <= (uint)IconID.SwiftSlaughter4)
        {
            var order = (int)(iconID - (uint)IconID.SwiftSlaughter1) + 1;
            for (var i = 0; i < _charges.Count; ++i)
            {
                if (_charges[i].Order == order)
                {
                    return;
                }
            }
            _charges.Add((actor, WorldState.FutureTime(13.2d), order));
            _charges.Sort(static (a, b) => a.Order.CompareTo(b.Order));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && _charges.Count != 0)
        {
            _charges.RemoveAt(0);
            ++NumCasts;
        }
    }
}

sealed class SwiftSlaughterAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SwiftSlaughterAOE, 15f);

sealed class BladesOfCarnageCombo(BossModule module) : Components.CastCounter(module, (uint)AID.BladesOfCarnageAndLiberation)
{
    private DateTime _hintUntil;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (WorldState.CurrentTime < _hintUntil)
        {
            hints.Add("Out → star → cross → stack center");
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _hintUntil = WorldState.FutureTime(12d);
        }
    }
}

sealed class FallingLaughter(BossModule module) : Components.CastInterruptHint(module, (uint)AID.FallingLaughter, hintExtra: "add", showNameInHint: true);

sealed class RavanaSeeing(BossModule module) : Components.DirectionalParry(module, [(uint)OID.Boss])
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var sides = spell.Action.ID switch
        {
            (uint)AID.TheSeeingTail => Side.Front | Side.Back,
            (uint)AID.TheSeeingWing => Side.Left | Side.Right,
            _ => Side.None
        };
        if (sides != Side.None)
        {
            PredictParrySide(caster.InstanceID, sides);
        }
    }
}

sealed class SlaughterCircle(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Slaughter, (uint)AID.SlaughterCircle, 12f, 7.3d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == SpreadAction)
        {
            Spreads.Clear();
        }
    }
}

sealed class Surpanakha(BossModule module) : Components.GenericBaitAway(module, (uint)AID.Surpanakha, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeCone _shape = new(40f, 65f.Degrees());

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.Surpanakha)
        {
            return;
        }

        NumCasts = 0;
        CurrentBaits.Clear();
        CurrentBaits.Add(new(Module.PrimaryActor, actor, _shape, WorldState.FutureTime(8.1d)));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Surpanakha:
                ++NumCasts;
                var next = WorldState.FutureTime(NumCasts == 3 ? 14.4d : 2.2d);
                var baits = CollectionsMarshal.AsSpan(CurrentBaits);
                for (var i = 0; i < baits.Length; ++i)
                {
                    baits[i].Activation = next;
                }

                break;
            case (uint)AID.DragonflyAvatar:
            case (uint)AID.ScorpionAvatar:
            case (uint)AID.BeetleAvatar:
                CurrentBaits.Clear();
                break;
        }
    }
}

sealed class Tapasya(BossModule module) : Components.GenericAOEs(module, (uint)AID.TapasyaFollowUp)
{
    private static readonly AOEShapeCone _shape = new(12f, 60f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Tapasya)
        {
            _aoe = [new(_shape, caster.Position, caster.Rotation, WorldState.FutureTime(2.6d))];
        }
        else if (spell.Action.ID == WatchedAction && ++NumCasts % 2 == 0)
        {
            _aoe = [];
        }
    }
}

sealed class TheRoseOfConquest(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCircle(6f), (uint)TetherID.Will, (uint)AID.TheRoseOfConquest, centerAtTarget: true)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            for (var i = CurrentBaits.Count - 1; i >= 0; --i)
            {
                if (CurrentBaits[i].Source == caster)
                {
                    CurrentBaits.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        for (var i = CurrentBaits.Count - 1; i >= 0; --i)
        {
            if (CurrentBaits[i].Source.IsDead)
            {
                CurrentBaits.RemoveAt(i);
            }
        }
        base.Update();
    }
}

sealed class TheRoseOfConquestOrbs(BossModule module) : Components.GenericAOEs(module, (uint)AID.TheRoseOfConquest)
{
    private static readonly AOEShapeCircle _shape = new(6f);
    private readonly Dictionary<Actor, ulong> _orbs = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        foreach (var o in _orbs.Keys)
        {
            if (!o.IsDead)
            {
                _aoes.Add(new(_shape, o.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var (o, targetID) in _orbs)
        {
            if (o.IsDead)
            {
                continue;
            }

            var dir = WorldState.Actors.Find(targetID) is Actor t && t.Position != o.Position ? (t.Position - o.Position).Normalized() : default;
            hints.AddForbiddenZone(new SDCapsule(o.Position, dir, 6f, 7f));
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Will)
        {
            _orbs[source] = tether.Target;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _orbs.Remove(caster);
        }
    }
}

sealed class BlindingBlade(BossModule module) : Components.Cleave(module, (uint)AID.BlindingBlade, new AOEShapeCone(10.5f, 45f.Degrees()))
{
    private bool _active = true;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BlindingBlade:
            case (uint)AID.BloodyFuller:
            case (uint)AID.ScorpionAvatar:
            case (uint)AID.BeetleAvatar:
                _active = false;
                break;
            case (uint)AID.DragonflyAvatar:
            case (uint)AID.Tapasya:
                _active = true;
                break;
        }
        base.OnEventCast(caster, spell);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_active)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_active)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_active)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class RavanaAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.MoonGana, (uint)OID.SpiritGana, (uint)OID.Chandrahas, (uint)OID.IronGate, (uint)OID.RavanasWill], 1)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        hints.PrioritizeTargetsByOID((uint)OID.RavanasWill, 3);
        PrioritizeCasting(hints, (uint)OID.MoonGana);
        PrioritizeCasting(hints, (uint)OID.SpiritGana);
    }

    private void PrioritizeCasting(AIHints hints, uint oid)
    {
        var ganas = Module.Enemies(oid);
        for (var i = 0; i < ganas.Count; ++i)
        {
            var g = ganas[i];
            if (g.IsTargetable && !g.IsDead && g.CastInfo != null)
            {
                hints.SetPriority(g, 2);
            }
        }
    }
}

sealed class T01RavanaStates : StateMachineBuilder
{
    public T01RavanaStates(BossModule module) : base(module)
    {
        DeathPhase(default, SinglePhase)
            .ActivateOnEnter<PreludeToSlaughterCast>()
            .ActivateOnEnter<PreludeToSlaughterCircle>()
            .ActivateOnEnter<PreludeToSlaughterRect>()
            .ActivateOnEnter<SlaughterRect>()
            .ActivateOnEnter<SlaughterCross>()
            .ActivateOnEnter<TheRoseOfHate>()
            .ActivateOnEnter<BloodyFuller>()
            .ActivateOnEnter<PillarsOfHeaven>()
            .ActivateOnEnter<PillarsOfHeavenKnockback>()
            .ActivateOnEnter<SwiftSlaughter>()
            .ActivateOnEnter<SwiftSlaughterCharges>()
            .ActivateOnEnter<SlaughterCast>()
            .ActivateOnEnter<SlaughterCircle>()
            .ActivateOnEnter<RavanaSeeing>()
            .ActivateOnEnter<Surpanakha>()
            .ActivateOnEnter<Tapasya>()
            .ActivateOnEnter<SwiftSlaughterAOE>()
            .ActivateOnEnter<BladesOfCarnageCombo>()
            .ActivateOnEnter<FallingLaughter>()
            .ActivateOnEnter<TheRoseOfConquest>()
            .ActivateOnEnter<TheRoseOfConquestOrbs>()
            .ActivateOnEnter<BlindingBlade>()
            .ActivateOnEnter<RavanaAdds>();
    }

    private void SinglePhase(uint id)
    {
        WaitForCast(id, (uint)AID.PreludeToSlaughterCast, 100f, "Prelude to Slaughter");
        Targetable(id + 0x10u, false, 14.9f, "Disappear");
        Targetable(id + 0x20u, true, 16.5f, "Reappear");
        Targetable(id + 0x30u, false, 20.4f, "Disappear");
        Targetable(id + 0x40u, true, 15.5f, "Reappear");
        WaitForCast(id + 0x50u, (uint)AID.BloodyFuller, 90f, "Bloody Fuller");
        Targetable(id + 0x60u, false, 6.7f, "Disappear");
        Targetable(id + 0x70u, true, 13.3f, "Reappear");
        SimpleState(id + 0xFF0000u, 10000f, "???");
    }

    private void WaitForCast(uint id, uint aid, float expected, string name)
        => Condition(id, expected, () => Module.PrimaryActor.CastInfo?.Action.ID == aid, name, 300f);
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 86, NameID = 3660)]
public sealed class T01Ravana(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var h = hints.PotentialTargets[i];
            if (h.Actor.FindStatus((uint)SID.Invincibility) != null)
            {
                h.Priority = AIHints.Enemy.PriorityInvincible;
            }
        }
    }
}

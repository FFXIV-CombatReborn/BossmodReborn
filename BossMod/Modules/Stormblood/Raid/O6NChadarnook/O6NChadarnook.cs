namespace BossMod.Stormblood.Raid.O6NChadarnook;

public enum OID : uint
{
    Boss = 0x21D1, // R3.800, Demon Chadarnook
    Goddess = 0x21D0, // R3.600, untargetable portrait
    Haunt = 0x21D2, // R3.800, clone
    Helper = 0x18D6, // R0.500, portrayals and casts
    Easterly = 0x210D, // R1.000, wind orbs
    Canvas = 0x1EA1A1,
}

public enum AID : uint
{
    BlackPaint = 20304, // duty action, paints a canvas
    Snort = 10270, // duty action while mounted on the wind painting
    AutoAttack = 10237, // Boss->player, no cast, single-target
    GoddessAuto = 10239, // Goddess->player, no cast, single-target
    DemonicHowl = 10284, // Boss->self, 3.0s cast, range 60 circle
    DemonicShear = 10282, // Boss->player, 3.0s cast, single-target
    Possession = 10243, // Boss->location, 10.0s cast, single-target
    HauntPossession = 10245, // Haunt->location, 10.0s cast, single-target
    Release = 10244, // Boss->location, 3.0s cast, single-target
    HauntRelease = 10249, // Haunt->location, 3.0s cast, single-target
    FlashFire = 10251, // Helper->self, no cast, range 100 circle
    Earthquake = 10257, // Helper->self, no cast, range 60 circle
    DemonicStone = 10311, // Helper->location, 5.0s cast, range 3 circle
    DemonicWave = 10287, // Boss->self, 5.0s cast, single-target
    DemonicWaveHit = 10289, // Helper->self, no cast, range 60 circle, knockback
    DemonicSpout1 = 10293, // Helper->location, 3.0s cast, range 4 circle
    DemonicSpout2 = 10295, // Helper->location, 3.0s cast, range 4 circle
    Featherlance = 10984, // Easterly->self, 1.0s cast, range 8 circle
    DemonicPain = 10987, // Boss->self, 6.0s cast, single-target, proximity tether
    FlashGale = 10306, // Helper->player, no cast, range 6 circle
    Downpour = 10269, // Waterfall->player, no cast, single-target
    GoddessPortrait = 10944, // Goddess->self, no cast, single-target
    PossessionVisual = 10242, // Boss->self, no cast, single-target
    DemonicStoneVisual = 10310, // Boss->self, no cast, single-target
    DemonicStoneRepeat = 10312, // Helper->location, no cast, range 3 circle
    DemonicSpoutVisual = 10291, // Boss->self, no cast, single-target
    DemonicTyphoon = 10301, // Boss->self, no cast, single-target
    DullPain = 10982, // Helper->player, no cast, range 2 circle
    FlashGaleVisual = 10305, // Boss->self, no cast, single-target
    HauntVisual = 11068, // Haunt->self, no cast, single-target
    Materialize = 10285, // Boss->self, 5.0s cast, single-target
    HauntWeaponskill = 10939, // Haunt->self, no cast, single-target
}

public enum IconID : uint
{
    FlashGale = 62, // stack, resolves about 6.3s later
    DemonicStone = 1
}

enum Element { Fire, Earth, Water, Wind }

sealed class DemonicHowl(BossModule module) : Components.RaidwideCast(module, (uint)AID.DemonicHowl);
sealed class DemonicShear(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DemonicShear);
sealed class DemonicStone(BossModule module) : Components.StandardChasingAOEs(module, 3f, (uint)AID.DemonicStone, (uint)AID.DemonicStoneRepeat, 5f, 1.05d, 5, true, (uint)IconID.DemonicStone, 8.1d);
sealed class DemonicSpout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DemonicSpout1, 4);
sealed class DemonicSpoutSecond(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DemonicSpout2, 4);
sealed class FlashGale(BossModule module) : Components.StackWithIcon(module, (uint)IconID.FlashGale, (uint)AID.FlashGale, 6, 6.3f);

sealed class DemonicPain(BossModule module) : Components.CastHint(module, (uint)AID.DemonicPain, "Away from boss")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Module.PrimaryActor.CastInfo?.Action.ID != (uint)AID.DemonicPain)
        {
            return;
        }

        var boss = Module.PrimaryActor.Position;
        hints.GoalZones.Add(p => (p - boss).LengthSq() > 225f ? 5f : 0f); // 15 yalms
    }
}

sealed class Easterlies(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(8f);
    private readonly Dictionary<ulong, DateTime> _activation = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var riskyBefore = WorldState.FutureTime(4d);
        foreach (var (id, activation) in _activation)
        {
            if (WorldState.Actors.Find(id) is Actor orb)
            {
                _aoes.Add(new(Shape, orb.Position, activation: activation, risky: activation < riskyBefore));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Easterly)
        {
            _activation[actor.InstanceID] = WorldState.FutureTime(14.8f);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Featherlance)
        {
            _activation.Remove(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _activation.Remove(actor.InstanceID);

}

sealed class Paintings(BossModule module) : BossComponent(module)
{
    private const uint EarthMount = 157;
    private const uint WindMount = 155;

    private static readonly (Element Element, WPos Painting, WPos Canvas)[] Spots =
    [
        (Element.Fire, new(16, 8.5f), new(7.5f, 7)),
        (Element.Water, new(-16, -8.5f), new(-11.4f, -3.7f)),
        (Element.Earth, new(16, -8.5f), new(8.5f, -9.7f)),
        (Element.Wind, new(-16, 8.5f), new(-7.5f, 5)),
    ];

    private readonly List<Element> _needed = [];
    private readonly HashSet<Element> _brushed = [];
    private readonly Dictionary<ulong, WPos> _orbSpawn = [];
    private bool _quakeDone;

    private static Element? FromPos(WPos pos)
    {
        var best = float.MaxValue;
        Element? element = null;
        foreach (var spot in Spots)
        {
            var dist = (spot.Painting - pos).LengthSq();
            if (dist < best)
            {
                best = dist;
                element = spot.Element;
            }
        }
        return best < 25 ? element : null; // 5 yalms
    }

    private void Need(WPos pos)
    {
        if (FromPos(pos) is not Element element || _needed.Contains(element))
        {
            return;
        }

        _needed.Add(element);
        if (element == Element.Earth)
        {
            _quakeDone = false;
        }
    }

    private void Done(Element element)
    {
        _needed.Remove(element);
        _brushed.Remove(element);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.Possession) or ((uint)AID.HauntPossession))
        {
            Need(spell.LocXZ);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FlashFire)
        {
            Done(Element.Fire);
        }
        else if (spell.Action.ID == (uint)AID.Earthquake)
        {
            _quakeDone = true;
            Done(Element.Earth);
        }
        else if (spell.Action.ID == (uint)AID.DemonicWaveHit)
        {
            Done(Element.Water);
        }
        else if (spell.Action.ID == (uint)AID.Featherlance)
        {
            Done(Element.Wind);
        }
        else if (spell.Action.ID is ((uint)AID.Release) or ((uint)AID.HauntRelease))
        {
            if (FromPos(caster.Position) is Element element)
            {
                Done(element);
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Easterly)
        {
            _orbSpawn[actor.InstanceID] = actor.Position;
        }
    }

    public override void OnActorDestroyed(Actor actor) => _orbSpawn.Remove(actor.InstanceID);

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.Canvas)
        {
            return;
        }

        foreach (var spot in Spots)
        {
            if ((actor.Position - spot.Canvas).LengthSq() < 9)
            {
                _brushed.Add(spot.Element);
            }
        }
    }

    private bool AllyOnWindMount(Actor player)
    {
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p != player && p.MountId == WindMount)
            {
                return true;
            }
        }
        return false;
    }

    private bool Open(Element element, Actor player)
    {
        if (!_needed.Contains(element) || _brushed.Contains(element))
        {
            return false;
        }

        return element != Element.Wind || !AllyOnWindMount(player);
    }

    private WPos? NextCanvas(Actor player)
    {
        foreach (var spot in Spots)
        {
            if (Open(spot.Element, player))
            {
                return spot.Canvas;
            }
        }

        return null;
    }

    private List<Actor> Orbs() => Module.Enemies((uint)OID.Easterly);

    private bool Blown(Actor orb) => _orbSpawn.TryGetValue(orb.InstanceID, out var spawn) && (orb.Position - spawn).LengthSq() > 36f;

    private bool AnyOrbNear(WPos p)
    {
        var orbs = Orbs();
        for (var i = 0; i < orbs.Count; ++i)
        {
            if (orbs[i].Position.InCircle(p, 8.5f))
            {
                return true;
            }
        }
        return false;
    }

    private WPos? SafePocket(WPos from)
    {
        var orbs = Orbs();
        var anyBlown = false;
        for (var i = 0; i < orbs.Count; ++i)
        {
            if (Blown(orbs[i]))
            {
                anyBlown = true;
                break;
            }
        }
        if (!anyBlown)
        {
            return null;
        }

        WPos? best = null;
        var bestDist = float.MaxValue;
        for (var x = -12; x <= 12; ++x)
        {
            for (var z = -12; z <= 12; ++z)
            {
                var p = new WPos(x, z);
                if (AnyOrbNear(p))
                {
                    continue;
                }

                var dist = (p - from).LengthSq();
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = p;
                }
            }
        }
        return best;
    }

    private static void Goal(AIHints hints, WPos pos, float radius) => hints.GoalZones.Add(AIHints.GoalSingleTarget(pos, radius, 10f));

    private void WindMounted(Actor actor, AIHints hints)
    {
        if (SafePocket(actor.Position) is WPos pocket)
        {
            hints.WantDismount = true;
            Goal(hints, pocket, 1.5f);
            return;
        }

        Actor? orb = null;
        var bestDist = float.MaxValue;
        var orbs = Orbs();
        for (var i = 0; i < orbs.Count; ++i)
        {
            var o = orbs[i];
            if (Blown(o))
            {
                continue;
            }

            var d = (o.Position - actor.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                orb = o;
            }
        }
        if (orb == null)
        {
            return;
        }

        var towardCenter = new WPos(0, 0) - orb.Position;
        var stand = towardCenter.LengthSq() < 1 ? orb.Position + new WDir(0, -4) : orb.Position + 3 * towardCenter.Normalized();
        Goal(hints, stand, 1.5f);

        var inside = towardCenter.Dot(actor.Position - orb.Position) > 0;
        if (inside && (actor.Position - orb.Position).LengthSq() < 64)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(AID.Snort), actor, ActionQueue.Priority.VeryHigh, facingAngle: actor.AngleTo(orb), forced: true);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.MountId == EarthMount && _quakeDone)
        {
            hints.WantDismount = true;
        }

        if (actor.MountId == WindMount)
        {
            WindMounted(actor, hints);
            return;
        }

        if (_needed.Contains(Element.Water) && _brushed.Contains(Element.Water))
        {
            return;
        }

        if (NextCanvas(actor) is WPos canvas)
        {
            Goal(hints, canvas, 1.5f);
            if ((actor.Position - canvas).LengthSq() <= 25f)
            {
                var paint = ActionID.MakeSpell(AID.BlackPaint);
                var duty = WorldState.Client.DutyActions;
                for (var i = 0; i < duty.Length; ++i)
                {
                    if (duty[i].Action.ID == paint.ID)
                    {
                        paint = duty[i].Action;
                        break;
                    }
                }
                hints.ActionsToExecute.Push(paint, actor, ActionQueue.Priority.VeryHigh, forced: true);
            }
            return;
        }

        if (AllyOnWindMount(actor) && _needed.Contains(Element.Wind) && SafePocket(actor.Position) is WPos pocket)
        {
            Goal(hints, pocket, 1.5f);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.MountId == EarthMount && _quakeDone)
        {
            hints.Add("Dismount");
        }
        else if (actor.MountId == WindMount)
        {
            hints.Add(SafePocket(actor.Position) != null ? "Dismount" : "Snort");
        }
        else if (NextCanvas(actor) is WPos canvas)
        {
            hints.Add((actor.Position - canvas).LengthSq() < 9 ? "Use the brush" : "Canvas");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var spot in Spots)
        {
            if (Open(spot.Element, pc))
            {
                Arena.ZoneCircleOutline(spot.Canvas, 1.5f, Colors.Safe);
            }
        }

        if ((pc.MountId == WindMount || AllyOnWindMount(pc) && _needed.Contains(Element.Wind)) && SafePocket(pc.Position) is WPos pocket)
        {
            Arena.ZoneCircle(pocket, 1.5f, Colors.SafeFromAOE);
            Arena.ZoneCircleOutline(pocket, 1.5f, Colors.Safe);
        }
    }
}

sealed class BoulderShadow(BossModule module) : Components.GenericLineOfSightAOE(module, (uint)AID.DemonicWave, 60, true)
{
    private static readonly WPos Painting = new(-16, -8.5f);
    private static readonly WPos Boulder = new(-11.37f, -3.68f);
    private const float Radius = 1.0f;
    private bool _water;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if ((spell.Action.ID == (uint)AID.Possession || spell.Action.ID == (uint)AID.HauntPossession) && (spell.LocXZ - Painting).LengthSq() < 25)
        {
            _water = true;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (_water && actor.OID == (uint)OID.Canvas && (actor.Position - Boulder).LengthSq() < 9)
        {
            Modify(Painting, [(Boulder, Radius)]);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DemonicWaveHit || spell.Action.ID == (uint)AID.Release && (caster.Position - Painting).LengthSq() < 25 || spell.Action.ID == (uint)AID.HauntRelease && (caster.Position - Painting).LengthSq() < 25)
        {
            _water = false;
            Modify(null, []);
        }
    }
}

sealed class O6NChadarnookStates : StateMachineBuilder
{
    public O6NChadarnookStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DemonicHowl>()
            .ActivateOnEnter<DemonicShear>()
            .ActivateOnEnter<DemonicStone>()
            .ActivateOnEnter<DemonicSpout>()
            .ActivateOnEnter<DemonicSpoutSecond>()
            .ActivateOnEnter<FlashGale>()
            .ActivateOnEnter<DemonicPain>()
            .ActivateOnEnter<Easterlies>()
            .ActivateOnEnter<Paintings>()
            .ActivateOnEnter<BoulderShadow>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 287, NameID = 7097)]
public sealed class O6NChadarnook(WorldState ws, Actor primary) : BossModule(ws, primary, new(0, 0), new ArenaBoundsRect(23, 15));

namespace BossMod.Stormblood.Raid.O7NGuardian;

public enum OID : uint
{
    Boss = 0x20CB, // R4.200
    Helper = 0x18D6, // R0.500
    EventHelper = 0x233C, // R0.500
    Missile = 0x20CD, // R1.300
    Tentacle = 0x20D0, // R7.200
    Ultros = 0x20CF, // R5.100
    Bibliognost = 0x20BA, // R1.500
    AirForce = 0x20CC, // R3.500
    DemonPad = 0x1EA8D2, // R0.500, paired with 0x1EA8D4
    ChakraPad = 0x1EA92A, // R0.500
    Bomb = 0x1EA8CF, // R0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/Ultros/AirForce->player, no cast, single-target
    Load = 10076, // Boss->self, 5.0s cast, single-target
    DiffractiveLaser = 10081, // Boss->self, 2.0s cast, range 10 circle
    MissileSimulation = 10084, // Boss->self, 3.0s cast, single-target
    MissileLaunch = 10758, // Missile->self, no cast, single-target
    DiffractivePlasma = 10094, // Boss->self, 4.0s cast, range 60 circle
    Explosion = 10085, // Missile->self, no cast, range 3 circle
    Shockwave = 10086, // Boss->self, 2.0s cast, range 60 circle, knockback 20
    Ink = 10077, // Helper->location, 3.0s cast, range 8 circle
    TentacleSimulation = 10078, // Boss->self, 3.0s cast, single-target
    Tentacle = 10079, // Tentacle->self, 3.0s cast, range 8 circle
    Wallop = 10080, // Tentacle->self, 3.0s cast, range 50+R width 10 rect
    RunProgram = 10095, // Boss->self, 4.0s cast, single-target
    ChainCannonStart = 10551, // Boss->self, no cast, single-target
    ChainCannon = 10096, // Boss->location, no cast, range 8 circle
    MainCannon = 10097, // Boss->location, 3.0s cast, range 60 circle, proximity
    ChainCannonEnd = 10552, // Boss->self, no cast, single-target
    DemonSimulation = 10066, // Boss->self, 15.0s cast, single-target
    BibliognostAuto = 10433, // Bibliognost->player, no cast, single-target
    BombDeployment = 10082, // Boss->self, 3.0s cast, single-target
    InterdimensionalExplosion = 10083, // Helper->self, no cast, range 50 circle
    BombCheck = 10721, // Helper->player, no cast, single-target
    MagitekRay = 10091, // Boss->self, 3.0s cast, range 40+R width 6 rect
    SuperChakraBurst = 10089, // Helper->self, no cast, range 60 circle
    ChakraBurst = 10090, // Helper->self, no cast, range 3 circle
    Prey = 10093, // Boss->player, no cast, single-target
    ArmAndHammer = 10092, // Boss->player, 4.0s cast, single-target
    DiffractiveLaserAirForce = 10047, // AirForce->self, 3.0s cast, range 60+R 90-degree cone
    AuraCannon = 10087, // Dadaluma->self, 3.0s cast, range 60+R width 10 rect
    DeepDarkness = 10687, // Bibliotaph->self, 4.0s cast, range 82 circle
    MagicBurst = 10688, // Bibliotaph->self, 4.0s cast, range 15 circle
}

public enum IconID : uint
{
    Prey = 30, // player
}

sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, 10);
sealed class DiffractivePlasma(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiffractivePlasma);
sealed class Ink(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ink, 8);
sealed class TentacleAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tentacle, 8);
sealed class Wallop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wallop, new AOEShapeRect(57.2f, 5));
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, new AOEShapeRect(44.2f, 3));
sealed class AirForceLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaserAirForce, new AOEShapeCone(63.5f, 45.Degrees()));
sealed class ArmAndHammer(BossModule module) : Components.SingleTargetCast(module, (uint)AID.ArmAndHammer);
sealed class AuraCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuraCannon, new AOEShapeRect(62.7f, 5f));
sealed class DeepDarkness(BossModule module) : Components.RaidwideCast(module, (uint)AID.DeepDarkness);
sealed class MagicBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagicBurst, 15f);
sealed class Shockwave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Shockwave, 20, shape: new AOEShapeCircle(60));

sealed class Missiles(BossModule module) : Components.GenericAOEs(module, (uint)AID.Explosion)
{
    private static readonly AOEShapeCircle Body = new(3f);
    private static readonly AOEShapeRect Lane = new(40f, 3f, 3f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var missiles = Module.Enemies((uint)OID.Missile);
        var now = WorldState.CurrentTime;
        for (var i = 0; i < missiles.Count; ++i)
        {
            var missile = missiles[i];
            if (missile.IsDead)
            {
                continue;
            }

            _aoes.Add(new(Body, missile.Position, activation: now));
            _aoes.Add(new(Lane, missile.Position, missile.Rotation, now));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }
}

sealed class ChainCannon(BossModule module) : Components.GenericAOEs(module, (uint)AID.ChainCannon)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCircle Shape = new(8);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChainCannon)
        {
            _aoes.Add(new(Shape, spell.TargetXZ, activation: WorldState.FutureTime(2.5f)));
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].Activation <= now)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class MainCannon(BossModule module) : Components.ProximityAOEs(module, (uint)AID.MainCannon, 18);

sealed class PreyMarker(BossModule module) : BossComponent(module)
{
    private DateTime _until;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Prey && actor == Raid.Player())
        {
            _until = WorldState.FutureTime(5.2f);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Prey)
        {
            _until = default;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_until > WorldState.CurrentTime)
        {
            hints.Add("Prey. Incoming damage and dot.");
        }
    }
}

class SoakPads(BossModule module, uint oid, int need, string hint) : BossComponent(module)
{
    private const float Radius = 3f;
    private readonly List<Actor> _pads = [];

    private int CountInside(WPos pos, Actor? exclude)
    {
        var party = Raid.WithoutSlot();
        var count = 0;
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (p != exclude && !p.IsDead && p.Position.InCircle(pos, Radius))
            {
                ++count;
            }
        }
        return count;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var pads = Pads();
        if (pads.Count == 0)
        {
            return;
        }

        for (var i = 0; i < pads.Count; ++i)
        {
            if (actor.Position.InCircle(pads[i].Position, Radius))
            {
                return;
            }
        }
        hints.Add(hint);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var pads = Pads();
        for (var i = 0; i < pads.Count; ++i)
        {
            var pad = pads[i];
            if (!actor.Position.InCircle(pad.Position, Radius))
            {
                continue;
            }

            if (CountInside(pad.Position, actor) < need)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(pad.Position, Radius, 10f));
                return;
            }
        }

        WPos? best = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i < pads.Count; ++i)
        {
            var pad = pads[i];
            if (CountInside(pad.Position, null) >= need)
            {
                continue;
            }

            var dist = (pad.Position - actor.Position).LengthSq();
            if (dist < bestDist)
            {
                bestDist = dist;
                best = pad.Position;
            }
        }
        if (best is WPos pos)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(pos, Radius, 10f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var pads = Pads();
        for (var i = 0; i < pads.Count; ++i)
        {
            var pos = pads[i].Position;
            Arena.ZoneCircle(pos, Radius, Colors.SafeFromAOE);
            Arena.ZoneCircleOutline(pos, Radius, Colors.Safe);
        }
    }

    private List<Actor> Pads()
    {
        _pads.Clear();
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (!actors[i].IsDead)
            {
                _pads.Add(actors[i]);
            }
        }
        return _pads;
    }
}

sealed class DemonPads(BossModule module) : BossComponent(module)
{
    private readonly List<WPos> _pads = [];
    private const float Radius = 3f;
    private const float SoakerRadius = 1.5f;
    private const int Need = 3;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.DemonPad)
        {
            _pads.Add(actor.Position);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.DemonPad)
        {
            for (var i = _pads.Count - 1; i >= 0; --i)
            {
                if (_pads[i].AlmostEqual(actor.Position, 0.5f))
                {
                    _pads.RemoveAt(i);
                }
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_pads.Count == 0)
        {
            return;
        }

        for (var i = 0; i < _pads.Count; ++i)
        {
            if (actor.Position.InCircle(_pads[i], SoakerRadius))
            {
                return;
            }
        }
        hints.Add("Seal the pad");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_pads.Count == 0)
        {
            return;
        }

        WPos? best = null;
        var bestCount = -1;
        var party = Raid.WithoutSlot();
        for (var i = 0; i < _pads.Count; ++i)
        {
            var pad = _pads[i];
            var count = 0;
            for (var j = 0; j < party.Length; ++j)
            {
                var p = party[j];
                if (p != actor && !p.IsDead && p.Position.InCircle(pad, SoakerRadius))
                {
                    ++count;
                }
            }
            if (count < Need && count > bestCount)
            {
                bestCount = count;
                best = pad;
            }
        }

        if (best is WPos pos)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(pos, SoakerRadius));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _pads.Count; ++i)
        {
            Arena.ZoneCircleOutline(_pads[i], Radius, Colors.Safe, 2f);
        }
    }
}

sealed class ChakraPads(BossModule module) : SoakPads(module, (uint)OID.ChakraPad, 1, "Catch an orb");

sealed class Bombs(BossModule module) : BossComponent(module)
{
    private const float Offset = 2.5f;
    private const float Radius = 2;
    private readonly Dictionary<ulong, float> _brightX = [];

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.Bomb)
        {
            return;
        }

        switch (state)
        {
            case 0x00104000: // E = defuse, W = bomb
                _brightX[actor.InstanceID] = Offset;
                break;
            case 0x01008000: // W = bomb, E = defuse
                _brightX[actor.InstanceID] = -Offset;
                break;
            case 0x00010200:
            case 0x00010002:
                _brightX.Remove(actor.InstanceID);
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor) => _brightX.Remove(actor.InstanceID);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var bombs = Live();
        if (bombs.Count == 0)
        {
            return;
        }

        for (var i = 0; i < bombs.Count; ++i)
        {
            var b = bombs[i];
            if (_brightX.TryGetValue(b.InstanceID, out var x) && actor.Position.InCircle(Wire(b, x), Radius))
            {
                return;
            }
        }
        hints.Add("Defuse the brighter wire");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        WPos? goal = null;
        var goalDist = float.MaxValue;
        var bombs = Live();
        for (var i = 0; i < bombs.Count; ++i)
        {
            var bomb = bombs[i];
            if (_brightX.TryGetValue(bomb.InstanceID, out var x))
            {
                var bright = Wire(bomb, x);
                hints.AddForbiddenZone(new SDCircle(Wire(bomb, -x), Radius));
                var dist = (actor.Position - bright).LengthSq();
                if (dist < goalDist)
                {
                    goalDist = dist;
                    goal = bright;
                }
            }
            else
            {
                hints.AddForbiddenZone(new SDCircle(Wire(bomb, Offset), Radius));
                hints.AddForbiddenZone(new SDCircle(Wire(bomb, -Offset), Radius));
            }
        }
        if (goal is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(spot, 1f, 10f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var bombs = Live();
        for (var i = 0; i < bombs.Count; ++i)
        {
            var bomb = bombs[i];
            if (_brightX.TryGetValue(bomb.InstanceID, out var x))
            {
                Arena.ZoneCircleOutline(Wire(bomb, x), Radius, Colors.Safe);
                Arena.ZoneCircleOutline(Wire(bomb, -x), Radius, Colors.Danger);
            }
            else
            {
                Arena.ZoneCircleOutline(Wire(bomb, Offset), Radius, Colors.Danger);
                Arena.ZoneCircleOutline(Wire(bomb, -Offset), Radius, Colors.Danger);
            }
        }
    }

    private readonly List<Actor> _live = [];

    private List<Actor> Live()
    {
        _live.Clear();
        var bombs = Module.Enemies((uint)OID.Bomb);
        for (var i = 0; i < bombs.Count; ++i)
        {
            if (!bombs[i].IsDead)
            {
                _live.Add(bombs[i]);
            }
        }
        return _live;
    }

    private static WPos Wire(Actor bomb, float x) => bomb.Position + new WDir(x, 0);
}

sealed class O7NGuardianStates : StateMachineBuilder
{
    public O7NGuardianStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<DiffractivePlasma>()
            .ActivateOnEnter<Ink>()
            .ActivateOnEnter<TentacleAOE>()
            .ActivateOnEnter<Wallop>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<AirForceLaser>()
            .ActivateOnEnter<ArmAndHammer>()
            .ActivateOnEnter<AuraCannon>()
            .ActivateOnEnter<DeepDarkness>()
            .ActivateOnEnter<MagicBurst>()
            .ActivateOnEnter<Shockwave>()
            .ActivateOnEnter<Missiles>()
            .ActivateOnEnter<ChainCannon>()
            .ActivateOnEnter<MainCannon>()
            .ActivateOnEnter<PreyMarker>()
            .ActivateOnEnter<DemonPads>()
            .ActivateOnEnter<ChakraPads>()
            .ActivateOnEnter<Bombs>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 288, NameID = 7107)]
public sealed class O7NGuardian(WorldState ws, Actor primary) : BossModule(ws, primary, new(0, 0), new ArenaBoundsSquare(20));

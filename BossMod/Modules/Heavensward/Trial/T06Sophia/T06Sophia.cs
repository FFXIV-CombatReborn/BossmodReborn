namespace BossMod.Heavensward.Trial.T06Sophia;

public enum OID : uint
{
    Boss = 0x178A, // R=5.000
    Barbelo = 0x178B, // R=5.000
    TheSecondDemiurge = 0x178D, // R=0.750
    TheThirdDemiurge = 0x178E, // R=0.750
    TheFirstDemiurge = 0x178F, // R=0.750
    Helper1 = 0x19A, // R=0.500
    Helper2 = 0x1B2, // R=0.500
    ArenaTilt = 0x1EA12C, // R=0.500–2.000 observed
    RingOfPain = 0x1EA199 // R=0.500
}

public enum AID : uint
{
    AutoAttackBoss = 6534, // Boss->player, no cast, single-target
    AutoAttackFirst = 870, // TheFirstDemiurge->player, no cast, single-target
    AutoAttackThird = 871, // TheThirdDemiurge->player, no cast, single-target
    AutoAttackSecond = 872, // TheSecondDemiurge->player, no cast, single-target
    QuasarVisual = 6510, // Boss->self, 2.7s cast, single-target
    QuasarMeteor = 6511, // Helper2->location, 5.2s cast, range 1 circle
    QuasarKnockbackShort = 6512, // Helper1->player, no cast, single-target
    QuasarKnockbackLong = 6513, // Helper1->player, no cast, single-target
    ThunderIII = 6514, // Boss->self, 3.0s cast, range 15+R circle
    AeroIII = 6515, // Boss->self, 3.0s cast, range 5+R circle
    ThunderII = 6516, // Boss->self, 3.0s cast, range 15+R 90.000-degree cone
    DischordantDamnation1 = 6517, // Dischordant Damnation, 40y circle
    DischordantCleansing1 = 6518, // Helper2->player, no cast, single-target
    DischordantDamnation2 = 6519, // Dischordant Damnation, 40y circle
    DischordantCleansing2 = 6520, // Helper2->player, no cast, single-target
    DivineSpark = 6521, // TheSecondDemiurge->self, 4.0s cast, range 50 circle
    CureII = 6522, // Cure II, 2.0s base cast, single-target
    GnosticSpear = 6523, // TheThirdDemiurge->self, 3.0s cast, range 20+R width 4 rect
    RingOfPain = 6524, // TheThirdDemiurge->self, 3.0s cast, range 5 circle
    VerticalKenoma = 6525, // TheFirstDemiurge->self, 2.0s cast, single-target
    HorizontalKenoma = 6526, // TheFirstDemiurge->self, 2.0s cast, single-target
    Revengeance = 6527, // Helper2->player, no cast, single-target
    CloudyHeavens = 6528, // Boss->self, 3.0s cast, range 50+R circle
    ScalesOfWisdomStart = 6529, // Boss->self, no cast, range 60 circle
    LightDew = 6530, // Barbelo->self, 1.0s cast, range 50+R width 18 rect
    BarbeloSeparate = 6531, // Boss->self, no cast, single-target
    BarbeloRejoin = 6532, // Boss->self, no cast, single-target
    Onrush = 6533, // Boss->self, 1.0s cast, range 50+R width 16 rect
    Cintamani = 6535, // Boss->self, no cast, range 45+R circle
    QuasarKnockbackMicro = 6537, // Helper1->player, no cast, single-target
    QuasarTilt = 6732, // Helper2->self, no cast, range 80 circle
    QuasarProximity = 6792, // Helper2->location, 5.0s cast, range 15 circle
    ScalesOfWisdomRaidwide = 6881 // Helper2->self, no cast, range 80+R circle
}

public enum IconID : uint
{
    Pairs1 = 77, // player->self
    Pairs2 = 78 // player->self
}

sealed class ThunderIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderIII, new AOEShapeDonut(5f, 20f));
sealed class AeroIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AeroIII, 10f);
sealed class ThunderII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderII, new AOEShapeCone(20f, 45f.Degrees()));
sealed class QuasarProximity(BossModule module) : Components.SimpleAOEs(module, (uint)AID.QuasarProximity, 15f);
sealed class LightDew(BossModule module) : Components.GenericAOEs(module, (uint)AID.LightDew)
{
    private static readonly AOEShapeRect _shape = new(55f, 9f);
    private AOEInstance[] _aoe = [];
    private DateTime _pending;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        if (_pending != default && _aoe.Length == 0)
        {
            Predict();
        }
    }

    private void Predict()
    {
        var barbelo = Module.Enemies((uint)OID.Barbelo);
        if (barbelo.Count == 0)
        {
            return;
        }

        var b = barbelo[0];
        if (Math.Abs(b.Position.Z - Arena.Center.Z) < 12f)
        {
            return;
        }

        _aoe = [new(_shape, (b.Position - 3.1f * b.Rotation.ToDirection()).Quantized(), b.Rotation, _pending)];
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BarbeloSeparate)
        {
            _pending = WorldState.FutureTime(5.1d);
            Predict();
        }
        else if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoe = [];
            _pending = default;
        }
    }
}

sealed class Onrush(BossModule module) : Components.GenericAOEs(module, (uint)AID.Onrush)
{
    private static readonly AOEShapeRect _shape = new(55f, 8f);
    private AOEInstance[] _aoe = [];
    private bool _armed = true;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        var boss = Module.PrimaryActor;
        if (boss.IsTargetable)
        {
            _armed = true;
            return;
        }
        if (_armed && _aoe.Length == 0 && Math.Abs(boss.Position.X - Arena.Center.X) > 18f)
        {
            _aoe = [new(_shape, (boss.Position - 3f * boss.Rotation.ToDirection()).Quantized(), boss.Rotation, WorldState.FutureTime(3.1d))];
            _armed = false;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoe = [];
            _armed = false;
        }
    }
}
sealed class CloudyHeavens(BossModule module) : Components.RaidwideCast(module, (uint)AID.CloudyHeavens);
sealed class DivineSpark(BossModule module) : Components.CastGaze(module, (uint)AID.DivineSpark);
sealed class CureII(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CureII);
sealed class GnosticSpear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GnosticSpear, new AOEShapeRect(20.75f, 2f));

sealed class RingOfPain(BossModule module) : Components.VoidzoneAtCastTarget(module, 5f, (uint)AID.RingOfPain, GetVoidzones, 1.7d)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var rings = module.Enemies((uint)OID.RingOfPain);
        var count = rings.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (rings[i].EventState != 7)
            {
                res.Add(rings[i]);
            }
        }

        return res;
    }
}

sealed class Demiurges(BossModule module) : Components.DirectionalParry(module, [(uint)OID.TheFirstDemiurge, (uint)OID.TheSecondDemiurge, (uint)OID.TheThirdDemiurge])
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var sides = spell.Action.ID switch
        {
            (uint)AID.VerticalKenoma => Side.Front | Side.Back,
            (uint)AID.HorizontalKenoma => Side.Left | Side.Right,
            _ => Side.None
        };
        if (sides != Side.None)
        {
            PredictParrySide(caster.InstanceID, sides);
        }
    }
}

sealed class Pairs(BossModule module) : BossComponent(module)
{
    private const float _radius = 4f;
    private BitMask _players1;
    private BitMask _players2;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Pairs1 && Raid.FindSlot(actor.InstanceID) is var s1 && s1 >= 0)
        {
            _players1.Set(s1);
        }
        else if (iconID == (uint)IconID.Pairs2 && Raid.FindSlot(actor.InstanceID) is var s2 && s2 >= 0)
        {
            _players2.Set(s2);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DischordantDamnation1 or (uint)AID.DischordantCleansing1 or (uint)AID.DischordantDamnation2 or (uint)AID.DischordantCleansing2)
        {
            _players1 = default;
            _players2 = default;
        }
    }

    private bool AtRisk(int slot, Actor actor)
    {
        var same = _players1[slot] ? _players1 : _players2;
        var opposite = _players1[slot] ? _players2 : _players1;
        var paired = false;
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, p) = party[i];
            if (s == slot || !p.Position.InCircle(actor.Position, _radius))
            {
                continue;
            }

            if (same[s])
            {
                return true;
            }

            paired |= opposite[s];
        }
        return !paired;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if ((_players1 | _players2)[slot] && AtRisk(slot, actor))
        {
            hints.Add("Stack with opposite color!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var all = _players1 | _players2;
        if (!all[pcSlot])
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, p) = party[i];
            if (s != pcSlot && all[s])
            {
                Arena.AddCircleUnfilled(p.Position, _radius, _players1[s] == _players1[pcSlot] ? Colors.Danger : Colors.Safe);
            }
        }
    }
}

abstract class Tilt(BossModule module, bool walls) : Components.GenericKnockback(module, (uint)AID.QuasarTilt, stopAtWall: walls)
{
    protected const float DistanceShort = 19f;
    protected const float DistanceLong = 25f;
    private const float SafeHalfWidth = 19.5f;
    protected float Distance;
    protected Angle Direction;
    protected DateTime Activation;
    private readonly Knockback[] _knockback = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => Distance > 0f ? _knockback.Single(new(Arena.Center, Distance, Activation, null, Direction, Kind.DirForward)) : [];

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Distance > 0f && !StopAtWall)
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBRectFixedDirection(Arena.Center, Distance * Direction.ToDirection(), SafeHalfWidth, 15f), Activation);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.QuasarTilt)
        {
            Distance = 0f;
        }
    }
}

sealed class ScalesOfWisdom(BossModule module) : Tilt(module, true)
{
    private bool _active;
    private int _tilts;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch (spell.Action.ID)
        {
            case (uint)AID.ScalesOfWisdomStart:
                _active = true;
                _tilts = 0;
                Distance = DistanceShort;
                Direction = -90f.Degrees();
                Activation = WorldState.FutureTime(7.9d);
                break;
            case (uint)AID.QuasarTilt:
                if (_active && ++_tilts == 1)
                {
                    Distance = DistanceShort;
                    Direction = 90f.Degrees();
                    Activation = WorldState.FutureTime(5d);
                }
                break;
            case (uint)AID.ScalesOfWisdomRaidwide:
                _active = false;
                break;
        }
    }
}

sealed class Quasar(BossModule module) : Tilt(module, false)
{
    private int _left;
    private int _right;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.QuasarMeteor)
        {
            return;
        }

        if (spell.LocXZ.X < 0f)
        {
            ++_left;
        }
        else
        {
            ++_right;
        }

        var diff = Math.Abs(_left - _right);
        Distance = diff == 0 ? 0f : diff == 1 ? DistanceShort : DistanceLong;
        Direction = (_left > _right ? -90f : 90f).Degrees();
        Activation = Module.CastFinishAt(spell, 0.7d);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.QuasarTilt)
        {
            _left = 0;
            _right = 0;
        }
    }
}

sealed class T06SophiaStates : StateMachineBuilder
{
    public T06SophiaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThunderIII>()
            .ActivateOnEnter<AeroIII>()
            .ActivateOnEnter<ThunderII>()
            .ActivateOnEnter<QuasarProximity>()
            .ActivateOnEnter<LightDew>()
            .ActivateOnEnter<Onrush>()
            .ActivateOnEnter<CloudyHeavens>()
            .ActivateOnEnter<DivineSpark>()
            .ActivateOnEnter<CureII>()
            .ActivateOnEnter<GnosticSpear>()
            .ActivateOnEnter<RingOfPain>()
            .ActivateOnEnter<Demiurges>()
            .ActivateOnEnter<Pairs>()
            .ActivateOnEnter<ScalesOfWisdom>()
            .ActivateOnEnter<Quasar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 183, NameID = 5199)]
public sealed class T06Sophia(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsRect(20f, 15f));

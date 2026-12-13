namespace BossMod.Stormblood.Trial.T08Suzaku;

class ScarletFever(BossModule module) : BossComponent(module)
{
    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ScarletFever)
        {
            Arena.Bounds = T08Suzaku.Phase2Arena;
        }
    }
}

class ScreamsOfTheDamned(BossModule module) : Components.RaidwideCast(module, (uint)AID.ScreamsOfTheDamned);
class SouthronStar(BossModule module) : Components.RaidwideCast(module, (uint)AID.SouthronStar);
class AshesToAshes(BossModule module) : Components.RaidwideCast(module, (uint)AID.AshesToAshes);
class ScarletFeverAOE(BossModule module) : Components.RaidwideCast(module, (uint)AID.ScarletFever);

class RuthlessRefrain(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.RuthlessRefrain, 8);
class Cremate(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Cremate);
class PhantomFlurryTankbuster(BossModule module) : Components.SingleTargetCastDelay(module, (uint)AID.PhantomFlurryVisual, (uint)AID.PhantomFlurryTankbuster, default);
class PhantomFlurryAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhantomFlurryAOE, new AOEShapeCone(41, 90.Degrees()));
class FleetingSummer(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FleetingSummer, new AOEShapeCone(40, 45.Degrees()));
class Swoop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Swoop, new AOEShapeRect(55, 3));
class Rekindle(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Spreadmarker, (uint)AID.Rekindle, 6f, 5d);
class WingAndAPrayer(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WingAndAPrayer, 9f);
class ScarletLady(BossModule module) : Components.Adds(module, (uint)OID.ScarletLady, 1);
class ScarletPlume(BossModule module) : Components.Adds(module, (uint)OID.ScarletPlume, 1);

class IncandescentInterlude(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Towers)
        {
            Towers.Add(new(actor.Position.Quantized(), 4f, 1, 2, activation: WorldState.FutureTime(9.8d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Burn or (uint)AID.Immolate)
        {
            Towers.Clear();
        }
    }
}

class RapturousEchoTowers(BossModule module) : Components.GenericTowers(module)
{
    private bool _done;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (_done || actor.OID != (uint)OID.RapturousEchoPlatform || state is not (0x00080004u or 0x02000100u or 0x00400020u or 0x10000800u))
        {
            return;
        }
        var pos = actor.Position;
        var count = Towers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Towers[i].Position.AlmostEqual(pos, 1f))
            {
                return;
            }
        }
        Towers.Add(new(pos, 1f, 1, 1, default, WorldState.FutureTime(6.7d)));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ScarletFever)
        {
            Towers.Clear();
            _done = true;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = Towers.Count;
        if (count == 0)
        {
            return;
        }
        var isRisky = true;
        for (var i = 0; i < count; ++i)
        {
            if (Towers[i].IsInside(actor))
            {
                isRisky = false;
                break;
            }
        }
        hints.Add("Stand in a tower and match the arrow direction!", isRisky);
    }
}

class ScarletMelody(BossModule module) : BossComponent(module)
{
    private readonly Dictionary<ulong, (WPos position, Angle direction, DateTime time)> _platforms = [];
    private static readonly Angle a175 = 175f.Degrees();

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.RapturousEchoPlatform)
        {
            return;
        }
        Angle? direction = state switch
        {
            0x00080004u => new Angle(),
            0x02000100u => -90f.Degrees(),
            0x00400020u => 180f.Degrees(),
            0x10000800u => 90f.Degrees(),
            _ => null
        };
        if (direction is Angle dir)
        {
            _platforms[actor.InstanceID] = (actor.Position, dir, WorldState.FutureTime(1d));
        }
        else
        {
            _platforms.Remove(actor.InstanceID);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var platform in _platforms.Values)
        {
            if (actor.Position.InCircle(platform.position, 1f))
            {
                hints.ForbiddenDirections.Add((platform.direction, a175, platform.time));
                return;
            }
        }
    }
}

class Hotspot(BossModule module) : Components.GenericAOEs(module, (uint)AID.Hotspot)
{
    private static readonly AOEShapeCone cone = new(21f, 45f.Degrees());
    private static readonly uint[] _songs = [(uint)OID.SongOfDurance, (uint)OID.SongOfOblivion, (uint)OID.SongOfSorrow, (uint)OID.SongOfFire];
    private readonly List<AOEInstance> _aoes = [];
    private Actor? _hand;
    private Angle _start;
    private DateTime _startTime;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var max = count > 2 ? 2 : count;
        aoes[0].Risky = true;
        if (max > 1)
        {
            aoes[0].Color = Colors.Danger;
        }
        return aoes[..max];
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (source.OID != (uint)OID.Suzaku1 || tether.ID != (uint)TetherID.Tether79)
        {
            return;
        }
        _hand = source;
        _start = Angle.FromDirection(source.Position - Arena.Center);
        _startTime = WorldState.CurrentTime;
        _aoes.Clear();
    }

    public override void Update()
    {
        if (_hand == null)
        {
            return;
        }
        var center = Arena.Center;
        var moved = (Angle.FromDirection(_hand.Position - center) - _start).Normalized().Deg;
        if (Math.Abs(moved) < 1f)
        {
            return;
        }
        _hand = null;
        var sign = moved > 0f ? 1f : -1f;
        var songs = Module.Enemies(_songs);
        var count = songs.Count;
        for (var i = 0; i < count; ++i)
        {
            var song = songs[i];
            if (song.IsDeadOrDestroyed)
            {
                continue;
            }
            var delta = sign * (Angle.FromDirection(song.Position - center) - _start).Normalized().Deg;
            if (delta < 0f)
            {
                delta += 360f;
            }
            var direction = song.OID switch
            {
                (uint)OID.SongOfDurance => -135f.Degrees(),
                (uint)OID.SongOfFire => 135f.Degrees(),
                (uint)OID.SongOfSorrow => 45f.Degrees(),
                _ => -45f.Degrees()
            };
            _aoes.Add(new(cone, center.Quantized(), direction, _startTime.AddSeconds(5.6d + delta / 5.66d), risky: false));
        }
        SortHelpers.SortAOEByActivation(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && Find(spell.Rotation) < 0)
        {
            _aoes.Insert(0, new(cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            var index = Find(spell.Rotation);
            if (index >= 0)
            {
                _aoes.RemoveAt(index);
            }
        }
    }

    private int Find(Angle rotation)
    {
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_aoes[i].Rotation.AlmostEqual(rotation, 0.1f))
            {
                return i;
            }
        }
        return -1;
    }
}

class WellOfFlame(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WellOfFlame, new AOEShapeRect(41, 10));

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS, Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 596, NameID = 6221)]
public class T08Suzaku(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaCenter, new ArenaBoundsCircle(20))
{
    private static readonly WPos ArenaCenter = new(100, 100);
    public static readonly ArenaBoundsCustom Phase2Arena = new([new Donut(ArenaCenter, 4, 20)]);
}

namespace BossMod.RealmReborn.Alliance.A31AngraMainyu;

class DoubleVision(BossModule module) : Components.RaidwideCast(module, (uint)AID.DoubleVision);
class MortalGaze1(BossModule module) : Components.CastGaze(module, (uint)AID.MortalGaze1);
sealed class MortalGaze2(BossModule module) : Components.CastGaze(module, (uint)AID.MortalGaze2);
sealed class Stare(BossModule module) : Components.Cleave(module, (uint)AID.Stare, new AOEShapeRect(63.2f, 4f), activeWhileCasting: false);
sealed class EyesOnMe(BossModule module) : Components.RaidwideCast(module, (uint)AID.EyesOnMe, "Raidwide (kill Daewa)");
sealed class Paralyze(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Paralyze, showNameInHint: true);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.FinalHourglass, (uint)OID.GrimReaper, (uint)OID.AngraMainyusDaewa], 1);

sealed class Brands(BossModule module) : Components.GenericAOEs(module, (uint)AID.DoubleVision)
{
    private static readonly AOEShapeCone _half = new(40f, 90f.Degrees());
    private readonly List<AOEInstance> _aoes = [];
    private DateTime _activation;
    private Angle _rotation;
    private WPos _origin;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        _aoes.Clear();
        if (actor.FindStatus((uint)SID.BrandOfTheSullen) != null)
        {
            _aoes.Add(new(_half, _origin, _rotation, _activation));
        }

        if (actor.FindStatus((uint)SID.BrandOfTheIreful) != null)
        {
            _aoes.Add(new(_half, _origin, _rotation + 180f.Degrees(), _activation));
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _origin = caster.Position;
            _rotation = spell.Rotation;
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.SullenGaze or (uint)AID.IrefulGaze)
        {
            _activation = default;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_activation == default)
        {
            return;
        }

        if (actor.FindStatus((uint)SID.BrandOfTheSullen) != null)
        {
            hints.Add("Stand on red (Ireful) side!");
        }
        else if (actor.FindStatus((uint)SID.BrandOfTheIreful) != null)
        {
            hints.Add("Stand on white (Sullen) side!");
        }
    }
}

abstract class PlayerCountCircle(BossModule module, uint iconID, uint resolve, int requireMultipleOf) : BossComponent(module)
{
    private const float Radius = 12f;
    private Actor? _target;
    private DateTime _activation;

    public override void OnEventIcon(Actor actor, uint icon, ulong targetID)
    {
        if (icon == iconID)
        {
            _target = WorldState.Actors.Find(targetID) ?? actor;
            _activation = WorldState.FutureTime(4.5d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == resolve)
        {
            _target = null;
            _activation = default;
        }
    }

    private int CountInside() => _target == null ? 0 : Raid.WithoutSlot().CountInRadius(_target.Position, Radius);

    private bool IsSafe(int count) => count % requireMultipleOf != 0;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == null || !actor.Position.InCircle(_target.Position, Radius))
        {
            return;
        }

        var count = CountInside();
        if (IsSafe(count))
        {
            hints.Add($"Safe count ({count}) - stay", false);
        }
        else
        {
            hints.Add(requireMultipleOf == 2 ? $"{count} is even - GTFO!" : $"{count} is a multiple of 3 - GTFO!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_target == null || actor == _target)
        {
            return;
        }

        hints.AddForbiddenZone(new SDCircle(_target.Position, Radius), _activation);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_target != null)
        {
            Arena.AddCircleUnfilled(_target.Position, Radius, IsSafe(CountInside()) ? Colors.Safe : Colors.Danger);
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => player == _target ? PlayerPriority.Danger : PlayerPriority.Irrelevant;
}

sealed class Level100Flare(BossModule module) : PlayerCountCircle(module, (uint)IconID.Icon44, (uint)AID.Level100Flare2, 2);
sealed class Level150Death(BossModule module) : PlayerCountCircle(module, (uint)IconID.Icon45, (uint)AID.Level150Death2, 3);

sealed class Roulette(BossModule module) : Components.GenericAOEs(module, (uint)AID.Death)
{
    private static readonly AOEShapeCone _quarter = new(40f, 45f.Degrees());
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private readonly List<Actor> _hourglasses = module.Enemies((uint)OID.FinalHourglass);
    private bool _active;
    private Angle? _lit;
    private DateTime _litAt;
    private Angle? _dir;
    private DateTime _until;

    private bool Showing => _dir != null && (_until == default || WorldState.CurrentTime < _until);

    private int GlassesAlive()
    {
        var count = 0;
        for (var i = 0; i < _hourglasses.Count; ++i)
        {
            if (!_hourglasses[i].IsDeadOrDestroyed)
            {
                ++count;
            }
        }
        return count;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (!Showing)
        {
            return [];
        }

        _aoe[0] = new(_quarter, Arena.Center, _dir!.Value);
        return _aoe;
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.GrimReaper && _active)
        {
            Resolve();
            return;
        }

        if (actor.OID != (uint)OID.FinalHourglass || _active)
        {
            return;
        }

        _active = true;
        _lit = _dir = null;
        _litAt = _until = default;
    }

    public override void OnActorEState(Actor actor, ushort state)
    {
        if (state != 0x8 || PointerDir(actor.OID) is not Angle dir)
        {
            return;
        }

        _lit = dir;
        _litAt = WorldState.CurrentTime;
        if (_active && GlassesAlive() == 0)
        {
            _dir = dir;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x00010010u && _active && _dir != null && PointerDir(actor.OID) != null)
        {
            Resolve();
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (actor.OID == (uint)OID.FinalHourglass)
        {
            LockIfStopped();
        }
    }

    private void Resolve()
    {
        _active = false;
        _dir = null;
        _lit = null;
        _litAt = _until = default;
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.FinalHourglass)
        {
            LockIfStopped();
        }
    }

    public override void Update()
    {
        if (_dir == null && _lit != null && _active && WorldState.CurrentTime >= _litAt.AddSeconds(1.3d))
        {
            _dir = _lit;
        }
    }

    private void LockIfStopped()
    {
        if (_dir == null && _lit != null && _active && GlassesAlive() == 0)
        {
            _dir = _lit;
        }
    }

    private static Angle? PointerDir(uint oid) => oid switch
    {
        (uint)OID.RoulettePointerNE => 45f.Degrees(),
        (uint)OID.RoulettePointerSE => 135f.Degrees(),
        (uint)OID.RoulettePointerSW => -135f.Degrees(),
        (uint)OID.RoulettePointerNW => -45f.Degrees(),
        _ => null
    };

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _dir = spell.Rotation;
            _until = WorldState.FutureTime(3d);
            _active = false;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (!_active && !Showing)
        {
            return;
        }

        var left = GlassesAlive();
        if (left > 0)
        {
            hints.Add($"Roulette: kill hourglasses ({left} left)!");
        }
        else if (Showing)
        {
            hints.Add("Roulette: GTFO from cone!");
        }
    }
}

sealed class DoomPads(BossModule module) : BossComponent(module)
{
    private const float PlatformRadius = 2f;
    private static readonly uint[] _cycle = [(uint)OID.DoomPlatformNW, (uint)OID.DoomPlatformNE, (uint)OID.DoomPlatformSE, (uint)OID.DoomPlatformSW];
    private BitMask _dooms;
    private Actor? _activePlatform;
    private int _lastFaded = -1;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_dooms[slot])
        {
            hints.Add("Cleanse your doom on glowy platform!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_dooms[slot] && _activePlatform is Actor target && actor.FindStatus((uint)SID.Doom) is ActorStatus doom)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(target.Position, PlatformRadius), doom.ExpireAt);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_dooms[pcSlot] && _activePlatform is Actor target)
        {
            Arena.ZoneCircle(target.Position, PlatformRadius, Colors.SafeFromAOE);
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state != 0x00010010u)
        {
            return;
        }

        var index = Array.IndexOf(_cycle, actor.OID);
        if (index < 0)
        {
            return;
        }

        var step = _lastFaded >= 0 && (index - _lastFaded + 4) % 4 == 3 ? 3 : 1;
        _lastFaded = index;
        var next = Module.Enemies(_cycle[(index + step) % 4]);
        _activePlatform = next.Count != 0 ? next[0] : null;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Doom)
        {
            _dooms.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Doom)
        {
            _dooms.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3231)]
public class A31AngraMainyu(WorldState ws, Actor primary) : BossModule(ws, primary, new(-147f, 297f), new ArenaBoundsCircle(30f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.FinalHourglass));
        Arena.Actors(Enemies((uint)OID.GrimReaper));
        Arena.Actors(Enemies((uint)OID.AngraMainyusDaewa));
    }
}

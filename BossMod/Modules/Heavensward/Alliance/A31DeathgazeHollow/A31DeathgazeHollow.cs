namespace BossMod.Heavensward.Alliance.A31DeathgazeHollow;

class DarkII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkII, new AOEShapeCone(50, 30.Degrees()));
class BoltOfDarkness3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BoltOfDarkness3, new AOEShapeRect(31.5f, 10));
class Benediction(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Benediction, 6f);
class VoidDeath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidDeath, 10);
class VoidAeroII(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.WindSpread, (uint)AID.VoidAeroII, 5f, 5.9d);
class VoidAeroIIIAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidAeroIIIAOE, 10f);
class VoidBlizzardIIIAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidBlizzardIIIAOE, new AOEShapeCone(60f, 10f.Degrees()));
class VoidBlizzardIVAOE(BossModule module) : Components.ProximityAOEs(module, (uint)AID.VoidBlizzardIVAOE, 18f);
class Unknown3(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Unknown3, 20f);
class Doomsay(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Doomsay, (uint)AID.Doomsay2], "Raidwide + Doom (esuna!)");
class Adds(BossModule module) : Components.Adds(module, (uint)OID.VoidSprite);

class VoidAeroIV(BossModule module) : Components.GenericKnockback(module, (uint)AID.VoidAeroIV2, stopAtWall: false)
{
    private readonly List<Actor> _crystals = [];
    private readonly List<Knockback> _kbs = [];
    private (WPos pos, Angle rot, DateTime act)? _kb;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _kbs.Clear();
        if (_kb is var (pos, rot, act))
        {
            var walls = new SafeWall[_crystals.Count];
            var side = 2f * rot.ToDirection().OrthoL();
            for (var i = 0; i < _crystals.Count; ++i)
            {
                var cpos = _crystals[i].Position;
                walls[i] = new(cpos - side, cpos + side);
            }
            _kbs.Add(new(pos, 37f, act, direction: rot, kind: Kind.DirForward, safeWalls: walls));
        }
        return CollectionsMarshal.AsSpan(_kbs);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is (uint)OID.IceCrystal1 or (uint)OID.IceCrystal2 or (uint)OID.IceCrystal3 or (uint)OID.IceCrystal4 or (uint)OID.IceCrystal5 or (uint)OID.IceCrystal6)
        {
            if (state == 0x00040008 && !_crystals.Contains(actor))
            {
                _crystals.Add(actor);
            }
            else if (state == 0x00010002)
            {
                _crystals.Remove(actor);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _kb = (spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _kb = null;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _crystals.Count; ++i)
        {
            Arena.AddCircleUnfilled(_crystals[i].Position, 2f, Colors.Safe);
        }

        base.DrawArenaForeground(pcSlot, pc);
    }
}

class VoidDeathPull(BossModule module) : Components.GenericKnockback(module, (uint)AID.VoidDeathKB2, stopAtWall: true)
{
    private readonly List<Knockback> _kbs = [];
    private WPos _origin;
    private DateTime _nextPull;
    private int _pullsLeft;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _kbs.Clear();
        if (_pullsLeft > 0)
        {
            _kbs.Add(new(_origin, 10f, _nextPull, kind: Kind.TowardsOrigin));
        }

        return CollectionsMarshal.AsSpan(_kbs);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VoidDeath)
        {
            _origin = spell.LocXZ;
            _nextPull = WorldState.FutureTime(1.1d);
            _pullsLeft = 2;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.VoidDeathKB && _pullsLeft > 0)
        {
            _pullsLeft = 1;
            _nextPull = WorldState.FutureTime(5d);
        }
        else if (spell.Action.ID == (uint)AID.VoidDeathKB2)
        {
            _pullsLeft = 0;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VoidDeath)
        {
            _pullsLeft = 0;
        }
    }
}

class VoidDeathIV(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(7.5f, 7.5f, 7.5f);
    private readonly List<(ulong id, WPos pos, DateTime act)> _squares = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _squares.Count;
        var span = CollectionsMarshal.AsSpan(_squares);
        for (var i = 0; i < count; ++i)
        {
            ref readonly var s = ref span[i];
            _aoes.Add(new(_shape, s.pos, default, s.act));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is (uint)OID.DeathSquare1 or (uint)OID.DeathSquare2 or (uint)OID.DeathSquare3 or (uint)OID.DeathSquare4 or (uint)OID.DeathSquare5 or (uint)OID.DeathSquare6 or (uint)OID.DeathSquare7 or (uint)OID.DeathSquare8)
        {
            if (state == 0x00100020)
            {
                _squares.Add((actor.InstanceID, actor.Position.Quantized(), WorldState.FutureTime(4.4d)));
            }
            else if (state is 0x00040010 or 0x00010002)
            {
                for (var i = _squares.Count - 1; i >= 0; --i)
                {
                    if (_squares[i].id == actor.InstanceID)
                    {
                        _squares.RemoveAt(i);
                    }
                }
            }
        }
    }
}

class FierceWind(BossModule module) : Components.Voidzone(module, 4f, GetWinds)
{
    private static List<Actor> GetWinds(BossModule module)
    {
        var winds = module.Enemies((uint)OID.FierceWind);
        var count = winds.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var w = winds[i];
            if (!w.IsDead)
            {
                active.Add(w);
            }
        }
        return active;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 220, NameID = 5507, SortOrder = 1)]
public class A31DeathgazeHollow(WorldState ws, Actor primary) : BossModule(ws, primary, new(300, 410), new ArenaBoundsRect(30, 15))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.VoidSprite => 2,
                (uint)OID.Boss => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.VoidSprite));
    }
}

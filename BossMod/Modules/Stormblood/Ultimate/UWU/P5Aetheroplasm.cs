namespace BossMod.Stormblood.Ultimate.UWU;

// tanks get knocked to one side of ultima, everyone else to the other
sealed class P5AethericBoom(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AethericBoom, 10f)
{
    private readonly DateTime _deadlineDefault = module.WorldState.FutureTime(6.1d);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var isTank = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT || assignment == PartyRolesConfig.Assignment.Unassigned && actor.Role == Role.Tank;
        var side = isTank ? -1f : 1f;
        var deadline = Casters.Count != 0 ? CollectionsMarshal.AsSpan(Casters)[0].Activation : _deadlineDefault;
        hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center + new WDir(default, 3f).Rotate((side * 45f).Degrees()), 1f), deadline);
    }
}

// four ultimaplasm orb pairs that have to be soaked; each role soaks its configured quadrants in order
sealed class P5Aetheroplasm(BossModule module) : Components.CastCounter(module, (uint)AID.AetheroplasmUltima)
{
    private enum Quadrant { SE, SW, NE, NW }

    private readonly List<Actor> _orbs = module.Enemies((uint)OID.Ultimaplasm);
    private readonly UWUConfig _config = Service.Config.Get<UWUConfig>();
    private readonly bool[] _exploded = new bool[4];

    private static readonly WPos[] _spots = [new(108f, 108f), new(92f, 108f), new(108f, 92f), new(92f, 92f)];
    private static readonly Quadrant[] _party = [Quadrant.SE, Quadrant.NE];
    private static readonly Quadrant[] _tanks = [Quadrant.SW, Quadrant.NW];
    private static readonly Quadrant[] _partyTankBooms = [Quadrant.SE];
    private static readonly Quadrant[] _mtTankBooms = [Quadrant.SW, Quadrant.NW];
    private static readonly Quadrant[] _otTankBooms = [Quadrant.NE, Quadrant.NW];

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var orb = _orbs[i];
            if (!orb.IsDead)
            {
                Arena.Actor(orb, Colors.Object, true);
            }
        }

        if (NextSpot(pc, AssignmentFor(pcSlot)) is { } spot)
        {
            Arena.AddCircleUnfilled(_spots[(int)spot], 1.5f, Colors.Safe);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            var pos = caster.Position;
            _exploded[(int)(pos.Z > Arena.Center.Z ? pos.X > Arena.Center.X ? Quadrant.SE : Quadrant.SW : pos.X > Arena.Center.X ? Quadrant.NE : Quadrant.NW)] = true;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (NumCasts >= 4)
        {
            return;
        }

        var mine = NextSpot(actor, assignment);
        if (mine is { } spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(_spots[(int)spot], 1f));
        }

        var list = Quadrants(actor, assignment);
        for (var i = 0; i < 4; ++i)
        {
            if (!_exploded[i] && Array.IndexOf(list, (Quadrant)i) < 0)
            {
                hints.AddForbiddenZone(new SDCircle(_spots[i], 7.5f));
            }
        }
    }

    private PartyRolesConfig.Assignment AssignmentFor(int slot) => Service.Config.Get<PartyRolesConfig>()[Raid.Members[slot].ContentId];

    private Quadrant? NextSpot(Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var list = Quadrants(actor, assignment);
        for (var i = 0; i < list.Length; ++i)
        {
            if (!_exploded[(int)list[i]])
            {
                return list[i];
            }
        }
        return null;
    }

    private Quadrant[] Quadrants(Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var isTank = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT || assignment == PartyRolesConfig.Assignment.Unassigned && actor.Role == Role.Tank;
        if (_config.P5AethericBoom == UWUConfig.AethericBoomOrbs.Standard)
        {
            return isTank ? _tanks : _party;
        }
        return !isTank ? _partyTankBooms : assignment == PartyRolesConfig.Assignment.OT ? _otTankBooms : _mtTankBooms;
    }
}

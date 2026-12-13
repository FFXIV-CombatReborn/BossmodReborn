namespace BossMod.Stormblood.Dungeon.D08TempleOfTheFist.D082Arbuda;

public enum OID : uint
{
    Boss = 0x1B55, // R=2.800
    Helper = 0x18D6, // R=0.500
    Floor = 0x1EA491 // R=2.000
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    FourfoldShear = 8153, // Boss->players, 4.0s cast, single-target
    CardinalShift = 8154, // Boss->self, no cast, range 80+R circle
    ForeAndAft = 8155, // Boss->self, 3.8s cast, single-target
    PortAndStar = 8156, // Boss->self, 3.8s cast, single-target
    Shear = 8157, // Helper->self, 4.0s cast, range 30+R ?-degree cone
    KillerInstinct = 8158, // Boss->self, 3.0s cast, single-target
    KillerInstinctHelper = 8159, // Helper->self, no cast, single-target
    CounterParry = 8160, // Helper->player, no cast, single-target
    HellsealVisual = 8161, // Boss->self, 4.5s cast, single-target
    HellsealSuccess = 8162, // Helper->player, no cast, single-target
    HellsealFail = 8207, // Helper->player, no cast, single-target
    TapasVisual = 8163, // Boss->self, 3.0s cast, single-target
    Tapas = 8164 // Helper->location, 3.0s cast, range 5 circle
}

public enum SID : uint
{
    Sunseal = 1135, // none->player, extra=0x0
    Moonseal = 1136, // none->player, extra=0x0
    DirectionalParry = 680, // Parry rate is increased for all attacks from a certain direction.
    VulnerabilityUp = 202, // Damage taken is increased.
    DamageDown = 696 // Helper->player, extra=0x0
}

sealed class FourfoldShear(BossModule module) : Components.SingleTargetCast(module, (uint)AID.FourfoldShear);
sealed class Shear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shear, new AOEShapeCone(30.5f, 45f.Degrees()));
sealed class Tapas(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tapas, 5f);
sealed class KillerInstinct(BossModule module) : Components.DirectionalParry(module, [(uint)OID.Boss]);

sealed class Hellseal(BossModule module) : BossComponent(module)
{
    private static readonly WPos _nw = new(-260.6f, -108.6f), _se = new(-239.4f, -87.4f), _ne = new(-239.4f, -108.6f), _sw = new(-260.6f, -87.4f);
    private static readonly WPos[] _allSuns = [_se, _nw], _allMoons = [_ne, _sw];
    private static readonly WPos[] _southSuns = [_se], _southMoons = [_sw];
    private const float SpotRadius = 2.5f;

    private WPos[] _suns = [];
    private WPos[] _moons = [];

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.Floor)
        {
            return;
        }

        switch (state)
        {
            case 0x00040008u:
                _suns = _allSuns;
                _moons = _allMoons;
                break;
            case 0x00200040u:
                _suns = _southSuns;
                _moons = _southMoons;
                break;
            default:
                _suns = [];
                _moons = [];
                break;
        }
    }

    private WPos[] Spots(Actor actor)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
        {
            return _suns;
        }

        if (actor.FindStatus((uint)SID.Moonseal) != null)
        {
            return _moons;
        }

        return [];
    }

    private static bool InAnySpot(Actor actor, WPos[] spots)
    {
        for (var i = 0; i < spots.Length; ++i)
        {
            if (actor.Position.InCircle(spots[i], SpotRadius))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
        {
            hints.Add("Go to the glowing sun symbol!", _suns.Length > 0 && !InAnySpot(actor, _suns));
        }
        else if (actor.FindStatus((uint)SID.Moonseal) != null)
        {
            hints.Add("Go to the glowing moon symbol!", _moons.Length > 0 && !InAnySpot(actor, _moons));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spots = Spots(actor);
        if (spots.Length == 0)
        {
            return;
        }

        var best = spots[0];
        var bestDistSq = (best - actor.Position).LengthSq();
        for (var i = 1; i < spots.Length; ++i)
        {
            var dSq = (spots[i] - actor.Position).LengthSq();
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = spots[i];
            }
        }
        hints.GoalZones.Add(AIHints.GoalSingleTarget(best, 1.5f, 10f));
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var spots = Spots(pc);
        for (var i = 0; i < spots.Length; ++i)
        {
            Arena.ZoneCircle(spots[i], SpotRadius, Colors.SafeFromAOE);
        }
    }
}

sealed class D082ArbudaStates : StateMachineBuilder
{
    public D082ArbudaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FourfoldShear>()
            .ActivateOnEnter<Shear>()
            .ActivateOnEnter<Tapas>()
            .ActivateOnEnter<KillerInstinct>()
            .ActivateOnEnter<Hellseal>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 236, NameID = 6118)]
public sealed class D082Arbuda(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new(
        [new Polygon(new(-250f, -98f), 19.5f, 64)],
        [new Rectangle(new(-250f, -78.47f), 10f, 1f), new Rectangle(new(-250f, -117.35f), 10f, 1f)]);
}

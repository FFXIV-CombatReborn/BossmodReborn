namespace BossMod.Stormblood.Dungeon.D08TempleOfTheFist.D082Arbuda;

public enum OID : uint
{
    Boss = 0x1B55,
    Helper = 0x18D6,
    Floor = 0x1EA491
}

public enum AID : uint
{
    AutoAttack = 870,

    FourfoldShear = 8153,
    CardinalShift = 8154,
    ForeAndAft = 8155,
    PortAndStar = 8156,
    Shear = 8157,
    KillerInstinct = 8158,
    KillerInstinctHelper = 8159,
    CounterParry = 8160,
    HellsealVisual = 8161,
    HellsealSuccess = 8162,
    HellsealFail = 8207,
    TapasVisual = 8163,
    Tapas = 8164
}

public enum SID : uint
{
    Sunseal = 1135,
    Moonseal = 1136,
    DirectionalParry = 680,
    VulnerabilityUp = 202,
    DamageDown = 696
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
            return;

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
            return _suns;
        if (actor.FindStatus((uint)SID.Moonseal) != null)
            return _moons;
        return [];
    }

    private static bool InAnySpot(Actor actor, WPos[] spots)
    {
        for (var i = 0; i < spots.Length; ++i)
        {
            if (actor.Position.InCircle(spots[i], SpotRadius))
                return true;
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Sunseal) != null)
            hints.Add("Go to the glowing sun symbol!", _suns.Length > 0 && !InAnySpot(actor, _suns));
        else if (actor.FindStatus((uint)SID.Moonseal) != null)
            hints.Add("Go to the glowing moon symbol!", _moons.Length > 0 && !InAnySpot(actor, _moons));
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spots = Spots(actor);
        if (spots.Length == 0)
            return;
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
            Arena.ZoneCircle(spots[i], SpotRadius, Colors.SafeFromAOE);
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

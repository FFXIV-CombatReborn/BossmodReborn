namespace BossMod.Stormblood.Ultimate.UWU;

sealed class P1Slipstream(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Slipstream, new AOEShapeCone(11.7f, 45f.Degrees()));
sealed class P1Downburst(BossModule module) : Components.Cleave(module, (uint)AID.Downburst, new AOEShapeCone(11.7f, 45f.Degrees()));
sealed class P1EyeOfTheStorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EyeOfTheStorm, new AOEShapeDonut(12f, 25f));
sealed class P1Gigastorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Gigastorm, 6.5f);
sealed class P2RadiantPlume(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadiantPlumeAOE, 8f);
sealed class P2Incinerate(BossModule module) : Components.Cleave(module, (uint)AID.Incinerate, new AOEShapeCone(15f, 60f.Degrees()), [(uint)OID.Ifrit]);
sealed class P3RockBuster(BossModule module) : Components.Cleave(module, (uint)AID.RockBuster, new AOEShapeCone(10.55f, 60f.Degrees()), [(uint)OID.Titan]); // TODO: verify angle
sealed class P3MountainBuster(BossModule module) : Components.Cleave(module, (uint)AID.MountainBuster, new AOEShapeCone(15.55f, 45f.Degrees()), [(uint)OID.Titan]); // TODO: verify angle
sealed class P3WeightOfTheLand(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WeightOfTheLandAOE, 6f);
abstract class Tumult(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Tumult)
{
    private uint _numHits;

    public void Start(double delay, uint numHits)
    {
        Activation = WorldState.FutureTime(delay);
        _numHits = numHits;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction && NumCasts < _numHits)
        {
            Activation = WorldState.FutureTime(1.1d);
        }
    }
}

sealed class P3Tumult(BossModule module) : Tumult(module);
sealed class P4Tumult(BossModule module) : Tumult(module);

sealed class Raidwides : Components.RaidwideCasts
{
    public Raidwides(BossModule module) : base(module, [(uint)AID.MistralShriek, (uint)AID.AerialBlast, (uint)AID.Hellfire, (uint)AID.Upheaval, (uint)AID.EarthenFury, (uint)AID.TankPurge, (uint)AID.Ultima])
    {
        KeepOnPhaseChange = true;
    }
}
sealed class P4Blight(BossModule module) : Components.CastCounter(module, (uint)AID.Blight);
sealed class P4HomingLasers(BossModule module) : Components.BaitAwayCast(module, (uint)AID.HomingLasers, 4f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class P4DiffractiveLaser(BossModule module) : Components.Cleave(module, (uint)AID.DiffractiveLaser, new AOEShapeCone(18f, 45f.Degrees()), [(uint)OID.UltimaWeapon]); // TODO: verify angle
sealed class P5MistralSongCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MistralSongCone, new AOEShapeCone(21.7f, 75f.Degrees()));
sealed class P5EnrageVictims(BossModule module) : Components.CastCounter(module, (uint)AID.EnrageSelectVictim);

sealed class P5AetherochemicalLaser(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.AetherochemicalLaserCenter, (uint)AID.AetherochemicalLaserRight, (uint)AID.AetherochemicalLaserLeft], new AOEShapeRect(46f, 4f));

sealed class P5LightPillar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightPillarAOE, 3); // TODO: consider showing circle around baiter

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - LTS)", PrimaryActorOID = (uint)OID.Garuda, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 539u, NameID = 2137u, PlanLevel = 70)]
public sealed class UWU : BossModule
{
    public UWU(WorldState ws, Actor primary) : this(ws, primary, BuildArena())
    {
        Ifrits = Enemies((uint)OID.Ifrit);
        _titan = Enemies((uint)OID.Titan);
        _lahabrea = Enemies((uint)OID.Lahabrea);
        _ultima = Enemies((uint)OID.UltimaWeapon);
    }

    private UWU(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(100f, 100f), 20f, 64)]);
        return (arena.Center, arena);
    }
    public static readonly ArenaBoundsSquare PathfindHugBorderBounds = new(22f); // used by AI when it needs to dodge right next to the arena edge

    private readonly List<Actor> _titan;
    private readonly List<Actor> _lahabrea;
    private readonly List<Actor> _ultima;
    private Actor? _mainIfrit;

    public List<Actor> Ifrits;

    public Actor? Garuda() => PrimaryActor.IsDestroyed ? null : PrimaryActor;
    public Actor? Ifrit() => _mainIfrit;
    public Actor? Titan() => _titan.Count != 0 ? _titan[0] : null;
    public Actor? Lahabrea() => _lahabrea.Count != 0 ? _lahabrea[0] : null;
    public Actor? Ultima() => _ultima.Count != 0 ? _ultima[0] : null;

    public override bool ShouldPrioritizeAllEnemies => true;

    protected override void UpdateModule()
    {
        if (_mainIfrit == null && StateMachine.ActivePhaseIndex == 1)
        {
            var count = Ifrits.Count;
            for (var i = 0; i < count; ++i)
            {
                var ifrit = Ifrits[i];
                if (ifrit.IsTargetable)
                {
                    _mainIfrit = ifrit;
                    return;
                }
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(Garuda());
        Arena.Actor(Ifrit());
        Arena.Actor(Titan());
        Arena.Actor(Lahabrea());
        Arena.Actor(Ultima());
    }
}

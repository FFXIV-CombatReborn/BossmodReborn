namespace BossMod.Heavensward.Trial.T07Zurvan;

public enum OID : uint
{
    Boss = 0x1996, // R=7.440
    BossP2 = 0x1997, // R=5.270
    Infinity = 0x1998, // R=5.270
    ExecratedWill = 0x1999, // R=3.600
    ExecratedWit = 0x199A, // R=3.000
    ExecratedThew = 0x199C, // R=2.100
    Helper = 0x199D, // R=0.500
    ExecratedWitHelper = 0x19A, // R=0.500
    PlatformE = 0x1EA28A, // R=2.000
    PlatformN = 0x1EA28B, // R=2.000
    PlatformW = 0x1EA28C, // R=2.000
    FlamingHalberdVoidzone = 0x1EA2A4, // R=0.500
    IcyVoidzone = 0x1EA2A5, // R=0.500
    SouthernCrossVoidzone = 0x1EA2A6, // R=0.500
    FireTower = 0x1EA2A7, // R=0.500
    IceTower = 0x1EA2A8 // R=0.500
}

public enum AID : uint
{
    AutoAttackP2 = 872, // BossP2->player, no cast, single-target
    AutoAttackAdd = 6498, // ExecratedThew/ExecratedWill->player, no cast, single-target
    Soar = 7689, // BossP2->self, 5.0s cast, single-target
    FlareStarVisual = 7710, // Boss->self, 3.0s cast, single-target
    FlareStar = 7711, // Helper->location, 3.6s cast, range 6 circle
    ThePurge = 7712, // Boss->self, no cast, range 100 circle
    Sarva1 = 7713, // BossP2->self, no cast, single-target
    TwinSpiritFirst = 7714, // Infinity->location, 4.0s cast, width 10 rect charge
    TwinSpiritSecond = 7715, // Infinity->location, 4.0s cast, width 10 rect charge
    FlamingHalberd = 7716, // Helper->location, no cast, range 12 circle
    DemonicDive = 7717, // BossP2->location, no cast, range 7 circle
    Sarva2 = 7719, // BossP2->self, no cast, single-target
    IceAndFire = 7720, // BossP2->self, no cast, single-target
    Ciclicle = 7723, // BossP2->self, 5.0s cast, range 20 circle
    SouthernCrossVisual = 7724, // BossP2->self, 3.0s cast, single-target
    SouthernCross = 7725, // Helper->location, 3.0s cast, range 6 circle
    Sarva3 = 7727, // BossP2->self, no cast, single-target
    AhuraMazda = 7728, // BossP2->self, no cast, range 100 circle
    HardThrust = 7729, // ExecratedWill->player, no cast, single-target
    Berserk = 7730, // ExecratedWill->self, no cast, single-target
    MeracydianMeteor = 7731, // ExecratedWit->location, 20.0s cast, range 100 circle
    Comet = 7732, // ExecratedWitHelper->location, 2.0s cast, range 4 circle
    Tyrfing = 7735, // BossP2->player, 3.0s cast, single-target
    TyrfingRest = 7736, // BossP2->player, no cast, single-target
    FireIII = 7737, // BossP2->player, no cast, range 5 circle
    MetalCutterP2 = 7738, // BossP2->self, no cast, range 30+R ?-degree cone
    WaveCannon = 7741, // BossP2->self, 5.0s cast, range 50+R width 10 rect
    MetalCutterP1 = 7744, // Boss->self, no cast, range 30+R ?-degree cone
    InfiniteFire = 7770, // Helper->player, no cast, single-target
    InfiniteIce = 7771, // Helper->player, no cast, single-target
    TheSouthStar = 7772, // Helper->self, no cast, range 2 circle
    TheNorthStar = 7773, // Helper->self, no cast, range 2 circle
    BrokenSeal = 7776 // BossP2->self, 3.0s cast, single-target
}

public enum SID : uint
{
    InfiniteFire = 1143, // Helper->player, extra=0x0
    InfiniteIce = 1144 // Helper->player, extra=0x0
}

public enum IconID : uint
{
    FlamingHalberd = 44, // player->self
    DemonicDive = 62 // player->self
}

sealed class MetalCutterP1(BossModule module) : Components.Cleave(module, (uint)AID.MetalCutterP1, new AOEShapeCone(37.4f, 45f.Degrees()));
sealed class MetalCutterP2(BossModule module) : Components.Cleave(module, (uint)AID.MetalCutterP2, new AOEShapeCone(35.3f, 45f.Degrees()), [(uint)OID.BossP2]);
sealed class FlareStar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlareStar, 6f);
sealed class TwinSpirit(BossModule module) : Components.SimpleChargeAOEGroups(module, [(uint)AID.TwinSpiritFirst, (uint)AID.TwinSpiritSecond], 5f);
sealed class DemonicDive(BossModule module) : Components.StackWithIcon(module, (uint)IconID.DemonicDive, (uint)AID.DemonicDive, 7f, 5.2d, 7);
sealed class Ciclicle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ciclicle, new AOEShapeDonut(10f, 20f));
sealed class SouthernCross(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SouthernCross, 6f);
sealed class Comet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Comet, 4f);
sealed class MeracydianMeteor(BossModule module) : Components.CastHint(module, (uint)AID.MeracydianMeteor, "Kill the Execrated Wit!", true);
sealed class Tyrfing(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Tyrfing);
sealed class FireIII(BossModule module) : Components.Cleave(module, (uint)AID.FireIII, new AOEShapeCircle(5f), [(uint)OID.BossP2], originAtTarget: true);
sealed class WaveCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WaveCannon, new AOEShapeRect(55.3f, 5f));

sealed class FlamingHalberd(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.FlamingHalberd, (uint)AID.FlamingHalberd, 12f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FlamingHalberd)
        {
            Spreads.Clear();
        }
    }
}

abstract class ZurvanVoidzone(BossModule module, float radius, uint oid) : Components.Voidzone(module, radius, m => GetVoidzones(m, oid))
{
    private static List<Actor> GetVoidzones(BossModule module, uint oid)
    {
        var zones = module.Enemies(oid);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class FlamingHalberdVoidzone(BossModule module) : ZurvanVoidzone(module, 8f, (uint)OID.FlamingHalberdVoidzone);
sealed class IcyVoidzone(BossModule module) : ZurvanVoidzone(module, 5f, (uint)OID.IcyVoidzone);
sealed class SouthernCrossVoidzone(BossModule module) : ZurvanVoidzone(module, 6f, (uint)OID.SouthernCrossVoidzone);

sealed class Platforms(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(20f, 45f.Degrees());
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state != 0x00040008u)
        {
            return;
        }

        Angle? dir = actor.OID switch
        {
            (uint)OID.PlatformE => 90f.Degrees(),
            (uint)OID.PlatformN => 180f.Degrees(),
            (uint)OID.PlatformW => -90f.Degrees(),
            _ => null
        };
        if (dir is Angle d)
        {
            _aoes.Add(new(_shape, Arena.Center, d, WorldState.FutureTime(5d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ThePurge)
        {
            _aoes.Clear();
        }
    }
}

sealed class BrokenSeal(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _fireTowers = module.Enemies((uint)OID.FireTower);
    private readonly List<Actor> _iceTowers = module.Enemies((uint)OID.IceTower);

    private List<Actor>? Towers(Actor actor) => actor.FindStatus((uint)SID.InfiniteFire) != null ? _fireTowers : actor.FindStatus((uint)SID.InfiniteIce) != null ? _iceTowers : null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var towers = Towers(actor);
        if (towers == null)
        {
            return;
        }

        var active = false;
        var count = towers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = towers[i];
            if (t.EventState == 7)
            {
                continue;
            }

            active = true;
            if (actor.Position.InCircle(t.Position, 2f))
            {
                return;
            }
        }
        if (active)
        {
            hints.Add("Soak the tower!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var own = Towers(pc);
        DrawTowers(_fireTowers, own == _fireTowers);
        DrawTowers(_iceTowers, own == _iceTowers);
    }

    private void DrawTowers(List<Actor> towers, bool safe)
    {
        var count = towers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (towers[i].EventState != 7)
            {
                Arena.AddCircleUnfilled(towers[i].Position, 2f, safe ? Colors.Safe : Colors.Danger, 2f);
            }
        }
    }
}

sealed class T07ZurvanStates : StateMachineBuilder
{
    public T07ZurvanStates(BossModule module) : base(module)
    {
        SimplePhase(default, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<MetalCutterP1>()
            .ActivateOnEnter<MetalCutterP2>()
            .ActivateOnEnter<FlareStar>()
            .ActivateOnEnter<TwinSpirit>()
            .ActivateOnEnter<DemonicDive>()
            .ActivateOnEnter<Ciclicle>()
            .ActivateOnEnter<SouthernCross>()
            .ActivateOnEnter<Comet>()
            .ActivateOnEnter<MeracydianMeteor>()
            .ActivateOnEnter<Tyrfing>()
            .ActivateOnEnter<FireIII>()
            .ActivateOnEnter<WaveCannon>()
            .ActivateOnEnter<FlamingHalberd>()
            .ActivateOnEnter<FlamingHalberdVoidzone>()
            .ActivateOnEnter<IcyVoidzone>()
            .ActivateOnEnter<SouthernCrossVoidzone>()
            .ActivateOnEnter<Platforms>()
            .ActivateOnEnter<BrokenSeal>(), "Single phase")
            .Raw.Update = () =>
            {
                var p2 = module.Enemies((uint)OID.BossP2);
                return module.PrimaryActor.IsDestroyed || p2.Count != 0 && p2[0].IsDead;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 223, NameID = 5567)]
public sealed class T07Zurvan(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _adds = [(uint)OID.ExecratedWit, (uint)OID.ExecratedWill, (uint)OID.ExecratedThew];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.ExecratedWit => 2,
                (uint)OID.ExecratedWill or (uint)OID.ExecratedThew => 1,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.BossP2));
        Arena.Actors(Enemies(_adds));
    }
}

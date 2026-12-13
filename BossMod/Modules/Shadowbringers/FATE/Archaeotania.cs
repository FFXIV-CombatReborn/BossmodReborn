namespace BossMod.Shadowbringers.FATE.Archaeotania;

public enum OID : uint
{
    Boss = 0x27AD, // R16.150, x1
    MegaflareHelper = 0x2AA0, // R0.500, spawn during fight
    TidalWaveHelper = 0x2BF4, // R0.500, spawn during fight
    TidalWaveVisualHelper = 0x2AB1, // R0.500, spawn during fight
    WindSlashHelper = 0x2995, // R0.500, spawn during fight
    Twister = 0x27B2, // R1.000, spawn during fight
    IceBoulder = 0x2A8D, // R2.200, spawn during fight
    AncientAevis = 0x2A8E, // R4.200, spawn during fight
    Aether = 0x2A8F // R2.000, spawn during fight
}

public enum AID : uint
{
    AutoAttackBoss = 17085, // Boss->player, no cast, single-target
    AutoAttackAdd = 870, // AncientAevis->player, no cast, single-target

    BlizzardBreath = 16445, // Boss->self, 3.0s cast, range 60 45-degree cone
    FlamesOfTheApocalypse = 16448, // Boss->self, 2.8s cast, range 15-30 donut
    MindBlast = 16447, // Boss->self, 2.8s cast, range 21 circle
    Megaflare = 16449, // Boss->self, 5.0s cast, single-target, visual (mechanic)
    MegaflareAOE = 17483, // MegaflareHelper->players, 5.0s cast, range 6 circle stack
    TidalWave = 16440, // Boss->self, 3.5s cast, single-target, visual
    TidalWaveVisual = 16452, // TidalWaveVisualHelper->self, 8.5s cast, range 62 width 62 rect, visual
    TidalWaveKnockbackE = 18121, // TidalWaveHelper->location, 8.5s cast, range 62 width 21 rect knockback 48 (cast from W edge)
    TidalWaveKnockbackS = 18122, // TidalWaveHelper->location, 8.5s cast, range 62 width 21 rect knockback 48 (cast from N edge)
    TidalWaveKnockbackW = 18123, // TidalWaveHelper->location, 8.5s cast, range 62 width 21 rect knockback 48 (cast from E edge)
    TidalWaveKnockbackN = 16775, // TidalWaveHelper->location, 8.5s cast, range 62 width 21 rect knockback 48 (cast from S edge)
    WindSlash = 16446, // Boss->self, 3.0s cast, single-target, visual
    WindSlashAOE = 16454, // WindSlashHelper->location, 2.6s cast, range 8 circle
    FlyAway = 16443, // Boss->self, no cast, single-target, applies invincibility
    FlyVisual = 16444, // Boss->self, no cast, single-target, visual (??? during flying)
    FlyReturn = 17389, // Boss->self, no cast, single-target, visual (??? after busters)
    Windwinder = 18057, // Twister->self, no cast, range 5 circle (cast every 2.6s)
    CivilizationBuster1 = 17089, // Boss->self, 4.3s cast, range 62 width 15 rect
    CivilizationBuster2 = 16441, // Boss->self, 4.3s cast, range 62 width 15 rect
    Touchdown = 16442, // Boss->self, 7.0s cast, range 60 circle with ~30 falloff
    PillarImpact = 16455, // IceBoulder->self, 7.0s cast, range 7 circle
    PillarPierce = 16456, // IceBoulder->self, 3.0s cast, range 65 width 8 rect
    HeadlongRush = 17042, // AncientAevis->self, 3.0s cast, range 9+R width 10 rect
    Gigaflare = 16451 // Boss->self, 120.0s cast, range 80 circle
}

public enum IconID : uint
{
    Megaflare = 62, // player
}

class BlizzardBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlizzardBreath, new AOEShapeCone(60f, 22.5f.Degrees()));
class FlamesOfTheApocalypse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlamesOfTheApocalypse, new AOEShapeDonut(15f, 30f));
class MindBlast(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MindBlast, 21f);

// note: helpers target their corresponding target for the duration of their life
class Megaflare(BossModule module) : Components.UniformStackSpread(module, 6f, default, 8)
{
    public override void Update()
    {
        // fallback if stack target dies before mechanic is resolved
        // sequence is boss starts casting > icons appear > helpers appear > boss finishes casting > helpers cast their aoe and die
        if (Module.PrimaryActor.CastInfo == null)
        {
            var helpers = Module.Enemies((uint)OID.MegaflareHelper);
            Stacks.RemoveAll(s => !helpers.Exists(h => !h.IsDead && h.TargetID == s.Target.InstanceID));
        }
        base.Update();
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Megaflare)
        {
            AddStack(actor, WorldState.FutureTime(5));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MegaflareAOE)
        {
            Stacks.RemoveAll(s => s.Target.InstanceID == spell.MainTargetID);
        }
    }
}

class TidalWave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.TidalWaveVisual, 48f, kind: Kind.DirForward);
class WindSlash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WindSlashAOE, 8f);
class Windwinder(BossModule module) : Components.Voidzone(module, 5f, static m => Components.Voidzone.AliveActors(m, (uint)OID.Twister));

abstract class CivilizationBuster(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(62f, 7.5f));
class CivilizationBuster1(BossModule module) : CivilizationBuster(module, (uint)AID.CivilizationBuster1);
class CivilizationBuster2(BossModule module) : CivilizationBuster(module, (uint)AID.CivilizationBuster2);

class Touchdown(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Touchdown, 30f); // TODO: verify falloff
class PillarImpact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PillarImpact, 7f);
class PillarPierce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PillarPierce, new AOEShapeRect(65f, 4f));
class AncientAevis(BossModule module) : Components.Adds(module, (uint)OID.AncientAevis);
class HeadlongRush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeadlongRush, new AOEShapeRect(13.2f, 5f));
class Aether(BossModule module) : Components.Adds(module, (uint)OID.Aether);

class ArchaeotaniaStates : StateMachineBuilder
{
    public ArchaeotaniaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BlizzardBreath>()
            .ActivateOnEnter<FlamesOfTheApocalypse>()
            .ActivateOnEnter<MindBlast>()
            .ActivateOnEnter<Megaflare>()
            .ActivateOnEnter<TidalWave>()
            .ActivateOnEnter<WindSlash>()
            .ActivateOnEnter<Windwinder>()
            .ActivateOnEnter<CivilizationBuster1>()
            .ActivateOnEnter<CivilizationBuster2>()
            .ActivateOnEnter<Touchdown>()
            .ActivateOnEnter<PillarImpact>()
            .ActivateOnEnter<PillarPierce>()
            .ActivateOnEnter<AncientAevis>()
            .ActivateOnEnter<HeadlongRush>()
            .ActivateOnEnter<Aether>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Fate, GroupID = 1432, NameID = 8234)]
public class Archaeotania(WorldState ws, Actor primary) : BossModule(ws, primary, new(279, 249), new ArenaBoundsSquare(29))
{
    protected override bool CheckPull() => base.CheckPull() && Raid.Player() is Actor player && (Center - player.Position).LengthSq() < 900f;
}

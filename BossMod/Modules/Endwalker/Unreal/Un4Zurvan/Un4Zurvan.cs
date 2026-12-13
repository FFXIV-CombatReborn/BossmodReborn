namespace BossMod.Endwalker.Unreal.Un4Zurvan;

abstract class MetalCutter(BossModule module, uint aid, uint oid) : Components.Cleave(module, aid, new AOEShapeCone(37.44f, 45f.Degrees()), [oid]);
sealed class P1MetalCutter(BossModule module) : MetalCutter(module, (uint)AID.MetalCutterP1, (uint)OID.BossP1);

sealed class P1FlareStar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlareStarAOE, 6f);
sealed class P1Purge(BossModule module) : Components.CastCounter(module, (uint)AID.Purge);
sealed class P2MetalCutter(BossModule module) : MetalCutter(module, (uint)AID.MetalCutterP2, (uint)OID.BossP2);
sealed class P2IcyVoidzone(BossModule module) : Components.Voidzone(module, 5f, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.IcyVoidzone));
sealed class P2BitingHalberd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BitingHalberd, new AOEShapeCone(55.27f, 135f.Degrees()));
sealed class P2TailEnd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailEnd, 15f);
sealed class P2Ciclicle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ciclicle, new AOEShapeDonut(10f, 20f)); // TODO: verify inner radius
sealed class P2SouthernCross(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SouthernCrossAOE, 6f);
sealed class P2SouthernCrossVoidzone(BossModule module) : Components.Voidzone(module, 6f, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.SouthernCrossVoidzone));
sealed class P2WaveCannon(BossModule module) : Components.BaitAwayCast(module, (uint)AID.WaveCannonSolo, new AOEShapeRect(55.27f, 5f));
sealed class P2TyrfingFire(BossModule module) : Components.Cleave(module, (uint)AID.TyrfingFire, new AOEShapeCircle(5), [(uint)OID.BossP2], originAtTarget: true);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - LTS)", PrimaryActorOID = (uint)OID.BossP1, GroupType = BossModuleInfo.GroupType.RemovedUnreal, GroupID = 951u, NameID = 5567u, PlanLevel = 90)]
public sealed class Un4Zurvan(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    private Actor? _bossP2;

    public Actor? BossP1() => PrimaryActor.IsDestroyed ? null : PrimaryActor;
    public Actor? BossP2() => _bossP2;

    protected override void UpdateModule()
    {
        _bossP2 ??= GetActor((uint)OID.BossP2);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actor(_bossP2);
    }
}

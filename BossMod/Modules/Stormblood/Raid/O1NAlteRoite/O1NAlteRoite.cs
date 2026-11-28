namespace BossMod.Stormblood.Raid.O1NAlteRoite;

sealed class Roar(BossModule module) : Components.RaidwideCast(module, (uint)AID.Roar);
sealed class ThinIce(BossModule module) : Components.ThinIce(module, 6f, true, (uint)SID.ThinIce, true);
sealed class Charybdis(BossModule module) : Components.RaidwideCast(module, (uint)AID.Charybdis);

sealed class ClampAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Clamp, new AOEShapeRect(9f + module.PrimaryActor.HitboxRadius, 5f));

sealed class TwinBoltTetheredBuster(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TwinBolt, hint: "Tankbuster! - Watch for Tethered Player!", AIHints.PredictedDamageType.Tankbuster);
sealed class TwinBoltAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TwinBolt1, 5f);

sealed class ClampKB(BossModule module)
    : Components.SimpleKnockbacks(
        module,
        (uint)AID.Clamp,
        distance: 20f,
        kind: Kind.DirForward,
        shape: new AOEShapeRect(9f + module.PrimaryActor.HitboxRadius, 5f)); // width 10 => halfwidth 5

sealed class BreathwingKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.BreathWing, distance: 20f, kind: Kind.DirForward);

sealed class DownburstKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Downburst, distance: 20f, kind: Kind.AwayFromOrigin);

sealed class DownburstTornado(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEShapeCircle _shape = new(5f);

    private readonly List<AOEInstance> _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = _aoesBuffer;
        aoes.Clear();
        foreach (var a in Module.Enemies((uint)OID.Gen_AlteRoite)
                     .Where(a => a.Position.InCircle(Module.Arena.Center, 2f) && Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.Downburst))
        {
            aoes.Add(new(_shape, a.Position.Quantized(), a.Rotation, default, Colors.Danger));
        }
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class BlazeLevinStackSpread(BossModule module) : Components.IconStackSpread(module, stackIcon: (uint)IconID.StackBlaze, spreadIcon: (uint)IconID.LevinSpread,
 stackAID: (uint)AID.Blaze, spreadAID: (uint)AID.Levinbolt, stackRadius: 6f, spreadRadius: 6f, activationDelay: 5.0);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 252u, NameID = 5629u)]
public class O1NAlteRoite(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f));

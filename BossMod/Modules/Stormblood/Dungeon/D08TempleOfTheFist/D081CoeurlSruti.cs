namespace BossMod.Stormblood.Dungeon.D08TempleOfTheFist.D081CoeurlSruti;

public enum OID : uint
{
    Boss = 0x1B53,
    CoeurlSmriti = 0x1B54,
    Helper = 0x18D6
}

public enum AID : uint
{
    AutoAttack = 870,

    Pounce = 8145,
    Jump = 8146,
    RadialBlaster = 8147,
    WideBlaster = 8148,
    BasicInstinct = 8149,
    ElectricBurst = 8150,
    HeatLightningVisual = 8151,
    HeatLightning = 8152
}

public enum SID : uint
{
    MagicVulnerabilityUp = 658,
    DamageUp = 290
}

sealed class RadialBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadialBlaster, 15.2f);
sealed class WideBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WideBlaster, new AOEShapeCone(30.2f, 60f.Degrees()));
sealed class ElectricBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.ElectricBurst);
sealed class HeatLightning(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HeatLightning, 5f);
sealed class BasicInstinct(BossModule module) : Components.CastHint(module, (uint)AID.BasicInstinct, "Coeurls gain damage up!");

sealed class D081CoeurlSrutiStates : StateMachineBuilder
{
    public D081CoeurlSrutiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RadialBlaster>()
            .ActivateOnEnter<WideBlaster>()
            .ActivateOnEnter<ElectricBurst>()
            .ActivateOnEnter<HeatLightning>()
            .ActivateOnEnter<BasicInstinct>()
            .Raw.Update = () =>
            {
                if (!module.PrimaryActor.IsDeadOrDestroyed)
                {
                    return false;
                }
                var smriti = module.Enemies((uint)OID.CoeurlSmriti);
                var count = smriti.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (!smriti[i].IsDeadOrDestroyed)
                    {
                        return false;
                    }
                }
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 236, NameID = 6119)]
public sealed class D081CoeurlSruti(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new(
        [new Polygon(new(423.15f, 460.90f), 19.5f, 64)],
        [new Rectangle(new(423.15f, 441.71f), 10f, 1f), new Rectangle(new(442.76f, 460.90f), 1f, 10f)]);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 1,
                (uint)OID.CoeurlSmriti => 0,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.CoeurlSmriti));
    }
}

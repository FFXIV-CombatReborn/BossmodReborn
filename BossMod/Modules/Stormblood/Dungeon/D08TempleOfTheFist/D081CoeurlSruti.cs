namespace BossMod.Stormblood.Dungeon.D08TempleOfTheFist.D081CoeurlSruti;

public enum OID : uint
{
    Boss = 0x1B53, // R=4.200
    CoeurlSmriti = 0x1B54, // R=4.200
    Helper = 0x18D6 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/CoeurlSmriti->player, no cast, single-target

    Pounce = 8145, // Boss/CoeurlSmriti->player, no cast, single-target
    Jump = 8146, // Boss/CoeurlSmriti->location, no cast, single-target
    RadialBlaster = 8147, // Boss->self, 4.0s cast, range 11+R circle
    WideBlaster = 8148, // CoeurlSmriti->self, 4.0s cast, range 26+R 120.000-degree cone
    BasicInstinct = 8149, // CoeurlSmriti->self, 3.0s cast, single-target
    ElectricBurst = 8150, // CoeurlSmriti->self, 4.0s cast, range 80+R circle
    HeatLightningVisual = 8151, // CoeurlSmriti->self, 3.4s cast, single-target
    HeatLightning = 8152 // Helper->player, 4.0s cast, range 5 circle
}

public enum SID : uint
{
    MagicVulnerabilityUp = 658, // Magic damage taken is increased.
    DamageUp = 290 // CoeurlSmriti->Helper/CoeurlSmriti, extra=0x0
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

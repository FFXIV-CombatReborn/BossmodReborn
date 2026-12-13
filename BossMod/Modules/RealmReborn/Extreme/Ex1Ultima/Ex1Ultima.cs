namespace BossMod.RealmReborn.Extreme.Ex1Ultima;

sealed class RadiantPlume(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadiantPlume, 8f);
sealed class WeightOfTheLand(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WeightOfTheLand, 6f);
sealed class Eruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Eruption, 8f);

abstract class MagitekRay(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(40f, 3f));
sealed class MagitekRayCenter(BossModule module) : MagitekRay(module, (uint)AID.MagitekRayCenter);
sealed class MagitekRayLeft(BossModule module) : MagitekRay(module, (uint)AID.MagitekRayLeft);
sealed class MagitekRayRight(BossModule module) : MagitekRay(module, (uint)AID.MagitekRayRight);

sealed class AssaultCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AssaultCannon, new AOEShapeRect(45f, 1f));

// TODO: homing lasers & ceruleum vent? do we care? damage is not high, and visual clutter sucks
// TODO: diffractive laser cleave? do we care?.. it's a bit problematic, since it shouldn't be active when many other mechanics are in progress, and it doesn't really add much value...
public sealed class Ex1UltimaStates : StateMachineBuilder
{
    public Ex1UltimaStates(BossModule module) : base(module)
    {
        // note: we don't use phases/states to represent fight progress, because 'phase' change can happen at different time and have different impact on ability timings
        // also 'phase' change can happen mid-mechanic, in which case mechanic still runs to completion - so we can't just remove components immediately
        // garuda end is PATE 0655 on UltimaGaruda
        // titan end is PATE 0656 on UltimaTitan
        // ifrit end is PATE 0657 on UltimaIfrit
        TrivialPhase(0u, 600f)
            .ActivateOnEnter<ViscousAetheroplasm>()
            .ActivateOnEnter<MistralSongVulcanBurst>()
            .ActivateOnEnter<EyeOfTheStormGeocrush>()
            .ActivateOnEnter<RadiantPlume>()
            .ActivateOnEnter<WeightOfTheLand>()
            .ActivateOnEnter<Eruption>()
            .ActivateOnEnter<CrimsonCyclone>()
            .ActivateOnEnter<TankPurge>()
            .ActivateOnEnter<MagitekRayCenter>()
            .ActivateOnEnter<MagitekRayLeft>()
            .ActivateOnEnter<MagitekRayRight>()
            .ActivateOnEnter<AethericBoom>()
            .ActivateOnEnter<Aetheroplasm>()
            .ActivateOnEnter<AssaultCannon>()
            .ActivateOnEnter<Freefire>()
            .ActivateOnEnter<Ex1UltimaAI>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 68u, NameID = 2137u)]
public sealed class Ex1Ultima(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.MagitekBit));
    }
}

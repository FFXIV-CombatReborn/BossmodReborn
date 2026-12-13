namespace BossMod.RealmReborn.Alliance.A32FiveheadedDragon;

class WhiteBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteBreath, new AOEShapeCone(30, 60.Degrees()));
class BreathOfFire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BreathOfFire, 6);
class BreathOfLight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BreathOfLight, 6);
class BreathOfPoison(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BreathOfPoison, 6);
class BreathOfIce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BreathOfIce, 6);

class Radiance(BossModule module) : Components.RaidwideCast(module, (uint)AID.Radiance);
class HeatWave(BossModule module) : Components.RaidwideCast(module, (uint)AID.HeatWave);
sealed class Discordance(BossModule module) : Components.RaidwideCast(module, (uint)AID.Discordance, "Raidwide, kill the heads!");
sealed class Stack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon318, (uint)AID.BreathOfThunder, 6f, 6d, 3);
sealed class TankCleave(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack1, new AOEShapeCone(14f, 60f.Degrees()), activeWhileCasting: false);
sealed class Fermata(BossModule module) : Components.BaitAwayIcon(module, 20f, (uint)IconID.Icon46, (uint)AID.Fermata, 8.6d);
sealed class Heads(BossModule module) : Components.AddsMulti(module, [(uint)OID.HeadOfPoison, (uint)OID.HeadOfFire, (uint)OID.HeadOfThunder, (uint)OID.HeadOfIce], 1);
sealed class Prominence(BossModule module) : Components.Adds(module, (uint)OID.Prominence, 2);
sealed class Slimes(BossModule module) : Components.AddsMulti(module, [(uint)OID.PoisonSlime, (uint)OID.ToxicSlime], 1);

sealed class IceFloor(BossModule module) : Components.VoidzoneAtCastTarget(module, 12f, (uint)AID.BreathOfIce, GetVoidzones, 7.4d)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var floors = module.Enemies((uint)OID.IceFloor);
        var result = new List<Actor>(floors.Count);
        for (var i = 0; i < floors.Count; ++i)
        {
            var z = floors[i];
            if (z.EventState != 7)
            {
                result.Add(z);
            }
        }
        return result;
    }
}

sealed class HeatWavePyretic(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Stay, WorldState.CurrentTime);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3227)]
public class A32FiveheadedDragon(WorldState ws, Actor primary) : BossModule(ws, primary, new(200, 180), new ArenaBoundsCircle(30))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.HeadOfFire));
        Arena.Actors(Enemies((uint)OID.HeadOfPoison));
        Arena.Actors(Enemies((uint)OID.HeadOfThunder));
        Arena.Actors(Enemies((uint)OID.HeadOfIce));
        Arena.Actors(Enemies((uint)OID.Prominence));
        Arena.Actors(Enemies((uint)OID.PoisonSlime));
        Arena.Actors(Enemies((uint)OID.ToxicSlime));
        Arena.Actors(Enemies((uint)OID.DragonfireFly));
    }
}

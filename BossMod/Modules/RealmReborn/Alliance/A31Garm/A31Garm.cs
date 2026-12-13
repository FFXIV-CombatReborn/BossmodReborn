namespace BossMod.RealmReborn.Alliance.A31Garm;

public enum OID : uint
{
    Boss = 0xD9C, // R3.700, x3
    Helper = 0x1B2, // R0.500
    TwoHeadedDragon = 0xD9D, // R4.000
    SacrificedNinja = 0xD9F, // R0.500
    SacrificedKunoichi = 0xD9E, // R0.500
    BurnPuddle = 0x1E9701 // R0.500, EventObj type, (EventState 7 = inactive)
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/SacrificedNinja/SacrificedKunoichi->player, no cast, single-target
    TheDragonsVoice = 3344, // Boss->self, 4.5s cast, range 30 circle
    TheRamsVoice = 3343, // Boss->self, 3.0s cast, range 6+R circle
    MarrowDrainLeft = 3340, // Boss->self, 3.0s cast, range 6+R 120-degree cone
    MarrowDrainMiddle = 3341, // Boss->self, 3.0s cast, range 6+R 120-degree cone
    MarrowDrainRight = 3342, // Boss->self, 3.0s cast, range 6+R 120-degree cone
    BurnPuddle = 3410, // Helper->location, 10.0s cast, range 14 circle

    MeanThrash = 3345, // TwoHeadedDragon->self, 2.0s cast, range 6+R 120-degree cone
    AutoAttackDragon = 682, // TwoHeadedDragon->players, no cast, range 6+R cone
    Diarchy = 3346, // TwoHeadedDragon->self, 0.5s cast, range 9+R cone
    BallOfFire = 3347, // TwoHeadedDragon->location, 3.0s cast, range 6 circle
    BallOfIce = 3348 // TwoHeadedDragon->location, 3.0s cast, range 6 circle
}

sealed class MarrowDrain(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.MarrowDrainLeft, (uint)AID.MarrowDrainMiddle, (uint)AID.MarrowDrainRight], new AOEShapeCone(9.7f, 60f.Degrees()));
sealed class TheDragonsVoice(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheDragonsVoice, new AOEShapeDonut(8f, 30f));
sealed class TheDragonsVoiceInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.TheDragonsVoice, showNameInHint: true);
sealed class TheRamsVoice(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheRamsVoice, 9f);
sealed class TheRamsVoiceInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.TheRamsVoice, showNameInHint: true);
sealed class BurnPuddle(BossModule module) : Components.VoidzoneAtCastTarget(module, 14f, (uint)AID.BurnPuddle, GetVoidzones, default)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.BurnPuddle);
        var result = new List<Actor>(enemies.Count);
        foreach (var z in enemies)
        {
            if (z.EventState != 7)
            {
                result.Add(z);
            }
        }
        return result;
    }
}
sealed class MeanThrash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MeanThrash, new AOEShapeCone(10f, 60f.Degrees()));
sealed class Diarchy(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Diarchy, new AOEShapeCone(13f, 45f.Degrees()));
sealed class BallOfFire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BallOfFire, 6f);
sealed class BallOfIce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BallOfIce, 6f);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.TwoHeadedDragon, (uint)OID.SacrificedNinja, (uint)OID.SacrificedKunoichi]);

sealed class A31GarmStates : StateMachineBuilder
{
    private static readonly uint[] _adds = [(uint)OID.TwoHeadedDragon, (uint)OID.SacrificedNinja, (uint)OID.SacrificedKunoichi];

    public A31GarmStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MarrowDrain>()
            .ActivateOnEnter<TheDragonsVoice>()
            .ActivateOnEnter<TheDragonsVoiceInterrupt>()
            .ActivateOnEnter<TheRamsVoice>()
            .ActivateOnEnter<TheRamsVoiceInterrupt>()
            .ActivateOnEnter<BurnPuddle>()
            .ActivateOnEnter<MeanThrash>()
            .ActivateOnEnter<Diarchy>()
            .ActivateOnEnter<BallOfFire>()
            .ActivateOnEnter<BallOfIce>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () =>
            {
                // done once all three garms are dead and the adds that spawned have been cleared
                foreach (var b in module.Enemies((uint)OID.Boss))
                {
                    if (!b.IsDeadOrDestroyed)
                    {
                        return false;
                    }
                }
                var addsSpawned = false;
                for (var i = 0; i < _adds.Length; ++i)
                {
                    foreach (var a in module.Enemies(_adds[i]))
                    {
                        addsSpawned = true;
                        if (!a.IsDeadOrDestroyed)
                        {
                            return false;
                        }
                    }
                }
                return addsSpawned;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3243)]
public sealed class A31Garm(WorldState ws, Actor primary) : BossModule(ws, primary, new(-77f, 383f), new ArenaBoundsCircle(30f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(Enemies((uint)OID.Boss));
    }
}

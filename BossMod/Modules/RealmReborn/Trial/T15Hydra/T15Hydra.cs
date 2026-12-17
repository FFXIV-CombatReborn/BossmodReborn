namespace BossMod.RealmReborn.Trial.T15Hydra;

public enum OID : uint
{
    Boss = 0x6A1, // R4.000, x1
    Wyvern = 0x6A2, // R2.880, x3, spawn during fight
    Helper = 0x7FB
}

public enum AID : uint
{
    AutoAttack = 682, // Boss->player, no cast, range 6+R cone, auto-attack
    AutoAttackWyvern = 870, // Wyvern->player, no cast, single-target

    WhiteBreath = 683, // Boss->self, 2.5s cast, range 10+R 120-degree cone, infirmity
    BallOfFire = 685, // Boss->location, 3.0s cast, range 6 circle, burns, leaves a fire patch
    BallOfIce = 687, // Boss->location, 3.0s cast, range 6 circle, heavy, leaves an ice patch
    RadiantBreath = 689, // Boss->self, 3.0s cast, sheet: range 20 circle; hits only past melee (safe at 5.8, hit at 9.4-19.3)
    Triumvirate = 1278, // Boss->self, 0.5s cast, range 9+R cone, at the tank, also hits anyone else in front (seen 47 degrees off)
    MeanThrash = 1279, // Boss->self, 2.0s cast, range 6+R 120-degree cone, behind him (the cast rotation already points backwards)
    FearItself = 1280, // Boss->self, 6.0s cast, sheet: range 54+R circle; hits only past melee (safe at 2.1, hit at 14.3), hysteria
    Bravery = 1281, // Wyvern->Boss, 2.5s cast, single-target, buffs him, not interruptible
    BlazingTrail = 1277, // Wyvern->self, no cast, range 15+R width 11 rect, at its target about every 8s
    SpikedTail = 1309 // Wyvern->player, no cast, single-target
}

public enum SID : uint
{
    Infirmity = 172, // HP recovery via healing magic is reduced.
    Hysteria = 296 // Unable to act on your own free will.
}

sealed class WhiteBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteBreath, new AOEShapeCone(14f, 60f.Degrees()));
sealed class MeanThrash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MeanThrash, new AOEShapeCone(10f, 60f.Degrees()));
sealed class MeanThrashKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.MeanThrash, 10f, shape: new AOEShapeCone(10f, 60f.Degrees()));
sealed class Balls(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BallOfFire, (uint)AID.BallOfIce], 6f);
sealed class RadiantBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadiantBreath, new AOEShapeDonut(6f, 20f));
sealed class FearItself(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FearItself, new AOEShapeDonut(6f, 58f));
sealed class Bravery(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Bravery);
sealed class Triumvirate(BossModule module) : Components.Cleave(module, (uint)AID.Triumvirate, new AOEShapeCone(13f, 50f.Degrees()));
sealed class BlazingTrail(BossModule module) : Components.Cleave(module, (uint)AID.BlazingTrail, new AOEShapeRect(17.88f, 5.5f), [(uint)OID.Wyvern]);

sealed class T15HydraStates : StateMachineBuilder
{
    public T15HydraStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WhiteBreath>()
            .ActivateOnEnter<MeanThrash>()
            .ActivateOnEnter<MeanThrashKnockback>()
            .ActivateOnEnter<Balls>()
            .ActivateOnEnter<RadiantBreath>()
            .ActivateOnEnter<FearItself>()
            .ActivateOnEnter<Bravery>()
            .ActivateOnEnter<Triumvirate>()
            .ActivateOnEnter<BlazingTrail>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 75, NameID = 2161)]
public sealed class T15Hydra(WorldState ws, Actor primary) : BossModule(ws, primary, new(-257.04f, 17.44f), new ArenaBoundsCircle(30f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.Wyvern)
            {
                e.Priority = 1;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Wyvern));
    }
}

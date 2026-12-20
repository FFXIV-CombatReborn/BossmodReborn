namespace BossMod.Shadowbringers.Foray.Skirmish.MyFamilyAndOtherAnimals;

public enum OID : uint
{
    Daguza = 0x2FCF, // R1.500, x1
    Henchman1 = 0x2F5A, // R1.000, x1
    Henchman2 = 0x2F5B, // R0.960, x1
    Henchman3 = 0x2F5C, // R0.960, x1
    Henchman4 = 0x2F5D, // R1.900, x1
    TamedPeiste = 0x2F5E, // R2.200, x1
    TamedMada = 0x2F5F, // R2.280, x1
    TamedLion = 0x2F60, // R2.000, x1
    TamedCyclops = 0x2F61, // R4.000, x1
    WarPrimelephas = 0x2F99 // R6.000, x1
}

public enum AID : uint
{
    AutoAttack1 = 21263, // Henchman1/Henchman2/Henchman3/Henchman4/TamedPeiste/TamedLion/TamedCyclops->player, no cast, single-target
    AutoAttack2 = 21264, // Daguza/TamedMada/WarPrimelephas->player, no cast, single-target

    Lunge = 21478, // Daguza->self, 3.0s cast, range 4 width 3 rect
    RunWild = 21286, // Daguza->WarPrimelephas, 4.0s cast, single-target

    Overpower = 21287, // Henchman1->self, 4.0s cast, range 6 90-degree cone
    Iai = 21288, // Henchman3->self, 3.0s cast, range 6 120-degree cone
    Buffet = 21289, // TamedMada->self, 3.0s cast, range 8 120-degree cone
    Glower = 21290, // TamedCyclops->self, 3.0s cast, range 17 width 7 rect
    HundredTonzeSwing = 21291, // TamedCyclops->self, 5.0s cast, range 13 circle

    TrunkSmash = 21438, // WarPrimelephas->self, 3.0s cast, range 6 ?-degree cone
    Rear = 21439 // WarPrimelephas->self, 3.0s cast, range 6 circle
}

sealed class Lunge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(6f, 45f.Degrees()));
sealed class Iai(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Iai, new AOEShapeCone(6f, 60f.Degrees()));
sealed class Buffet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Buffet, new AOEShapeCone(8f, 60f.Degrees()));
sealed class Glower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Glower, new AOEShapeRect(17f, 3.5f));
sealed class HundredTonzeSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HundredTonzeSwing, 13f);
sealed class TrunkSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TrunkSmash, new AOEShapeCone(6f, 60f.Degrees()));
sealed class Rear(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rear, 6f);

sealed class MyFamilyAndOtherAnimalsStates : StateMachineBuilder
{
    public MyFamilyAndOtherAnimalsStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<Overpower>()
            .ActivateOnEnter<Iai>()
            .ActivateOnEnter<Buffet>()
            .ActivateOnEnter<Glower>()
            .ActivateOnEnter<HundredTonzeSwing>()
            .ActivateOnEnter<TrunkSmash>()
            .ActivateOnEnter<Rear>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1619u, PrimaryActorOID = (uint)OID.Daguza)]
public sealed class MyFamilyAndOtherAnimals(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Henchman1, (uint)OID.Henchman2, (uint)OID.Henchman3, (uint)OID.Henchman4, (uint)OID.TamedPeiste, (uint)OID.TamedMada, (uint)OID.TamedLion, (uint)OID.TamedCyclops, (uint)OID.WarPrimelephas];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Daguza or (uint)OID.Henchman1 or (uint)OID.Henchman2 or (uint)OID.Henchman3 or (uint)OID.Henchman4 or (uint)OID.TamedPeiste or (uint)OID.TamedMada or (uint)OID.TamedLion or (uint)OID.TamedCyclops or (uint)OID.WarPrimelephas => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

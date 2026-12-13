namespace BossMod.RealmReborn.Dungeon.D24TamTaraDeepcroftHard.D243AvereBravearm;

public enum OID : uint
{
    Boss = 0xBF3, // R=1.800
    EddaPureheart = 0xBF4, // R=0.500
    BestGargoyle = 0xBF1, // R=2.300
    BestVodoriga = 0xBF2, // R=1.200
    GroomToBe = 0xBF0, // R=0.500
    EddaCircle = 0x1E963E // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target

    EyesForYou = 2403, // Boss->self, no cast, range 6+R ?-degree cone
    HeadOverHeels = 2404, // Boss->player, no cast, single-target
    Desolation = 2406, // BestGargoyle->self, 2.5s cast, range 55+R width 6 rect
    RedWedding = 2402, // EddaPureheart->self, no cast, range 50+R circle
    TerrorEye = 2407 // BestVodoriga->location, 2.5s cast, range 6 circle
}

public enum SID : uint
{
    Bleeding = 320 // none->player, extra=0x0
}

sealed class EyesForYou(BossModule module) : Components.Cleave(module, (uint)AID.EyesForYou, new AOEShapeCone(7.8f, 45f.Degrees()));
sealed class Desolation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Desolation, new AOEShapeRect(57.3f, 3f));
sealed class TerrorEye(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TerrorEye, 6f);

sealed class EddaCircle(BossModule module) : Components.Voidzone(module, 5.5f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.EddaCircle);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }
        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class RedWedding(BossModule module) : Components.RaidwideInstant(module, (uint)AID.RedWedding, 36.1d)
{
    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor.OID == (uint)OID.EddaPureheart && modelState == 12)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

sealed class Grooms(BossModule module) : Components.Adds(module, (uint)OID.GroomToBe, 1)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the zombies before they reach the center!");
        }
    }
}

sealed class D243AvereBravearmStates : StateMachineBuilder
{
    public D243AvereBravearmStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<EyesForYou>()
            .ActivateOnEnter<Desolation>()
            .ActivateOnEnter<TerrorEye>()
            .ActivateOnEnter<EddaCircle>()
            .ActivateOnEnter<RedWedding>()
            .ActivateOnEnter<Grooms>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 24, NameID = 2860)]
public sealed class D243AvereBravearm(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Circle(new(-50.95f, -12.13f), 19.5f)], [new Rectangle(new(-68.84f, -3.64f), 8f, 1.5f, -64.6f.Degrees())]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.EddaPureheart), Colors.Object, true);
    }
}

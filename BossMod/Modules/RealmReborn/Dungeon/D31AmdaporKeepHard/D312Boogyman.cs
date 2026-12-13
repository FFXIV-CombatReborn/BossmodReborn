namespace BossMod.RealmReborn.Dungeon.D31AmdaporKeepHard.D312Boogyman;

public enum OID : uint
{
    Boss = 0xD62, // R1.800, x1
    Doppelganger = 0xD63, // R=1.800
    Luminescence = 0xD64, // R1.000, x1 (spawn during fight)
    BloodmoonSacrifice = 0xD65, // R=0.750
    BloodmoonMartyr = 0xD67 // R=0.750
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/BloodmoonSacrifice/BloodmoonMartyr/Doppelganger->player, no cast, single-target

    SmiteOfGloom = 3169, // Boss/Doppelganger->players, 3.0s cast, range 3 circle
    RipplesOfGloom = 3170, // Boss->self, 3.0s cast, range 80+R circle
    Invisible = 3171, // Boss/Doppelganger->self, 3.0s cast, single-target
    Entrance = 3173, // Boss/Doppelganger->self, 2.5s cast, range 60+R 120.000-degree cone
    Doppelganger = 3174, // Boss->self, 3.0s cast, single-target
    BanishingLight = 3175, // Luminescence->player, 1.0s cast, single-target
    CadavericSpasm = 3177, // BloodmoonSacrifice->player, no cast, single-target
    SpontaneousCombustion = 3179 // BloodmoonMartyr->self, 15.0s cast, range 60+R circle
}

public enum SID : uint
{
    Invisible = 616, // Boss->Boss, extra=0x0
    Irradiated = 617 // none->player, extra=0x0
}

// while the boss is invisible, players need Irradiated (from a luminescence orb) to hit it:
// without it, go to an orb (or where the last one vanished); with it, go after the boss
sealed class InvisibilityMechanic(BossModule module) : BossComponent(module)
{
    private bool invisible;
    private BitMask irradiated;
    private readonly List<Actor> luminescences = [];
    private WPos? lastLuminescence;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!invisible)
        {
            return;
        }
        if (irradiated[slot])
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(Module.PrimaryActor, 1f, 10f));
            return;
        }
        var count = luminescences.Count;
        if (count != 0)
        {
            // upstream had these two branches swapped, so it never walked to a live orb
            for (var i = 0; i < count; ++i)
            {
                var l = luminescences[i];
                hints.GoalZones.Add(AIHints.GoalProximity(l.Position, 0.5f, 10f));
                hints.SetPriority(l, 1);
            }
        }
        else if (lastLuminescence is WPos last)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(last, 0.25f, 10f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (invisible && !irradiated[slot])
        {
            hints.Add("Touch a luminescence to see the boss!");
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Luminescence)
        {
            luminescences.Add(actor);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Luminescence)
        {
            lastLuminescence = actor.Position;
            luminescences.Remove(actor);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Invisible && actor == Module.PrimaryActor)
        {
            invisible = true;
        }
        else if (status.ID == (uint)SID.Irradiated)
        {
            irradiated.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Invisible && actor == Module.PrimaryActor)
        {
            invisible = false;
        }
        else if (status.ID == (uint)SID.Irradiated)
        {
            irradiated.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }
}

sealed class SmiteOfGloom(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.SmiteOfGloom, 3f);
sealed class RipplesOfGloom(BossModule module) : Components.RaidwideCast(module, (uint)AID.RipplesOfGloom);
sealed class Entrance(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Entrance, new AOEShapeCone(61.8f, 60f.Degrees()));
sealed class SpontaneousCombustion(BossModule module) : Components.RaidwideCast(module, (uint)AID.SpontaneousCombustion, "Raidwide + bleed, kill the Martyr!");
sealed class BloodmoonMartyr(BossModule module) : Components.Adds(module, (uint)OID.BloodmoonMartyr, 2);
sealed class BloodmoonSacrifice(BossModule module) : Components.Adds(module, (uint)OID.BloodmoonSacrifice, 1);

sealed class D312BoogymanStates : StateMachineBuilder
{
    public D312BoogymanStates(D312Boogyman module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<InvisibilityMechanic>()
            .ActivateOnEnter<SmiteOfGloom>()
            .ActivateOnEnter<RipplesOfGloom>()
            .ActivateOnEnter<Entrance>()
            .ActivateOnEnter<SpontaneousCombustion>()
            .ActivateOnEnter<BloodmoonMartyr>()
            .ActivateOnEnter<BloodmoonSacrifice>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && module.DoppelgangersDead();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Simon Latusek (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 29, NameID = 3274)]
public sealed class D312Boogyman(WorldState ws, Actor primary) : BossModule(ws, primary, new(200f, -150f), new ArenaBoundsSquare(20f))
{
    public bool DoppelgangersDead()
    {
        var doppelgangers = Enemies((uint)OID.Doppelganger);
        var count = doppelgangers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!doppelgangers[i].IsDeadOrDestroyed)
            {
                return false;
            }
        }
        return true;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Doppelganger));
        Arena.Actors(Enemies((uint)OID.Luminescence), Colors.Object, true);
    }
}

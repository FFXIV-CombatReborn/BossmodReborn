namespace BossMod.RealmReborn.Dungeon.D20LostCityOfAmdapor.D201DecayingGourmand;

public enum OID : uint
{
    Boss = 0xA80, // R=2.850
    VoraciousMaw = 0xA81 // R=2.850
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    MoldyPhlegm = 941, // Boss->location, 2.5s cast, range 6 circle
    Attractant = 1845, // Boss->player, no cast, single-target
    Devour = 1846, // Boss->player, no cast, single-target
    DirtySneeze = 1847, // Boss->player, no cast, single-target
    Beatdown = 1848, // Boss->self, 2.0s cast, range 3+R width 3 rect
    SporeCloud = 1849, // Boss->self, no cast, range 40+R circle
    Inhale = 1854 // Boss->player, no cast, single-target
}

public enum SID : uint
{
    Pollen = 19, // puddle DoT
    Poison = 275, // Boss->player, extra=0x1
    Prey = 420, // Boss->player, extra=0x0
    Devoured = 421 // Boss->player, extra=0x0
}

public enum TetherID : uint
{
    Attractant = 17 // Boss->player
}

sealed class MoldyPhlegm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MoldyPhlegm, 6f);
sealed class Beatdown(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Beatdown, new AOEShapeRect(5.85f, 1.5f));
sealed class Pollen(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Pollen, "Pollen", "pollen");
sealed class SporeCloud(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Poison, "Poison", "poisoned");

sealed class VoraciousMawHint(BossModule module) : BossComponent(module)
{
    private BitMask _preyed;
    private BitMask _devoured;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey)
        {
            _preyed[Raid.FindSlot(actor.InstanceID)] = true;
        }
        else if (status.ID == (uint)SID.Devoured)
        {
            _devoured[Raid.FindSlot(actor.InstanceID)] = true;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey)
        {
            _preyed[Raid.FindSlot(actor.InstanceID)] = false;
        }
        else if (status.ID == (uint)SID.Devoured)
        {
            _devoured[Raid.FindSlot(actor.InstanceID)] = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_preyed[slot])
        {
            hints.Add("Targeted by Inhale!");
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_devoured.Any())
        {
            hints.Add("Kill Voracious Maw to free devoured ally!");
        }
    }
}

sealed class D201DecayingGourmandStates : StateMachineBuilder
{
    public D201DecayingGourmandStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MoldyPhlegm>()
            .ActivateOnEnter<Beatdown>()
            .ActivateOnEnter<Pollen>()
            .ActivateOnEnter<SporeCloud>()
            .ActivateOnEnter<VoraciousMawHint>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 22, NameID = 2556)]
public sealed class D201DecayingGourmand(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, -18f), new ArenaBoundsCircle(24f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID == (uint)OID.VoraciousMaw ? 2 : 1;
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.VoraciousMaw));
    }
}

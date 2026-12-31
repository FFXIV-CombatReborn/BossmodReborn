namespace BossMod.RealmReborn.Dungeon.D27SastashaHard.D271Karlabos;

public enum OID : uint
{
    Boss = 0xCBA, // R=4.000
    Tail = 0xD08 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target

    Impale = 3054, // Boss->player, no cast, single-target
    MarkOfDeath = 3055, // Boss->player, no cast, single-target
    Inspire = 3056, // Boss->player, no cast, single-target
    StunClaws = 3057, // Boss->player, no cast, single-target
    Expire = 3058, // Boss->self, no cast, single-target
    AquaBall = 3059, // D08->player, no cast, range 5 circle
    TailScrew = 3060, // Boss->player, 3.0s cast, single-target
    WildInstinct = 3061 // Boss->self, no cast, single-target
}

public enum SID : uint
{
    Slime = 569, // Tail->player, extra=0x0
    Prey = 420 // Boss->player, extra=0x0
}

class MarkOfDeath(BossModule module) : Components.SingleTargetInstant(module, (uint)AID.MarkOfDeath)
{
    private BitMask _marked;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _marked[slot] = true;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Prey && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _marked[slot] = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        // Tanks should pass the stun to a DPS so they can stun TailScrew later
        if (_marked[slot] && actor.Role == Role.Tank)
        {
            hints.Add("Run through a DPS!");
        }
    }
}

// Cast is vulnerable to stun, but not interrupt
class TailScrew(BossModule module) : Components.CastInterruptHint(module, (uint)AID.TailScrew, false, true);
sealed class TailScrewDamage(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TailScrew, "Tail Screw: cleanse Slime from the target!");
class AquaBall(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Slime, "Slime", "slimed");

sealed class AquaBallSpread(BossModule module) : Components.UniformStackSpread(module, default, 5f)
{
    public override void Update()
    {
        if (Spreads.Count != 0 && Spreads.Ref(0).Activation.AddSeconds(1d) < WorldState.CurrentTime)
        {
            Spreads.Clear();
        }

        base.Update();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Expire:
                Spreads.Clear();
                AddSpreads(Raid.WithoutSlot(false, true), WorldState.FutureTime(1.8d));
                break;
            case (uint)AID.AquaBall:
                Spreads.Clear();
                break;
        }
    }
}

class D271KarlabosStates : StateMachineBuilder
{
    public D271KarlabosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AquaBall>()
            .ActivateOnEnter<AquaBallSpread>()
            .ActivateOnEnter<TailScrew>()
            .ActivateOnEnter<TailScrewDamage>()
            .ActivateOnEnter<MarkOfDeath>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Zaventh, The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 28, NameID = 3014)]
public class D271Karlabos(WorldState ws, Actor primary) : BossModule(ws, primary, new(166.5f, -85.25f), new ArenaBoundsCircle(21.5f));

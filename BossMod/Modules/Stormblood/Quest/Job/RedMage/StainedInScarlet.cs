namespace BossMod.Stormblood.Quest.Job.RedMage.StainedInScarlet;

public enum OID : uint
{
    Boss = 0x1AF5, // R0.500
    Arya = 0x1AF3, // R0.500
    EmptyAssassin = 0x1AF4, // R0.500
    Voidfire = 0x1AFA, // R1.000
}

public enum AID : uint
{
    DarkFireIIIBoss = 1305, // Boss->location, 2.2s cast, range 5 circle
    DarkFireIII = 8017, // Helper->location, 2.2s cast, range 5 circle
    BlackBlood = 8009, // Boss->player, 4.7s cast, range 5 circle stack with Arya
    EnchantedMoulinet = 8015, // Boss->self, 2.7s cast, range 6 120-degree cone
    Brand = 7870, // Boss->player, 2.7s cast, width 4 rect charge, always at the player so not dodgeable
    Soulsteal = 8018, // Boss->player, 7.7s cast, single-target
    FireBurst = 8019, // Voidfire->self, 24.7s cast, range 10 circle, gives Suppuration; covers the arena, a killed Voidfire leaves the only safe gap
}

class DarkFireIIIBoss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkFireIIIBoss, 5);
class DarkFireIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkFireIII, 5);
class BlackBlood(BossModule module) : StackWithAlly(module, (uint)AID.BlackBlood, (uint)OID.Arya, 5f);
class EnchantedMoulinet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EnchantedMoulinet, new AOEShapeCone(6, 60.Degrees()));

class FireBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireBurst, 10)
{
    public bool GapOpen { get; private set; }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!GapOpen && Casters.Count > 0)
        {
            hints.Add("Destroy a Voidfire to open a safe spot!");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (actor.OID == (uint)OID.Voidfire && Casters.Count > 0)
        {
            GapOpen = true;
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => GapOpen ? base.ActiveAOEs(slot, actor) : [];

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        base.OnCastFinished(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            GapOpen = Casters.Count > 0 && (GapOpen || caster.IsDead);
        }
    }
}

class LambardStates : StateMachineBuilder
{
    public LambardStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DarkFireIIIBoss>()
            .ActivateOnEnter<DarkFireIII>()
            .ActivateOnEnter<BlackBlood>()
            .ActivateOnEnter<EnchantedMoulinet>()
            .ActivateOnEnter<FireBurst>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68118, NameID = 6670)]
public class Lambard(WorldState ws, Actor primary) : BossModule(ws, primary, new(392, -353), new ArenaBoundsCircle(25))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var arya = Enemies((uint)OID.Arya).Find(a => !a.IsDead);
        Actor? voidfire = null;
        if (FindComponent<FireBurst>()?.GapOpen != true)
        {
            var nearest = float.MaxValue;
            foreach (var fire in Enemies((uint)OID.Voidfire))
            {
                if (fire.IsDead || !fire.IsTargetable)
                {
                    continue;
                }

                if (fire.InstanceID == actor.TargetID)
                {
                    voidfire = fire;
                    break;
                }
                var distance = actor.DistanceToHitbox(fire);
                if (distance < nearest)
                {
                    nearest = distance;
                    voidfire = fire;
                }
            }
        }
        foreach (var h in hints.PotentialTargets)
        {
            h.Priority = h.Actor == voidfire ? 2
                : (OID)h.Actor.OID == OID.Voidfire ? AIHints.Enemy.PriorityPointless
                : (OID)h.Actor.OID == OID.EmptyAssassin ? 1 : 0;
        }

        if (actor.Class != Class.RDM || hints.ForbiddenZones.Exists(z => z.shapeDistance.Distance(actor.Position) < 0))
        {
            return;
        }

        if (actor.HPMP.CurHP < actor.HPMP.MaxHP * 3 / 10)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(BossMod.RDM.AID.Vercure), actor, ActionQueue.Priority.VeryHigh);
        }
        else if (arya != null && arya.HPMP.CurHP < arya.HPMP.MaxHP / 2)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(BossMod.RDM.AID.Vercure), arya, ActionQueue.Priority.VeryHigh);
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var enemy in WorldState.Actors)
        {
            if (!enemy.IsAlly && enemy.IsTargetable)
            {
                Arena.Actor(enemy);
            }
        }
    }
}

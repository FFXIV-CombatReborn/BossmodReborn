namespace BossMod.Shadowbringers.Quest.Role.TheLostAndTheFound.Yxtlilton;

public enum OID : uint
{
    Boss = 0x29B0,
    Helper = 0x233C
}

public enum AID : uint
{
    TheCodexOfDarknessII = 17010, // Boss->self, 3.0s cast, range 100 circle
    TheCodexOfGravity = 17014, // Boss->player, 4.5s cast, range 6 circle
}

class CodexOfDarknessII(BossModule module) : Components.RaidwideCast(module, (uint)AID.TheCodexOfDarknessII);
class CodexOfGravity(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.TheCodexOfGravity, 6f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Stacks.Count != 0)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 1.5f), Stacks[0].Activation);
        }
    }
}

class LamittAI(WorldState ws) : QuestBattle.UnmanagedRotation(ws, 25f)
{
    protected override void Exec(Actor? primaryTarget)
    {
        if (primaryTarget == null)
        {
            return;
        }

        var party = World.Party.WithoutSlot(false, false);

        Hints.GoalZones.Add(p =>
        {
            var count = 0;
            for (var i = 0; i < party.Length; ++i)
            {
                var act = party[i];
                if (act.Position.InCircle(p, 15 + 0.5f + act.HitboxRadius))
                {
                    ++count;
                }
            }
            return count;
        });

        if (party.Length == 0)
        {
            return;
        }

        var lowest = party[0];
        for (var i = 1; i < party.Length; ++i)
        {
            if (party[i].PendingHPRatio < lowest.PendingHPRatio)
            {
                lowest = party[i];
            }
        }
        var esunable = Array.Find(party, x => x.FindStatus(482) != null);
        var doomed = Array.Find(party, x => x.FindStatus(1769) != null);
        var partyHealth = 0f;
        for (var i = 0; i < party.Length; ++i)
        {
            partyHealth += party[i].PendingHPRatio;
        }

        partyHealth /= party.Length;

        // pre heal during doom cast since it does insane damage for some reason
        if (primaryTarget.CastInfo is { Action.ID: 17011 } ci && ci.TargetID == Player.InstanceID)
        {
            if (Player.PendingHPRatio <= 0.8f)
            {
                UseAction(Roleplay.AID.RonkanCureII, Player);
            }
        }

        if (partyHealth < 0.6f)
        {
            UseAction(Roleplay.AID.RonkanMedica, Player);
        }

        if (lowest.HPMP.CurHP * 3 <= lowest.HPMP.MaxHP)
        {
            UseAction(Roleplay.AID.RonkanCureII, lowest);
        }

        if (esunable != null)
        {
            UseAction(Roleplay.AID.RonkanEsuna, esunable);
        }

        if (doomed != null)
        {
            UseAction(Roleplay.AID.RonkanRenew, doomed);
            UseAction(Roleplay.AID.RonkanCureII, doomed);
        }

        UseAction(Roleplay.AID.RonkanStoneII, primaryTarget);
    }
}

class AutoLamitt(BossModule module) : QuestBattle.UnmanagedRotationComponent<LamittAI>(module);

class YxtliltonStates : StateMachineBuilder
{
    public YxtliltonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AutoLamitt>()
            .ActivateOnEnter<CodexOfDarknessII>()
            .ActivateOnEnter<CodexOfGravity>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68806, NameID = 8393)]
public class Yxtlilton(WorldState ws, Actor primary) : BossModule(ws, primary, new(-120f, -770f), new ArenaBoundsCircle(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var a in WorldState.Actors)
        {
            if (!a.IsAlly)
            {
                Arena.Actor(a);
            }
        }
    }
}

namespace BossMod.QuestBattle.Endwalker.MSQ;

class ImperialAI(WorldState ws) : UnmanagedRotation(ws, 3f)
{
    protected override void Exec(Actor? primaryTarget)
    {
        if (Player.FindStatus(2736u) != null)
        {
            var someTarget = Hints.FirstPotentialTarget(x => x.Actor.Position.InRect(new WPos(68f, -222f), new WDir(52f, default), 16f) && (x.Actor.Position - Player.Position).LengthSq() <= 900f);
            if (someTarget != null)
            {
                UseAction(Roleplay.AID.DiffractiveMagitekCannonIFTC, someTarget.Actor, 0, someTarget.Actor.PosRot.XYZ());
                UseAction(Roleplay.AID.MagitekCannonIFTC, someTarget.Actor, 0, someTarget.Actor.PosRot.XYZ());
            }
            // mount rotation
            return;
        }

        if (Player.HPMP.CurHP < Player.HPMP.MaxHP * 0.75f && World.Client.DutyActions[0].CurCharges > 0)
        {
            UseAction(Roleplay.AID.MedicalKit, Player, -50f);
        }

        if (primaryTarget is not { IsAlly: false })
        {
            return;
        }

        if (Player.InCombat)
        {
            UseAction(Roleplay.AID.RampartIFTC, Player, -50f);
        }

        switch (ComboAction)
        {
            case Roleplay.AID.RiotBladeIFTC:
                UseAction(Roleplay.AID.FightOrFlightIFTC, Player, -50f);
                UseAction(Roleplay.AID.RageOfHaloneIFTC, primaryTarget);
                break;
            case Roleplay.AID.FastBladeIFTC:
                UseAction(Roleplay.AID.FightOrFlightIFTC, Player, -50f);
                UseAction(Roleplay.AID.RiotBladeIFTC, primaryTarget);
                break;
        }

        UseAction(Roleplay.AID.FastBladeIFTC, primaryTarget);
    }
}

[ZoneModuleInfo(BossModuleInfo.Maturity.Contributed, 793u)]
internal class InFromTheCold(WorldState ws) : QuestBattle(ws)
{
    private readonly ImperialAI _ai = new(ws);

    public override void AddQuestAIHints(Actor player, AIHints hints)
    {
        foreach (var h in hints.PotentialTargets)
        {
            var a = h.Actor;
            var pos = a.Position;
            if (!pos.InCircle(player.Position, 40f))
            {
                continue;
            }

            if (!a.InCombat && !pos.AlmostEqual(new(111f, -317f), 10f))
            {
                hints.AddForbiddenZone(new SDCone(pos, 8.5f + a.HitboxRadius, a.Rotation, 45f.Degrees()));
                hints.AddForbiddenZone(new SDCircle(pos, a.HitboxRadius));
            }
        }

        _ai.Execute(player, hints);
    }

    public override List<QuestObjective> DefineObjectives(WorldState ws) => [
        new QuestObjective(ws)
            .Named("Combat")
            .Hints((player, hints) => hints.ForcedMovement = new(default, default, 1f))
            .With(obj => {
                obj.Update += () => obj.CompleteIf(World.Party.Player()?.PosRot.Z > -320f);
            }),

        new QuestObjective(ws)
            .Named("Medkit")
            .Hints((player, hints) => hints.PrioritizeTargetsByOID(0x3507))
            .WithInteract(0x3507u)
            .With(obj => obj.OnDutyActionsChange += (op) => obj.CompleteIf(op.Slots[0].Action.ID == 27315u)),

        new QuestObjective(ws)
            .Named("F")
            .WithInteract(0x3507u)
            .With(obj => obj.OnEventObjectAnimation += (act, p1, p2) => obj.CompleteIf(act.OID == 0x1EA1A1u && p1 == 4 && p2 == 8)),

        new QuestObjective(ws)
            .Named("Reaper 1")
            .MoveHint(new WPos(134f, -290f), 0.1f)
            .MoveHint(new WPos(133f, -262f), 0.2f)
            .MoveHint(new WPos(133f, -234f), 0.3f)
            .WithInteract(0x1EB456u)
            .With(obj => obj.OnDirectorUpdate += (diru) => obj.CompleteIf(diru.UpdateID == 0x10000002u && diru.Param1 == 0x76DFu)),

        new QuestObjective(ws)
            .Named("Wounded Imperial")
            .Hints((player, hints) => {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(new WPos(105, -259), 3));
                if (player.Position.AlmostEqual(new WPos(111.218f, -257.802f), 2)) { hints.WantJump = true; } })
            .With(obj => obj.OnDirectorUpdate += (diru) => obj.CompleteIf(diru.UpdateID == 0x10000002u && diru.Param1 == 0x76E0u)),

        new QuestObjective(ws)
            .Named("Key")
            .WithInteract(0xFE20Bu)
            .With(obj => obj.OnDirectorUpdate += (diru) => obj.CompleteIf(diru.UpdateID == 0x10000002u && diru.Param1 == 0x76E2u)),

        new QuestObjective(ws)
            .Named("Fuel")
            .MoveHint(new WPos(133f, -231f), 0.1f)
            .MoveHint(new WPos(160f, -224f), 0.2f)
            .MoveHint(new WPos(188f, -227f), 0.3f)
            .WithInteract(0x1EB69Eu)
            .Hints((player, hints) => {
                if (player.Position.AlmostEqual(new WPos(109f, -257.263f), 2f))
                {
                    hints.WantJump = true;
                }
            })
            .With(obj => obj.OnStatusGain += (act, st) => obj.CompleteIf(act.OID == default && st.ID == 404u)),

        new QuestObjective(ws)
            .Named("Refuel")
            .MoveHint(new WPos(165f, -235f), 0.1f)
            .MoveHint(new WPos(137f, -233f), 0.2f)
            .Hints((player, hints) => {
                hints.InteractWithOID(World, 0x1EB56Fu);
                if (hints.InteractWithTarget == null) { hints.InteractWithOID(World, 0x1EB4F1u); } })
            .With(obj => obj.OnDirectorUpdate += (diru) => obj.CompleteIf(diru.UpdateID == 0x10000002u && diru.Param1 == 0x76C1u)),

        new QuestObjective(ws)
            .Named("Mount")
            .WithInteract(0x1EB45B)
            .With(obj => obj.OnStatusGain += (act, st) => obj.CompleteIf(act.OID == default && st.ID == 2736u)),

        new QuestObjective(ws)
            .Named("Combat")
            .With(obj => obj.OnDirectorUpdate += (diru) => obj.CompleteIf(diru.UpdateID == 0x10000002u && diru.Param1 == 0x76C2u)),

        new QuestObjective(ws)
            .Named("Help the townspeople")
            .WithConnection(new Vector3(96, 10.8f, -215.7f))
            .WithConnection(new Vector3(17, 10.8f, -154.9f))
            .Hints((player, hints) => {
                hints.WantDismount = true;
            })
            .CompleteOnKilled(0x351C), // almasty

        new QuestObjective(ws)
            .Named("Miniboss")
            .WithConnection(new Vector3(-80, 10.8f, -181.5f))
            .With(obj => {
                obj.OnStatusGain += (act, st) => obj.CompleteIf(act.OID == default && st.ID == 2737u);
            }),

        new QuestObjective(ws)
            .Named("Leave")
            .Hints((player, hints) => hints.ForcedMovement = new(-0.33f, default, 0.67f))
    ];
}

namespace BossMod.RealmReborn.Alliance.A33QueenScylla;

public enum OID : uint
{
    Boss = 0xDA0, // R3.250, Queen Scylla
    ForbiddenGate = 0xE73, // R1.500
    ForbiddenGateLarge = 0xE74, // R1.500
    Thor = 0xDA1, // R1.000
    Jormungand = 0xDA2, // R2.300
    XandesClone = 0xDA3, // R3.000
    FakeChest = 0x1E9709 // R0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/Thor/Jormungand/XandesClone->player, no cast, single-target
    Unholy = 2362, // Boss->location, no cast, range 40 circle
    Firewalker = 2329, // Boss->self, no cast, range 5+R cone
    VoidCall = 3439, // ForbiddenGate/ForbiddenGateLarge->self, 15.0s cast, single-target
    AncientFlare = 2347, // Boss->self, 6.0s cast, range 81 circle
    LightningBolt = 2368, // Thor->location, 2.5s cast, range 5 circle
    Tremblor = 2381, // Jormungand->location, 3.0s cast, range 6 circle
    DoubleAxeHandle = 2354, // XandesClone->player, no cast, single-target
    AncientQuake = 3413, // XandesClone->self, no cast, range 60 circle
    AncientQuaga = 3412, // XandesClone->self, 5.0s cast, range 60 circle
    AuraCannon = 2358 // XandesClone->self, 3.0s cast, range 60+R width 10 rect
}

sealed class AncientFlare(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientFlare);
sealed class AncientFlareInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.AncientFlare, showNameInHint: true);
sealed class AncientQuaga(BossModule module) : Components.RaidwideCast(module, (uint)AID.AncientQuaga);
sealed class AncientQuagaInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.AncientQuaga, showNameInHint: true);
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 5f);
sealed class Tremblor(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tremblor, 6f);
sealed class AuraCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuraCannon, new AOEShapeRect(63f, 5f));

sealed class Firewalker(BossModule module) : Components.Cleave(module, (uint)AID.Firewalker, new AOEShapeCone(8.25f, 45f.Degrees()), activeWhileCasting: false);

sealed class ForbiddenGates(BossModule module) : Components.AddsMulti(module, [(uint)OID.ForbiddenGate, (uint)OID.ForbiddenGateLarge], 2);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Thor, (uint)OID.Jormungand], 1);
sealed class Bosses(BossModule module) : Components.AddsMulti(module, [(uint)OID.Boss, (uint)OID.XandesClone]);

// one of the chests summons xande's clone, which has to be opened for the encounter to progress
sealed class FalseChest(BossModule module) : BossComponent(module)
{
    private Actor? ActiveChest()
    {
        foreach (var c in Module.Enemies((uint)OID.FakeChest))
        {
            if (c.IsTargetable)
            {
                return c;
            }
        }
        return null;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveChest() != null)
        {
            hints.Add("Open chest to summon Xande");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (ActiveChest() is not Actor chest)
        {
            return;
        }

        hints.InteractWithTarget = chest;
        hints.GoalZones.Add(AIHints.GoalSingleTarget(chest.Position, 3f));
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (ActiveChest() is Actor chest)
        {
            Arena.ZoneCircleOutline(chest.Position, 1.5f, Colors.Safe);
        }
    }
}

sealed class A33QueenScyllaStates : StateMachineBuilder
{
    public A33QueenScyllaStates(BossModule module) : base(module)
    {
        var gatesSeen = false;
        var xandeSeen = false;
        var addsSeen = false;
        TrivialPhase()
            .ActivateOnEnter<AncientFlare>()
            .ActivateOnEnter<AncientFlareInterrupt>()
            .ActivateOnEnter<AncientQuaga>()
            .ActivateOnEnter<AncientQuagaInterrupt>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<Tremblor>()
            .ActivateOnEnter<AuraCannon>()
            .ActivateOnEnter<Firewalker>()
            .ActivateOnEnter<ForbiddenGates>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<Bosses>()
            .ActivateOnEnter<FalseChest>()
            .Raw.Update = () =>
            {
                var xande = module.Enemies((uint)OID.XandesClone);
                var jorm = module.Enemies((uint)OID.Jormungand);
                var thor = module.Enemies((uint)OID.Thor);
                var gates = module.Enemies((uint)OID.ForbiddenGate);
                var gatesLarge = module.Enemies((uint)OID.ForbiddenGateLarge);
                gatesSeen |= gates.Count + gatesLarge.Count != 0;
                xandeSeen |= xande.Count != 0;
                addsSeen |= jorm.Count + thor.Count != 0;

                var xandeCleared = xandeSeen && AllDead(xande);
                var gatesCleared = gatesSeen && AllDead(gates) && AllDead(gatesLarge);
                var addsCleared = addsSeen && AllDead(jorm) && AllDead(thor);
                var addsDone = !addsSeen || addsCleared;
                return module.PrimaryActor.IsDeadOrDestroyed && xandeCleared && (gatesSeen || addsSeen) && (gatesCleared || addsCleared) && addsDone;
            };
    }

    private static bool AllDead(List<Actor> actors)
    {
        for (var i = 0; i < actors.Count; ++i)
        {
            if (!actors[i].IsDeadOrDestroyed)
            {
                return false;
            }
        }
        return true;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3247)]
public sealed class A33QueenScylla(WorldState ws, Actor primary) : BossModule(ws, primary, new(130f, 265f), new ArenaBoundsCircle(30f));

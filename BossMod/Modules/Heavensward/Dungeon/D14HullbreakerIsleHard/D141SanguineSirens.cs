namespace BossMod.Heavensward.Dungeon.D14HullbreakerIsleHard.D141SanguineSirens;

public enum OID : uint
{
    Boss = 0x1638, // R=0.550
    Targirl = 0x1639, // R=0.550
    Lodeswoman = 0x163B, // R=0.550
    Gunner = 0x163E, // R=0.550
    BattleCoeurl = 0x1641, // R=2.520
    LadyInfernal = 0x1678, // R=0.500
    Helper = 0x1683 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target
    AutoAttackCoeurl = 872, // BattleCoeurl->player, no cast, single-target

    Overpower = 6109, // Targirl->self, 3.0s cast, range 6+R 90.000-degree cone
    IronTempest = 1003, // Targirl->self, 3.5s cast, range 5+R circle
    DeadOrAlive = 6110, // Lodeswoman->self, 3.0s cast, range 40+R width 3 rect
    Cannonfire = 6112, // LadyInfernal->location, 3.0s cast, range 7 circle
    Pounce = 6111 // BattleCoeurl->player, no cast, single-target
}

public enum SID : uint
{
    HealingMagicDown = 697, // BattleCoeurl->player, extra=0x0
    PhysicalDamageUp = 1018, // none->EminentGrief, extra=0x8
    VulnerabilityUp = 893 // Lodeswoman->player, extra=0x1
}

public enum TetherID : uint
{
    BattleCoeurl = 12 // BattleCoeurl->player
}

sealed class DeadOrAlive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeadOrAlive, new AOEShapeRect(40.55f, 1.5f));
sealed class Cannonfire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cannonfire, 7f);
sealed class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(6.55f, 45f.Degrees()));
sealed class IronTempest(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronTempest, 5.55f);
sealed class Sirens(BossModule module) : Components.AddsMulti(module, [(uint)OID.Targirl, (uint)OID.Lodeswoman, (uint)OID.Gunner], 1);

sealed class BattleCoeurl(BossModule module) : Components.Adds(module, (uint)OID.BattleCoeurl, 2)
{
    private readonly Dictionary<ulong, ulong> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.BattleCoeurl)
        {
            _tethers[source.InstanceID] = tether.Target;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.BattleCoeurl)
        {
            _tethers.Remove(source.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _tethers.Remove(actor.InstanceID);

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Battle Coeurl tethered to the healer!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = Actors.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = Actors[i];
            if (!c.IsDeadOrDestroyed && c.IsTargetable && _tethers.TryGetValue(c.InstanceID, out var targetId) && WorldState.Actors.Find(targetId) is { } target)
            {
                Arena.AddLine(c.Position, target.Position, Colors.Danger);
            }
        }
    }
}

sealed class D141SanguineSirensStates : StateMachineBuilder
{
    public D141SanguineSirensStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DeadOrAlive>()
            .ActivateOnEnter<Cannonfire>()
            .ActivateOnEnter<Overpower>()
            .ActivateOnEnter<IronTempest>()
            .ActivateOnEnter<Sirens>()
            .ActivateOnEnter<BattleCoeurl>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed || module.PrimaryActor.IsTargetable;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 172, NameID = 4848)]
public sealed class D141SanguineSirens(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(220f, 10.8f), new(230.2f, 10.8f), new(232.4f, 6.7f), new(236.6f, 3f), new(240.4f, -1.5f), new(242f, -9.1f), new(241.8f, -16.8f),
        new(239.6f, -24.7f), new(237.5f, -28.5f), new(232.1f, -31.9f), new(229.2f, -36.1f), new(224.9f, -39.1f), new(220f, -38.6f), new(217.6f, -38.3f), new(215.1f, -38.6f),
        new(212.8f, -37.7f), new(210.7f, -36.5f), new(207.3f, -32.9f), new(206.9f, -29.7f), new(205.7f, -28f), new(200.7f, -24.5f), new(199.7f, -22.7f), new(198.4f, -16.8f),
        new(197.4f, -15f), new(197.4f, -9f), new(198.4f, -7.2f), new(200.3f, 0.3f), new(207.2f, 7.2f), new(214.2f, 10.8f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override bool CheckPull() => !PrimaryActor.IsTargetable && IsAnyActorInCombat([(uint)OID.Targirl, (uint)OID.Lodeswoman, (uint)OID.Gunner, (uint)OID.BattleCoeurl]);
}

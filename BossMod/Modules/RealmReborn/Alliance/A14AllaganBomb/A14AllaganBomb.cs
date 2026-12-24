namespace BossMod.RealmReborn.Alliance.A14AllaganBomb;

public enum OID : uint
{
    Boss = 0x967, // R1.500-4.500, x1
    Vassago = 0x96A, // R4.600, x3
    AllaganBalloon = 0x968, // R2.400, x0 (spawn during fight)
    AllaganNapalm = 0x969 // R2.400, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 1461, // Vassago->player, no cast, single-target
    GrimHalo = 1773, // Vassago->self, no cast, range 6+R circle
    GrimCleaver = 1772, // Vassago->location, no cast, range 1 circle
    GrimFate = 1775, // Vassago->self, no cast, range 8+R 120-degree cone
    AutoAttackBalloon = 1459, // AllaganBalloon->player, no cast, single-target
    CorruptedTail = 1771, // Vassago->player, no cast, single-target
    Desolation = 1774, // Vassago->self, 3.0s cast, range 55+R width 6 rect
    FlameBurst = 1758, // Vassago->location, 5.0s cast, range 12 circle
    Burst = 764
}

sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Vassago, (uint)OID.AllaganBalloon, (uint)OID.AllaganNapalm]);
sealed class Desolation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Desolation, new AOEShapeRect(59.6f, 3f));
sealed class FlameBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlameBurst, 12f);
sealed class GrimFate(BossModule module) : Components.Cleave(module, (uint)AID.GrimFate, new AOEShapeCone(12.6f, 60f.Degrees()), [(uint)OID.Vassago]);

// the bomb should only be attacked once all vassagos are dead
sealed class BossPrio(BossModule module) : Components.GenericInvincible(module)
{
    private readonly Actor[] _boss = [module.PrimaryActor];

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor)
    {
        foreach (var v in Module.Enemies((uint)OID.Vassago))
        {
            if (!v.IsDead)
            {
                return _boss;
            }
        }
        return [];
    }
}

sealed class A14AllaganBombStates : StateMachineBuilder
{
    public A14AllaganBombStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BossPrio>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<Desolation>()
            .ActivateOnEnter<FlameBurst>()
            .ActivateOnEnter<GrimFate>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 1873)]
public sealed class A14AllaganBomb(WorldState ws, Actor primary) : BossModule(ws, primary, new(-110f, -165.6f), new ArenaBoundsCircle(33.2f));

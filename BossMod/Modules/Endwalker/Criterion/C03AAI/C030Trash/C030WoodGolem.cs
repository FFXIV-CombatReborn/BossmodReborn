namespace BossMod.Endwalker.VariantCriterion.C03AAI.C030Trash2;

abstract class Tornado(BossModule module, uint aid) : Components.SpreadFromCastTargets(module, aid, 4f);
sealed class NTornado(BossModule module) : Tornado(module, (uint)AID.NTornado);
sealed class STornado(BossModule module) : Tornado(module, (uint)AID.STornado);

abstract class Ovation(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(12f, 2f));
sealed class NOvation(BossModule module) : Ovation(module, (uint)AID.NOvation);
sealed class SOvation(BossModule module) : Ovation(module, (uint)AID.SOvation);

abstract class C030WoodGolemStates : StateMachineBuilder
{
    private readonly bool _savage;

    public C030WoodGolemStates(BossModule module, bool savage) : base(module)
    {
        _savage = savage;
        DeathPhase(0, SinglePhase);
    }

    private void SinglePhase(uint id)
    {
        AncientAero(id, 11.5f);
        Tornado(id + 0x10000u, 2);
        Ovation(id + 0x20000u, 2.7f);
        SimpleState(id + 0xFF0000u, 10f, "???");
    }

    private void AncientAero(uint id, float delay)
    {
        CastStart(id, _savage ? AID.SAncientAero : AID.NAncientAero, delay);

        var castEnd = SimpleState(id + 1u, 5f, "Interruptible raidwide"); // note: we use custom state instead of cast-end, since cast-end happens whenever anyone presses interrupt - and if not interrupted, spell finish can be slightly delayed
        castEnd.Raw.Comment = "Interruptible cast end";
        castEnd.Raw.Update = timeSinceTransition => Module.PrimaryActor.CastInfo == null && timeSinceTransition >= castEnd.Raw.Duration ? 0 : -1;
    }

    private void Tornado(uint id, float delay)
    {
        Cast(id, _savage ? AID.STornado : AID.NTornado, delay, 5f, "Spread")
            .ActivateOnEnter<NTornado>(!_savage)
            .ActivateOnEnter<STornado>(_savage)
            .DeactivateOnExit<Tornado>();
    }

    private void Ovation(uint id, float delay)
    {
        Cast(id, _savage ? AID.SOvation : AID.NOvation, delay, 4f, "Line")
            .ActivateOnEnter<NOvation>(!_savage)
            .ActivateOnEnter<SOvation>(_savage)
            .DeactivateOnExit<Ovation>();
    }
}
sealed class C030NWoodGolemStates(BossModule module) : C030WoodGolemStates(module, false);
sealed class C030SWoodGolemStates(BossModule module) : C030WoodGolemStates(module, true);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", PrimaryActorOID = (uint)OID.NWoodGolem, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 979u, NameID = 12560u, SortOrder = 6)]
public sealed class C030NWoodGolem(WorldState ws, Actor primary) : C030Trash2(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", PrimaryActorOID = (uint)OID.SWoodGolem, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 980u, NameID = 12560u, SortOrder = 6)]
public sealed class C030SWoodGolem(WorldState ws, Actor primary) : C030Trash2(ws, primary);

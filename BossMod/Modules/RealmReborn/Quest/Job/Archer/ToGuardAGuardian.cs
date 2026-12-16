namespace BossMod.RealmReborn.Quest.Job.ToGuardAGuardian;

public enum OID : uint
{
    Boss = 0x39C, // R1.350, x1
    IxaliLostwing = 0x39D, // R1.080, x5
    IxaliSlowbeak = 0x39E, // R1.080, x5
    IxaliSincaller = 0x39F, // R1.080, x2
    Blanga = 0x3A0, // R1.440, x1
    LesserGargoyle = 0x3A1, // R2.300, x1
    MaskedMage = 0x3A2, // R0.500, x1
    GalfridTheGallant = 0x39A, // R0.500, x1, ally
    MiraudontTheMadder = 0x39B, // R0.550, x1, ally
    Yda = 0x398, // R0.500, x1, ally
    Papalymo = 0x399 // R0.500, x1, ally
}

public enum AID : uint
{
    AutoAttack1 = 870, // Boss/IxaliLostwing->player, no cast, single-target
    AutoAttack2 = 871, // IxaliSlowbeak->player, no cast, single-target
    FastBlade = 9, // Boss->player, no cast, single-target
    SavageBlade = 11, // Boss->player, no cast, single-target
    SwiftGust = 424, // Boss->self, no cast, single-target
    VoidCall = 867, // Boss->self, 3.0s cast, single-target, summons Blanga
    PowerWave = 2188, // IxaliLostwing->self, no cast, range 6+R ?-degree cone
    ComingStorm = 423, // IxaliLostwing->self, 2.5s cast, single-target
    TrueThrust = 75, // IxaliSlowbeak->player, no cast, single-target
    Feint = 76, // IxaliSlowbeak->player, no cast, single-target
    Stone = 119, // IxaliSincaller->player, 1.5s cast, single-target
    Cure = 120, // IxaliSincaller->self, 1.5s cast, single-target
    Aero = 121, // IxaliSincaller->player, no cast, single-target
    FluidAura = 134, // IxaliSincaller->player, no cast, single-target
    TerrorEye = 740, // Blanga->location, 2.5s cast, range 6 circle
    CorruptedTail = 619, // LesserGargoyle->player, no cast, single-target
    Fire = 141, // MaskedMage->player, 2.0s cast, single-target
    Blizzard = 142, // MaskedMage->player, 2.0s cast, single-target
    BlizzardII = 146, // MaskedMage->self, 2.0s cast, range 5 circle
    FireII = 147 // MaskedMage->player, 3.0s cast, range 5 circle
}

sealed class TerrorEye(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TerrorEye, 6f);
sealed class BlizzardII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlizzardII, 5f);
sealed class FireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireII, 5f);

sealed class Cure(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Cure)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.IxaliSincaller)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

sealed class FireInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Fire);
sealed class BlizzardInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Blizzard);
sealed class BlizzardIIInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.BlizzardII);
sealed class FireIIInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.FireII);

sealed class Sincallers(BossModule module) : Components.Adds(module, (uint)OID.IxaliSincaller, 2);
sealed class Blanga(BossModule module) : Components.Adds(module, (uint)OID.Blanga, 2);
sealed class Ixali(BossModule module) : Components.AddsMulti(module, [(uint)OID.IxaliLostwing, (uint)OID.IxaliSlowbeak], 1);
sealed class LesserGargoyle(BossModule module) : Components.Adds(module, (uint)OID.LesserGargoyle, 1);

sealed class QuzalHuatotlStates : StateMachineBuilder
{
    public QuzalHuatotlStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TerrorEye>()
            .ActivateOnEnter<Cure>()
            .ActivateOnEnter<Sincallers>()
            .ActivateOnEnter<Blanga>()
            .ActivateOnEnter<Ixali>();
    }
}

sealed class MaskedMageStates : StateMachineBuilder
{
    public MaskedMageStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BlizzardII>()
            .ActivateOnEnter<FireII>()
            .ActivateOnEnter<FireInterrupt>()
            .ActivateOnEnter<BlizzardInterrupt>()
            .ActivateOnEnter<BlizzardIIInterrupt>()
            .ActivateOnEnter<FireIIInterrupt>()
            .ActivateOnEnter<LesserGargoyle>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 65983, NameID = 946)]
public sealed class QuzalHuatotl(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", PrimaryActorOID = (uint)OID.MaskedMage, GroupType = BossModuleInfo.GroupType.Quest, GroupID = 65983, NameID = 617)]
public sealed class MaskedMage(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    private bool Engaged()
    {
        if (PrimaryActor.InCombat)
        {
            return true;
        }
        var gargoyles = Enemies((uint)OID.LesserGargoyle);
        var count = gargoyles.Count;
        for (var i = 0; i < count; ++i)
        {
            if (gargoyles[i].InCombat)
            {
                return true;
            }
        }
        return false;
    }

    protected override bool CheckPull() => PrimaryActor.IsTargetable && Engaged();

    public override bool CheckReset() => !Engaged();
}

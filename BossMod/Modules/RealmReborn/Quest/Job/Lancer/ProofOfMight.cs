namespace BossMod.RealmReborn.Quest.Job.ProofOfMight;

public enum OID : uint
{
    Boss = 0x223,
    SpurnedSoul1 = 0x5FB,
    SpurnedSoul2 = 0x5FC
}

public enum AID : uint
{
    AutoAttack = 871, // attack, single-target

    Heartstopper = 866, // 3.5y line, 3y wide
    RingOfFrost = 1316, // 6.5y circle
    TheTradersSpurn = 1317, // the Traders' Spurn, single-target
    FireII = 147
}

sealed class Heartstopper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heartstopper, new AOEShapeRect(3.5f, 1.5f));
sealed class RingOfFrost(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RingOfFrost, 6.5f);
sealed class FireII(BossModule module) : Components.CastInterruptHint(module, (uint)AID.FireII);
sealed class SpurnedSouls(BossModule module) : Components.AddsMulti(module, [(uint)OID.SpurnedSoul1, (uint)OID.SpurnedSoul2], 1);

sealed class ProofOfMightStates : StateMachineBuilder
{
    public ProofOfMightStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Heartstopper>()
            .ActivateOnEnter<RingOfFrost>()
            .ActivateOnEnter<FireII>()
            .ActivateOnEnter<SpurnedSouls>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 65975, NameID = 614)]
public sealed class ProofOfMight(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

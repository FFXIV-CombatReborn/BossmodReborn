namespace BossMod.RealmReborn.Quest.MSQ.FoolMeTwice;

public enum OID : uint
{
    Boss = 0x7C4,
    Sagittarius = 0x7C5,
    Eques = 0x7C6,
    Hoplomachus = 0x7C7,
    Medicus = 0x7C8
}

public enum AID : uint
{
    AutoAttackHoplomachus = 870, // attack, single-target
    AutoAttackEques = 871, // attack, single-target
    AutoAttackSagittarius = 873, // attack, single-target

    PhotonStream = 1172, // Photon Stream, 10y line + hitbox, 2y wide
    MagitekCannon = 1204, // 6y circle
    Overclock = 1286, // Overclock, 3.0s base cast, single-target
    Heartstopper = 866 // 3.5y line, 3y wide
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 6f);
sealed class Heartstopper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heartstopper, new AOEShapeRect(3.5f, 1.5f));
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Medicus, (uint)OID.Sagittarius, (uint)OID.Eques, (uint)OID.Hoplomachus], 1);

sealed class FoolMeTwiceStates : StateMachineBuilder
{
    public FoolMeTwiceStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<Heartstopper>()
            .ActivateOnEnter<Adds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 66540, NameID = 2092)]
public sealed class FoolMeTwice(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);

namespace BossMod.Stormblood.Foray.Anemos.Serket;

public enum OID : uint
{
    Boss = 0x2124,
    Helper = 0x216C
}

public enum AID : uint
{
    AutoAttack = 10840, // attack, single-target

    VenomShotVisual = 10699, // Venom Shot, 5.0s base cast, single-target
    VenomShot = 10700 // spread on cast targets
}

sealed class VenomShot(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.VenomShot, 5f);

sealed class SerketStates : StateMachineBuilder
{
    public SerketStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VenomShot>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1339, SortOrder = 11)]
public sealed class Serket(WorldState ws, Actor primary) : AnemosNM(ws, primary);

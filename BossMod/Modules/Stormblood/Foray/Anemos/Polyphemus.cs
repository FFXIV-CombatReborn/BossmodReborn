namespace BossMod.Stormblood.Foray.Anemos.Polyphemus;

public enum OID : uint
{
    Boss = 0x2166
}

public enum AID : uint
{
    AutoAttack = 10861, // attack, single-target

    TenThousandTonzeSwing = 10862, // 26y circle
    PredatorialInstinct = 10863, // Predatorial Instinct, 40y circle + hitbox
    OneHundredTonzeSwipe = 10865, // 15y 120° cone
    Glower = 10866 // 19y line, 7y wide
}

sealed class TenThousandTonzeSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TenThousandTonzeSwing, 26f);
sealed class OneHundredTonzeSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OneHundredTonzeSwipe, new AOEShapeCone(15f, 60f.Degrees()));
sealed class Glower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Glower, new AOEShapeRect(19f, 3.5f));

sealed class PolyphemusStates : StateMachineBuilder
{
    public PolyphemusStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TenThousandTonzeSwing>()
            .ActivateOnEnter<OneHundredTonzeSwipe>()
            .ActivateOnEnter<Glower>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1337, SortOrder = 14)]
public sealed class Polyphemus(WorldState ws, Actor primary) : AnemosNM(ws, primary);

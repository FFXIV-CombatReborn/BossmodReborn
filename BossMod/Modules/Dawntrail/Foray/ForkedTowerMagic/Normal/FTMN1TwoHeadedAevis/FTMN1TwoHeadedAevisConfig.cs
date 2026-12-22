namespace BossMod.Dawntrail.Foray.ForkedTowerMagic.Normal.FTMN1TwoHeadedAevis;

[ConfigKey("encounter.ftmn1twoheadedaevis")]
[ConfigDisplay(Order = 0x171, Parent = typeof(DawntrailConfig))]
public sealed class FTMN1TwoHeadedAevisConfig : ConfigNode
{
    [PropertyDisplay("Force AI to target assigned head")]
    public bool ForceTargeting = false;
}

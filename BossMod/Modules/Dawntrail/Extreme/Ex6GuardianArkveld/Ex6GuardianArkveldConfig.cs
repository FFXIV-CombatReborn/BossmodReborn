namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

[ConfigKey("encounter.ex6guardianarkveld")]
[ConfigDisplay(Order = 0x150, Parent = typeof(DawntrailConfig))]
public class Ex6GuardianArkveldConfig : ConfigNode
{
    public enum LimitCutStrategy
    {
        [PropertyDisplay("Take turns at cardinals (1 W/E)")]
        Circle,
        [PropertyDisplay("Even numbers north, odd numbers south")]
        EvenNorth,
    }

    [PropertyDisplay("Use WTFDIG strats (Hector, wtfdig.info/73/ex6)", tooltip: "Draws your positions and shows hint text for your role. Needs party roles to be assigned. Limit cut always uses the cardinals strat while this is enabled.")]
    public bool UseWTFDIG;

    [PropertyDisplay("Limit cut positioning hints")]
    public LimitCutStrategy LimitCutHints = LimitCutStrategy.Circle;

    public LimitCutStrategy LimitCut => UseWTFDIG ? LimitCutStrategy.Circle : LimitCutHints;
}

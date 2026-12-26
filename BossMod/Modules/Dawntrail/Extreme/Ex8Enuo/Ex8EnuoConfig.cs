namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

[ConfigKey("encounter.ex8enuo")]
[ConfigDisplay(Order = 0x160, Parent = typeof(DawntrailConfig))]
sealed class Ex8EnuoConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector (color pairs on intercards)")]
        Hector,

        [PropertyDisplay("Modified (1L_, color pairs on cardinals)")]
        Modified
    }

    public enum WTFDIGIntermission
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Hector (original pairs, northmost/southmost on your side)")]
        Hector,

        [PropertyDisplay("Snake (G1 west, G2 east)")]
        Snake,

        [PropertyDisplay("A-CW (clockwise from north)")]
        ACW
    }

    public enum WTFDIGHunts
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("CW to CW")]
        CWCW,

        [PropertyDisplay("CW to CCW")]
        CWCCW
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/75/ex8)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG Intermission", depends: nameof(UseWTFDIG))]
    public WTFDIGIntermission WTFDIGIntermissionStrategy = WTFDIGIntermission.Default;

    [PropertyDisplay("WTFDIG Naught Hunts", depends: nameof(UseWTFDIG))]
    public WTFDIGHunts WTFDIGHuntsStrategy = WTFDIGHunts.Default;

    public WTFDIGIntermission Intermission => WTFDIGIntermissionStrategy != WTFDIGIntermission.Default ? WTFDIGIntermissionStrategy
        : WTFDIGStrategy == WTFDIGStrat.Modified ? WTFDIGIntermission.Snake : WTFDIGIntermission.Hector;
    public bool SecondHuntCCW => WTFDIGHuntsStrategy != WTFDIGHunts.Default ? WTFDIGHuntsStrategy == WTFDIGHunts.CWCCW : WTFDIGStrategy == WTFDIGStrat.Modified;
}

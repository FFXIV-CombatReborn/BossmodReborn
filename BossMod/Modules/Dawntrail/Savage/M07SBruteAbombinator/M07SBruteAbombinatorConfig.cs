namespace BossMod.Dawntrail.Savage.M07SBruteAbombinator;

[ConfigKey("encounter.m07sbruteabombinator")]
[ConfigDisplay(Order = 0x120, Parent = typeof(DawntrailConfig))]
public sealed class M07SBruteAbombinatorConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Toxic Friends (NA/EU)")]
        Toxic,
        [PropertyDisplay("Kindred (uptime seeds)")]
        Kindred,
        [PropertyDisplay("Game8 (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR
    }

    public enum WTFDIGPhase2
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Locked (NA/EU)")]
        Locked,
        [PropertyDisplay("Fixed")]
        Fixed,
        [PropertyDisplay("Game8 (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR
    }

    public enum WTFDIGPhase3
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Toxic Friends (NA/EU)")]
        Toxic,
        [PropertyDisplay("Hector")]
        Hector,
        [PropertyDisplay("Game8 (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/72/m7s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Toxic;

    [PropertyDisplay("WTFDIG P2/Seeds", depends: nameof(UseWTFDIG))]
    public WTFDIGPhase2 WTFDIGPhase2Strategy = WTFDIGPhase2.Default;

    [PropertyDisplay("WTFDIG P3", depends: nameof(UseWTFDIG))]
    public WTFDIGPhase3 WTFDIGPhase3Strategy = WTFDIGPhase3.Default;

    public WTFDIGPhase2 P2 => WTFDIGPhase2Strategy != WTFDIGPhase2.Default ? WTFDIGPhase2Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Game8 => WTFDIGPhase2.Game8,
        WTFDIGStrat.MR => WTFDIGPhase2.MR,
        _ => WTFDIGPhase2.Locked
    };

    public WTFDIGPhase3 P3 => WTFDIGPhase3Strategy != WTFDIGPhase3.Default ? WTFDIGPhase3Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Game8 => WTFDIGPhase3.Game8,
        WTFDIGStrat.MR => WTFDIGPhase3.MR,
        _ => WTFDIGPhase3.Toxic
    };

    [PropertyDisplay("Enable seed AOE prediction")]
    public bool EnableSeedPrediction = true;

    [PropertyDisplay("Enable lariat prediction")]
    public bool EnableLariatPrediction = true;
}

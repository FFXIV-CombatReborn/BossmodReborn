namespace BossMod.Dawntrail.Savage.M11STheTyrant;

[ConfigKey("encounter.m11sthetyrant")]
[ConfigDisplay(Order = 0x160, Parent = typeof(DawntrailConfig))]
public sealed class M11STheTyrantConfig : ConfigNode
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector (NA)")]
        Hector,
        [PropertyDisplay("USB + WdZ + Fixed (EU)")]
        USBWdZ,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGSplit
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Toxic")]
        Toxic,
        [PropertyDisplay("Kindred No Buddies")]
        NoBuddies,
        [PropertyDisplay("Hector No Buddies")]
        Hector,
        [PropertyDisplay("Honeyburger (WdZ)")]
        WdZ
    }

    public enum WTFDIGEcliptic
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Toxic")]
        Toxic,
        [PropertyDisplay("Uptime (IEH)")]
        Uptime,
        [PropertyDisplay("Fixed (3CJ)")]
        Fixed
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/74/m11s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG Arena Split", depends: nameof(UseWTFDIG))]
    public WTFDIGSplit WTFDIGSplitStrategy = WTFDIGSplit.Default;

    [PropertyDisplay("WTFDIG Ecliptic Stampede", depends: nameof(UseWTFDIG))]
    public WTFDIGEcliptic WTFDIGEclipticStrategy = WTFDIGEcliptic.Default;

    public WTFDIGSplit Split => WTFDIGSplitStrategy != WTFDIGSplit.Default ? WTFDIGSplitStrategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Hector => WTFDIGSplit.Hector,
        WTFDIGStrat.USBWdZ => WTFDIGSplit.WdZ,
        _ => WTFDIGSplit.Toxic
    };

    public WTFDIGEcliptic Ecliptic => WTFDIGEclipticStrategy != WTFDIGEcliptic.Default ? WTFDIGEclipticStrategy : WTFDIGStrategy == WTFDIGStrat.USBWdZ ? WTFDIGEcliptic.Fixed : WTFDIGEcliptic.Toxic;
}

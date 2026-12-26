namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

[ConfigKey("encounter.ex4zelenia")]
[ConfigDisplay(Order = 0x140, Parent = typeof(DawntrailConfig))]
public sealed class Ex4ZeleniaConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Raidplan (-Wj9 & k9Vc)")]
        Raidplan,

        [PropertyDisplay("Hector")]
        Hector,

        [PropertyDisplay("Mrhappy")]
        Mrhappy,

        [PropertyDisplay("Yukizuri (OT east, H2 south)")]
        Yukizuri
    }

    public enum WTFDIGWitchHunt
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Supports bait first")]
        SupportsFirst,

        [PropertyDisplay("DPS bait first")]
        DPSFirst,

        [PropertyDisplay("DPS in first")]
        DPSIn
    }

    public enum WTFDIGBloom3
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Relative (single inner slice is new north)")]
        Relative,

        [PropertyDisplay("Colors (true north)")]
        Colors
    }

    public enum WTFDIGEscelonsFall2
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Braindead (clock spots)")]
        Clocks,

        [PropertyDisplay("Supports north, DPS south")]
        NorthSouth,

        [PropertyDisplay("Supports west, DPS east")]
        WestEast
    }

    public enum WTFDIGBloom4
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Relative (four empty tiles are new south)")]
        Relative,

        [PropertyDisplay("True north")]
        TrueNorth
    }

    public enum WTFDIGBloom6
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Tank LB3")]
        TankLB3,

        [PropertyDisplay("G1 north, G2 south")]
        NorthSouth,

        [PropertyDisplay("G1 west, G2 east")]
        WestEast
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/72/ex4)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Raidplan;

    [PropertyDisplay("WTFDIG Escelons' Fall 1/3", depends: nameof(UseWTFDIG))]
    public WTFDIGWitchHunt WTFDIGWitchHuntStrategy = WTFDIGWitchHunt.Default;

    [PropertyDisplay("WTFDIG Bloom 3", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom3 WTFDIGBloom3Strategy = WTFDIGBloom3.Default;

    [PropertyDisplay("WTFDIG Escelons' Fall 2", depends: nameof(UseWTFDIG))]
    public WTFDIGEscelonsFall2 WTFDIGEscelonsFall2Strategy = WTFDIGEscelonsFall2.Default;

    [PropertyDisplay("WTFDIG Bloom 4", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom4 WTFDIGBloom4Strategy = WTFDIGBloom4.Default;

    [PropertyDisplay("WTFDIG Bloom 6", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom6 WTFDIGBloom6Strategy = WTFDIGBloom6.Default;

    [PropertyDisplay("Dangerous rose tile color:")]
    [AllowTransparency]
    public Color RoseTileColor = new(0x80008080);

    public WTFDIGWitchHunt WitchHunt => WTFDIGWitchHuntStrategy != WTFDIGWitchHunt.Default ? WTFDIGWitchHuntStrategy
        : WTFDIGStrategy == WTFDIGStrat.Hector ? WTFDIGWitchHunt.DPSIn : WTFDIGWitchHunt.SupportsFirst;
    public WTFDIGBloom3 Bloom3 => WTFDIGBloom3Strategy != WTFDIGBloom3.Default ? WTFDIGBloom3Strategy
        : WTFDIGStrategy is WTFDIGStrat.Raidplan or WTFDIGStrat.Hector ? WTFDIGBloom3.Relative : WTFDIGBloom3.Colors;
    public WTFDIGEscelonsFall2 EscelonsFall2 => WTFDIGEscelonsFall2Strategy != WTFDIGEscelonsFall2.Default ? WTFDIGEscelonsFall2Strategy
        : WTFDIGStrategy is WTFDIGStrat.Raidplan or WTFDIGStrat.Yukizuri ? WTFDIGEscelonsFall2.NorthSouth : WTFDIGEscelonsFall2.WestEast;
    public WTFDIGBloom4 Bloom4 => WTFDIGBloom4Strategy != WTFDIGBloom4.Default ? WTFDIGBloom4Strategy
        : WTFDIGStrategy == WTFDIGStrat.Hector ? WTFDIGBloom4.TrueNorth : WTFDIGBloom4.Relative;
    public WTFDIGBloom6 Bloom6 => WTFDIGBloom6Strategy != WTFDIGBloom6.Default ? WTFDIGBloom6Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Raidplan => WTFDIGBloom6.TankLB3,
        WTFDIGStrat.Hector => WTFDIGBloom6.WestEast,
        _ => WTFDIGBloom6.NorthSouth
    };
}

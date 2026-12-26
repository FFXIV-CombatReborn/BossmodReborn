namespace BossMod.Dawntrail.Savage.M05SDancingGreen;

[ConfigKey("encounter.m05sdancinggreen")]
[ConfigDisplay(Order = 0x100, Parent = typeof(DawntrailConfig))]
public sealed class M05SDancingGreenConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector (NA/EU)")]
        Hector,
        [PropertyDisplay("Game8/Nukemaru (JP)")]
        Game8,
        [PropertyDisplay("MR (OCE)")]
        MR,
        [PropertyDisplay("Latte")]
        Latte,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/72/m5s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("Draw moving exaflare pattern", tooltip: "If disabled the full Ride the Waves exaflare pattern is drawn from the beginning. Otherwise it will move like in normal mode.")]
    public bool MovingExaflares = true;

    [PropertyDisplay("Show all spotlight positions of same order", tooltip: "If enabled all spotlight positions are shown that match your own order.")]
    public bool ShowFromSameOrder = true;
    [PropertyDisplay("Show all spotlight positions of different order", tooltip: "If enabled all spotlight positions are shown that do not match your own order.")]
    public bool ShowFromDifferentOrder = false;

    [PropertyDisplay("Time left before spotlights get drawn")]
    [PropertySlider(0.1f, 34, Speed = 1)]
    public float SpotlightTimer = 34;
}

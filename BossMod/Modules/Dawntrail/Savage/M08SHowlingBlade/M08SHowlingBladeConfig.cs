namespace BossMod.Dawntrail.Savage.M08SHowlingBlade;

[ConfigKey("encounter.m08showlingblade")]
[ConfigDisplay(Order = 0x130, Parent = typeof(DawntrailConfig))]
public sealed class M08SHowlingBladeConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Pastebin + Rinon (NA)")]
        PastebinRinon,
        [PropertyDisplay("Pastebin")]
        Pastebin,
        [PropertyDisplay("84d + DOG (EU)")]
        Dog,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGDecay
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Fering (NA)")]
        Fering,
        [PropertyDisplay("Toxic Friends (EU)")]
        Toxic
    }

    public enum WTFDIGTerrestrial
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Clock (NA)")]
        Clock,
        [PropertyDisplay("Toxic Friends")]
        Toxic,
        [PropertyDisplay("DN")]
        DN,
        [PropertyDisplay("Full Rinon (EU)")]
        FullRinon,
        [PropertyDisplay("Half Rinon")]
        HalfRinon
    }

    public enum WTFDIGMoonlight
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Quad (NA/EU)")]
        Quad,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGTwofold
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Original")]
        Original,
        [PropertyDisplay("Caster southeast (EU)")]
        CasterSE
    }

    public enum WTFDIGLament
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Rinon (NA)")]
        Rinon,
        [PropertyDisplay("Toxic Friends (EU)")]
        Toxic
    }

    public enum WTFDIGLastRay
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,
        [PropertyDisplay("Rinon (NA)")]
        Rinon,
        [PropertyDisplay("Toxic Friends (EU)")]
        Toxic
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/72/m8s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.PastebinRinon;

    [PropertyDisplay("WTFDIG Millennial Decay", depends: nameof(UseWTFDIG))]
    public WTFDIGDecay WTFDIGDecayStrategy = WTFDIGDecay.Default;

    [PropertyDisplay("WTFDIG Terrestrial Rage", depends: nameof(UseWTFDIG))]
    public WTFDIGTerrestrial WTFDIGTerrestrialStrategy = WTFDIGTerrestrial.Default;

    [PropertyDisplay("WTFDIG Beckon Moonlight", depends: nameof(UseWTFDIG))]
    public WTFDIGMoonlight WTFDIGMoonlightStrategy = WTFDIGMoonlight.Default;

    [PropertyDisplay("WTFDIG Twofold Tempest", depends: nameof(UseWTFDIG))]
    public WTFDIGTwofold WTFDIGTwofoldStrategy = WTFDIGTwofold.Default;

    [PropertyDisplay("WTFDIG Lone Wolf's Lament", depends: nameof(UseWTFDIG))]
    public WTFDIGLament WTFDIGLamentStrategy = WTFDIGLament.Default;

    [PropertyDisplay("WTFDIG Ultraviolent Ray 4", depends: nameof(UseWTFDIG))]
    public WTFDIGLastRay WTFDIGLastRayStrategy = WTFDIGLastRay.Default;

    public WTFDIGDecay Decay => WTFDIGDecayStrategy != WTFDIGDecay.Default ? WTFDIGDecayStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon or WTFDIGStrat.Pastebin ? WTFDIGDecay.Fering : WTFDIGDecay.Toxic;

    public WTFDIGTerrestrial Terrestrial => WTFDIGTerrestrialStrategy != WTFDIGTerrestrial.Default ? WTFDIGTerrestrialStrategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Dog => WTFDIGTerrestrial.FullRinon,
        WTFDIGStrat.Toxic => WTFDIGTerrestrial.Toxic,
        _ => WTFDIGTerrestrial.Clock
    };

    public WTFDIGMoonlight Moonlight => WTFDIGMoonlightStrategy != WTFDIGMoonlight.Default ? WTFDIGMoonlightStrategy : WTFDIGStrategy is WTFDIGStrat.Toxic ? WTFDIGMoonlight.Toxic : WTFDIGMoonlight.Quad;

    public WTFDIGTwofold Twofold => WTFDIGTwofoldStrategy != WTFDIGTwofold.Default ? WTFDIGTwofoldStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGTwofold.Original : WTFDIGTwofold.CasterSE;

    public WTFDIGLament Lament => WTFDIGLamentStrategy != WTFDIGLament.Default ? WTFDIGLamentStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGLament.Rinon : WTFDIGLament.Toxic;

    public WTFDIGLastRay LastRay => WTFDIGLastRayStrategy != WTFDIGLastRay.Default ? WTFDIGLastRayStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGLastRay.Rinon : WTFDIGLastRay.Toxic;

    [PropertyDisplay("Show platform numbers")]
    public bool ShowPlatformNumbers = true;

    [PropertyDisplay("Platform number colors:")]
    [AllowTransparency]
    public Color[] PlatformNumberColors = [new(0xffffffff), new(0xffffffff), new(0xffffffff), new(0xffffffff), new(0xffffffff)];

    [PropertyDisplay("Platform number font size")]
    [PropertySlider(0.1f, 100, Speed = 1)]
    public float PlatformNumberFontSize = 22;

    public enum ReignStrategy
    {
        [PropertyDisplay("Show both safespots for current role")]
        Any,
        [PropertyDisplay("Assume G1 left, G2 right when looking at boss from arena center")]
        Standard,
        [PropertyDisplay("Assume G1 right, G2 left when looking at boss from arena center")]
        Inverse,
        [PropertyDisplay("None")]
        Disabled
    }

    [PropertyDisplay("Revolutionary/Eminent Reign positioning hints")]
    public ReignStrategy ReignHints = ReignStrategy.Standard;

    [PropertyDisplay("Show Rinon/Toxic Friends tower spots for Lone Wolf's Lament")]
    public bool LoneWolfsLamentHints = true;
}

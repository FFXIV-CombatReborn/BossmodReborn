namespace BossMod.Dawntrail.Extreme.Ex7Doomtrain;

[ConfigKey("encounter.ex7doomtrain")]
[ConfigDisplay(Order = 0x158, Parent = typeof(DawntrailConfig))]
sealed class Ex7DoomtrainConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector (NA)")]
        Hector,

        [PropertyDisplay("Game8 (JP)")]
        Game8
    }

    public enum WTFDIGIntermission
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Hector (Slide 30)")]
        Hector,

        [PropertyDisplay("Slide 6")]
        Slide6,

        [PropertyDisplay("Static (healers and melees ignore the train direction)")]
        Static,

        [PropertyDisplay("Game8")]
        Game8
    }

    public enum WTFDIGArcane
    {
        [PropertyDisplay("Default for the selected strat")]
        Default,

        [PropertyDisplay("Normal")]
        Normal,

        [PropertyDisplay("2/6 cheese (ignore the moving AOE)")]
        Cheese
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/74/ex7)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG Intermission", depends: nameof(UseWTFDIG))]
    public WTFDIGIntermission WTFDIGIntermissionStrategy = WTFDIGIntermission.Default;

    [PropertyDisplay("WTFDIG Arcane Revelation", depends: nameof(UseWTFDIG))]
    public WTFDIGArcane WTFDIGArcaneStrategy = WTFDIGArcane.Default;

    public WTFDIGIntermission Intermission => WTFDIGIntermissionStrategy != WTFDIGIntermission.Default ? WTFDIGIntermissionStrategy
        : WTFDIGStrategy == WTFDIGStrat.Game8 ? WTFDIGIntermission.Game8 : WTFDIGIntermission.Hector;
    public bool ArcaneCheese => WTFDIGArcaneStrategy != WTFDIGArcane.Default ? WTFDIGArcaneStrategy == WTFDIGArcane.Cheese : WTFDIGStrategy == WTFDIGStrat.Game8;
}

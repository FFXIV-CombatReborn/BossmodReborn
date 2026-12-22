namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

[ConfigKey("encounter.ch01cloudofdarkness")]
[ConfigDisplay(Order = 0x020, Parent = typeof(DawntrailConfig))]
sealed class Ch01CloudOfDarknessConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Raidplan (Aurelia/wfJ/o1Z)")]
        Raidplan,

        [PropertyDisplay("CODCAR")]
        CODCAR,

        [PropertyDisplay("HealerOut")]
        HealerOut,

        [PropertyDisplay("Idyll/game8")]
        Idyll
    }

    public enum WTFDIGAllianceLetter
    {
        [PropertyDisplay("Auto (your in-game alliance)")]
        Auto,

        A,
        B,
        C
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/71/chaotic)", tooltip: "Draws your positions and shows hint text for the selected strat (phase 1 is not covered by Idyll). Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG strat", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Raidplan;

    [PropertyDisplay("WTFDIG alliance", tooltip: "Auto uses the alliance letter the game shows for your party. Pick a letter if your group plays different spots, or for replays recorded before the letter was logged.", depends: nameof(UseWTFDIG))]
    public WTFDIGAllianceLetter WTFDIGAlliance = WTFDIGAllianceLetter.Auto;

    [PropertyDisplay("Show occupied tiles on radar", tooltip: "Required for AI to not step on occupied tiles.")]
    public bool ShowOccupiedTiles = true;
}

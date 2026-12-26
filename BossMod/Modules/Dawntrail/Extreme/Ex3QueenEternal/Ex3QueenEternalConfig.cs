namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

[ConfigKey("encounter.ex3queeneternal")]
[ConfigDisplay(Order = 0x010, Parent = typeof(DawntrailConfig))]
sealed class Ex3QueenEternalConfig() : ConfigNode()
{
    public enum WTFDIGCoronation
    {
        [PropertyDisplay("Counterclockwise (left)")]
        CCW,
        [PropertyDisplay("Clockwise (right)")]
        CW
    }

    [PropertyDisplay("Use WTFDIG strats (Hector, wtfdig.info/71/ex3)", tooltip: "Draws your positions and shows hint text for your role. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG Coronation", depends: nameof(UseWTFDIG))]
    public WTFDIGCoronation WTFDIGCoronationStrategy = WTFDIGCoronation.CCW;

    [PropertyDisplay("WTFDIG Radical Shift: fixed spots that are safe on every platform", depends: nameof(UseWTFDIG))]
    public bool WTFDIGRadicalShift = true;

    [PropertyDisplay("Absolute Authority: ignore flares, stack together")]
    public bool AbsoluteAuthorityIgnoreFlares = true;

    [PropertyDisplay("Fixed bridge spots for West/East tethers", tooltip: "West/East stretch tethers without crossing is typically used on EU/NA partyfinder, the other option is usually used by JP")]
    [PropertyCombo("No crossing", "Cross (JP)")]
    public bool SideTethersCrossStrategy = false;
}

namespace BossMod.Dawntrail.Extreme.Ex5Necron;

[ConfigKey("encounter.ex5necron")]
[ConfigDisplay(Order = 0x148, Parent = typeof(DawntrailConfig))]
sealed class Ex5NecronConfig() : ConfigNode()
{
    public enum WTFDIGMassMacabre
    {
        [PropertyDisplay("Normal (G1 west, G2 east)")]
        Normal,

        [PropertyDisplay("Uptime (M1/R2 swap, melees take the north towers)")]
        Uptime
    }

    [PropertyDisplay("Use WTFDIG strats (Hector, wtfdig.info/73/ex5)", tooltip: "Draws your positions and shows hint text for your role. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG Mass Macabre (MM2)", depends: nameof(UseWTFDIG))]
    public WTFDIGMassMacabre WTFDIGMassMacabreStrategy = WTFDIGMassMacabre.Normal;
}

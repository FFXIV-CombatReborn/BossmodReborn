namespace BossMod.Dawntrail.Extreme.Ex2ZoraalJa;

[ConfigKey("encounter.ex2zoraalja")]
[ConfigDisplay(Order = 0x00C, Parent = typeof(DawntrailConfig))]
sealed class Ex2ZoraalJaConfig() : ConfigNode()
{
    [PropertyDisplay("Use WTFDIG strats (Conga/Hector, wtfdig.info/70/ex2)", tooltip: "Draws your positions and shows hint text for your role. Needs party roles to be assigned.")]
    public bool UseWTFDIG;
}

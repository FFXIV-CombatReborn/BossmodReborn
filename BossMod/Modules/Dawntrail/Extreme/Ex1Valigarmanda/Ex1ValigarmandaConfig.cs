namespace BossMod.Dawntrail.Extreme.Ex1Valigarmanda;

[ConfigKey("encounter.ex1valigarmanda")]
[ConfigDisplay(Order = 0x008, Parent = typeof(DawntrailConfig))]
sealed class Ex1ValigarmandaConfig() : ConfigNode()
{
    [PropertyDisplay("Use WTFDIG strats (Hector, wtfdig.info/70/ex1)", tooltip: "Draws your positions and shows hint text for your role. Needs party roles to be assigned.")]
    public bool UseWTFDIG;
}

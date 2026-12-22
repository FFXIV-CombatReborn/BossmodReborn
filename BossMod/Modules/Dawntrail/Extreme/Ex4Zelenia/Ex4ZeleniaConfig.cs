namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

[ConfigKey("encounter.ex4zelenia")]
[ConfigDisplay(Order = 0x140, Parent = typeof(DawntrailConfig))]
public sealed class Ex4ZeleniaConfig() : ConfigNode()
{
    [PropertyDisplay("Dangerous rose tile color:")]
    [AllowTransparency]
    public Color RoseTileColor = new(0x80008080);
}

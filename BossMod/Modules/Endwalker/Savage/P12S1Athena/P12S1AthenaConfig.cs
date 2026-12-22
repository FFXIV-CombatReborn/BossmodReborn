namespace BossMod.Endwalker.Savage.P12S1Athena;

[ConfigKey("encounter.p12s1athena")]
[ConfigDisplay(Order = 0x1C1, Parent = typeof(EndwalkerConfig))]
public sealed class P12S1AthenaConfig() : ConfigNode()
{
    public enum EngravementOfSouls1Strategy
    {
        None,

        [PropertyDisplay("Supports CW from N, look for first matching person in final spot")]
        Default,
    }

    [PropertyDisplay("Engravement of Souls 1: resolution hints")]
    public EngravementOfSouls1Strategy Engravement1Hints = EngravementOfSouls1Strategy.Default;
}

namespace BossMod.Shadowbringers;

[ConfigKey("modules.shadowbringers")]
[ConfigDisplay(Order = 3, Parent = typeof(ModuleConfig))]
public sealed class ShadowbringersConfig() : ConfigNode();

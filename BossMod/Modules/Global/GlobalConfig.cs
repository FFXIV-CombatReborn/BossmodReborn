namespace BossMod.Global;

[ConfigKey("modules.global")]
[ConfigDisplay(Order = 99, Parent = typeof(ModuleConfig))]
public sealed class GlobalConfig() : ConfigNode();

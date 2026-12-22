namespace BossMod.Heavensward;

[ConfigKey("modules.heavensward")]
[ConfigDisplay(Order = 1, Parent = typeof(ModuleConfig))]
public sealed class HeavenswardConfig() : ConfigNode();

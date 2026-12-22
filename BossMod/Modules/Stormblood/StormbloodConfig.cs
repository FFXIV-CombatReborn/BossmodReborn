namespace BossMod.Stormblood;

[ConfigKey("modules.stormblood")]
[ConfigDisplay(Order = 2, Parent = typeof(ModuleConfig))]
public sealed class StormbloodConfig() : ConfigNode();

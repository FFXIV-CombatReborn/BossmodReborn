namespace BossMod;

[ConfigKey("actions.gnb")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class GNBConfig : ConfigNode
{
    [PropertyDisplay("Prevent use of 'Lightning Shot' too early when in pre-pull", tooltip: "Stops a Lightning Shot you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyLightningShot = true;
}

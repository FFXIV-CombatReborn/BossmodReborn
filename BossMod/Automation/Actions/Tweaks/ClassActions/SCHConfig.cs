namespace BossMod;

[ConfigKey("actions.sch")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class SCHConfig : ConfigNode
{
    [PropertyDisplay("Prevent use of 'Broil' too early when in pre-pull", tooltip: "Stops a Broil you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyBroil = true;
}

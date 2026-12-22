namespace BossMod;

[ConfigKey("actions.rpr")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class RPRConfig : ConfigNode
{
    [PropertyDisplay("Forbid Harpe too early in prepull", tooltip: "Stops a Harpe you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyHarpe = true;

    [PropertyDisplay("Align Hell's Egress/Ingress with camera direction", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool AlignDashToCamera = false;
}

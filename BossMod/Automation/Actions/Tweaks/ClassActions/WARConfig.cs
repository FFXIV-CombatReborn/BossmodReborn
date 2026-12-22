namespace BossMod;

[ConfigKey("actions.war")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class WARConfig : ConfigNode
{
    [PropertyDisplay("Prefer self-targeted holmgang; requires smart targeting to be enabled (and allows overriding target by mouseover)", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on. Has no effect while Rotation Solver Reborn is loaded, because smart targeting switches itself off then.")]
    public bool HolmgangSelf = true;

    [PropertyDisplay("Forbid tomahawk too early in prepull", tooltip: "Stops a Tomahawk you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyTomahawk = true;
}

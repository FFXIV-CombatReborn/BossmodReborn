namespace BossMod;

[ConfigKey("actions.pld")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class PLDConfig : ConfigNode
{
    [PropertyDisplay("Prevent use of 'Holy Spirit' too early when in pre-pull", tooltip: "Stops a Holy Spirit you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyHolySpirit = true;

    [PropertyDisplay("Prevent use of 'Shield Lob' too early when in pre-pull (if Holy Spirit is not unlocked)", tooltip: "Stops a Shield Lob you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyShieldLob = true;

    public enum WingsBehavior : uint
    {
        [PropertyDisplay("Game default (character-relative, backwards)")]
        Default = 0,

        [PropertyDisplay("Character-relative, forwards")]
        CharacterForward = 1,

        [PropertyDisplay("Camera-relative, backwards")]
        CameraBackward = 2,

        [PropertyDisplay("Camera-relative, forwards")]
        CameraForward = 3,
    }

    [PropertyDisplay("Passage of Arms direction", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public WingsBehavior Wings = WingsBehavior.Default;
}

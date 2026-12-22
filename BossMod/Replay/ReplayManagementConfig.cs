using Dalamud.Interface;

namespace BossMod;

[ConfigKey("replays")]
[ConfigDisplay(Name = "Replays", Order = 0)]
public sealed class ReplayManagementConfig : ConfigNode
{
    [SectionStart("Recording", icon: FontAwesomeIcon.Video)]
    [PropertyDisplay("Show replay management UI")]
    public bool ShowUI = false;

    [PropertyDisplay("Show chat alert when a duty with no module is entered or recorded")]
    public bool ImportantDutyAlert = true;

    [PropertyDisplay("Auto record duties, field operation combat and outdoor encounters")]
    public bool AutoRecord2 = true;

    [PropertyDisplay("Auto record in Duty Recorder replays", depends: nameof(AutoRecord2))]
    public bool AutoARR = false;

    [PropertyDisplay("Anonymize replays", tooltip: "If this option is disabled, replays will contain personally identifying information for your character and any other player you see during the recording - specifically, names and content IDs.")]
    public bool Anonymize = false;

    [PropertyDisplay("Max replays to keep before removal", tooltip: "0 keeps every replay.")]
    [PropertySlider(0, 1000)]
    public int MaxReplays = 0;

    [PropertyDisplay("Maximum extracted clears to keep", tooltip: "0 keeps every clear.")]
    [PropertySlider(0, 1000)]
    public int MaxClears = 0;

    [PropertyDisplay("Maximum recordings with errors to keep", tooltip: "0 keeps every error recording.")]
    [PropertySlider(0, 1000)]
    public int MaxErrors = 0;

    [PropertyDisplay("Format for recorded logs")]
    public ReplayLogFormat WorldLogFormat = ReplayLogFormat.BinaryCompressed;

    [SectionStart("Upload", icon: FontAwesomeIcon.CloudUploadAlt)]
    [PropertyDisplay("Anonymize replays before uploading", tooltip: "Uploads a copy with player names and content IDs replaced. Your own replay file is not changed.")]
    public bool AnonymizeUploads = true;

    public string ReplayFolder = "";
    public float ViewerSplit = 0.45f;
    public int ViewerLanes = 831;
}

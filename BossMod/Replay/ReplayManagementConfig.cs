using Dalamud.Interface;

namespace BossMod;

[ConfigDisplay(Name = "Replays", Order = 0)]
public sealed class ReplayManagementConfig : ConfigNode
{
    [SectionStart("Recording", icon: FontAwesomeIcon.Video)]
    [PropertyDisplay("Show replay management UI")]
    public bool ShowUI = false;

    [PropertyDisplay("Show chat alert when a duty with no module is entered or recorded")]
    public bool ImportantDutyAlert = true;

    [PropertyDisplay("Auto record replays on duty start/end or outdoor module start/end")]
    public bool AutoRecord2 = true;

    [PropertyDisplay("Auto record in Duty Recorder replays", depends: nameof(AutoRecord2))]
    public bool AutoARR = false;

    [PropertyDisplay("Anonymize replays", tooltip: "If this option is disabled, replays will contain personally identifying information for your character and any other player you see during the recording - specifically, names and content IDs.")]
    public bool Anonymize = false;

    [PropertyDisplay("Max replays to keep before removal", tooltip: "0 keeps every replay.")]
    [PropertySlider(0, 1000)]
    public int MaxReplays = 0;

    [PropertyDisplay("Format for recorded logs")]
    public ReplayLogFormat WorldLogFormat = ReplayLogFormat.BinaryCompressed;

    [SectionStart("Packets", icon: FontAwesomeIcon.NetworkWired)]
    [PropertyDisplay("Record and store server packets in the replay")]
    public bool RecordServerPackets = false;

    [PropertyDisplay("Filter noisy server packets (movement, HP/MP, inventory) when recording", depends: nameof(RecordServerPackets))]
    public bool FilterNoisyServerPackets = false;

    [PropertyDisplay("Dump server packets into dalamud.log")]
    public bool DumpServerPackets = false;

    [PropertyDisplay("Ignore packets for other players when dumping to dalamud.log", depends: nameof(DumpServerPackets))]
    public bool DumpServerPacketsPlayerOnly = false;

    [PropertyDisplay("Dump client packets into dalamud.log")]
    public bool DumpClientPackets = false;
    public string ReplayFolder = "";
    public float ViewerSplit = 0.45f;
    public int ViewerLanes = 831;
}

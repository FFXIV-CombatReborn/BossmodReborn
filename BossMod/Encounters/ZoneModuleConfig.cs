using Dalamud.Interface;

namespace BossMod;

[ConfigKey("zonemodules")]
[ConfigDisplay(Name = "Full duty automation", Order = 6)]
public sealed class ZoneModuleConfig : ConfigNode
{
    [SectionStart("General", icon: FontAwesomeIcon.None)]
    [PropertyCombo(["Dummy (dev work only)", "Work in progress", "Contributed", "Verified", "AI support"])]
    [PropertyDisplay("Required maturity for zone modules to be loaded")]
    public BossModuleInfo.Maturity MinMaturity = BossModuleInfo.Maturity.Contributed;

    [PropertyDisplay("Enable automatic execution of quest battles / solo duties")]
    public bool EnableQuestBattles = false;

    [PropertyDisplay("Use dash abilities for navigation (Smudge, Elusive Jump, etc)")]
    public bool UseDash = true;

    [SectionStart("Display", icon: FontAwesomeIcon.WindowMaximize)]
    [PropertyDisplay("Draw waypoints in game world")]
    public bool ShowWaypoints = false;

    [PropertyDisplay("Lock zone module window movement and mouse interaction")]
    public bool Lock = false;

    [PropertyDisplay("Make zone module windows transparent", tooltip: "Removes the black background from zone module windows. Transparency works only on the game's monitor.")]
    public bool TransparentMode = false;
}

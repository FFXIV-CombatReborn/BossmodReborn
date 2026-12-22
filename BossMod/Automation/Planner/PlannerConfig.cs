using Dalamud.Interface;

namespace BossMod.Autorotation;

[ConfigKey("planner")]
[ConfigDisplay(Name = "Cooldown planner", Order = 5)]
public sealed class PlannerConfig : ConfigNode
{
    [SectionStart("Interface", icon: FontAwesomeIcon.Desktop)]
    [PropertyDisplay("Show cooldown plan window")]
    public bool ShowUI = false;

    public enum DtrStatus
    {
        [PropertyDisplay("Disabled")]
        None,
        [PropertyDisplay("Text only")]
        TextOnly,
        [PropertyDisplay("With icon")]
        Icon
    }

    [PropertyDisplay("Show preset and plan status in server bar")]
    [PropertyRadio]
    public DtrStatus ShowDTR = DtrStatus.None;

    [PropertyDisplay("Show positional hints in world", tooltip: "For positional abilities, shows whether to move to your target's flank or rear.")]
    public bool ShowPositionals = false;

    [SectionStart("Suspending automatically", icon: FontAwesomeIcon.PauseCircle)]
    [PropertyDisplay("Suspend the cooldown plan on death")]
    public bool SuspendPlanOnDeath = true;

    [PropertyDisplay("Suspend the cooldown plan if a Luring Trap is triggered", tooltip: "Only applicable in Deep Dungeons")]
    public bool SuspendPlanOnLuring = false;

    [PropertyDisplay("Resume a suspended cooldown plan when exiting combat")]
    public bool ResumePlanOnCombatEnd = true;

    [SectionStart("Pull safety", icon: FontAwesomeIcon.ShieldAlt)]
    [PropertyDisplay("Early pull threshold", tooltip: "If someone enters combat with a boss while the countdown is longer than this value, it's considered a ninja-pull and the cooldown plan is suspended", format: "%.1f s")]
    [PropertySlider(0, 30, Speed = 1)]
    public float EarlyPullThreshold = 1.5f;

    [PropertyDisplay("Suspend the cooldown plan if the boss is pulled without a countdown", tooltip: "Only applies if you have a cooldown plan active.")]
    public bool PlannedPullSafety = true;
}

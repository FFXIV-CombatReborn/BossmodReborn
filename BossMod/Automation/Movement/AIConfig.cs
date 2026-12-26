using BossMod.Autorotation;
using BossMod.Autorotation.MiscAI;
using Dalamud.Interface;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod.AI;

public enum AIMovementMode
{
    [PropertyDisplay("Full")]
    Full,
    [PropertyDisplay("Positional only")]
    PositionalOnly
}

readonly record struct TargetDistanceRange(float Minimum, float Maximum)
{
    public const float Limit = 30f;
    public static readonly TargetDistanceRange MeleeDefault = new(0f, 2.5f);
    public static readonly TargetDistanceRange RangedDefault = new(0f, 15f);

    public static TargetDistanceRange DefaultFor(Role role) => role is Role.Healer or Role.Ranged ? RangedDefault : MeleeDefault;

    public TargetDistanceRange Normalize(TargetDistanceRange fallback)
    {
        var maximum = float.IsFinite(Maximum) ? Math.Clamp(Maximum, 0f, Limit) : fallback.Maximum;
        var minimum = float.IsFinite(Minimum) ? Math.Clamp(Minimum, 0f, maximum) : Math.Min(fallback.Minimum, maximum);
        return new(minimum, maximum);
    }
}

readonly record struct RoleDistanceThresholds(TargetDistanceRange Tank, TargetDistanceRange Healer, TargetDistanceRange Melee, TargetDistanceRange Ranged);

[ConfigKey("ai", Version = 2, Retired = ["PresetName"])]
[ConfigDisplay(Name = "Automovement", Order = 7)]
sealed class AIConfig : ConfigNode
{
    [SectionStart("Interface", icon: FontAwesomeIcon.Desktop)]
    [PropertyDisplay("Show automovement window", tooltip: "A small window to turn automovement on and off and change the settings you use most. Also /bmrai ui.")]
    public bool DrawUI = false;

    [PropertyDisplay("Show status in the server info bar", tooltip: "Shows whether automovement is on. Click it to turn automovement on or off.")]
    public bool ShowDTR = false;

    [PropertyDisplay("Confirm /bmrai commands in chat")]
    public bool EchoToChat = true;

    [SectionStart("Automovement", icon: FontAwesomeIcon.Robot)]
    [PropertyDisplay("Follow", tooltip: "The party member the AI follows and assists once automovement is on. Usually yourself.", renderer: typeof(AIFollowSlotRenderer))]
    public int FollowSlot = 0;

    [PropertyDisplay("Movement", tooltip: "Full: dodges mechanics, follows the selected party member or your target, and goes to positionals.\nPositional only: only moves you around your target to its flank or rear while you're in melee range. It never dodges mechanics, follows anyone or walks you to the target, and it leaves you alone while you stand in a danger zone.")]
    [PropertyRadio]
    public AIMovementMode MovementMode = AIMovementMode.Full;

    [PropertyDisplay("Pause movement", tooltip: "Stops all automovement. Targeting keeps working. Other plugins can turn this on for a while.")]
    public bool ForbidMovement = false;

    [PropertyDisplay("Stay idle while mounted", tooltip: "While you're mounted, the AI neither moves nor picks targets.")]
    public bool ForbidAIMovementMounted = false;

    [SectionStart("Following", icon: FontAwesomeIcon.Users)]
    [PropertyDisplay("Follow in combat", tooltip: "Keep following while the followed party member is in combat. Following your target needs this too.")]
    public bool FollowDuringCombat = true;

    [PropertyDisplay("Follow during boss fights", tooltip: "Keep following while a boss module is running. When this is off, the boss module alone decides where you stand.", depends: nameof(FollowDuringCombat))]
    public bool FollowDuringActiveBossModule = true;

    [PropertyDisplay("Follow out of combat")]
    public bool FollowOutOfCombat = false;

    [PropertyDisplay("Follow distance", tooltip: "How close to stay to the followed party member.", format: "%.1f y", step: 0.1f)]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToSlot = 1f;

    [PropertyDisplay("Focus target the followed party member")]
    public bool FocusTargetMaster = false;

    [PropertyDisplay("Follow your target", tooltip: "When you have a target, stay near it instead of near the followed party member. The follow switches above still decide when this happens.")]
    public bool FollowTarget = true;

    [PropertyDisplay("Distance thresholds", tooltip: "Minimum and maximum gap between your hitbox and the target's hitbox, based on your role. A minimum of 0 turns off the minimum distance.", depends: nameof(FollowTarget), tags: ["Tank", "Healer", "Melee DPS", "Ranged DPS"], renderer: typeof(AIDistanceThresholdsRenderer))]
    public RoleDistanceThresholds DistanceThresholds = new(TargetDistanceRange.MeleeDefault, TargetDistanceRange.RangedDefault, TargetDistanceRange.MeleeDefault, TargetDistanceRange.RangedDefault);

    [SectionStart("Positionals", icon: FontAwesomeIcon.Crosshairs)]
    [PropertyDisplay("Positional", tooltip: "Where to stand around your target. Used by Positional only movement, and by Full movement while following your target. Flank and rear are skipped while the target is attacking you, unless it's casting.")]
    [PropertyCombo(["Any", "Flank", "Rear", "Front"])]
    [PropertyRadio]
    public Positional DesiredPositional = Positional.Any;

    [PropertyDisplay("Use Rotation Solver Reborn's positional", tooltip: "Whenever Rotation Solver Reborn asks for a positional, use it instead of the one above.")]
    public bool FollowRSRDesiredPositional = true;

    [PropertyDisplay("Always go to the positional", tooltip: "Goes to the positional above in every fight, even when you aren't following your target. With Rotation Solver Reborn's positional turned on, only that one is used. Does nothing under True North.")]
    public bool AlwaysGoToPositional = false;

    [PropertyDisplay("Distance from positional edges", tooltip: "How far inside the flank or rear to stand.", depends: nameof(AlwaysGoToPositional))]
    public GoToPositional.EdgeBufferStrategy PositionalEdgeBuffer = GoToPositional.EdgeBufferStrategy.None;

    [SectionStart("Positioning", icon: FontAwesomeIcon.MapMarkerAlt)]
    [PropertyDisplay("Stay near your target", tooltip: "Stays within the range below of your target, in and out of combat and whatever the follow settings are. Replaces the distance thresholds while you have a target.")]
    public bool StayNearTarget = false;

    [PropertyDisplay("Range to target", tooltip: "Measured from the edge of the target's hitbox. At 1 y you stay right on that edge.", depends: nameof(StayNearTarget), format: "%.1f y", step: 0.1f)]
    [PropertySlider(1f, 30f, Speed = 0.1f)]
    public float StayNearTargetRange = 1f;

    [PropertyDisplay("Stay near a party role", tooltip: "Stays within the range below of the first party member with this role, on top of everything else. Has no effect if it's your own role.")]
    public Role StayNearRole = Role.None;

    [PropertyDisplay("Range to that party member", tooltip: "Measured from the edge of their hitbox. At 1 y you stay right on that edge.", format: "%.1f y", step: 0.1f)]
    [PropertySlider(1f, 30f, Speed = 0.1f)]
    public float StayNearRoleRange = 20f;

    [PropertyDisplay("Stay in Ley Lines", tooltip: "Black Mage only: goes back into your Ley Lines while they're active.")]
    public bool StayInLeylines = false;

    [PropertyDisplay("Follow loosely", tooltip: "Walks into attack range of your target when nothing else decides where to stand, and leans towards the party member below without giving up a better spot.")]
    public bool LooseFollow = false;

    [PropertyDisplay("Lean towards", tooltip: "Uses the follow distance. Pick yourself to only stay in attack range.", depends: nameof(LooseFollow), renderer: typeof(AILooseFollowRenderer))]
    public int LooseFollowSlot = 0;

    [PropertyDisplay("Move to a fixed spot", tooltip: "Goes to the spot below and stays there instead of looking for a safe one. It doesn't dodge.")]
    public bool MoveToFixedSpot = false;

    [PropertyDisplay("Fixed spot", depends: nameof(MoveToFixedSpot), renderer: typeof(AIFixedSpotRenderer))]
    public AITarget FixedSpot = new(StrategyTarget.PointCenter, 0, 0f, 0f);

    [SectionStart("Uptime and casting", icon: FontAwesomeIcon.Stopwatch)]
    [PropertyDisplay("Staying in range", tooltip: "What to do when the safe spot is out of attack range. The two options that wait for a last GCD or moment follow the times in a cooldown plan; without one they never leave range.")]
    public NormalMovement.RangeStrategy UptimeRange = NormalMovement.RangeStrategy.Any;

    [PropertyDisplay("Stay in range of", tooltip: "Automatic uses your current target.", renderer: typeof(AIUptimeTargetRenderer))]
    public AITarget UptimeRangeTarget = default;

    [PropertyDisplay("Casting while moving", tooltip: "What automovement tells the rotation about casts when you need to move.")]
    public AICastHandling CastHandling = AICastHandling.Unmanaged;

    [PropertyDisplay("Ignore special mechanics", tooltip: "Keeps moving through knockbacks, pyretics, freezing and misdirection instead of handling them.")]
    public bool IgnoreSpecialModes = false;

    [PropertyDisplay("Separate delay for dodging", tooltip: "Uses its own reaction delay when there's a danger zone to get out of. The normal one is used for everything else.")]
    public bool SeparateDodgeDelay = false;

    [PropertyDisplay("Dodge delay", tooltip: "How long to wait before dodging.", depends: nameof(SeparateDodgeDelay), format: "%.2f s", step: 0.05f)]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double DodgeDelay = default;

    [SectionStart("Advanced", icon: FontAwesomeIcon.Cogs)]
    [PropertyDisplay("Reaction delay", tooltip: "How long to wait before moving once a new safe spot is found. Keep this low: too high and you won't reach safety in time. Fights with fast mechanics may need a lower value.", format: "%.2f s", step: 0.05f)]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double MoveDelay = default;

    [PropertyDisplay("Extra distance from danger zones", tooltip: "Prefer spots at least this far from danger zones. Capped at 3 y so pathfinding still finds a spot.", format: "%.1f y", step: 0.1f)]
    [PropertySlider(0f, 3f, Speed = 0.1f)]
    public float PreferredDistance = 0f;

    [PropertyDisplay("Use obstacle maps", tooltip: "Obstacle maps tell pathfinding where walls and ledges are. Only turn this off if movement gets stuck, e.g. in some deep dungeons.")]
    public bool UseObstacleMaps = true;

    [PropertyDisplay("Use NavReborn for dynamic obstacle avoidance", tooltip: "When no module or obstacle map covers the area, use NavReborn's walkable terrain to plan around walls and ledges. Requires NavReborn to be loaded.", depends: nameof(UseObstacleMaps))]
    public bool UseNavReborn = false;

    [PropertyDisplay("Override cooldown plan defaults", tooltip: "Uses the movement settings on this page instead of a cooldown plan's default ones. What the plan schedules still wins. Turn this on if a plan keeps automovement from moving between its entries.")]
    public bool OverridePlanDefaults = false;

    [PropertyDisplay("Broadcast keypresses to other game windows", tooltip: "Only useful for multiboxing. Can cause hitching on some computers, so leave it off unless you need it.")]
    public bool BroadcastToSlaves = false;

    [SectionStart("Targeting and actions", icon: FontAwesomeIcon.Bolt)]
    [PropertyDisplay("Use actions", tooltip: "Lets automovement pick targets and use actions such as Sprint. With this off, automovement still moves you but leaves targeting and actions to you.")]
    public bool AllowActions = false;

    [PropertyDisplay("Pick targets", tooltip: "Attacks the followed party member's target or the closest priority enemy, and walks into range of it.", depends: nameof(AllowActions))]
    public bool PickTargets = false;

    [PropertyDisplay("Manual targeting", tooltip: "Automovement stays on whatever you target instead of picking targets itself.", depends: nameof(PickTargets))]
    public bool ManualTarget2 = true;

    [PropertyDisplay("Go idle out of combat", tooltip: "Once the followed party member has stood still out of combat for a while, the AI stops picking targets. Any movement wakes it up.")]
    public bool AutoAFK = false;

    [PropertyDisplay("Idle after", tooltip: "Seconds out of combat without movement before the AI goes idle.", depends: nameof(AutoAFK), format: "%.0f s", step: 1f)]
    [PropertySlider(0f, 300f)]
    public float AFKModeTimer = 10f;

    [SectionStart("Automatic targeting", icon: FontAwesomeIcon.Bullseye)]
    [PropertyDisplay("Automatic targeting", tooltip: "Targets enemies by priority, and pulls the kinds you turn on below.", depends: nameof(AllowActions))]
    public bool AutoTarget = false;

    [PropertyDisplay("Switch targets", depends: nameof(AutoTarget))]
    public AutoTarget.RetargetStrategy Retarget = Autorotation.MiscAI.AutoTarget.RetargetStrategy.NoTarget;

    [PropertyDisplay("Most enemies to pull at once", tooltip: "0 means no limit.", depends: nameof(AutoTarget))]
    [PropertySlider(0f, 30f)]
    public int MaxPulledTargets = 0;

    [PropertyDisplay("Everything", tooltip: "Pulls every enemy, whatever the options below say.", depends: nameof(AutoTarget))]
    public bool TargetEverything = false;

    [PropertyDisplay("Bosses in quest battles", depends: nameof(AutoTarget))]
    public bool TargetQuestBattles = false;

    [PropertyDisplay("Deep dungeon bosses", tooltip: "Only while you're alone.", depends: nameof(AutoTarget))]
    public bool TargetDeepDungeons = false;

    [PropertyDisplay("Everything in unsynced duties", depends: nameof(AutoTarget))]
    public bool TargetUnsynced = false;

    [PropertyDisplay("Hunt marks once they've been pulled", depends: nameof(AutoTarget))]
    public bool TargetHunts = false;

    [PropertyDisplay("Enemies in the current FATE", depends: nameof(AutoTarget))]
    public bool TargetFates = false;

    [PropertyDisplay("Ignore passive enemies in hand-in FATEs", depends: nameof(TargetFates))]
    public bool IgnorePassiveFateMobs = false;

    [PropertyDisplay("Enemies in treasure dungeons", depends: nameof(AutoTarget))]
    public bool TargetTreasureHunts = false;

    [PropertyDisplay("Enemies in your current Zodiac book", depends: nameof(AutoTarget))]
    public bool TargetZodiac = false;

    [PropertyDisplay("Field operation targets", tooltip: "Bozja, Eureka, Occult Crescent and other foray encounters with a module.", depends: nameof(AutoTarget))]
    public bool TargetForays = false;

    [PropertyDisplay("Open treasure coffers", tooltip: "Works without automatic targeting too.", depends: nameof(AllowActions))]
    public bool OpenTreasure = false;

    [SectionStart("FATEs", icon: FontAwesomeIcon.Flag)]
    [PropertyDisplay("FATE helper", tooltip: "Helps with the FATE you're synced to, and gets you out of spots without line of sight.")]
    public bool FateHelper = false;

    [PropertyDisplay("Hand in items", tooltip: "Hands in once you're carrying 10.", depends: nameof(FateHelper))]
    public bool FateHandIn = true;

    [PropertyDisplay("Collect items", tooltip: "Picks up FATE items out of combat instead of starting fights.", depends: nameof(FateHandIn))]
    public bool FateCollect = true;

    [PropertyDisplay("Level sync", depends: nameof(FateHelper))]
    public AIHints.FateSync FateSync = AIHints.FateSync.None;

    [PropertyDisplay("Resummon your chocobo", tooltip: "Uses Gysahl Greens when less than a minute is left.", depends: nameof(FateHelper))]
    public bool FateChocobo = true;

    [SectionStart("Hotkey overrides", icon: FontAwesomeIcon.Keyboard)]
    [PropertyDisplay("Hotkey overrides", tooltip: "Changes automovement settings while you hold Shift, Ctrl or Alt.", renderer: typeof(AIHotkeyOverridesRenderer))]
    public AIHotkeyOverride[] HotkeyOverrides = [];

    public TargetDistanceRange TargetDistanceFor(Role role) => (role switch
    {
        Role.Tank => DistanceThresholds.Tank,
        Role.Healer => DistanceThresholds.Healer,
        Role.Ranged => DistanceThresholds.Ranged,
        _ => DistanceThresholds.Melee
    }).Normalize(TargetDistanceRange.DefaultFor(role));

    public void SetTargetDistance(Role role, TargetDistanceRange range) => DistanceThresholds = role switch
    {
        Role.Tank => DistanceThresholds with { Tank = range },
        Role.Healer => DistanceThresholds with { Healer = range },
        Role.Ranged => DistanceThresholds with { Ranged = range },
        _ => DistanceThresholds with { Melee = range }
    };

    public override void Deserialize(JsonElement j, JsonSerializerOptions ser)
    {
        if (!j.TryGetProperty(nameof(DistanceThresholds), out _))
        {
            var legacy = TargetDistanceRange.MeleeDefault;
            var minimum = j.TryGetProperty("MinDistance", out var min) && min.ValueKind == JsonValueKind.Number && min.TryGetSingle(out var low) ? low : legacy.Minimum;
            var maximum = j.TryGetProperty("MaxDistanceToTarget", out var max) && max.ValueKind == JsonValueKind.Number && max.TryGetSingle(out var high) ? high : legacy.Maximum;
            var range = new TargetDistanceRange(minimum, maximum).Normalize(legacy);
            if (range != legacy)
            {
                DistanceThresholds = new(range, range, range, range);
            }
        }

        base.Deserialize(j, ser);

        if (AIPresetMigration.Convert(j.TryGetProperty(AIPresetMigration.PresetField, out var preset) && preset.ValueKind == JsonValueKind.String ? preset.GetString() : null) is JsonObject converted)
        {
            using var values = JsonDocument.Parse(converted.ToJsonString());
            base.Deserialize(values.RootElement, ser);
        }
    }

    public override bool IsFieldEnabled(string fieldName) => fieldName switch
    {
        nameof(FollowDuringCombat) or nameof(FollowOutOfCombat) or nameof(MaxDistanceToSlot) or nameof(FollowTarget) => MovementMode == AIMovementMode.Full,
        nameof(DesiredPositional) or nameof(FollowRSRDesiredPositional) => MovementMode == AIMovementMode.PositionalOnly || FollowTarget || AlwaysGoToPositional,
        nameof(AlwaysGoToPositional) or nameof(StayNearTarget) or nameof(StayNearRole) or nameof(StayInLeylines) or nameof(LooseFollow) or nameof(MoveToFixedSpot) or nameof(UptimeRange) => MovementMode == AIMovementMode.Full,
        nameof(StayNearRoleRange) => MovementMode == AIMovementMode.Full && StayNearRole != Role.None,
        nameof(UptimeRangeTarget) => MovementMode == AIMovementMode.Full && UptimeRange is not NormalMovement.RangeStrategy.Any and not NormalMovement.RangeStrategy.Drag,
        _ => true
    };
}

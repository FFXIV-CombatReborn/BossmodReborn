using Dalamud.Interface;
using System.Text.Json;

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

[ConfigKey("ai")]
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

    public AIMovementMode? MovementModeOverride { get; set; }

    public AIMovementMode EffectiveMovementMode => MovementModeOverride ?? MovementMode;

    [PropertyDisplay("Pause movement", tooltip: "Stops all automovement. Targeting and the preset keep working. Other plugins can turn this on for a while.")]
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
    [PropertyDisplay("Positional", tooltip: "Where to stand around your target. Used by Positional only movement, and by Full movement while following your target unless the preset sets a positional or target range. Flank and rear are skipped while the target is attacking you, unless it's casting.")]
    [PropertyCombo(["Any", "Flank", "Rear", "Front"])]
    [PropertyRadio]
    public Positional DesiredPositional = Positional.Any;

    [PropertyDisplay("Use Rotation Solver Reborn's positional", tooltip: "Whenever Rotation Solver Reborn asks for a positional, use it instead of the one above.")]
    public bool FollowRSRDesiredPositional = true;

    [SectionStart("Advanced", icon: FontAwesomeIcon.Cogs)]
    [PropertyDisplay("Reaction delay", tooltip: "How long to wait before moving once a new safe spot is found. Keep this low: too high and you won't reach safety in time. Fights with fast mechanics may need a lower value.", format: "%.2f s", step: 0.05f)]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double MoveDelay = default;

    [PropertyDisplay("Extra distance from danger zones", tooltip: "Prefer spots at least this far from danger zones. Capped at 3 y so pathfinding still finds a spot.", format: "%.1f y", step: 0.1f)]
    [PropertySlider(0f, 3f, Speed = 0.1f)]
    public float PreferredDistance = 0f;

    [PropertyDisplay("Use obstacle maps", tooltip: "Obstacle maps tell pathfinding where walls and ledges are. Only turn this off if movement gets stuck, e.g. in some deep dungeons.")]
    public bool UseObstacleMaps = true;

#if DEBUG
    [PropertyDisplay("Use NavReborn for dynamic obstacle avoidance", tooltip: "When no module or obstacle map covers the area, use NavReborn's walkable terrain to plan around walls and ledges. Requires NavReborn to be loaded.", depends: nameof(UseObstacleMaps))]
    public bool UseNavReborn = true;
#else
    public bool UseNavReborn => false;
#endif

    [PropertyDisplay("Broadcast keypresses to other game windows", tooltip: "Only useful for multiboxing. Can cause hitching on some computers, so leave it off unless you need it.")]
    public bool BroadcastToSlaves = false;

    [SectionStart("Presets", icon: FontAwesomeIcon.Bolt)]
    [PropertyDisplay("Use actions", tooltip: "Lets automovement pick targets and use actions such as Sprint. With this off, automovement still moves you but leaves targeting and actions to you.")]
    public bool AllowActions = false;

    [PropertyDisplay("Manual targeting", tooltip: "Automovement stays on whatever you target instead of picking targets itself.")]
    public bool ManualTarget2 = true;

    [PropertyDisplay("Go idle out of combat", tooltip: "Once the followed party member has stood still out of combat for a while, the AI stops picking targets. Any movement wakes it up.")]
    public bool AutoAFK = false;

    [PropertyDisplay("Idle after", tooltip: "Seconds out of combat without movement before the AI goes idle.", depends: nameof(AutoAFK), format: "%.0f s", step: 1f)]
    [PropertySlider(0f, 300f)]
    public float AFKModeTimer = 10f;

    public string? PresetName;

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
    }

    public override bool IsFieldEnabled(string fieldName) => fieldName switch
    {
        nameof(FollowDuringCombat) or nameof(FollowOutOfCombat) or nameof(MaxDistanceToSlot) or nameof(FollowTarget) => MovementMode == AIMovementMode.Full,
        nameof(DesiredPositional) or nameof(FollowRSRDesiredPositional) => MovementMode == AIMovementMode.PositionalOnly || FollowTarget,
        _ => true
    };
}

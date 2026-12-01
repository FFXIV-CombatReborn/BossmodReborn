namespace BossMod.AI;

public enum AIMovementMode
{
    [PropertyDisplay("Full")]
    Full,
    [PropertyDisplay("Positional only")]
    PositionalOnly
}

[ConfigDisplay(Name = "Automovement", Order = 7)]
sealed class AIConfig : ConfigNode
{
    [PropertyDisplay("Follow", tooltip: "The party member the AI follows and assists once automovement is on. Usually yourself.", renderer: typeof(AIFollowSlotRenderer))]
    public int FollowSlot = 0;

    [PropertyDisplay("Movement", tooltip: "Full: dodges mechanics, follows the selected party member or your target, and goes to positionals.\nPositional only: only moves you around your target to its flank or rear while you're in melee range. It never dodges mechanics, follows anyone or walks you to the target, and it leaves you alone while you stand in a danger zone.")]
    [PropertyRadio]
    public AIMovementMode MovementMode = AIMovementMode.Full;

    [PropertyDisplay("Pause movement", tooltip: "Stops all automovement. Targeting and the AI autorotation preset keep working. Other plugins can turn this on for a while.")]
    public bool ForbidMovement = false;

    [PropertyDisplay("Stay idle while mounted", tooltip: "While you're mounted, the AI neither moves nor picks targets.")]
    public bool ForbidAIMovementMounted = false;

    [PropertyDisplay("Follow in combat", tooltip: "Keep following while the followed party member is in combat. Following your target needs this too.")]
    public bool FollowDuringCombat = true;

    [PropertyDisplay("Follow during boss fights", tooltip: "Keep following while a boss module is running. When this is off, the boss module alone decides where you stand.")]
    public bool FollowDuringActiveBossModule = true;

    [PropertyDisplay("Follow out of combat")]
    public bool FollowOutOfCombat = false;

    [PropertyDisplay("Follow distance", tooltip: "How close to stay to the followed party member.")]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToSlot = 1f;

    [PropertyDisplay("Focus target the followed party member")]
    public bool FocusTargetMaster = false;

    [PropertyDisplay("Follow your target", tooltip: "When you have a target, stay near it instead of near the followed party member. The follow switches above still decide when this happens.")]
    public bool FollowTarget = true;

    [PropertyDisplay("Distance to target", tooltip: "How close to stay to your target, measured from the edge of its hitbox.")]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToTarget = 2.6f;

    [PropertyDisplay("Minimum distance to target", tooltip: "Don't get closer than this to the edge of your target's hitbox. 0 turns it off.")]
    [PropertySlider(0f, 25f, Speed = 0.1f)]
    public float MinDistance = 0f;

    [PropertyDisplay("Positional", tooltip: "Where to stand around your target. Used by Positional only movement, and by Full movement while following your target without an AI autorotation preset. Flank and rear are skipped while the target is attacking you, unless it's casting.")]
    [PropertyCombo(["Any", "Flank", "Rear", "Front"])]
    [PropertyRadio]
    public Positional DesiredPositional = Positional.Any;

    [PropertyDisplay("Use Rotation Solver Reborn's positional", tooltip: "Whenever Rotation Solver Reborn asks for a positional, use it instead of the one above.")]
    public bool FollowRSRDesiredPositional = true;

    [PropertyDisplay("Don't use actions", tooltip: "The AI autorotation preset doesn't target or use actions. Movement keeps working.")]
    public bool ForbidActions = false;

    [PropertyDisplay("Manual targeting", tooltip: "The AI autorotation preset attacks whatever you target instead of picking targets itself.")]
    public bool ManualTarget = false;

    [PropertyDisplay("Go idle out of combat", tooltip: "Once the followed party member has stood still out of combat for a while, the AI stops targeting and using the autorotation preset. Any movement wakes it up.")]
    public bool AutoAFK = false;

    [PropertyDisplay("Idle after", tooltip: "Seconds out of combat without movement before the AI goes idle.")]
    [PropertySlider(0f, 300f)]
    public float AFKModeTimer = 10f;

    [PropertyDisplay("Show automovement window", tooltip: "A small window to turn automovement on and off and change the settings you use most. Also /bmrai ui.")]
    public bool DrawUI = false;

    [PropertyDisplay("Show status in the server info bar", tooltip: "Shows whether automovement is on. Click it to turn automovement on or off.")]
    public bool ShowDTR = false;

    [PropertyDisplay("Confirm /bmrai commands in chat")]
    public bool EchoToChat = true;

    [PropertyDisplay("Reaction delay", tooltip: "How long to wait before moving once a new safe spot is found. Keep this low: too high and you won't reach safety in time. Fights with fast mechanics may need a lower value.")]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double MoveDelay = default;

    [PropertyDisplay("Extra distance from danger zones", tooltip: "Prefer spots at least this far from danger zones. Capped at 3 y so pathfinding still finds a spot.")]
    [PropertySlider(0f, 3f, Speed = 0.1f)]
    public float PreferredDistance = 0f;

    [PropertyDisplay("Don't load obstacle maps", tooltip: "Obstacle maps tell pathfinding where walls and ledges are. Only turn this on if movement gets stuck, e.g. in some deep dungeons.")]
    public bool DisableObstacleMaps = false;

    [PropertyDisplay("Broadcast keypresses to other game windows", tooltip: "Only useful for multiboxing. Can cause hitching on some computers, so leave it off unless you need it.")]
    public bool BroadcastToSlaves = false;

    public string? AIAutorotPresetName;
}

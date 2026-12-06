namespace BossMod.Dawntrail.Ultimate.DMU;

[ConfigDisplay(Order = 0x400, Parent = typeof(DawntrailConfig))]
public sealed class DMUConfig : ConfigNode
{
    [SectionStart("Strategy Settings")]
    [PropertyDisplay("P1 Graven Image 1 strategy")]
    public P1GravenImage1Strategy P1GravenImage1 = P1GravenImage1Strategy.GravenImage1LPDU;

    [PropertyDisplay("Yarn Flash / Piren (JP): melee inner, healer-first priority, wind eight-player tank LB")]
    public bool YarnPirenStrategy = false;

    // Yarn Flash / Piren (JP) always plays Modified Xolo arrows; "None" still disables the hints.
    public P1TeleTrouncingStrategy TeleTrouncingStrategy()
        => YarnPirenStrategy && P1TeleTrouncing != P1TeleTrouncingStrategy.TeleTrouncingNone ? P1TeleTrouncingStrategy.Modified_Xolo : P1TeleTrouncing;

    // Yarn sleep/confusion spreads: melee inner, ranged and healers in the outer corners (offsets from arena centre; include the spread's 1y margin).
    public static WDir YarnSpreadOffset(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT => new(-4.5f, -4.5f),
        PartyRolesConfig.Assignment.OT => new(4.5f, -4.5f),
        PartyRolesConfig.Assignment.M1 => new(-4.5f, 4.5f),
        PartyRolesConfig.Assignment.M2 => new(4.5f, 4.5f),
        PartyRolesConfig.Assignment.R1 => new(-10.5f, -10.5f),
        PartyRolesConfig.Assignment.R2 => new(10.5f, -10.5f),
        PartyRolesConfig.Assignment.H1 => new(-10.5f, 10.5f),
        PartyRolesConfig.Assignment.H2 => new(10.5f, 10.5f),
        _ => default
    };

    public enum P1GravenImage1Strategy
    {
        [PropertyDisplay("None")]
        GravenImage1None,

        [PropertyDisplay("LPDU / Kefka Bin (NA)")]
        GravenImage1LPDU,
    }

    [PropertyDisplay("P1 Wave Cannon conga priority", tooltip: "Conga order is West to East")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("HHTTMMRR", [3, 2, 1, 0, 4, 5, 6, 7])]
    [GroupPreset("H2 H1 MT OT M1 M2 R1 R2", [2, 3, 1, 0, 4, 5, 6, 7])]
    public GroupAssignmentUnique P1WaveCannonAssignment = new() { Assignments = [3, 2, 1, 0, 4, 5, 6, 7] };

    [PropertyDisplay("P1 Wave Cannon safe spot hints", tooltip: "Will display roughly where to stand for your bait")]
    public bool P1WaveCannonHints = true;

    [PropertyDisplay("P1 Graven Image 1 knockback stand-spot hints", tooltip: "Displays the stand spot before knockback in addition to the destination")]
    public bool P1GravenImage1KnockbackAdditionalHints = true;

    public enum P1DoubleTroubleStrategy
    {
        [PropertyDisplay("None")]
        DoubleTroubleNone,

        [PropertyDisplay("LPDU")]
        DoubleTroubleLPDU,

        [PropertyDisplay("Kefka Bin (NA)")]
        DoubleTroubleKefkaBin
    }

    [PropertyDisplay("P1 DoubleTrouble strategy")]
    public P1DoubleTroubleStrategy P1DoubleTrouble = P1DoubleTroubleStrategy.DoubleTroubleLPDU;

    [PropertyDisplay("P1 DoubleTrouble Knockback safe spot hints", tooltip: "Will display roughly where to stand for the stack, but you may still need to adjust")]
    public bool P1DoubleTroubleKnockbackHints = true;

    public enum P1GravenImage2Strategy
    {
        [PropertyDisplay("None")]
        GravenImage2None,

        [PropertyDisplay("LPDU - Uptime Graven Image 2")]
        GravenImage2LPDUUptime,

        [PropertyDisplay("Kefka Bin (NA)")]
        GravenImage2KefkaBin,

        // Saved configs from before upstream's P1 rewrite: without these the whole DMUConfig node fails to load and resets (Yarn flag included).
        GravenImage2Uptime = GravenImage2LPDUUptime,
        GravenImage2Normal = GravenImage2LPDUUptime,
    }

    [PropertyDisplay("P1 Graven Image 2 strategy")]
    public P1GravenImage2Strategy P1GravenImage2 = P1GravenImage2Strategy.GravenImage2LPDUUptime;

    public enum P1TeleTrouncingStrategy
    {
        [PropertyDisplay("None")]
        TeleTrouncingNone,

        [PropertyDisplay("Modified Xolo")]
        Modified_Xolo,

        [PropertyDisplay("Freaky arrow CW box (Merry Go Round)")]
        Freaky_Arrow,
    }

    [PropertyDisplay("P1 TeleTrouncing strategy")]
    public P1TeleTrouncingStrategy P1TeleTrouncing = P1TeleTrouncingStrategy.Freaky_Arrow;

    [PropertyDisplay("P1 TeleTrouncing Static Spots")]
    public bool P1TeleTrouncingStaticSpots = true;

    [PropertyDisplay("P1 Graven Image 3 strategy")]
    public P1GravenImage3Strategy P1GravenImage3 = P1GravenImage3Strategy.GravenImage3LPDU;

    public enum P1GravenImage3Strategy
    {
        [PropertyDisplay("None")]
        GravenImage3None,

        [PropertyDisplay("LPDU")]
        GravenImage3LPDU,

        [PropertyDisplay("Kefka Bin (NA)")]
        GravenImage3KefkaBin,
    }

    public enum P2ForsakenStrategy
    {
        [PropertyDisplay("None")]
        ForsakenNone,

        [PropertyDisplay("EU meow braindead strategy using markerless")]
        Meow_Markerless,

        [PropertyDisplay("EU meow braindead strategy using DN ZENITH markers")]
        Meow_DN_ZENITH_Markers,

        [PropertyDisplay("NA Kroxy-Rinon (341 Melee Flex)")]
        Kroxy_Rinon_Melee_Flex,
    }

    [PropertyDisplay("P2 Forsaken strategy")]
    public P2ForsakenStrategy P2Forsaken = P2ForsakenStrategy.Meow_Markerless;

    public enum P2ForsakenFinalBaitStrategy
    {
        [PropertyDisplay("Relative to Set 8 midpoint")]
        RelativeToSet8Midpoint,

        [PropertyDisplay("At Waymark A (WTFDIG)")]
        AtWaymarkA,
    }

    [PropertyDisplay("P2 Forsaken final bait (Set 9)")]
    public P2ForsakenFinalBaitStrategy P2ForsakenFinalBait = P2ForsakenFinalBaitStrategy.RelativeToSet8Midpoint;

    public enum P2TrineStrategy
    {
        [PropertyDisplay("None")]
        TrineNone,

        [PropertyDisplay("Mid Trines (1st CW from A / CCW from 1)")]
        MidTrines,
    }

    [PropertyDisplay("P2 Trine strategy")]
    public P2TrineStrategy P2Trine = P2TrineStrategy.MidTrines;

    [PropertyDisplay("P3 Decisive Battle swap tanks", tooltip: "Swap tanks so OT goes Chaos and MT goes Exdeath")]
    public bool P3DecisiveBattleSwapTanks = false;

    public enum P3CrystalsStrategy
    {
        [PropertyDisplay("None")]
        CrystalsNone,

        [PropertyDisplay("Kefka Bin (NA) - 8-Stack TLB3")]
        KefkaBinLB3,

        [PropertyDisplay("LPDU (EU)")]
        LPDU,
    }

    [PropertyDisplay("P3 Crystals strategy")]
    public P3CrystalsStrategy P3Crystals = P3CrystalsStrategy.KefkaBinLB3;

    public enum P3BlackHoleStrategy
    {
        [PropertyDisplay("None")]
        BlackHoleNone,

        [PropertyDisplay("D>S>A (NA Kefka Bin / Old BH)")]
        DSA,

        [PropertyDisplay("S>D>A")]
        SDA,
    }

    [PropertyDisplay("P3 Black Hole order")]
    public P3BlackHoleStrategy P3BlackHole = P3BlackHoleStrategy.DSA;

    public enum P3BlackHoleAimStrategy
    {
        [PropertyDisplay("Clockwise")]
        Clockwise,

        [PropertyDisplay("Counter-Clockwise")]
        CounterClockwise,

        [PropertyDisplay("Outward")]
        Outward,
    }

    [PropertyDisplay("P3 Black Hole laser aim")]
    public P3BlackHoleAimStrategy P3BlackHoleAim = P3BlackHoleAimStrategy.Clockwise;

    public enum P3StompAMoleStrategy
    {
        [PropertyDisplay("None")]
        StompAMoleNone,

        [PropertyDisplay("Kefka Bin (NA) - G1 Left / G2 Right")]
        KefkaBinSplit,

        [PropertyDisplay("LPDU (EU) - Tanks+Melee Left / Healer+Ranged Right")]
        LPDURole,
    }

    [PropertyDisplay("P3 Stomp-a-Mole / Blizzard strategy")]
    public P3StompAMoleStrategy P3StompAMole = P3StompAMoleStrategy.KefkaBinSplit;

    [PropertyDisplay("P4 Kefka Says hints")]
    public bool P4KefkaSaysHints = true;

    public enum P5Strategy
    {
        [PropertyDisplay("None")]
        P5None,

        [PropertyDisplay("Kefka Bin (NA)")]
        KefkaBin,

        [PropertyDisplay("LPDU (EU)")]
        LPDU,
    }

    [PropertyDisplay("P5 Strategy")]
    public P5Strategy P5Strat = P5Strategy.KefkaBin;

    [PropertyDisplay("P5 Maddening Orchestra Wave 2 bait priority (Left -> Mid -> Right)")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("H1 H2 M1 M2 R1 R2 (Left->Right)", [6, 7, 0, 1, 2, 3, 4, 5])]
    public GroupAssignmentUnique P5MaddeningOrchestraPriority = new() { Assignments = [6, 7, 0, 1, 2, 3, 4, 5] };

    [SectionStart("AI Settings")]
    [PropertyDisplay("P1 RevoltingRuinIII always around true north?", tooltip: "Used by AI and tankbuster hints")]
    public bool P1RevoltingRuinIIIAlwaysAroundTrueNorth = true;

    [PropertyDisplay("P1 RevoltingRuinIII 1st bait", tooltip: "Tank assigned to bait the opening Revolting Ruin III")]
    [PropertyCombo("MT", "OT")]
    public bool P1RevoltingRuinIIIBait1OT = false;

    [PropertyDisplay("P1 HyperDrive always around true north?", tooltip: "Used by AI and tankbuster hints")]
    public bool P1HyperDriveAlwaysAroundTrueNorth = true;

    [PropertyDisplay("P1 HyperDrive 1st bait", tooltip: "Tank assigned to bait the first Hyperdrive")]
    [PropertyCombo("MT", "OT")]
    public bool P1HyperDriveBait1OT = false;

    [PropertyDisplay("P1 HyperDrive 2nd bait", tooltip: "Tank assigned to bait the second Hyperdrive")]
    [PropertyCombo("MT", "OT")]
    public bool P1HyperDriveBait2OT = false;
}

namespace BossMod.Dawntrail.Ultimate.DMU;

[ConfigKey("encounter.dmu")]
[ConfigDisplay(Order = 0x400, Parent = typeof(DawntrailConfig))]
public sealed class DMUConfig : ConfigNode
{
    [SectionStart("Strategy Settings")]
    [PropertyDisplay("Use WTFDIG strats (Kefkabin or LPDU)", tooltip: "Overrides the strategy and assignment settings below. Needs party roles to be assigned.")]
    public bool UseNAUR;

    public enum NAURArrows
    {
        [PropertyDisplay("Merry-Go-Round (big box, clockwise)")]
        MerryGoRound,

        [PropertyDisplay("Filipino (four small boxes on the intercards)")]
        Filipino,

        [PropertyDisplay("Static Freaky (big box, knockback stack inside the arrow ring)")]
        StaticFreaky,
    }

    public enum NAURForsaken
    {
        [PropertyDisplay("Kroxy-Rinon (AAABBBBA, tanks/melees flex)")]
        KroxyRinon,

        [PropertyDisplay("South Adjust (AAABBBBA, rear player in the tower flexes)")]
        SouthAdjust,

        [PropertyDisplay("p3Z / Meow (AAABBBBA, set 1 stack follows buddy)")]
        P3Z,

        [PropertyDisplay("LPDU (AAABBBBA, fixed set 1, melees flex)")]
        LPDU,
    }

    public enum NAURBowels
    {
        [PropertyDisplay("LB3 Cheese")]
        LB3Cheese,

        [PropertyDisplay("SG3K (no LB)")]
        SG3K,

        [PropertyDisplay("Eq0 (Walldeath)")]
        Eq0,

        [PropertyDisplay("LPDU (Middeath)")]
        LPDU,
    }

    public enum NAURBlackHole
    {
        [PropertyDisplay("D>S>A (old)")]
        DSA,

        [PropertyDisplay("DSA Double (single player takes both set 1/4 double tethers)")]
        DSADouble,

        [PropertyDisplay("S>D>A")]
        SDA,

        [PropertyDisplay("LPDU (D>S>A, role stomps)")]
        LPDU,
    }

    [PropertyDisplay("WTFDIG P1 Arrows", depends: nameof(UseNAUR))]
    public NAURArrows NAURArrowsStrategy = NAURArrows.MerryGoRound;

    [PropertyDisplay("WTFDIG P2 Forsaken", depends: nameof(UseNAUR))]
    public NAURForsaken NAURForsakenStrategy = NAURForsaken.KroxyRinon;

    [PropertyDisplay("WTFDIG P3 Bowels/LC", depends: nameof(UseNAUR))]
    public NAURBowels NAURBowelsStrategy = NAURBowels.LB3Cheese;

    [PropertyDisplay("WTFDIG P3 Black Hole", depends: nameof(UseNAUR))]
    public NAURBlackHole NAURBlackHoleStrategy = NAURBlackHole.DSA;

    [PropertyDisplay("P1 Graven Image 1 strategy", separator: true)]
    public P1GravenImage1Strategy P1GravenImage1 = P1GravenImage1Strategy.GravenImage1LPDU;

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

        [PropertyDisplay("Static Freaky (CW box, knockback stack inside the arrow ring)")]
        Static_Freaky,

        [PropertyDisplay("Filipino (four small boxes on the intercards, fixed tether spots)")]
        Filipino_Box,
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

        [PropertyDisplay("NA South Adjust (rear player in the tower flexes)")]
        South_Adjust,

        [PropertyDisplay("LPDU (fixed set 1, melees flex)")]
        LPDU,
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

        [PropertyDisplay("LPDU (EU) - Middeath")]
        LPDU,

        [PropertyDisplay("SG3K (no LB)")]
        SG3K,

        [PropertyDisplay("Eq0 (EU) - Walldeath")]
        Eq0,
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

        [PropertyDisplay("DSA Double (1st DPS takes both set 1 tethers, 3rd support both set 4 tethers)")]
        DSADouble,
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

    public P1GravenImage1Strategy GravenImage1 => UseNAUR ? P1GravenImage1Strategy.GravenImage1LPDU : P1GravenImage1;
    public GroupAssignmentUnique WaveCannonAssignment => UseNAUR ? DMUNaur.WaveCannon : P1WaveCannonAssignment;
    public P1DoubleTroubleStrategy DoubleTrouble => UseNAUR ? P1DoubleTroubleStrategy.DoubleTroubleKefkaBin : P1DoubleTrouble;
    public P1GravenImage2Strategy GravenImage2 => UseNAUR ? P1GravenImage2Strategy.GravenImage2KefkaBin : P1GravenImage2;
    public P1TeleTrouncingStrategy TeleTrouncing => !UseNAUR ? P1TeleTrouncing : NAURArrowsStrategy switch
    {
        NAURArrows.Filipino => P1TeleTrouncingStrategy.Filipino_Box,
        NAURArrows.StaticFreaky => P1TeleTrouncingStrategy.Static_Freaky,
        _ => P1TeleTrouncingStrategy.Freaky_Arrow
    };
    public bool TeleTrouncingStaticSpots => UseNAUR || P1TeleTrouncingStaticSpots || P1TeleTrouncing == P1TeleTrouncingStrategy.Filipino_Box;
    public P1GravenImage3Strategy GravenImage3 => UseNAUR ? P1GravenImage3Strategy.GravenImage3KefkaBin : P1GravenImage3;
    public P2ForsakenStrategy Forsaken => !UseNAUR ? P2Forsaken : NAURForsakenStrategy switch
    {
        NAURForsaken.SouthAdjust => P2ForsakenStrategy.South_Adjust,
        NAURForsaken.P3Z => P2ForsakenStrategy.Meow_Markerless,
        NAURForsaken.LPDU => P2ForsakenStrategy.LPDU,
        _ => P2ForsakenStrategy.Kroxy_Rinon_Melee_Flex
    };
    public P2ForsakenFinalBaitStrategy ForsakenFinalBait => UseNAUR ? P2ForsakenFinalBaitStrategy.AtWaymarkA : P2ForsakenFinalBait;
    public P2TrineStrategy Trine => UseNAUR ? P2TrineStrategy.MidTrines : P2Trine;
    public bool DecisiveBattleSwapTanks => !UseNAUR && P3DecisiveBattleSwapTanks;
    public P3CrystalsStrategy Crystals => !UseNAUR ? P3Crystals : NAURBowelsStrategy switch
    {
        NAURBowels.SG3K => P3CrystalsStrategy.SG3K,
        NAURBowels.Eq0 => P3CrystalsStrategy.Eq0,
        NAURBowels.LPDU => P3CrystalsStrategy.LPDU,
        _ => P3CrystalsStrategy.KefkaBinLB3
    };
    public P3BlackHoleStrategy BlackHole => !UseNAUR ? P3BlackHole : NAURBlackHoleStrategy switch
    {
        NAURBlackHole.DSADouble => P3BlackHoleStrategy.DSADouble,
        NAURBlackHole.SDA => P3BlackHoleStrategy.SDA,
        _ => P3BlackHoleStrategy.DSA
    };
    public P3BlackHoleAimStrategy BlackHoleAim => UseNAUR ? P3BlackHoleAimStrategy.Clockwise : P3BlackHoleAim;
    public P3StompAMoleStrategy StompAMole => !UseNAUR ? P3StompAMole : NAURBlackHoleStrategy == NAURBlackHole.LPDU ? P3StompAMoleStrategy.LPDURole : P3StompAMoleStrategy.KefkaBinSplit;
    public P5Strategy FinalPhaseStrat => UseNAUR ? P5Strategy.KefkaBin : P5Strat;
    public GroupAssignmentUnique MaddeningOrchestraPriority => UseNAUR ? DMUNaur.MaddeningOrchestra : P5MaddeningOrchestraPriority;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1GravenImage1) or nameof(P1WaveCannonAssignment) or nameof(P1DoubleTrouble) or nameof(P1GravenImage2) or nameof(P1TeleTrouncing) or nameof(P1TeleTrouncingStaticSpots)
            or nameof(P1GravenImage3) or nameof(P2Forsaken) or nameof(P2ForsakenFinalBait) or nameof(P2Trine) or nameof(P3DecisiveBattleSwapTanks) or nameof(P3Crystals)
            or nameof(P3BlackHole) or nameof(P3BlackHoleAim) or nameof(P3StompAMole) or nameof(P5Strat) or nameof(P5MaddeningOrchestraPriority) => false,
        _ => true
    };
}

namespace BossMod.Endwalker.Ultimate.DSR;

[ConfigKey("encounter.dsr", Former = ["encounter.dsw1", "encounter.dsw2"])]
[ConfigDisplay(Order = 0x200, Parent = typeof(EndwalkerConfig))]
public sealed class DSRConfig() : ConfigNode()
{
    public enum P1HeavensflameHints
    {
        [PropertyDisplay("Don't show any hints")]
        None,

        [PropertyDisplay("Match waymark colors: circle=red, triangle=green, cross=blue, square=purple")]
        Waymarks,

        [PropertyDisplay("LPDU (inter)cardinals: cross=N/S, square=NE/SW, circle=E/W, triangle=SE/NW")]
        LPDU,
    }

    [PropertyDisplay("P1 Heavensflame: resolution hints")]
    [FormerKeys("Heavensflame")]
    public P1HeavensflameHints P1Heavensflame = P1HeavensflameHints.None;

    [PropertyDisplay("P2 Sanctity of the Ward (charges): group assignments")]
    [GroupDetails(["West/Across", "East/Behind"])]
    [GroupPreset("Default light parties", [0, 1, 0, 1, 0, 1, 0, 1])]
    [GroupPreset("Inverted light parties", [1, 0, 1, 0, 1, 0, 1, 0])]
    public GroupAssignmentLightParties P2SanctityGroups = GroupAssignmentLightParties.DefaultLightParties();

    [PropertyDisplay("P2 Sanctity of the Ward (charges): groups relative to DRK (across/behind) rather than absolute (west/east)")]
    public bool P2SanctityRelative = false;

    [PropertyDisplay("P2 Sanctity of the Ward (charges): role responsible for balancing groups (if not set, swap with role partner instead)")]
    public Role P2SanctitySwapRole;

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): automatically use knockback immunity if needed")]
    public bool P2Sanctity2AutomaticAntiKB = true;

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): pair assignments")]
    [GroupDetails(["North", "East", "South", "West"])]
    [GroupPreset("MT/R1 N, OT/R2 S, H1/M1 E, H2/M2 W", [0, 2, 1, 3, 1, 3, 0, 2])]
    [GroupPreset("MT/R1 N, OT/R2 S, H1/M1 W, H2/M2 E", [0, 2, 3, 1, 3, 1, 0, 2])]
    public GroupAssignmentDDSupportPairs P2Sanctity2Pairs = GroupAssignmentDDSupportPairs.DefaultOneMeleePerPair();

    public enum P2PreyCardinals
    {
        [PropertyDisplay("N/S always")]
        AlwaysNS,

        [PropertyDisplay("E/W always")]
        AlwaysEW,

        [PropertyDisplay("N/S, unless both preys start at E & W")]
        PreferNS,

        [PropertyDisplay("E/W, unless both preys start at N & S")]
        PreferEW,
    }

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): preferred cardinals for prey targets")]
    public P2PreyCardinals P2Sanctity2PreyCardinals;

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): force preferred cardinals even for 120-degree pattern (simpler swaps, but trickier movement)")]
    public bool P2Sanctity2ForcePreferredPrey = true;

    public enum P2PreySwapDirection
    {
        [PropertyDisplay("All prey roles rotate clockwise")]
        RotateCW,

        [PropertyDisplay("All prey roles rotate counterclockwise")]
        RotateCCW,

        [PropertyDisplay("Pairwise: N <-> E, S <-> W")]
        PairsNE,

        [PropertyDisplay("Pairwise: N <-> W, S <-> E")]
        PairsNW,
    }

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): swap direction if both prey targets are on wrong cardinals")]
    public P2PreySwapDirection P2Sanctity2SwapDirection;

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): preferred outer tower for prey role")]
    [PropertyCombo("CCW (leftmost, if facing outside)", "CW (rightmost, if facing outside)")]
    public bool P2Sanctity2PreferCWTowerAsPrey = true;

    public enum P2OuterTowers
    {
        [PropertyDisplay("Don't try to assign outer towers")]
        None,

        [PropertyDisplay("Always use preferred direction")]
        AlwaysPreferred,

        [PropertyDisplay("Prey targets both use common opposite direction, if it gives better angle; players in quadrants without prey targets still use preferred direction")]
        SynchronizedTargets,

        [PropertyDisplay("Prey targets both use common opposite direction, if it gives better angle; players in all quadrants use same direction")]
        SynchronizedRole,

        [PropertyDisplay("Prey targets use whatever direction gives the best angle; players in quadrants without prey targets still use preferred direction")]
        Individual
    }

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): outer tower assignment strategy")]
    public P2OuterTowers P2Sanctity2OuterTowers = P2OuterTowers.Individual;

    public enum P2InnerTowers
    {
        [PropertyDisplay("Don't try to assign inner towers")]
        None,

        [PropertyDisplay("Assign closest unambiguous inner tower")]
        Closest,

        [PropertyDisplay("Assign first CW tower that is not assigned to someone closer")]
        CW,
    }

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): inner tower assignment strategy")]
    public P2InnerTowers P2Sanctity2InnerTowers = P2InnerTowers.CW;

    [PropertyDisplay("P2 Sanctity of the Ward (meteors): intercardinal for non-prey role for second towers")]
    [PropertyCombo("CCW", "CW")]
    public bool P2Sanctity2NonPreyTowerCW = false;

    [PropertyDisplay("P3 Dive from Grace: look west for arrows rather than east (so forward arrow takes E spot, backward arrow takes W spot)")]
    public bool P3DiveFromGraceLookWest = false;

    [PropertyDisplay("P3 enumeration towers: assignments")]
    [GroupDetails(["NW Flex", "NE Flex", "SE Flex", "SW Flex", "NW Stay", "NE Stay", "SE Stay", "SW Stay"])]
    [GroupPreset("LPDU", [1, 3, 6, 0, 2, 4, 5, 7])]
    [GroupPreset("LPDU but CCW", [0, 2, 5, 7, 1, 3, 4, 6])]
    [GroupPreset("NA", [1, 3, 4, 6, 0, 2, 5, 7])]
    public GroupAssignmentUnique P3DarkdragonDiveCounterGroups = GroupAssignmentUnique.Default();

    [PropertyDisplay("P3 enumeration towers: prefer flexing to CCW tower (rather than to CW)")]
    public bool P3DarkdragonDiveCounterPreferCCWFlex = false;

    public enum P5HeavensflameStrategy
    {
        [PropertyDisplay("LPDU: fixed shape positions")]
        LPDU,

        [PropertyDisplay("NAUR / APD: dooms anchor, non-dooms adjust")]
        NAUR,
    }

    [PropertyDisplay("P5 Death of the Heavens: PlayStation positions")]
    public P5HeavensflameStrategy P5HeavensflamePositions = P5HeavensflameStrategy.LPDU;

    public enum P6MortalVow
    {
        [PropertyDisplay("Don't assume any order")]
        None,

        [PropertyDisplay("LPDU: MT->OT->M1 (M2 as fallback)->R1")]
        TanksMeleeR1,

        [PropertyDisplay("LPDU: MT->OT->M1 (M2 as fallback)->R2")]
        TanksMeleeR2,
    }

    [PropertyDisplay("P6 Mortal Vow pass order")]
    public P6MortalVow P6MortalVowOrder = P6MortalVow.None;

    [PropertyDisplay("P6 Wroth Flames: assign a personal NAUR spread/stack position")]
    public bool P6WrothNaurAssignments = false;

    [PropertyDisplay("P6 Wroth Flames: west-to-east priority within each debuff group")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("NAUR: M1 M2 R1 R2 H1 H2 MT OT", [6, 7, 4, 5, 0, 1, 2, 3])]
    public GroupAssignmentUnique P6WrothPriority = new() { Assignments = [6, 7, 4, 5, 0, 1, 2, 3] };

    [PropertyDisplay("P6 Wroth Flames: respect overhead attack and bind/ignore markers")]
    public bool P6WrothRespectSigns = true;
}

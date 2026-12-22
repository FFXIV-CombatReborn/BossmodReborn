namespace BossMod.Dawntrail.Ultimate.FRU;

[ConfigKey("encounter.fru")]
[ConfigDisplay(Order = 0x200, Parent = typeof(DawntrailConfig))]
public sealed class FRUConfig() : ConfigNode()
{
    public enum NAURUtopianSkyTethers
    {
        [PropertyDisplay("Role + fixed tethers (short tether S, long tether N, T1/M1 flex)")]
        RoleFixedTethers,

        [PropertyDisplay("Role only (T1/M1 swap with the highest priority tethered player)")]
        RoleOnly
    }

    public enum NAURFallOfFaithConga
    {
        [PropertyDisplay("Light party conga R1-H1-M1-T1-T2-M2-H2-R2 (G1 W, G2 E)")]
        LightParty,

        [PropertyDisplay("Role conga H1-H2-T1-T2-M1-M2-R1-R2 (supports W, DPS E)")]
        Role
    }

    public enum NAURAkhMorn
    {
        [PropertyDisplay("7-1 (party center, tank out)")]
        TankOut,

        [PropertyDisplay("6-2 (both tanks stack, rest of party stack)")]
        TanksTogether,

        [PropertyDisplay("4-4 light party stacks (G1 N, G2 S)")]
        LightParties,

        [PropertyDisplay("1-1-6 (each tank takes their own alone, party stacks center)")]
        TanksSolo
    }

    public enum NAURDarkestDance
    {
        [PropertyDisplay("OT baits")]
        OffTank,

        [PropertyDisplay("MT baits")]
        MainTank
    }

    public enum NAURSomberDance
    {
        [PropertyDisplay("Split (MT baits the far hit, OT takes the close hit)")]
        Split,

        [PropertyDisplay("MT invulns and takes both hits")]
        MainTankInvuln,

        [PropertyDisplay("OT invulns and takes both hits")]
        OffTankInvuln
    }

    [PropertyDisplay("Use NAUR strats (North American PF, naurffxiv.com/ultimate/fru)", tooltip: "Overrides the assignment settings below with NAUR role positions and draws NAUR position indicators and hint text for your role. Needs party roles to be assigned.")]
    public bool UseNAUR;

    [PropertyDisplay("NAUR P1 Utopian Sky tethers", depends: nameof(UseNAUR))]
    public NAURUtopianSkyTethers NAURUtopianSkyTetherStrategy = NAURUtopianSkyTethers.RoleFixedTethers;

    [PropertyDisplay("NAUR P1 Fall of Faith conga", depends: nameof(UseNAUR))]
    public NAURFallOfFaithConga NAURFallOfFaithCongaStrategy = NAURFallOfFaithConga.LightParty;

    [PropertyDisplay("NAUR P3 Darkest Dance baiter", depends: nameof(UseNAUR))]
    public NAURDarkestDance NAURDarkestDanceBaiter = NAURDarkestDance.OffTank;

    [PropertyDisplay("NAUR P4 Somber Dance", depends: nameof(UseNAUR))]
    public NAURSomberDance NAURSomberDanceStrategy = NAURSomberDance.Split;

    [PropertyDisplay("NAUR P4 Akh Morn", depends: nameof(UseNAUR))]
    public NAURAkhMorn NAURAkhMornStrategy = NAURAkhMorn.TankOut;

    // TODO: fixed tethers option
    [PropertyDisplay("P1 Bound of Faith (light party tethers): group assignments & flex priority (lower number flexes)", separator: true)]
    [GroupDetails(["N prio 1", "N prio 2", "N prio 3", "N prio 4", "S prio 1", "S prio 2", "S prio 3", "S prio 4"])]
    [GroupPreset("Supports N, DD S", [0, 1, 2, 3, 4, 5, 6, 7])]
    [GroupPreset("G1 N, G2 S, TMRH", [0, 4, 3, 7, 1, 5, 2, 6])]
    public GroupAssignmentUnique P1BoundOfFaithAssignment = GroupAssignmentUnique.DefaultRoles();

    [PropertyDisplay("P1 Fall of Faith (cone tethers): conga priority (two people without tethers with lower priorities join odd group)")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("HHTTMMRR", [2, 3, 0, 1, 4, 5, 6, 7])]
    [GroupPreset("HRMTTMRH", [3, 4, 0, 7, 2, 5, 1, 6])]
    [GroupPreset("NAUR light party R1H1M1T1T2M2H2R2", [3, 4, 1, 6, 2, 5, 0, 7])]
    public GroupAssignmentUnique P1FallOfFaithAssignment = new() { Assignments = [2, 3, 0, 1, 4, 5, 6, 7] };

    [PropertyDisplay("P1 Fall of Faith (cone tethers): odd groups go W (rather than N)")]
    public bool P1FallOfFaithEW = false;

    [PropertyDisplay("P1 Explosions: tower fill priority (lower number goes north)")]
    [GroupDetails(["Tank N", "Tank S", "Fixed N", "Fixed Center", "Fixed S", "Flex 1", "Flex 2", "Flex 3"])]
    [GroupPreset("H1-R2-H2 fixed, M1-M2-R1 flex", [0, 1, 2, 4, 5, 6, 7, 3])]
    public GroupAssignmentUnique P1ExplosionsAssignment = new() { Assignments = [0, 1, 2, 4, 5, 6, 7, 3] };

    [PropertyDisplay("P1 Explosions: flex roles only fill 3/4 if their natural tower is 1 (instead of doing conga)")]
    public bool P1ExplosionsPriorityFill;

    [PropertyDisplay("P1 Explosions: have tanks stack on tankbuster (survivable with saves, simplifies uptime)")]
    public bool P1ExplosionsTankbusterCheese;

    [PropertyDisplay("P2 Diamond Dust: cardinal assignments")]
    [GroupDetails(["Support N", "Support E", "Support S", "Support W", "DD N", "DD E", "DD S", "DD W"])]
    [GroupPreset("Default", [0, 2, 3, 1, 7, 6, 4, 5])]
    [GroupPreset("NAUR color buddies", [0, 1, 3, 2, 7, 6, 4, 5])]
    public GroupAssignmentUnique P2DiamondDustCardinals = new() { Assignments = [0, 2, 3, 1, 7, 6, 4, 5] };

    [PropertyDisplay("P2 Diamond Dust: supports go to CCW intercardinal")]
    public bool P2DiamondDustSupportsCCW;

    [PropertyDisplay("P2 Diamond Dust: DD go to CCW intercardinal")]
    public bool P2DiamondDustDDCCW;

    [PropertyDisplay("P2 Diamond Dust: knockback groups")]
    [GroupDetails(["G1 (CCW from N)", "G2 (CW from NE)"])]
    public GroupAssignmentLightParties P2DiamondDustKnockbacks = GroupAssignmentLightParties.DefaultLightParties();

    [PropertyDisplay("P2 Light Rampant: conga spots (lower numbers to the west, assume CW rotation)")]
    [GroupDetails(["N1", "N2", "N3", "N4", "S1", "S2", "S3", "S4"])]
    [GroupPreset("HHTT/RRMM", [2, 3, 0, 1, 6, 7, 4, 5])]
    public GroupAssignmentUnique P2LightRampantAssignment = GroupAssignmentUnique.DefaultRoles();

    [PropertyDisplay("P3 Ultimate Relativity: spot assignments (lower number goes NW/SW)")]
    [GroupDetails(["1", "2", "3", "4"])]
    [GroupPreset("HTTH/RMMR", [1, 2, 0, 3, 1, 2, 0, 3])]
    [GroupPreset("NAUR (G1 adjusts)", [2, 3, 1, 0, 2, 3, 1, 0])]
    public GroupAssignmentDDSupportPairs P3UltimateRelativityAssignment = GroupAssignmentDDSupportPairs.DefaultMeleeTogether();

    [PropertyDisplay("P3 Apocalypse: assignments (G1 CCW from N, G2 CW from NE, in case of conflict 'lower' number flexes)")]
    [GroupDetails(["G1 prio1", "G1 prio2", "G1 prio3", "G1 prio4", "G2 prio1", "G2 prio2", "G2 prio3", "G2 prio4"])]
    [GroupPreset("TTHH/MMRR", [0, 1, 2, 3, 4, 5, 6, 7])]
    [GroupPreset("TMRH/TMRH", [0, 4, 3, 7, 1, 5, 2, 6])]
    public GroupAssignmentUnique P3ApocalypseAssignments = GroupAssignmentUnique.DefaultRoles();

    [PropertyDisplay("P3 Apocalypse: uptime swaps (only consider swaps within prio 1/2 and 3/4, assuming these are melee and ranged)")]
    public bool P3ApocalypseUptime;

    [PropertyDisplay("P3 Apocalypse: ignore swaps and use initial static positions for spreads")]
    public bool P3ApocalypseStaticSpreads;

    [PropertyDisplay("P4 Darklit Dragonsong: assignments (lower prio stays more clockwise, lowest prio support takes N tower)")]
    [GroupDetails(["Support prio1", "Support prio2", "Support prio3", "Support prio4", "DD prio1", "DD prio2", "DD prio3", "DD prio4"])]
    [GroupPreset("Default (healer N)", [2, 3, 0, 1, 4, 5, 6, 7])]
    public GroupAssignmentUnique P4DarklitDragonsongAssignments = new() { Assignments = [2, 3, 0, 1, 4, 5, 6, 7] };

    [PropertyDisplay("P4 Crystallize Time: assignments for claws (lower prio goes west)")]
    [GroupDetails(["Prio 1", "Prio 2", "Prio 3", "Prio 4", "Prio 5", "Prio 6", "Prio 7", "Prio 8"])]
    [GroupPreset("Default HTMR", [3, 2, 1, 0, 4, 5, 6, 7])]
    [GroupPreset("NAUR supports W, G1 adjusts", [2, 0, 3, 1, 4, 6, 5, 7])]
    public GroupAssignmentUnique P4CrystallizeTimeAssignments = new() { Assignments = [3, 2, 1, 0, 4, 5, 6, 7] };

    // ai-only settings
    [SectionStart("AI-only settings")]
    [PropertyDisplay("P1 Cyclonic Break (proteans): bait clock spots (supports should be near dd to resolve pairs)", tooltip: "Only used by AI")]
    [GroupDetails(["N", "NE", "E", "SE", "S", "SW", "W", "NW"])]
    [GroupPreset("Default", [0, 4, 6, 2, 5, 3, 7, 1])]
    [GroupPreset("NAUR (H2 S, T2 E)", [0, 2, 6, 4, 5, 3, 7, 1])]
    public GroupAssignmentUnique P1CyclonicBreakSpots = new() { Assignments = [0, 4, 6, 2, 5, 3, 7, 1] };

    [PropertyDisplay("P1 Cyclonic Break (proteans): pairs dodge direction", tooltip: "Only used by AI")]
    [PropertyCombo("Supports CW, DD CCW", "Supports CCW, DD CW")]
    public bool P1CyclonicBreakStackSupportsCCW = true;

    [PropertyDisplay("P1 Cyclonic Break (proteans): spread dodge direction for supports", tooltip: "Only used by AI")]
    [PropertyCombo("CW", "CCW")]
    public bool P1CyclonicBreakSpreadSupportsCCW;

    [PropertyDisplay("P1 Cyclonic Break (proteans): spread dodge direction for DD", tooltip: "Only used by AI")]
    [PropertyCombo("CW", "CCW")]
    public bool P1CyclonicBreakSpreadDDCCW;

    [PropertyDisplay("P1 Utopian Sky: initial clock spots (MT should be near OT to resolve tankbuster)", tooltip: "Only used by AI")]
    [GroupDetails(["N", "NE", "E", "SE", "S", "SW", "W", "NW"])]
    [GroupPreset("Default", [0, 1, 6, 2, 5, 3, 7, 4])]
    [GroupPreset("NAUR (T2/R2 swap)", [0, 1, 6, 4, 5, 3, 7, 2])]
    public GroupAssignmentUnique P1UtopianSkyInitialSpots = new() { Assignments = [0, 1, 6, 2, 5, 3, 7, 4] };

    [PropertyDisplay("P1 Utopian Sky: spread spots (G1 CCW from N, G2 CW from NE)", tooltip: "Only used by AI")]
    [GroupDetails(["G1 Close", "G1 Far Center", "G1 Far Left", "G1 Far Right", "G2 Close", "G2 Far Center", "G2 Far Left", "G2 Far Right"])]
    [GroupPreset("Default", [1, 5, 0, 4, 2, 6, 3, 7])]
    public GroupAssignmentUnique P1UtopianSkySpreadSpots = new() { Assignments = [1, 5, 0, 4, 2, 6, 3, 7] };

    [PropertyDisplay("P2 Mirror Mirror: spread spots for first proteans (looking from boss toward blue mirror)", tooltip: "Only used by AI")]
    [GroupDetails(["Boss opposite right", "Boss opposite left", "Boss side right", "Boss side left", "Mirror diagonal right", "Mirror diagonal left", "Mirror wall right", "Mirror wall left"])]
    [GroupPreset("Default", [0, 1, 4, 5, 2, 3, 6, 7])]
    public GroupAssignmentUnique P2MirrorMirror1SpreadSpots = new() { Assignments = [0, 1, 4, 5, 2, 3, 6, 7] };

    [PropertyDisplay("P2 Mirror Mirror: spread spots for second proteans (looking toward red mirror, if both red mirrors are symmetrical assume CW rotation)", tooltip: "Only used by AI")]
    [GroupDetails(["Boss wall opposite other", "Boss wall facing other", "Boss center", "Boss diagonal", "Mirror wall right", "Mirror wall left", "Mirror center right", "Mirror center left"])]
    [GroupPreset("Default", [1, 0, 6, 7, 2, 3, 4, 5])]
    public GroupAssignmentUnique P2MirrorMirror2SpreadSpots = new() { Assignments = [1, 0, 6, 7, 2, 3, 4, 5] };

    [PropertyDisplay("P2 Banish after Light Rampant: spread clock spots (supports should be near dd to resolve pairs)", tooltip: "Only used by AI")]
    [GroupDetails(["N", "NE", "E", "SE", "S", "SW", "W", "NW"])]
    [GroupPreset("Default", [0, 4, 6, 2, 5, 3, 7, 1])]
    [GroupPreset("NAUR (H2 S, T2 E)", [0, 2, 6, 4, 5, 3, 7, 1])]
    public GroupAssignmentUnique P2Banish2SpreadSpots = new() { Assignments = [0, 4, 6, 2, 5, 3, 7, 1] };

    [PropertyDisplay("P2 Banish after Light Rampant: role that moves from their default spread spot to resolve pairs", tooltip: "Only used by AI")]
    [PropertyCombo("DD", "Supports")]
    public bool P2Banish2SupportsMoveToStack = true;

    [PropertyDisplay("P2 Banish after Light Rampant: direction to move to resolve pairs", tooltip: "Only used by AI")]
    [PropertyCombo("CW", "CCW")]
    public bool P2Banish2MoveCCWToStack = true;

    [PropertyDisplay("P2 Intermission: clock spots (cardinals prioritize their crystals, intercardinals bait)", tooltip: "Only used by AI")]
    [GroupDetails(["N", "NE", "E", "SE", "S", "SW", "W", "NW"])]
    [GroupPreset("Default", [0, 2, 5, 3, 4, 6, 7, 1])]
    [GroupPreset("NAUR (T/M cardinals, H/R intercardinals)", [0, 2, 5, 3, 6, 4, 7, 1])]
    public GroupAssignmentUnique P2IntermissionClockSpots = new() { Assignments = [0, 2, 5, 3, 4, 6, 7, 1] };

    [PropertyDisplay("P3 Apocalypse: dark water 1 direction for group 1 (group 2 is opposite)", tooltip: "Only used by AI")]
    [PropertySlider(-180, 180)]
    public float P3ApocalypseDarkWater1ReferenceDirection = -90;

    [PropertyDisplay("P3 Darkest Dance: baiter", tooltip: "Only used by AI")]
    [PropertyCombo("MT", "OT")]
    public bool P3DarkestDanceOTBait;

    [PropertyDisplay("P4 Somber Dance: baiter", tooltip: "Only used by AI")]
    [PropertyCombo("MT", "OT")]
    public bool P4SomberDanceOTBait = true;

    [PropertyDisplay("P5 Akh Morn: side assignments", tooltip: "Only used by AI")]
    [GroupDetails(["Left (looking at boss)", "Right (looking at boss)"])]
    public GroupAssignmentLightParties P5AkhMornAssignments = GroupAssignmentLightParties.DefaultLightParties();

    [PropertyDisplay("P5 Polarizing Strikes: bait order", tooltip: "Only used by AI")]
    [GroupDetails(["Left 1", "Left 2", "Left 3", "Left 4", "Right 1", "Right 2", "Right 3", "Right 4"])]
    [GroupPreset("TMRH", [0, 4, 3, 7, 1, 5, 2, 6])]
    public GroupAssignmentUnique P5PolarizingStrikesAssignments = new() { Assignments = [0, 4, 3, 7, 1, 5, 2, 6] };

    public GroupAssignmentUnique FallOfFaithAssignment => UseNAUR ? NAURFallOfFaithCongaStrategy == NAURFallOfFaithConga.Role ? FRUNaur.FallOfFaithRole : FRUNaur.FallOfFaithLightParty : P1FallOfFaithAssignment;
    public bool FallOfFaithEW => UseNAUR || P1FallOfFaithEW;
    public GroupAssignmentUnique ExplosionsAssignment => UseNAUR ? FRUNaur.Explosions : P1ExplosionsAssignment;
    public bool ExplosionsPriorityFill => !UseNAUR && P1ExplosionsPriorityFill;
    public GroupAssignmentUnique DiamondDustCardinals => UseNAUR ? FRUNaur.DiamondDustCardinals : P2DiamondDustCardinals;
    public bool DiamondDustSupportsCCW => UseNAUR || P2DiamondDustSupportsCCW;
    public bool DiamondDustDDCCW => UseNAUR || P2DiamondDustDDCCW;
    public GroupAssignmentLightParties DiamondDustKnockbacks => UseNAUR ? FRUNaur.LightParties : P2DiamondDustKnockbacks;
    public GroupAssignmentUnique LightRampantAssignment => UseNAUR ? FRUNaur.LightRampant : P2LightRampantAssignment;
    public GroupAssignmentDDSupportPairs UltimateRelativityAssignment => UseNAUR ? FRUNaur.UltimateRelativity : P3UltimateRelativityAssignment;
    public GroupAssignmentUnique ApocalypseAssignments => UseNAUR ? FRUNaur.Apocalypse : P3ApocalypseAssignments;
    public bool ApocalypseUptime => !UseNAUR && P3ApocalypseUptime;
    public bool ApocalypseStaticSpreads => UseNAUR || P3ApocalypseStaticSpreads;
    public float ApocalypseDarkWater1ReferenceDirection => UseNAUR ? -90f : P3ApocalypseDarkWater1ReferenceDirection;
    public GroupAssignmentUnique CrystallizeTimeAssignments => UseNAUR ? FRUNaur.CrystallizeTimeClaws : P4CrystallizeTimeAssignments;
    public GroupAssignmentUnique CyclonicBreakSpots => UseNAUR ? FRUNaur.Clocks : P1CyclonicBreakSpots;
    public bool CyclonicBreakStackSupportsCCW => UseNAUR || P1CyclonicBreakStackSupportsCCW;
    public bool CyclonicBreakSpreadSupportsCCW => UseNAUR || P1CyclonicBreakSpreadSupportsCCW;
    public bool CyclonicBreakSpreadDDCCW => !UseNAUR && P1CyclonicBreakSpreadDDCCW;
    public GroupAssignmentUnique UtopianSkyInitialSpots => UseNAUR ? FRUNaur.UtopianSkyInitialSpots : P1UtopianSkyInitialSpots;
    public GroupAssignmentUnique Banish2SpreadSpots => UseNAUR ? FRUNaur.Clocks : P2Banish2SpreadSpots;
    public bool Banish2SupportsMoveToStack => UseNAUR || P2Banish2SupportsMoveToStack;
    public bool Banish2MoveCCWToStack => UseNAUR || P2Banish2MoveCCWToStack;
    public GroupAssignmentUnique IntermissionClockSpots => UseNAUR ? FRUNaur.IntermissionClocks : P2IntermissionClockSpots;
    public bool SomberDanceOTBait => UseNAUR ? NAURSomberDanceStrategy == NAURSomberDance.OffTankInvuln : P4SomberDanceOTBait;
    public bool SomberDanceInvuln => UseNAUR && NAURSomberDanceStrategy != NAURSomberDance.Split;
    public bool DarkestDanceOTBait => UseNAUR ? NAURDarkestDanceBaiter == NAURDarkestDance.OffTank : P3DarkestDanceOTBait;
    public GroupAssignmentLightParties AkhMornAssignments => UseNAUR ? FRUNaur.LightParties : P5AkhMornAssignments;
    public GroupAssignmentUnique PolarizingStrikesAssignments => UseNAUR ? FRUNaur.PolarizingStrikes : P5PolarizingStrikesAssignments;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1BoundOfFaithAssignment) or nameof(P1FallOfFaithAssignment) or nameof(P1FallOfFaithEW) or nameof(P1ExplosionsAssignment) or nameof(P1ExplosionsPriorityFill)
            or nameof(P2DiamondDustCardinals) or nameof(P2DiamondDustSupportsCCW) or nameof(P2DiamondDustDDCCW) or nameof(P2DiamondDustKnockbacks) or nameof(P2LightRampantAssignment)
            or nameof(P3UltimateRelativityAssignment) or nameof(P3ApocalypseAssignments) or nameof(P3ApocalypseUptime) or nameof(P3ApocalypseStaticSpreads)
            or nameof(P4DarklitDragonsongAssignments) or nameof(P4CrystallizeTimeAssignments) or nameof(P1CyclonicBreakSpots) or nameof(P1CyclonicBreakStackSupportsCCW)
            or nameof(P1CyclonicBreakSpreadSupportsCCW) or nameof(P1CyclonicBreakSpreadDDCCW) or nameof(P1UtopianSkyInitialSpots) or nameof(P2MirrorMirror1SpreadSpots)
            or nameof(P2MirrorMirror2SpreadSpots) or nameof(P2Banish2SpreadSpots) or nameof(P2Banish2SupportsMoveToStack) or nameof(P2Banish2MoveCCWToStack)
            or nameof(P2IntermissionClockSpots) or nameof(P3ApocalypseDarkWater1ReferenceDirection) or nameof(P4SomberDanceOTBait) or nameof(P3DarkestDanceOTBait) or nameof(P5AkhMornAssignments)
            or nameof(P5PolarizingStrikesAssignments) => false,
        _ => true
    };
}

namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

static class Ch01CloudOfDarknessWTFDIG
{
    public enum Mechanic
    {
        None, Flare, FlareStack, LightParty, RapidBeam, Aero, Death,
        Idle, Pairs, Spread, Towers, InnerTowers, Cross, Donut, Seeds, Vines, VineBreak, AOEs, WildCharge, Pivot, Chasers, ChaserRun, Swap
    }

    public enum Area { NW, NE, SW, SE, W, E }

    public readonly struct Spot(Mechanic mechanic, WPos[] positions, string note = "")
    {
        public readonly Mechanic Mechanic = mechanic;
        public readonly WPos[] Positions = positions;
        public readonly string Note = note;
    }

    public readonly struct Plan(Area area, int slot, int swappedTile, int swappedPlatform)
    {
        public readonly Area Area = area;
        public readonly int Slot = slot;
        public readonly int SwappedTile = swappedTile;
        public readonly int SwappedPlatform = swappedPlatform;
    }

    public sealed class Strat(string tilePriority, Spot[][] slots, Plan[] plans)
    {
        public readonly string TilePriority = tilePriority;
        public readonly Spot[][] Slots = slots;
        public readonly Plan[] Plans = plans;
    }

    public static Strat GetStrat(Ch01CloudOfDarknessConfig.WTFDIGStrat strat) => strat switch
    {
        Ch01CloudOfDarknessConfig.WTFDIGStrat.CODCAR => codcar,
        Ch01CloudOfDarknessConfig.WTFDIGStrat.HealerOut => healerOut,
        Ch01CloudOfDarknessConfig.WTFDIGStrat.Idyll => idyll,
        _ => raidplan
    };

    public static bool IsTile(Area area) => area < Area.W;

    public static string Describe(Mechanic mechanic) => mechanic switch
    {
        Mechanic.Flare => "take flare to your corner",
        Mechanic.FlareStack => "stay north, away from flares",
        Mechanic.LightParty => "light party stack",
        Mechanic.RapidBeam => "alliance line stack",
        Mechanic.Aero => "get knocked into your corner",
        Mechanic.Death => "start in your corner, move in after the first hit",
        Mechanic.Idle => "default position",
        Mechanic.Pairs => "pair stack",
        Mechanic.Spread => "spread",
        Mechanic.Towers or Mechanic.InnerTowers => "soak marked tower",
        Mechanic.Cross => "cross safe spot",
        Mechanic.Donut => "donut safe spot",
        Mechanic.Seeds => "drop seed",
        Mechanic.Vines => "take vine tether",
        Mechanic.VineBreak => "break vine tether",
        Mechanic.AOEs => "spread for circle AOEs",
        Mechanic.WildCharge => "line stack",
        Mechanic.Pivot => "rotating line start",
        Mechanic.Chasers => "chasing AOE start",
        Mechanic.ChaserRun => "run one full clockwise lap",
        Mechanic.Swap => "position swap",
        _ => ""
    };

    public static WPos MirrorX(WPos position) => new(200f - position.X, position.Z);

    private static WPos[] Tile(float x, float z) => TileNS(x, z, x, 200f - z);
    private static WPos[] TileNS(float northX, float northZ, float southX, float southZ) => [new(northX, northZ), new(200f - northX, northZ), new(southX, southZ), new(200f - southX, southZ)];
    private static WPos[] TileCW(float x, float z) => [new(x, z), new(200f - z, x), new(z, 200f - x), new(200f - x, 200f - z)];
    private static WPos[] TileRotated(float nwX, float nwZ, float neX, float neZ) => [new(nwX, nwZ), new(neX, neZ), new(200f - neX, 200f - neZ), new(200f - nwX, 200f - nwZ)];
    private static WPos[] Tiles(float nwX, float nwZ, float neX, float neZ, float swX, float swZ, float seX, float seZ) => [new(nwX, nwZ), new(neX, neZ), new(swX, swZ), new(seX, seZ)];
    private static WPos[] Side(float x, float z) => [new(x, z), new(200f - x, z)];
    private static WPos[] SideRotated(float x, float z) => [new(x, z), new(200f - x, 200f - z)];
    private static WPos[] SideChoice(float x1, float z1, float x2, float z2) => [new(x1, z1), new(x2, z2), new(200f - x1, z1), new(200f - x2, z2)];
    private static WPos[] SideChoiceRotated(float x1, float z1, float x2, float z2) => [new(x1, z1), new(x2, z2), new(200f - x1, 200f - z1), new(200f - x2, 200f - z2)];

    private static readonly WPos[] towersNorthEast = [new(73.5f, 95.5f), new(78f, 100f), new(126.5f, 95.5f), new(131f, 100f)];
    private static readonly WPos[] towersSouthWest = [new(73.5f, 104.5f), new(69f, 100f), new(126.5f, 104.5f), new(122f, 100f)];

    private static readonly WPos[] breakFarNorth = Side(77f, 71f);
    private static readonly WPos[] breakFarSouth = Side(77f, 129f);
    private static readonly WPos[] breakNearNorth = Side(69.9f, 78.6f);
    private static readonly WPos[] breakNearSouth = Side(69.9f, 121.4f);

    private static readonly Spot[] platform =
    [
        new(Mechanic.Donut, Side(80.2f, 100f)),
        new(Mechanic.Pivot, SideRotated(67f, 117.5f))
    ];
    private static readonly Spot[] platformSeeds = [.. platform, new(Mechanic.Seeds, SideChoice(69.5f, 93.5f, 69.5f, 106.5f))];
    private static readonly Spot[] raidplanPlatform = [.. platformSeeds, new(Mechanic.Cross, Side(67.4f, 117.5f))];
    private static readonly Spot[] codcarPlatform = [.. platform, new(Mechanic.Cross, SideChoice(67.4f, 82.5f, 67.4f, 117.5f)), new(Mechanic.Seeds, SideChoice(61.5f, 96.3f, 61.5f, 103.7f))];
    private static readonly Spot[] healerOutPlatform = [.. platformSeeds, new(Mechanic.Cross, SideRotated(67.4f, 117.5f))];
    private static readonly Spot[] idyllPlatform = [.. platformSeeds, new(Mechanic.Cross, SideChoice(67.4f, 82.5f, 67.4f, 117.5f))];

    private static readonly Spot[] tankTile =
    [
        new(Mechanic.Idle, Tile(91f, 85f)),
        new(Mechanic.Cross, Tile(83.4f, 83.4f)),
        new(Mechanic.Donut, Tile(91f, 85f)),
        new(Mechanic.AOEs, Tile(94f, 85f)),
        new(Mechanic.Chasers, TileCW(85f, 91f)),
        new(Mechanic.Swap, Tile(91f, 85f)),
        new(Mechanic.Seeds, Tile(86.5f, 96f))
    ];
    private static readonly Spot[] sideTile =
    [
        new(Mechanic.Idle, Tile(79f, 85f)),
        new(Mechanic.Cross, Tile(79.4f, 83.4f)),
        new(Mechanic.AOEs, Tile(77.5f, 84.7f)),
        new(Mechanic.Chasers, Tile(79f, 85f)),
        new(Mechanic.Seeds, Tile(86.5f, 96f))
    ];
    private static readonly Spot[] outerTile =
    [
        new(Mechanic.Idle, Tile(85f, 79f)),
        new(Mechanic.Cross, Tile(83.4f, 79.4f)),
        new(Mechanic.AOEs, Tile(86.5f, 77.5f)),
        new(Mechanic.Chasers, Tile(85f, 79f)),
        new(Mechanic.Swap, Tile(85f, 85f)),
        new(Mechanic.Seeds, Tile(86.5f, 96f))
    ];

    private static readonly Strat raidplan = new("T > H > D",
    [
        [.. tankTile, new(Mechanic.WildCharge, Tile(86.5f, 86.5f)), new(Mechanic.Pivot, TileRotated(103f, 85f, 115f, 86f))],
        [.. sideTile, new(Mechanic.Donut, Tile(85f, 91f)), new(Mechanic.WildCharge, Tile(80.5f, 83.2f)), new(Mechanic.Swap, Tile(79f, 85f)), new(Mechanic.Pivot, TileRotated(97f, 85f, 121f, 85f))],
        [.. outerTile, new(Mechanic.Donut, Tile(86.5f, 86.5f)), new(Mechanic.WildCharge, Tile(83.5f, 80.2f)), new(Mechanic.Pivot, TileRotated(91f, 85f, 115f, 79f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(73.8f, 96.7f), "M1"), new(Mechanic.Spread, Side(74.8f, 94f)), new(Mechanic.Towers, towersNorthEast), new(Mechanic.AOEs, Side(78.9f, 94.4f)), new(Mechanic.WildCharge, Side(79f, 100f), "in front"), new(Mechanic.Swap, Side(68.8f, 96.3f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(73.8f, 103.3f), "M2"), new(Mechanic.Spread, Side(74.7f, 106f)), new(Mechanic.Towers, towersSouthWest), new(Mechanic.AOEs, Side(79f, 104.3f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, Side(68.7f, 100.3f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(73.8f, 94.3f), "tank"), new(Mechanic.Spread, Side(70.2f, 94.7f)), new(Mechanic.Towers, towersNorthEast), new(Mechanic.Vines, Side(78.5f, 97f)), new(Mechanic.VineBreak, breakNearSouth), new(Mechanic.AOEs, Side(67.8f, 94.4f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, Side(78.5f, 95.8f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(73.8f, 105.5f), "healer"), new(Mechanic.Spread, Side(69.3f, 105.7f)), new(Mechanic.Towers, towersSouthWest), new(Mechanic.Vines, Side(78.1f, 103f)), new(Mechanic.VineBreak, breakNearNorth), new(Mechanic.AOEs, Side(67.5f, 105.2f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, Side(78.5f, 104.7f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(70.1f, 100f), "R2"), new(Mechanic.Spread, Side(67.7f, 98.3f)), new(Mechanic.Towers, towersNorthEast), new(Mechanic.Vines, Side(66.6f, 97.7f)), new(Mechanic.VineBreak, breakFarSouth), new(Mechanic.AOEs, Side(65.9f, 115.5f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, Side(68.7f, 104.6f))],
        [.. raidplanPlatform, new(Mechanic.Pairs, Side(67.3f, 100f), "R1"), new(Mechanic.Spread, Side(67.6f, 102f)), new(Mechanic.Towers, towersSouthWest), new(Mechanic.Vines, Side(66.8f, 101.4f)), new(Mechanic.VineBreak, breakFarNorth), new(Mechanic.AOEs, Side(65.5f, 85.7f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, Side(78.4f, 100.2f))]
    ],
    [
        new(Area.W, 3, 0, 3), new(Area.SW, 0, 0, 3), new(Area.W, 4, 1, 4), new(Area.SW, 1, 1, 4), new(Area.W, 5, 2, 5), new(Area.W, 6, 2, 6), new(Area.W, 7, 2, 7), new(Area.W, 8, 2, 8),
        new(Area.NW, 0, 0, 3), new(Area.NE, 0, 0, 3), new(Area.NW, 1, 1, 4), new(Area.NE, 1, 1, 4), new(Area.NW, 2, 2, 7), new(Area.NE, 2, 2, 7), new(Area.SW, 2, 2, 7), new(Area.SE, 2, 2, 7),
        new(Area.E, 3, 0, 3), new(Area.SE, 0, 0, 3), new(Area.E, 4, 1, 4), new(Area.SE, 1, 1, 4), new(Area.E, 5, 2, 5), new(Area.E, 6, 2, 6), new(Area.E, 7, 2, 7), new(Area.E, 8, 2, 8)
    ]);

    private static readonly Strat codcar = new("T > H > D",
    [
        [.. tankTile, new(Mechanic.WildCharge, Tile(90f, 85.7f)), new(Mechanic.Pivot, TileRotated(115f, 85f, 115f, 89.8f))],
        [.. sideTile, new(Mechanic.Donut, Tile(85f, 91f)), new(Mechanic.WildCharge, Tile(86.3f, 82.8f)), new(Mechanic.Swap, Tile(85f, 91f)), new(Mechanic.Pivot, TileRotated(109f, 85f, 121f, 85f))],
        [.. outerTile, new(Mechanic.Donut, Tile(86.5f, 86.5f)), new(Mechanic.WildCharge, Tile(83.7f, 79.8f)), new(Mechanic.Pivot, TileRotated(103f, 85f, 115f, 79f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(70.9f, 100.3f), "healer"), new(Mechanic.Spread, SideRotated(66.6f, 100f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 95.5f)), new(Mechanic.AOEs, Side(75.4f, 104.7f)), new(Mechanic.WildCharge, Side(79f, 100f), "in front"), new(Mechanic.Swap, SideRotated(69.4f, 99.7f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(66.7f, 100.3f), "tank"), new(Mechanic.Spread, SideRotated(67.5f, 94.1f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 95.5f)), new(Mechanic.Vines, SideRotated(66.6f, 95.7f)), new(Mechanic.VineBreak, SideRotated(77f, 129f)), new(Mechanic.AOEs, SideRotated(62.9f, 105.8f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(69.3f, 95.4f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(75.6f, 102.8f), "alliance A ranged"), new(Mechanic.Spread, SideRotated(67.5f, 105.8f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 95.5f)), new(Mechanic.AOEs, Side(76.7f, 95.1f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(69.2f, 104.5f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(79.2f, 105.1f), "melee"), new(Mechanic.Spread, SideRotated(73.8f, 106.9f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 104.5f)), new(Mechanic.Vines, SideRotated(66.6f, 103.4f)), new(Mechanic.VineBreak, SideRotated(77f, 71f)), new(Mechanic.AOEs, SideRotated(63f, 93.4f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.2f, 104.9f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(75.6f, 97.5f), "R2"), new(Mechanic.Spread, SideRotated(80.4f, 100f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 104.5f)), new(Mechanic.Vines, SideRotated(79.3f, 103.4f)), new(Mechanic.VineBreak, SideRotated(69.9f, 78.6f)), new(Mechanic.AOEs, SideRotated(66.2f, 81.8f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.2f, 100f))],
        [.. codcarPlatform, new(Mechanic.Pairs, SideRotated(79.2f, 94.9f), "R1"), new(Mechanic.Spread, SideRotated(73.8f, 93.1f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 104.5f)), new(Mechanic.Vines, SideRotated(80f, 95.4f)), new(Mechanic.VineBreak, SideRotated(69.9f, 121.4f)), new(Mechanic.AOEs, SideRotated(66.4f, 118f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.3f, 95f))]
    ],
    [
        new(Area.W, 3, 0, 3), new(Area.E, 3, 0, 3), new(Area.W, 4, 1, 4), new(Area.E, 4, 1, 4), new(Area.W, 5, 2, 5), new(Area.E, 5, 2, 5), new(Area.W, 6, 2, 6), new(Area.E, 6, 2, 6),
        new(Area.NW, 0, 0, 3), new(Area.SW, 0, 0, 3), new(Area.NW, 1, 1, 4), new(Area.SW, 1, 1, 4), new(Area.NW, 2, 2, 5), new(Area.SW, 2, 2, 5), new(Area.W, 7, 2, 7), new(Area.W, 8, 2, 8),
        new(Area.NE, 0, 0, 3), new(Area.SE, 0, 0, 3), new(Area.NE, 1, 1, 4), new(Area.SE, 1, 1, 4), new(Area.NE, 2, 2, 5), new(Area.SE, 2, 2, 5), new(Area.E, 7, 2, 7), new(Area.E, 8, 2, 8)
    ]);

    private static readonly Strat healerOut = new("T > M > R",
    [
        [.. tankTile, new(Mechanic.WildCharge, Tile(86.5f, 86.5f)), new(Mechanic.Pivot, TileRotated(103f, 85f, 115f, 86f))],
        [.. outerTile, new(Mechanic.Donut, Tile(85f, 91f)), new(Mechanic.WildCharge, Tile(83.5f, 80.2f)), new(Mechanic.Pivot, TileRotated(97f, 85f, 115f, 79f))],
        [.. sideTile, new(Mechanic.Donut, Tile(86.5f, 86.5f)), new(Mechanic.WildCharge, Tile(80.5f, 83.2f)), new(Mechanic.Swap, Tile(79f, 85f)), new(Mechanic.Pivot, TileRotated(91f, 85f, 121f, 85f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(77.1f, 100f), "alliance B healer"), new(Mechanic.Spread, Side(80.4f, 100f)), new(Mechanic.Towers, SideChoice(73.5f, 95.5f, 69f, 100f)), new(Mechanic.AOEs, Side(79.2f, 94.4f)), new(Mechanic.WildCharge, Side(79f, 100f), "in front"), new(Mechanic.Swap, Side(69f, 96f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(71f, 102.6f), "H2"), new(Mechanic.Spread, Side(67.7f, 104.5f)), new(Mechanic.Towers, SideChoice(73.5f, 95.5f, 69f, 100f)), new(Mechanic.AOEs, Side(79.2f, 104.2f)), new(Mechanic.WildCharge, Side(72.5f, 100f), "behind tank"), new(Mechanic.Swap, Side(69f, 104f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(70.8f, 97.4f), "H1"), new(Mechanic.Spread, Side(68f, 95.3f)), new(Mechanic.Towers, SideChoice(73.5f, 95.5f, 69f, 100f)), new(Mechanic.Vines, Side(78.3f, 103.2f)), new(Mechanic.VineBreak, breakNearNorth), new(Mechanic.AOEs, Side(67.6f, 94f)), new(Mechanic.WildCharge, Side(72.5f, 100f), "behind tank"), new(Mechanic.Swap, Side(69f, 100f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(68.5f, 95.3f), "ranged"), new(Mechanic.Spread, Side(67.5f, 100f)), new(Mechanic.Towers, SideChoice(73.5f, 104.5f, 78f, 100f)), new(Mechanic.Vines, Side(78.3f, 97.2f)), new(Mechanic.VineBreak, breakNearSouth), new(Mechanic.AOEs, Side(67.6f, 105.3f)), new(Mechanic.WildCharge, Side(65.5f, 100f), "back, on the ring"), new(Mechanic.Swap, Side(79f, 100f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(69f, 104.3f), "melee"), new(Mechanic.Spread, Side(74.6f, 105.9f)), new(Mechanic.Towers, SideChoice(73.5f, 104.5f, 78f, 100f)), new(Mechanic.Vines, Side(66.6f, 97.2f)), new(Mechanic.VineBreak, breakFarSouth), new(Mechanic.AOEs, Side(65.6f, 115.5f)), new(Mechanic.WildCharge, Side(65.5f, 100f), "back, on the ring"), new(Mechanic.Swap, Side(79f, 104f))],
        [.. healerOutPlatform, new(Mechanic.Pairs, Side(80.1f, 100f), "tank"), new(Mechanic.Spread, Side(74.8f, 93.5f)), new(Mechanic.Towers, SideChoice(73.5f, 104.5f, 78f, 100f)), new(Mechanic.Vines, Side(66.6f, 101.2f)), new(Mechanic.VineBreak, breakFarNorth), new(Mechanic.AOEs, Side(65.7f, 85.7f)), new(Mechanic.WildCharge, Side(65.5f, 100f), "back, on the ring"), new(Mechanic.Swap, Side(79f, 96f))]
    ],
    [
        new(Area.W, 3, 0, 3), new(Area.SW, 0, 0, 3), new(Area.W, 6, -1, 6), new(Area.W, 7, -1, 7), new(Area.W, 4, 1, 4), new(Area.SW, 1, 1, 4), new(Area.W, 5, 2, 5), new(Area.SW, 2, 2, 5),
        new(Area.NW, 0, 0, 3), new(Area.NE, 0, 0, 3), new(Area.W, 8, -1, 8), new(Area.E, 8, -1, 8), new(Area.NW, 1, 1, 4), new(Area.NE, 1, 1, 4), new(Area.NW, 2, 2, 5), new(Area.NE, 2, 2, 5),
        new(Area.E, 3, 0, 3), new(Area.SE, 0, 0, 3), new(Area.E, 6, -1, 6), new(Area.E, 7, -1, 7), new(Area.E, 4, 1, 4), new(Area.SE, 1, 1, 4), new(Area.E, 5, 2, 5), new(Area.SE, 2, 2, 5)
    ]);

    private static readonly Strat idyll = new("T > H > D",
    [
        [new(Mechanic.Idle, Tile(94f, 85f)), new(Mechanic.InnerTowers, Tile(91f, 85f)), new(Mechanic.Cross, Tile(83.4f, 83.4f)), new(Mechanic.Donut, Tile(91f, 85f)), new(Mechanic.Seeds, Tile(83.5f, 95f), "priority H > D > T"), new(Mechanic.AOEs, Tile(94f, 85f)), new(Mechanic.WildCharge, Tile(89.3f, 86f)), new(Mechanic.Pivot, TileRotated(115f, 85f, 121f, 85f)), new(Mechanic.Chasers, TileCW(85f, 91f)), new(Mechanic.Swap, Tile(91f, 85f))],
        [new(Mechanic.Idle, TileNS(85f, 80f, 85f, 106f)), new(Mechanic.InnerTowers, TileNS(85f, 79f, 85f, 109f)), new(Mechanic.Cross, TileNS(83.4f, 79.4f, 79.4f, 116.6f)), new(Mechanic.Donut, TileNS(86.5f, 86.5f, 85f, 109f)), new(Mechanic.Seeds, Tile(83.5f, 95f), "priority H > D > T"), new(Mechanic.AOEs, TileNS(84.7f, 78.5f, 85f, 106f)), new(Mechanic.WildCharge, TileNS(85.4f, 81f, 85.4f, 114.9f)), new(Mechanic.Pivot, Tiles(109.5f, 85f, 115f, 79f, 85f, 109.8f, 91f, 115f)), new(Mechanic.Chasers, TileNS(85f, 79f, 79f, 115f)), new(Mechanic.Swap, TileNS(85f, 85f, 85f, 109f))],
        [new(Mechanic.Idle, TileNS(85f, 93.3f, 85f, 120f)), new(Mechanic.InnerTowers, TileNS(85f, 91f, 85f, 121f)), new(Mechanic.Cross, TileNS(79.4f, 83.4f, 83.4f, 120.6f)), new(Mechanic.Donut, TileNS(85f, 91f, 86.5f, 113.5f)), new(Mechanic.Seeds, Tile(83.5f, 95f), "priority H > D > T"), new(Mechanic.AOEs, TileNS(85f, 93.8f, 84.8f, 121.5f)), new(Mechanic.WildCharge, TileNS(85.6f, 85f, 85.2f, 119.2f)), new(Mechanic.Pivot, Tiles(103.5f, 85f, 115f, 89.8f, 85f, 121f, 97.5f, 115f)), new(Mechanic.Chasers, TileNS(79f, 85f, 85f, 121f)), new(Mechanic.Swap, TileNS(85f, 91f, 85f, 115f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(71.7f, 99.3f), "H2"), new(Mechanic.Spread, SideRotated(68.5f, 101.3f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.AOEs, SideRotated(75f, 93.6f)), new(Mechanic.WildCharge, Side(79f, 100f), "in front"), new(Mechanic.Swap, SideRotated(69.5f, 100f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(68.5f, 99.3f), "MT"), new(Mechanic.Spread, SideRotated(68.5f, 96.9f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.Vines, SideRotated(69.7f, 93.9f)), new(Mechanic.VineBreak, SideRotated(77f, 129f)), new(Mechanic.AOEs, SideRotated(75.3f, 105.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(69.5f, 104f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(74.1f, 101f), "R1"), new(Mechanic.Spread, SideRotated(74.2f, 105.2f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.AOEs, SideRotated(65.6f, 93.5f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(69.5f, 96f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(74.1f, 96.1f), "R2"), new(Mechanic.Spread, SideRotated(73.2f, 93.1f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.Vines, SideRotated(80.2f, 97.6f)), new(Mechanic.VineBreak, SideRotated(69.9f, 121.4f)), new(Mechanic.AOEs, SideRotated(65.6f, 106f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.8f, 96f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(74.1f, 104.2f), "M1"), new(Mechanic.Spread, SideRotated(70.1f, 103.7f)), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.Vines, SideRotated(80.2f, 102.8f)), new(Mechanic.VineBreak, SideRotated(69.9f, 78.6f)), new(Mechanic.AOEs, SideRotated(69.3f, 81.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.8f, 100f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(74.5f, 93.1f), "M2"), new(Mechanic.Spread, SideRotated(70.1f, 93.9f)), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.Vines, SideRotated(70f, 106.9f)), new(Mechanic.VineBreak, SideRotated(77f, 71f)), new(Mechanic.AOEs, SideRotated(69f, 117.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank"), new(Mechanic.Swap, SideRotated(77.8f, 103.5f))],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(71.2f, 99.7f), "R1"), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.AOEs, SideRotated(75f, 94f)), new(Mechanic.WildCharge, Side(79f, 100f), "in front")],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(73.7f, 102.6f), "M2"), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.AOEs, SideRotated(75.3f, 105.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank")],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(73.7f, 96f), "R2"), new(Mechanic.Towers, SideChoiceRotated(69f, 100f, 73.5f, 104.5f)), new(Mechanic.AOEs, SideRotated(65.6f, 93.5f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank")],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(73.7f, 106f), "healer"), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.AOEs, SideRotated(65.6f, 106f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank")],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(68.8f, 100f), "tank"), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.AOEs, SideRotated(69.3f, 81.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank")],
        [.. idyllPlatform, new(Mechanic.Pairs, SideRotated(74f, 93.1f), "tile DPS"), new(Mechanic.Towers, SideChoiceRotated(78f, 100f, 73.5f, 95.5f)), new(Mechanic.AOEs, SideRotated(69f, 117.6f)), new(Mechanic.WildCharge, Side(72f, 100f), "behind tank")]
    ],
    [
        new(Area.W, 3, 0, 9), new(Area.NW, 0, 0, 9), new(Area.NW, 1, 1, 10), new(Area.W, 4, 1, 10), new(Area.W, 5, 2, 11), new(Area.W, 6, 2, 12), new(Area.W, 7, 2, 13), new(Area.W, 8, 2, 14),
        new(Area.SW, 0, 0, 9), new(Area.SE, 0, 0, 9), new(Area.SW, 1, 1, 10), new(Area.SE, 1, 1, 10), new(Area.NW, 2, 2, 11), new(Area.NE, 2, 2, 11), new(Area.SW, 2, 2, 11), new(Area.SE, 2, 2, 11),
        new(Area.E, 3, 0, 9), new(Area.NE, 0, 0, 9), new(Area.NE, 1, 1, 10), new(Area.E, 4, 1, 10), new(Area.E, 5, 2, 11), new(Area.E, 6, 2, 12), new(Area.E, 7, 2, 13), new(Area.E, 8, 2, 14)
    ]);
}

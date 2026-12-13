namespace BossMod.Heavensward.Trial.T02Bismarck;

public enum OID : uint
{
    Boss = 0xEF8, // R6.000
    Helper = 0xEF9, // R0.500
    VaporBubble = 0xEFA, // R1.200
    LanMaiiVundu = 0xEFC, // R1.500
    VukMaiiVundu = 0xEFD, // R1.300
    SoSanuwa = 0xEFE, // R3.500
    FunnelCloud = 0xEFF, // R1.000
    UlSanuwa = 0xF00, // R3.500
    MagitekFieldGenerator = 0xF60, // R1.000
    ChitinCarapace = 0x1147, // R5.000, Part
    Corona = 0x1148, // R5.000, Part
    Dragonkiller = 0x12EB, // R1.000
    HelperB = 0x1214, // R0.500
    HelperC = 0x1303, // R1.000
    FieldGeneratorSwitch = 0x1E9A25, // EventObj
    DragonkillerNorth = 0x1E9A28, // EventObj
    DragonkillerSouth = 0x1E9A29 // EventObj
}

public enum AID : uint
{
    AutoAttackAdd = 872, // LanMaiiVundu/SoSanuwa/UlSanuwa->player, no cast, single-target
    BaleenBombVisual = 4011, // Boss->self, 3.0s cast, single-target, visual
    LightningBoltVisual = 4016, // Boss->self, 3.0s cast, single-target, visual
    MagickedBubble = 4017, // Boss->self, no cast, single-target
    WhaleSong = 4019, // Boss->self, no cast, single-target
    Windcaller = 4021, // Boss->self, 3.0s cast, single-target
    WaterCannon = 4024, // VaporBubble->self, no cast, range 3 circle
    Morrowmotes = 4026, // LanMaiiVundu/VukMaiiVundu->self, no cast, single-target
    PowerfulGust = 4029, // VukMaiiVundu->player, 1.0s cast, single-target
    DryFin = 4031, // SoSanuwa->self, no cast, range 9+R cone
    WetFin = 4033, // UlSanuwa->self, no cast, range 9+R cone
    Shrug = 4038, // Helper->player, no cast, single-target
    BismarckHit4039 = 4039, // Boss->self, no cast, single-target
    BismarckHit4040 = 4040, // Boss->self, no cast, single-target
    BismarckHit4041 = 4041, // Boss->self, no cast, single-target
    HardsilverChain = 4042, // Dragonkiller->self, no cast, single-target
    FunnelCloudHit = 4765, // Helper->self, no cast, range 4 circle
    GeneratorHit = 4778, // MagitekFieldGenerator->self, no cast, single-target
    ThunderheadVisual = 4906, // Boss->self, 3.0s cast, single-target, visual
    CetaceanRage = 4918, // Boss->self, 6.0s cast, range 50 circle
    PrimalTears = 4924, // Helper->self, 3.0s cast, range 8 circle
    BreachBlast = 4925, // Boss->self, no cast, range 50 circle
    HowlingWing = 4928, // LanMaiiVundu->self, 2.5s cast, range 30 width 6 rect
    ExtremeWind = 4929, // VukMaiiVundu->location, 2.5s cast, range 5 circle
    BaleenBomb = 4932, // Helper->location, 3.5s cast, range 5 circle
    VacuumWave = 4933, // Helper->self, no cast, range 100 circle
    AtmosphericDisruption = 4934, // Helper->self, no cast
    Thunderhead = 4935, // Helper->location, 3.0s cast, range 5 circle
    LightningBolt = 4936, // Helper->location, 4.0s cast, range 4 circle
    BreachBlastRepeat = 5062, // Helper->self, no cast, range 50 circle
    AtmosphericDisruptionLand = 5064 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    VulnerabilityDown = 350, // none->SoSanuwa/UlSanuwa
    Whaleback = 719 // none->player
}

public enum TetherID : uint
{
    SanuwaLink = 35, // SoSanuwa->UlSanuwa
    DragonkillerA = 39, // Dragonkiller->Boss
    DragonkillerB = 40 // Dragonkiller->Boss
}

sealed class BaleenBomb(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BaleenBomb, 5f);
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 4f);
sealed class Thunderhead(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderhead, 5f);
sealed class PrimalTears(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PrimalTears, 8f);
sealed class HowlingWing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HowlingWing, new AOEShapeRect(30f, 3f));
sealed class ExtremeWind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExtremeWind, 5f);
sealed class CetaceanRage(BossModule module) : Components.RaidwideCast(module, (uint)AID.CetaceanRage);
sealed class PowerfulGust(BossModule module) : Components.SingleTargetCast(module, (uint)AID.PowerfulGust);
sealed class DryFin(BossModule module) : Components.Cleave(module, (uint)AID.DryFin, new AOEShapeCone(12.5f, 45f.Degrees()), [(uint)OID.SoSanuwa]);
sealed class WetFin(BossModule module) : Components.Cleave(module, (uint)AID.WetFin, new AOEShapeCone(12.5f, 45f.Degrees()), [(uint)OID.UlSanuwa]);

// the two Sanuwas buff each other while tethered, so their tanks need to drag them at least 15y apart
sealed class SanuwaSeparation(BossModule module) : BossComponent(module)
{
    private const float MinDistance = 15f;

    private Actor? Dry => T02Bismarck.FirstAlive(Module, (uint)OID.SoSanuwa);
    private Actor? Wet => T02Bismarck.FirstAlive(Module, (uint)OID.UlSanuwa);

    private Actor? OtherSanuwa(Actor tank, Actor? dry, Actor? wet)
    {
        if (dry == null || wet == null)
        {
            return null;
        }

        return dry.TargetID == tank.InstanceID ? wet : wet.TargetID == tank.InstanceID ? dry : null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var dry = Dry;
        var wet = Wet;
        if (OtherSanuwa(actor, dry, wet) != null && (dry!.Tether.ID == (uint)TetherID.SanuwaLink || dry.Position.InCircle(wet!.Position, MinDistance)))
        {
            hints.Add("Pull the Sanuwas apart!");
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var dry = Dry;
        if (dry != null && Wet != null)
        {
            hints.Add(dry.Tether.ID == (uint)TetherID.SanuwaLink ? "Sanuwas linked: they take less damage!" : "Keep the Sanuwas apart");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (OtherSanuwa(actor, Dry, Wet) is not Actor other)
        {
            return;
        }

        hints.AddForbiddenZone(new SDCircle(other.Position, MinDistance));
        if (hints.FindEnemy(other) is AIHints.Enemy e)
        {
            e.Priority = AIHints.Enemy.PriorityUndesirable;
            e.ShouldBeTanked = false;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (OtherSanuwa(pc, Dry, Wet) is Actor other)
        {
            Arena.ZoneCircleOutline(other.Position, MinDistance, Colors.Danger);
        }
    }
}

sealed class FunnelCloud(BossModule module) : Components.Voidzone(module, 4.5f, GetClouds)
{
    private static List<Actor> GetClouds(BossModule module) => module.Enemies((uint)OID.FunnelCloud);
}

// while the shell is up, everyone needs to stand on Bismarck's back
sealed class Whaleback(BossModule module) : BossComponent(module)
{
    private bool ShellUp => T02Bismarck.AnyTargetable(Module, (uint)OID.ChitinCarapace) || T02Bismarck.AnyTargetable(Module, (uint)OID.Corona);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Whaleback) == null && ShellUp)
        {
            hints.Add("Get on Bismarck's back!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Whaleback) == null && ShellUp)
        {
            hints.AddForbiddenZone(new SDInvertedRect(new WPos(1.5f, -4.5f), new WPos(8.5f, -4.5f), 2.5f));
        }
    }
}

// field generator and Dragonkiller cannons; each live cannon gets one gunner, assigned by proximity
sealed class Interactables(BossModule module) : BossComponent(module)
{
    private readonly Dictionary<ulong, ulong> _gunners = [];
    private readonly List<Actor> _cannons = [];
    private readonly List<Actor> _party = [];
    private readonly List<ulong> _stale = [];

    private List<Actor> Cannons()
    {
        _cannons.Clear();
        AddTargetable(_cannons, (uint)OID.DragonkillerNorth);
        AddTargetable(_cannons, (uint)OID.DragonkillerSouth);
        _cannons.Sort(static (a, b) => a.InstanceID.CompareTo(b.InstanceID));
        return _cannons;
    }

    private void AddTargetable(List<Actor> list, uint oid)
    {
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                list.Add(actors[i]);
            }
        }
    }

    private Actor? FirstTargetable(uint oid)
    {
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                return actors[i];
            }
        }
        return null;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (FirstTargetable((uint)OID.FieldGeneratorSwitch) != null)
        {
            hints.Add("Use the field generator!");
        }

        if (FirstTargetable((uint)OID.DragonkillerNorth) != null || FirstTargetable((uint)OID.DragonkillerSouth) != null)
        {
            hints.Add("Fire the Dragonkiller cannons!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        _party.Clear();
        var raid = Raid.WithoutSlot();
        for (var i = 0; i < raid.Length; ++i)
        {
            if (!raid[i].IsDead)
            {
                _party.Add(raid[i]);
            }
        }
        var cannons = Cannons();

        // forget assignments for cannons that are no longer usable
        _stale.Clear();
        foreach (var k in _gunners.Keys)
        {
            var found = false;
            for (var i = 0; i < cannons.Count; ++i)
            {
                if (cannons[i].InstanceID == k)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                _stale.Add(k);
            }
        }
        for (var i = 0; i < _stale.Count; ++i)
        {
            _gunners.Remove(_stale[i]);
        }

        if (cannons.Count != 0)
        {
            if (_party.Count <= 1)
            {
                // solo: take the nearest cannon
                Actor? nearest = null;
                var best = float.MaxValue;
                for (var i = 0; i < cannons.Count; ++i)
                {
                    var d = actor.DistanceToHitbox(cannons[i]);
                    if (d < best)
                    {
                        best = d;
                        nearest = cannons[i];
                    }
                }
                hints.InteractWithTarget = nearest;
                if (cannons.Count == 1)
                {
                    hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Sprint), actor, ActionQueue.Priority.High);
                }

                return;
            }

            for (var c = 0; c < cannons.Count; ++c)
            {
                var cannon = cannons[c];
                if (_gunners.TryGetValue(cannon.InstanceID, out var id) && PartyContains(id))
                {
                    continue;
                }

                Actor? gunner = null;
                var best = float.MaxValue;
                for (var i = 0; i < _party.Count; ++i)
                {
                    var p = _party[i];
                    if (_gunners.ContainsValue(p.InstanceID))
                    {
                        continue;
                    }

                    var d = cannon.DistanceToHitbox(p);
                    if (d < best)
                    {
                        best = d;
                        gunner = p;
                    }
                }
                if (gunner != null)
                {
                    _gunners[cannon.InstanceID] = gunner.InstanceID;
                }
            }
            for (var c = 0; c < cannons.Count; ++c)
            {
                var cannon = cannons[c];
                if (_gunners.TryGetValue(cannon.InstanceID, out var id) && id == actor.InstanceID)
                {
                    hints.InteractWithTarget = cannon;
                    hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Sprint), actor, ActionQueue.Priority.High);
                    break;
                }
            }
        }
        else if (_party.Count <= 1 && FirstTargetable((uint)OID.FieldGeneratorSwitch) is Actor generator)
        {
            hints.InteractWithTarget = generator;
        }
    }

    private bool PartyContains(ulong id)
    {
        for (var i = 0; i < _party.Count; ++i)
        {
            if (_party[i].InstanceID == id)
            {
                return true;
            }
        }
        return false;
    }
}

// the arena is the airship deck; while Bismarck is chained down its shell becomes walkable too
sealed class DeckArena(BossModule module) : BossComponent(module)
{
    public override void Update()
    {
        var shellUp = false;
        var chains = Module.Enemies((uint)OID.Dragonkiller);
        for (var i = 0; i < chains.Count; ++i)
        {
            if (chains[i].Tether.ID != 0)
            {
                shellUp = true;
                break;
            }
        }
        var bounds = shellUp ? T02Bismarck.ShellBounds : T02Bismarck.DeckBounds;
        if (!ReferenceEquals(Arena.Bounds, bounds))
        {
            Arena.Bounds = bounds;
            Arena.Center = bounds.Center;
        }
    }
}

sealed class BismarckAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.LanMaiiVundu, (uint)OID.VukMaiiVundu, (uint)OID.SoSanuwa, (uint)OID.UlSanuwa,
(uint)OID.VaporBubble, (uint)OID.ChitinCarapace, (uint)OID.Corona], 1);

sealed class T02BismarckStates : StateMachineBuilder
{
    public T02BismarckStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DeckArena>()
            .ActivateOnEnter<BaleenBomb>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<Thunderhead>()
            .ActivateOnEnter<PrimalTears>()
            .ActivateOnEnter<HowlingWing>()
            .ActivateOnEnter<ExtremeWind>()
            .ActivateOnEnter<CetaceanRage>()
            .ActivateOnEnter<PowerfulGust>()
            .ActivateOnEnter<DryFin>()
            .ActivateOnEnter<WetFin>()
            .ActivateOnEnter<SanuwaSeparation>()
            .ActivateOnEnter<FunnelCloud>()
            .ActivateOnEnter<Interactables>()
            .ActivateOnEnter<Whaleback>()
            .ActivateOnEnter<BismarckAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 88, NameID = 3649)]
public sealed class T02Bismarck(WorldState ws, Actor primary) : BossModule(ws, primary, DeckBounds.Center, DeckBounds)
{
    private static readonly WPos[] _deck = [
        new(-17.5f, -18f), new(-12.5f, -18f), new(-11.5f, -14.5f), new(-10f, -13.5f), new(-8f, -12.5f), new(-4.5f, -11.5f), new(-4f, -7.5f), new(-3.5f, -6f),
        new(-0.5f, -3.5f), new(-0.5f, -1.5f), new(-2.5f, 0f), new(-3.5f, 1.5f), new(-1f, 4.5f), new(0f, 6.5f), new(-2f, 10f), new(-8f, 12f),
        new(-10f, 14f), new(-11.5f, 14.5f), new(-11.5f, 18.5f), new(-17f, 19.5f), new(-19f, 18f), new(-22f, 16f), new(-24f, 13.5f), new(-26.5f, 11f),
        new(-27f, 7.5f), new(-28f, 5f), new(-28f, 1.5f), new(-26.5f, 0f), new(-26.5f, -7f), new(-25.5f, -11.5f), new(-21f, -12.5f), new(-20.5f, -14.5f),
        new(-19f, -15.5f)];
    private static readonly WPos[] _shell = [new(-6f, -10.5f), new(9.5f, -10.5f), new(9.5f, 1.5f), new(-6f, 1.5f)];

    public static readonly ArenaBoundsCustom DeckBounds = new([new PolygonCustom(_deck)]);
    public static readonly ArenaBoundsCustom ShellBounds = new([new PolygonCustom(_deck), new PolygonCustom(_shell)]);

    public static Actor? FirstAlive(BossModule module, uint oid)
    {
        var actors = module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (!actors[i].IsDead)
            {
                return actors[i];
            }
        }
        return null;
    }

    public static bool AnyTargetable(BossModule module, uint oid)
    {
        var actors = module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    protected override bool CheckPull()
    {
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].InCombat)
            {
                return true;
            }
        }
        return false;
    }
}

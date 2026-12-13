namespace BossMod.RealmReborn.Alliance.A35Atomos;

public enum OID : uint
{
    Boss = 0xDA4, // R4.000, x3, howling/moaning/roaring Atomos
    AtomosPrime = 0xE6E, // R1.000
    Helper = 0x1B2, // R0.500
    SacrificedSoldier = 0xDA5, // R3.000
    MoonringBlade = 0xBD8, // R1.000
    UpperPad1 = 0x1E9738, // R=2.000
    UpperPad2 = 0x1E9739, // R=2.000
    UpperPad3 = 0x1E973A, // R=2.000
    UpperPad4 = 0x1E973B, // R=2.000
    UpperPad5 = 0x1E973C, // R=2.000
    UpperPad6 = 0x1E973D, // R=2.000
    UpperPad7 = 0x1E973E, // R=2.000
    UpperPad8 = 0x1E973F, // R=2.000
    UpperPad9 = 0x1E9740, // R=2.000
    UpperPad10 = 0x1E9741, // R=2.000
    UpperPad11 = 0x1E9742, // R=2.000
    UpperPad12 = 0x1E9743 // R=2.000
}

public enum AID : uint
{
    AutoAttack = 870, // SacrificedSoldier->player, no cast, single-target
    AetherialDistribution = 3419, // AtomosPrime->Boss, no cast, single-target
    BlackHole = 3414, // Boss->self, no cast, range 15+R cone
    WhiteHole = 3415, // Boss->self, 6.0s cast, range 15+R 120-degree cone
    JumpPadVisual = 3438, // Helper->self, no cast
    Shockwave = 3416, // Boss->self, 4.0s cast, range 19 circle
    HuntersMoon = 2345, // SacrificedSoldier->Helper, no cast, single-target
    Aura = 3081, // Helper->location, no cast, range 8 circle
    HuntersMoonResolve = 3418, // Helper->MoonringBlade, no cast, range 5 circle
    AstralPunch = 2346 // SacrificedSoldier->self, no cast, range 8+R 90-degree cone
}

static class Platforms
{
    // since some people might not have gone to the right platform, establish the right one by proximity to atomos
    public static Actor? OurAtomos(BossModule module, Actor actor)
    {
        Actor? best = null;
        var bestDistSq = float.MaxValue;
        foreach (var b in module.Enemies((uint)OID.Boss))
        {
            if (b.IsDeadOrDestroyed)
            {
                continue;
            }

            var distSq = (b.Position - actor.Position).LengthSq();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = b;
            }
        }
        return best;
    }

    public static bool OnAtomosPlatform(BossModule module, Actor actor, WPos pos)
        => OurAtomos(module, actor) is Actor mine && pos.InCircle(mine.Position, A35Atomos.PlatformRadius + 2f);

    // players knocked off the platform land on the lower ring
    public static bool OnRing(Actor actor) => actor.PosRot.Y < A35Atomos.HeightThreshold;
}

// only the white hole on the player's own platform matters to them
sealed class WhiteHole(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteHole, new AOEShapeCone(19f, 60f.Degrees()))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Platforms.OnRing(actor))
        {
            return;
        }

        foreach (var c in Casters)
        {
            if (Platforms.OnAtomosPlatform(Module, actor, c.Origin))
            {
                hints.AddForbiddenZone(Shape, c.Origin, c.Rotation, c.Activation);
            }
        }
    }
}

sealed class Shockwave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Shockwave, 19f, shape: new AOEShapeCircle(19f))
{
    // anything that isn't on one of the platforms means falling down to the ring
    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        foreach (var b in Module.Enemies((uint)OID.Boss))
        {
            if (pos.InCircle(b.Position, A35Atomos.PlatformRadius))
            {
                return false;
            }
        }
        return true;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Platforms.OnRing(actor))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class ShockwaveHint(BossModule module) : Components.CastHint(module, (uint)AID.Shockwave, "Knockback - stay under boss!");

sealed class BlackHole(BossModule module) : Components.Cleave(module, (uint)AID.BlackHole, new AOEShapeCone(19f, 45f.Degrees()), activeWhileCasting: false)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Platforms.OnRing(actor))
        {
            return;
        }

        foreach (var (origin, target, angle) in OriginsAndTargets())
        {
            if (actor != target && Platforms.OnAtomosPlatform(Module, actor, origin.Position))
            {
                hints.AddForbiddenZone(Shape, origin.Position, angle, NextExpected);
            }
        }
    }
}

sealed class AstralPunch(BossModule module) : Components.Cleave(module, (uint)AID.AstralPunch, new AOEShapeCone(11f, 45f.Degrees()), [(uint)OID.SacrificedSoldier]);

sealed class SacrificedSoldier(BossModule module) : Components.Adds(module, (uint)OID.SacrificedSoldier, 1)
{
    // only prioritise soldiers on the player's own platform
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = hints.PotentialTargets[i];
            if (t.Actor.OID == (uint)OID.SacrificedSoldier && Platforms.OnAtomosPlatform(Module, actor, t.Actor.Position))
            {
                t.Priority = 1;
            }
        }
    }
}

// upper pads: EANM 0x00800100 = glowing, 0x00040008 = off
// lower pads: mid-angles between uppers at RingOuterRadius from Atomos
sealed class JumpPads(BossModule module) : BossComponent(module)
{
    private readonly HashSet<ulong> _glowingUpper = [];
    private readonly List<WPos> _lowerPads = [];
    private readonly List<Actor> _upperPads = [];

    public static bool IsUpperPad(uint oid) => oid is >= (uint)OID.UpperPad1 and <= (uint)OID.UpperPad12;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (!IsUpperPad(actor.OID))
        {
            return;
        }

        if (state == 0x00800100u)
        {
            _glowingUpper.Add(actor.InstanceID);
        }
        else if (state == 0x00040008u)
        {
            _glowingUpper.Remove(actor.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _glowingUpper.Remove(actor.InstanceID);

    // note: returns a shared buffer, which is overwritten by the next call
    private List<Actor> UpperPads()
    {
        _upperPads.Clear();
        for (var oid = (uint)OID.UpperPad1; oid <= (uint)OID.UpperPad12; ++oid)
        {
            _upperPads.AddRange(Module.Enemies(oid));
        }

        return _upperPads;
    }

    // note: returns a shared buffer, which is overwritten by the next call
    private List<WPos> LowerPadsNear(Actor atomos)
    {
        _lowerPads.Clear();
        foreach (var pad in UpperPads())
        {
            if (pad.Position.InCircle(atomos.Position, 16f))
            {
                _lowerPads.Add(atomos.Position + (pad.Position - atomos.Position).Normalized().Rotate(45f.Degrees()) * A35Atomos.RingOuterRadius);
            }
        }
        return _lowerPads;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Platforms.OurAtomos(Module, actor) is not Actor mine)
        {
            return;
        }

        if (Platforms.OnRing(actor))
        {
            // clear everything when on the ring since the only thing that matters is getting to a jump pad
            hints.ForbiddenZones.Clear();
            hints.GoalZones.Clear();
            foreach (var pad in LowerPadsNear(mine))
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(pad, A35Atomos.JumpPadGoalRadius, 5f));
            }
        }
        else
        {
            hints.AddForbiddenZone(new SDInvertedCircle(mine.Position, A35Atomos.PlatformRadius));
            foreach (var a in UpperPads())
            {
                if (_glowingUpper.Contains(a.InstanceID) && a.Position.InCircle(mine.Position, 16f))
                {
                    hints.GoalZones.Add(AIHints.GoalSingleTarget(a.Position, A35Atomos.JumpPadGoalRadius, 5f));
                }
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Platforms.OnRing(pc))
        {
            foreach (var atomos in Module.Enemies((uint)OID.Boss))
            {
                if (atomos.IsDeadOrDestroyed)
                {
                    continue;
                }

                var safe = Platforms.OnAtomosPlatform(Module, pc, atomos.Position);
                foreach (var pad in LowerPadsNear(atomos))
                {
                    Arena.ZoneCircleOutline(pad, A35Atomos.JumpPadGoalRadius, safe ? Colors.Safe : Colors.Danger);
                }
            }
        }
        else
        {
            foreach (var a in UpperPads())
            {
                if (_glowingUpper.Contains(a.InstanceID))
                {
                    Arena.ZoneCircleOutline(a.Position, A35Atomos.JumpPadGoalRadius, Platforms.OnAtomosPlatform(Module, pc, a.Position) ? Colors.Safe : Colors.Danger);
                }
            }
        }
    }
}

sealed class A35AtomosStates : StateMachineBuilder
{
    public A35AtomosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WhiteHole>()
            .ActivateOnEnter<Shockwave>()
            .ActivateOnEnter<ShockwaveHint>()
            .ActivateOnEnter<BlackHole>()
            .ActivateOnEnter<SacrificedSoldier>()
            .ActivateOnEnter<AstralPunch>()
            .ActivateOnEnter<JumpPads>()
            .Raw.Update = () =>
            {
                foreach (var b in module.Enemies((uint)OID.Boss))
                {
                    if (!b.IsDeadOrDestroyed)
                    {
                        return false;
                    }
                }
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3380)]
public sealed class A35Atomos(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public const float PlatformRadius = 18f;
    public const float RingOuterRadius = 26f;
    public const float JumpPadRadius = 3.6f;
    public const float JumpPadGoalRadius = 2.6f;
    public const float HeightThreshold = 93f;

    private static readonly WPos arenaCenter = new(default, 31f);
    private static readonly WDir[] platformOffsets = [new(-31f, 18f), new(default, -36f), new(31f, 18f)];
    private static readonly Angle[] lowerPadBases = [30f.Degrees(), default, -30f.Degrees()];
    private static readonly ArenaBoundsCustom arena = BuildArena();

    // three platforms, each surrounded by the lower ring with four jump pads on its outer edge
    private static ArenaBoundsCustom BuildArena()
    {
        var shapes = new List<Shape>(15);
        for (var i = 0; i < platformOffsets.Length; ++i)
        {
            var c = arenaCenter + platformOffsets[i];
            shapes.Add(new Polygon(c, RingOuterRadius, 96));
            for (var j = 0; j < 4; ++j)
            {
                shapes.Add(new Polygon(c + RingOuterRadius * (lowerPadBases[i] + j * 90f.Degrees()).ToDirection(), JumpPadRadius, 32));
            }
        }
        return new([.. shapes]);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(Enemies((uint)OID.Boss));
    }
}

namespace BossMod.RealmReborn.Alliance.A12Atomos;

public enum OID : uint
{
    Boss = 0x963, // R4.000, x3
    Dira = 0x966, // R2.000, x0-2 (spawn during fight)
    Valefor = 0x964, // R5.000, x0-2 (spawn during fight)
    GreaterDemon = 0x965, // R2.000, x0-2 (spawn during fight)

    RingA = 0x1E8F7D, // R=2.000
    RingB = 0x1E8F7E, // R=2.000
    RingC = 0x1E8F7F, // R=2.000

    PlatformA = 0x1E8F80, // R=2.000
    PlatformB = 0x1E8F81, // R=2.000
    PlatformC = 0x1E8F82 // R=2.000
}

public enum AID : uint
{
    AutoAttack = 1461, // GreaterDemon/Valefor/Dira->player, no cast, single-target
    DarkOrb = 911, // GreaterDemon->player, no cast, single-target
    Condemnation = 1770, // GreaterDemon->self, no cast, range 6+R 90-degree cone
    RottenBreath = 1790, // Valefor->self, 1.0s cast, range 6+R 120-degree cone
    TheLook = 1791, // Valefor->self, no cast, range 6+R 120?-degree cone
    VoidFireII = 1829, // Dira->location, 3.0s cast, range 5 circle
    SweetSteel = 1831, // Dira->self, no cast, range 6+R ?-degree cone
    DarkMist = 1833, // Dira->self, 4.0s cast, range 8+R circle
    TailDrive = 1844 // Valefor->self, 2.5s cast, range 8+R 90-degree cone
}

sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Dira, (uint)OID.Valefor, (uint)OID.GreaterDemon]);
sealed class VoidFireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidFireII, 5f);
sealed class DarkMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkMist, 10f);
sealed class RottenBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RottenBreath, new AOEShapeCone(11f, 60f.Degrees()));
sealed class TailDrive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailDrive, new AOEShapeCone(13f, 45f.Degrees()));
sealed class SweetSteel(BossModule module) : Components.Cleave(module, (uint)AID.SweetSteel, new AOEShapeCone(8f, 45f.Degrees()), [(uint)OID.Dira]);
sealed class TheLook(BossModule module) : Components.Cleave(module, (uint)AID.TheLook, new AOEShapeCone(11f, 60f.Degrees()), [(uint)OID.Valefor]);
sealed class Condemnation(BossModule module) : Components.Cleave(module, (uint)AID.Condemnation, new AOEShapeCone(8f, 45f.Degrees()), [(uint)OID.GreaterDemon]);

// each platform's atomos is only vulnerable while its ring is lowered, and adds can only be hit from their own platform
sealed class Ring(BossModule module) : Components.GenericInvincible(module)
{
    private BitMask _vulnerable;
    private readonly List<Actor> _forbidden = [];
    private static readonly uint[] _adds = [(uint)OID.Dira, (uint)OID.Valefor, (uint)OID.GreaterDemon];

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor)
    {
        _forbidden.Clear();
        var platform = A12Atomos.GetPlatform(actor);
        for (var i = 0; i < _adds.Length; ++i)
        {
            foreach (var e in Module.Enemies(_adds[i]))
            {
                if (platform != A12Atomos.GetPlatform(e))
                {
                    _forbidden.Add(e);
                }
            }
        }
        var m = (A12Atomos)Module;
        for (var i = 0; i < 3; ++i)
        {
            if (m.Atomos[i] is Actor a && (platform != i || !_vulnerable[i]))
            {
                _forbidden.Add(a);
            }
        }
        return CollectionsMarshal.AsSpan(_forbidden);
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        var id = actor.OID switch
        {
            (uint)OID.RingA => 0,
            (uint)OID.RingB => 1,
            (uint)OID.RingC => 2,
            _ => -1
        };
        if (id >= 0)
        {
            if (state == 0x10042200u)
            {
                _vulnerable.Clear(id);
            }
            else if (state == 0x04400880u)
            {
                _vulnerable.Set(id);
            }
        }
    }
}

// four players have to stand on their platform's pad to lower the ring
sealed class Pad(BossModule module) : BossComponent(module)
{
    private readonly Actor?[] _pads = new Actor?[3];
    private BitMask _activePads;

    public override void Update()
    {
        if (_pads[0] == null)
        {
            _pads[0] = First((uint)OID.PlatformA);
            _pads[1] = First((uint)OID.PlatformB);
            _pads[2] = First((uint)OID.PlatformC);
        }
    }

    private Actor? First(uint oid)
    {
        var e = Module.Enemies(oid);
        return e.Count != 0 ? e[0] : null;
    }

    // pad activate = 00400080, pad deactivate = 00040200
    public override void OnActorEAnim(Actor actor, uint state)
    {
        var ix = (int)actor.OID - (int)OID.PlatformA;
        if (ix is < 0 or > 2)
        {
            return;
        }

        if (state == 0x00400080u)
        {
            _activePads.Set(ix);
        }
        else if (state == 0x00040200u)
        {
            _activePads.Clear(ix);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var myPlatform = A12Atomos.GetPlatform(pc);
        for (var i = 0; i < 3; ++i)
        {
            if (_pads[i] is not Actor pad)
            {
                continue;
            }

            var color = PadBoss(i)?.IsDeadOrDestroyed == true ? Colors.Border : _activePads[i] ? Colors.Safe : Colors.Danger;
            Arena.ZoneCircleOutline(pad.Position, 4f, color, i == myPlatform ? 2f : 1f);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var platform = A12Atomos.GetPlatform(actor);
        if (_pads[platform] is not Actor myPad || PadBoss(platform)?.IsDeadOrDestroyed == true)
        {
            return;
        }

        if (Raid.WithoutSlot().CountInRadius(myPad.Position, 4f) < 4)
        {
            hints.Add("Stand on pad!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var platform = A12Atomos.GetPlatform(actor);
        if (_pads[platform] is not Actor myPad || PadBoss(platform)?.IsDeadOrDestroyed == true)
        {
            return;
        }

        var others = Raid.WithoutSlot().CountInRadius(myPad.Position, 4f) - (actor.Position.InCircle(myPad.Position, 4f) ? 1 : 0);
        if (others < 4)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(myPad.Position, 4f), DateTime.MaxValue);
        }
    }

    // the pad on one platform lowers the ring of the next one
    private Actor? PadBoss(int platform) => ((A12Atomos)Module).Atomos[(platform + 1) % 3];
}

sealed class A12AtomosStates : StateMachineBuilder
{
    public A12AtomosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<Ring>()
            .ActivateOnEnter<Pad>()
            .ActivateOnEnter<VoidFireII>()
            .ActivateOnEnter<DarkMist>()
            .ActivateOnEnter<RottenBreath>()
            .ActivateOnEnter<TailDrive>()
            .ActivateOnEnter<SweetSteel>()
            .ActivateOnEnter<TheLook>()
            .ActivateOnEnter<Condemnation>()
            .Raw.Update = () =>
            {
                var bosses = module.Enemies((uint)OID.Boss);
                for (var i = 0; i < bosses.Count; ++i)
                {
                    if (!bosses[i].IsDead)
                    {
                        return false;
                    }
                }
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 1872)]
public sealed class A12Atomos(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos center = new(232.5f, 280f);
    private static readonly ArenaBoundsCustom arena = BuildArena();

    // three platforms, each with four small notches cut into the long edges
    private static ArenaBoundsCustom BuildArena()
    {
        WDir[] notch = [new(-5.2f, default), new(-2.5f, 2.6f), new(2.5f, 2.6f), new(5.2f, default)];
        WDir[] notchOffsets = [new(-18.8f, -12.8f), new(6.16f, -12.8f)];
        var platforms = new Shape[3];
        var cutouts = new List<Shape>(12);
        for (var p = 0; p < 3; ++p)
        {
            var pc = center + new WDir(default, (p - 1) * 35.2f);
            platforms[p] = new Rectangle(pc, 37.65f, 12.3f);
            for (var o = 0; o < 2; ++o)
            {
                for (var mirror = 0; mirror < 2; ++mirror)
                {
                    var verts = new WPos[4];
                    for (var v = 0; v < 4; ++v)
                    {
                        var d = notch[v] + notchOffsets[o];
                        verts[v] = pc + (mirror == 0 ? d : new WDir(d.X, -d.Z));
                    }
                    cutouts.Add(new PolygonCustom(verts));
                }
            }
        }
        return new(platforms, [.. cutouts]);
    }

    public static int GetPlatform(Actor a)
    {
        var zdist = a.Position.Z - 280f;
        return MathF.Abs(zdist) < 15f ? 1 : zdist < 0f ? 0 : 2;
    }

    public readonly Actor?[] Atomos = new Actor?[3];
    private static readonly WPos[] _atomosSpots = [new(253f, 244f), new(253f, 279f), new(253f, 315f)];

    protected override void UpdateModule()
    {
        var bosses = Enemies((uint)OID.Boss);
        for (var i = 0; i < 3; ++i)
        {
            if (Atomos[i] != null)
            {
                continue;
            }

            for (var j = 0; j < bosses.Count; ++j)
            {
                if (bosses[j].Position.InCircle(_atomosSpots[i], 5f))
                {
                    Atomos[i] = bosses[j];
                    break;
                }
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(Enemies((uint)OID.Boss));
    }
}

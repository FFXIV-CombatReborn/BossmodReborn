namespace BossMod.Stormblood.Raid.O11NOmega;

public enum OID : uint
{
    Boss = 0x2477, // R6.750
    Helper = 0x233C, // R0.500
    RocketPunch = 0x2597, // R2.500
    RocketPunchBig = 0x2596, // R8.000
    LevelChecker = 0x2479, // R3.990
    ConductiveFocus = 0x25A6, // R2.490
    LoopSpot = 0x1EAA09, // R0.500
    BurnPuddle = 0x1E8D9B, // R0.500
}

public enum AID : uint
{
    OmegaJammer = 12911, // duty action
    AutoAttack = 872, // Boss->player, no cast, single-target
    AtomicRay = 12934, // Boss->self, 4.0s cast, range 80 circle
    MustardBomb = 12935, // Boss->player, 5.0s cast, range 5 circle
    StarboardWaveCannon = 12929, // Boss->self, 5.0s cast, range 60+R 210-degree cone
    StarboardWaveCannon2 = 12930, // Boss->self, 3.0s cast, range 60+R 210-degree cone
    LarboardWaveCannon = 12931, // Boss->self, 5.0s cast, range 60+R 210-degree cone
    LarboardWaveCannon2 = 12932, // Boss->self, 3.0s cast, range 60+R 210-degree cone
    BallisticMissile = 12926, // Boss->self, no cast, single-target
    BallisticImpact = 12927, // Helper->player, no cast, range 6 circle
    FlameThrower = 12925, // Helper->self, 4.0s cast, range 60+R 30-degree cone
    FlameThrowerVisual = 12924, // Boss->self, 4.0s cast, single-target
    PeripheralSynthesis = 12912, // Boss->self, 3.0s cast, single-target
    RushSmall = 13830, // Helper->self, no cast, range 8 width 5 rect
    ProgramLoop = 12915, // Boss->self, 4.0s cast, single-target
    Executable = 13736, // LevelChecker->self, 5.0s cast, single-target
    CriticalStorageViolation = 12921, // Helper->self, no cast, range 80 circle
    StorageViolation = 12920, // Helper->self, no cast, range 3 circle
    Reset = 13738, // LevelChecker->self, 3.0s cast, range 12 circle
    Reformat = 13737, // LevelChecker->self, 3.0s cast, range 10-20 donut
    DeltaAttack = 12923, // Boss->self, 30.0s cast, range 100+R width 100 rect
    ForceQuit = 12922, // LevelChecker->self, 24.0s cast, range 80 circle
    Rush = 13724, // RocketPunchBig->self, 7.0s cast, range 49+R width 15 rect
    ElectricSlide = 12933, // Boss->player, 5.0s cast, range 6 circle
    Blaster = 12928, // Boss->player, no cast, range 15 circle
}

public enum IconID : uint
{
    BallisticMissile = 101, // player
    Stack = 62, // player
}

public enum TetherID : uint
{
    Blaster = 84, // Boss->player
}

sealed class AtomicRay(BossModule module) : Components.RaidwideCast(module, (uint)AID.AtomicRay);
sealed class MustardBomb(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.MustardBomb, 5);
sealed class WaveCannon(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.StarboardWaveCannon, (uint)AID.StarboardWaveCannon2, (uint)AID.LarboardWaveCannon, (uint)AID.LarboardWaveCannon2], new AOEShapeCone(66.75f, 105.Degrees()));
sealed class FlameThrower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlameThrower, new AOEShapeCone(60.5f, 15.Degrees()));
sealed class RocketPunchRush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rush, new AOEShapeRect(57, 7.5f));
sealed class Reset(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Reset, 12);
sealed class Reformat(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Reformat, new AOEShapeDonut(10, 20));
sealed class ForceQuit(BossModule module) : Components.RaidwideCast(module, (uint)AID.ForceQuit);
sealed class DeltaAttack(BossModule module) : Components.RaidwideCast(module, (uint)AID.DeltaAttack);
sealed class ElectricSlide(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.ElectricSlide, 6);
sealed class Blaster(BossModule module) : Components.TankbusterTether(module, (uint)AID.Blaster, (uint)TetherID.Blaster, 15, 8.1f);

sealed class BallisticImpact(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(6), (uint)IconID.BallisticMissile, (uint)AID.BallisticImpact, 8.1f, true)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (ActiveBaitsOn(actor).Count != 0 && (actor.Position - Arena.Center).LengthSq() < 16 * 16)
        {
            hints.Add("Drop fire at the edge!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var baits = ActiveBaitsOn(actor);
        for (var i = 0; i < baits.Count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 16f), baits[i].Activation);
        }
    }
}

sealed class BallisticPuddle(BossModule module) : Components.Voidzone(module, 6, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.BurnPuddle);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class RocketPunch(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(2.5f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var punches = Module.Enemies((uint)OID.RocketPunch);
        var now = WorldState.CurrentTime;
        for (var i = 0; i < punches.Count; ++i)
        {
            if (!punches[i].IsDead)
            {
                _aoes.Add(new(Shape, punches[i].Position, default, now));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }
}

sealed class ElectricFloor(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Inner = new(4f);
    private static readonly AOEShapeDonut Outer = new(18f, 30f);
    private bool _active;
    private bool _seenChecker;
    private readonly AOEInstance[] _aoes = new AOEInstance[2];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (!_active)
        {
            return [];
        }

        var pos = O11NOmega.FirstAlive(Module, (uint)OID.LevelChecker)?.Position ?? Arena.Center;
        var now = WorldState.CurrentTime;
        _aoes[0] = new(Inner, pos, default, now);
        _aoes[1] = new(Outer, pos, default, now);
        return _aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ProgramLoop)
        {
            _active = true;
            _seenChecker = false;
        }
    }

    public override void Update()
    {
        if (!_active)
        {
            return;
        }

        if (O11NOmega.FirstAlive(Module, (uint)OID.LevelChecker) != null)
        {
            _seenChecker = true;
        }
        else if (_seenChecker)
        {
            _active = false;
        }
    }
}

sealed class Loop(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.LoopSpot)
        {
            Towers.Add(new(actor.Position, 3, activation: WorldState.FutureTime(8)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.StorageViolation or (uint)AID.CriticalStorageViolation)
        {
            Towers.Clear();
        }
    }

    public override void Update()
    {
        var max = Towers.Count > 4 ? 1 : 2;
        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < towers.Length; ++i)
        {
            towers[i].MaxSoakers = max;
        }

        // the level checker's Reset/Reformat take priority over soaking
        var enable = true;
        var checkers = Module.Enemies((uint)OID.LevelChecker);
        for (var i = 0; i < checkers.Count; ++i)
        {
            if (checkers[i].CastInfo?.Action.ID is (uint)AID.Reset or (uint)AID.Reformat)
            {
                enable = false;
                break;
            }
        }
        EnableHints = enable;
    }
}

sealed class OmegaJammer(BossModule module) : BossComponent(module)
{
    private int _induction = -1; // director 80037577

    public override void OnEventDirectorUpdate(uint updateID, uint param1, uint param2, uint param3, uint param4)
    {
        if (updateID == 0x8000000C && param1 == 0x1B)
        {
            _induction = param2 == uint.MaxValue ? 10000 : (int)param2;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Focus() != null)
        {
            hints.Add($"Jammer the focus!");
        }
        else if (Punch(actor) != null)
        {
            hints.Add("Jammer the fists!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var target = Focus() ?? Punch(actor);
        if (target == null)
        {
            return;
        }

        var reach = 20 + actor.HitboxRadius + target.HitboxRadius;
        if (hints.FindEnemy(target) is AIHints.Enemy enemy)
        {
            enemy.ShouldBeTargeted = true;
        }

        hints.AddForbiddenZone(new SDInvertedCircle(target.Position, reach - 1), WorldState.CurrentTime);
        if ((actor.Position - target.Position).LengthSq() <= reach * reach)
        {
            var jammer = ActionID.MakeSpell(AID.OmegaJammer);
            var duty = WorldState.Client.DutyActions;
            for (var i = 0; i < duty.Length; ++i)
            {
                if (duty[i].Action.ID == jammer.ID)
                {
                    jammer = duty[i].Action;
                    break;
                }
            }
            hints.ActionsToExecute.Push(jammer, target, ActionQueue.Priority.VeryHigh, forced: true);
        }
    }

    private Actor? Focus() => _induction >= 10000 ? null : O11NOmega.FirstAlive(Module, (uint)OID.ConductiveFocus);

    private Actor? Punch(Actor actor)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        var punches = Module.Enemies((uint)OID.RocketPunch);
        for (var i = 0; i < punches.Count; ++i)
        {
            var p = punches[i];
            if (p.IsDead)
            {
                continue;
            }

            var d = (p.Position - actor.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }
}

sealed class O11NOmegaStates : StateMachineBuilder
{
    public O11NOmegaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AtomicRay>()
            .ActivateOnEnter<MustardBomb>()
            .ActivateOnEnter<WaveCannon>()
            .ActivateOnEnter<BallisticImpact>()
            .ActivateOnEnter<BallisticPuddle>()
            .ActivateOnEnter<FlameThrower>()
            .ActivateOnEnter<RocketPunch>()
            .ActivateOnEnter<RocketPunchRush>()
            .ActivateOnEnter<ElectricFloor>()
            .ActivateOnEnter<Loop>()
            .ActivateOnEnter<Reset>()
            .ActivateOnEnter<Reformat>()
            .ActivateOnEnter<ForceQuit>()
            .ActivateOnEnter<DeltaAttack>()
            .ActivateOnEnter<ElectricSlide>()
            .ActivateOnEnter<Blaster>()
            .ActivateOnEnter<OmegaJammer>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 589, NameID = 7695)]
public sealed class O11NOmega(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(20f))
{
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
}

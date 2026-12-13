namespace BossMod.Stormblood.Trial.T06Rathalos;

public enum OID : uint
{
    Boss = 0x2129, // R5.460, x?
    Helper = 0x18D6, // R0.500, x?, mixed types
    WyvernsTail = 0x23C0, // R3.900, x?, Part type
    SteppeSheep = 0x212B, // R0.700, x?
    SteppeYamaa = 0x212C, // R1.920, x?
    SteppeYamaa1 = 0x212D, // R1.920, x?
    SteppeCoeurl = 0x212E, // R3.150, x?
    Garula = 0x212A, // R4.000, x?
    Fireball = 0x1E9927 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    Roar = 11460, // Boss->self, no cast, range 50+R circle
    MangleVisual = 10346, // Boss->self, 2.5s cast, range 10 120-degree cone
    Mangle = 11449, // Helper->self, no cast, range 10 120-degree cone
    TailSmash = 10347, // Helper->self, no cast, range 11 ?-degree cone
    RushVisual1 = 10349, // Boss->location, 2.0s cast, width 9 rect charge
    Rush1 = 11452, // Helper->location, no cast, width 9 rect charge
    TailSwingVisual = 10348, // Boss->self, no cast, range 11 180-degree cone
    TailSwing = 11451, // Helper->self, no cast, range 11 180-degree cone
    Roar2 = 10356, // Boss->self, no cast, range 50+R circle
    KingOfTheSkiesVisual = 10357, // Boss->location, no cast, range 50 circle
    KingOfTheSkies = 11546, // Helper->location, no cast, range 50 circle
    SweepingFlamesVisual = 10361, // Boss->self, no cast, range 11 120-degree cone
    SweepingFlames = 11457, // Helper->self, no cast, range 11 120-degree cone
    Mangle2Visual = 10362, // Boss->self, 1.0s cast, range 9 90-degree cone
    Mangle2 = 11458, // Helper->self, no cast, range 9 90-degree cone
    RushVisual2 = 10360, // Boss->location, 1.5s cast, width 10 rect charge
    Rush2 = 11456, // Helper->location, no cast, width 9 rect charge
    FireballBossFirst = 10358, // Boss->player, 5.0s cast, range 5 circle
    FireballFirst = 11450, // Helper->player, no cast, range 5 circle
    FireBreath = 10350, // Boss->player, 5.0s cast, single-target
    FireBreathAOE = 11453, // Helper->location, no cast, range 5 circle
    FlamingRecoilVisual1 = 10352, // Boss->location, 2.0s cast, range 8 circle
    FlamingRecoilVisual2 = 10354, // Boss->location, 2.0s cast, range 8 circle
    FlamingRecoil1 = 11454, // Helper->location, no cast, range 8 circle
    FlamingRecoil2 = 11455, // Helper->location, no cast, range 8 circle
    VeniVidiVici = 21847, // Boss->location, no cast, width 10 rect charge

    GarulaRush = 10367, // Garula->Boss, 2.0s cast, width 8 rect charge, stuns boss
    CoeurlAuto = 870, // SteppeCoeurl->player/Boss, no cast, single-target
    MobAutos = 872, // SteppeSheep/SteppeYamaa/SteppeYamaa1/Garula->player/Boss, no cast, single-target
    Lullaby = 10363, // SteppeSheep->self, 3.0s cast, range 3+R circle
    Lanolin = 10351, // SteppeYamaa1->self, 2.5s cast, single-target
    HeadButt = 10364, // SteppeYamaa->location, 2.5s cast, range 3+R width 3 rect
    WideBlaster = 10365, // SteppeCoeurl->self, 5.5s cast, range 31 120-degree cone
    Heave = 10366 // Garula->self, no cast, range 9+R 120-degree cone
}

public enum SID : uint
{
    Burns = 267, // Helper->player, extra=0x0
    Poison = 559, // Helper->player, extra=0x0
    Scalebound = 1495 // none->player, extra=0x0
}

sealed class Mangle(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone coneFront = new(10f, 60f.Degrees()), coneBack = new(11f, 45f.Degrees());
    private readonly List<AOEInstance> _aoes = [];
    private Actor? _caster;
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_caster == null)
        {
            return [];
        }
        _aoes.Clear();
        _aoes.Add(new(coneFront, _caster.Position, _caster.Rotation, _activation));
        _aoes.Add(new(coneBack, _caster.Position, _caster.Rotation + 180f.Degrees(), _activation.AddSeconds(0.3d)));
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void Update()
    {
        if (_caster != null && WorldState.CurrentTime > _activation.AddSeconds(1.5d))
        {
            _caster = null;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MangleVisual)
        {
            _caster = caster;
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.TailSmash)
        {
            _caster = null;
        }
    }
}

sealed class FireBreath(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FireBreath, 5f);

sealed class FlamingRecoil(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FlamingRecoilVisual1 or (uint)AID.FlamingRecoilVisual2)
        {
            _aoe = [new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell, 0.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FlamingRecoil1 or (uint)AID.FlamingRecoil2)
        {
            _aoe = [];
        }
    }
}
sealed class HeadButt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeadButt, new AOEShapeRect(4.92f, 1.5f));
sealed class WideBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WideBlaster, new AOEShapeCone(31f, 60f.Degrees()));
sealed class Heave(BossModule module) : Components.Cleave(module, (uint)AID.Heave, new AOEShapeCone(13f, 60f.Degrees()), [(uint)OID.Garula]);
sealed class GarulaRush(BossModule module) : Components.ChargeAOEs(module, (uint)AID.GarulaRush, 4f);
sealed class Lullaby(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lullaby, 3.7f);

sealed class Rush(BossModule module) : Components.GenericAOEs(module)
{
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.RushVisual1 or (uint)AID.RushVisual2)
        {
            var delay = spell.Action.ID == (uint)AID.RushVisual1 ? 0.6d : 1.3d;
            var chargeDir = spell.LocXZ - caster.Position;
            _aoe = [new(new AOEShapeRect(chargeDir.Length() + 6f, 4.5f), caster.Position, chargeDir.ToAngle(), Module.CastFinishAt(spell, delay))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.Rush1 or (uint)AID.Rush2)
        {
            _aoe = [];
        }
    }
}

sealed class TailSwing(BossModule module) : Components.GenericAOEs(module, (uint)AID.TailSwingVisual)
{
    private static readonly AOEShapeCone _shape = new(11f, 90f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, caster.Position, spell.Rotation - 90f.Degrees(), WorldState.FutureTime(1.9d))];
        }
        else if (spell.Action.ID == (uint)AID.TailSwing)
        {
            _aoe = [];
        }
    }
}

sealed class SweepingFlames(BossModule module) : Components.GenericAOEs(module, (uint)AID.SweepingFlamesVisual)
{
    private static readonly AOEShapeCone _shape = new(11f, 60f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, caster.Position, spell.Rotation, WorldState.FutureTime(1.5d))];
        }
        else if (spell.Action.ID == (uint)AID.SweepingFlames)
        {
            _aoe = [];
        }
    }
}

sealed class Mangle2(BossModule module) : Components.GenericAOEs(module, (uint)AID.Mangle2Visual)
{
    private static readonly AOEShapeCone _shape = new(9f, 45f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, caster.Position, spell.Rotation, Module.CastFinishAt(spell, 0.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Mangle2)
        {
            _aoe = [];
        }
    }
}

sealed class FireballStack(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FireballBossFirst, 5f);

sealed class FirePuddle(BossModule module) : Components.VoidzoneAtCastTarget(module, 5f, (uint)AID.FireballFirst, GetPuddles, 0.5d)
{
    private static List<Actor> GetPuddles(BossModule module) => module.Enemies((uint)OID.Fireball);
}

sealed class KingOfTheSkies(BossModule module) : Components.GenericLineOfSightAOE(module, (uint)AID.KingOfTheSkiesVisual, 100f, false)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var garulas = Module.Enemies((uint)OID.Garula);
            var blockers = new (WPos, float)[garulas.Count];
            for (var i = 0; i < garulas.Count; ++i)
            {
                blockers[i] = (garulas[i].Position, garulas[i].HitboxRadius);
            }

            Modify(new(100f, 82f), blockers, WorldState.FutureTime(7d));
        }
        else if (spell.Action.ID == (uint)AID.KingOfTheSkies)
        {
            Modify(null, []);
        }
    }
}

sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.SteppeYamaa, (uint)OID.SteppeYamaa1, (uint)OID.SteppeSheep, (uint)OID.SteppeCoeurl, (uint)OID.Garula]);

sealed class TargetHints(BossModule module) : BossComponent(module)
{
    private Actor? _tail;

    public override void OnActorTargetable(Actor actor)
    {
        if (actor.OID == (uint)OID.WyvernsTail)
        {
            _tail = actor;
        }
    }

    public override void OnActorUntargetable(Actor actor)
    {
        if (actor.OID == (uint)OID.WyvernsTail)
        {
            _tail = null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.HPRatio < 0.25f)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.MegaPotion), null, ActionQueue.Priority.VeryHigh);
        }

        if (actor.FindStatus((uint)SID.Scalebound) != null)
        {
            var party = Raid.WithSlot();
            for (var i = 0; i < party.Length; ++i)
            {
                var (partySlot, member) = party[i];
                if (member.FindStatus((uint)SID.Burns) != null || member.FindStatus((uint)SID.Poison) != null)
                {
                    hints.ShouldCleanse.Set(partySlot);
                }
            }
        }

        if (_tail != null && !_tail.IsDead)
        {
            hints.SetPriority(_tail, 1);
            hints.SetPriority(Module.PrimaryActor, AIHints.Enemy.PriorityUndesirable);
        }
    }
}

sealed class T06RathalosStates : StateMachineBuilder
{
    public T06RathalosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Mangle>()
            .ActivateOnEnter<FireBreath>()
            .ActivateOnEnter<FlamingRecoil>()
            .ActivateOnEnter<HeadButt>()
            .ActivateOnEnter<WideBlaster>()
            .ActivateOnEnter<Heave>()
            .ActivateOnEnter<GarulaRush>()
            .ActivateOnEnter<Lullaby>()
            .ActivateOnEnter<Rush>()
            .ActivateOnEnter<TailSwing>()
            .ActivateOnEnter<Mangle2>()
            .ActivateOnEnter<FireballStack>()
            .ActivateOnEnter<FirePuddle>()
            .ActivateOnEnter<KingOfTheSkies>()
            .ActivateOnEnter<SweepingFlames>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<TargetHints>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 474, NameID = 7221)]
public sealed class T06Rathalos(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(24.5f));

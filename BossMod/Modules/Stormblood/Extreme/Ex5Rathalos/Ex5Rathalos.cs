namespace BossMod.Stormblood.Extreme.Ex5Rathalos;

public enum OID : uint
{
    Boss = 0x212F, // R5.460, x1
    Helper = 0x18D6, // R1.300, x1, mixed
    WyvernsTail = 0x23D9, // R3.900, x1, Part type
    SteppeSheep = 0x2131, // R0.700, x0 (spawn during fight)
    SteppeYamaa = 0x2132, // R1.920, x0 (spawn during fight)
    SteppeYamaa1 = 0x2133, // R1.920, x0 (spawn during fight)
    SteppeCoeurl = 0x2134, // R3.150, x0 (spawn during fight)
    Garula = 0x2130, // R4.000, x0 (spawn during fight)
    Fireball = 0x1E9927 // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    Roar1 = 11459, // Boss->self, no cast, range 50+R circle
    MangleVisual = 10323, // Boss->self, 2.5s cast, range 10 120-degree cone
    Mangle = 10332, // Helper->self, no cast, range 10 120-degree cone
    TailSmash = 10324, // Helper->self, no cast, range 11 ?-degree cone, used right after Mangle
    RushVisual1 = 10326, // Boss->location, 2.0s cast, width 9 rect charge
    Rush1 = 10813, // Helper->location, no cast, width 9 rect charge
    TailSwingVisual = 10325, // Boss->self, no cast, range 11 180-degree cone
    TailSwing = 10812, // Helper->self, no cast, range 11 180-degree cone
    Roar2 = 10333, // Boss->self, no cast, range 50+R circle, applies stun
    KingOfTheSkiesVisual = 10334, // Boss->location, no cast, range 50 circle
    KingOfTheSkies = 11545, // Helper->location, no cast, range 50 circle
    SweepingFlamesVisual = 10338, // Boss->self, no cast, range 11 120-degree cone
    SweepingFlames = 11446, // Helper->self, no cast, range 11 120-degree cone
    Mangle2Visual = 10339, // Boss->self, 0.7s cast, range 9 90-degree cone
    Mangle2 = 11447, // Helper->self, no cast, range 9 90-degree cone
    FireballBossFirst = 10335, // Boss->player, 5.0s cast, range 5 circle
    FireballFirst = 10336, // Helper->player, no cast, range 5 circle
    FireballBossRest = 11530, // Boss->player, 3.0s cast, range 5 circle
    FireballRest = 11531, // Helper->player, no cast, range 5 circle
    RushVisual2 = 10337, // Boss->location, 1.0s cast, width 10 rect charge
    Rush2 = 11445, // Helper->location, no cast, width 9 rect charge
    VeniVidiVici = 21847, // Boss->location, no cast, width 10 rect charge
    FireBreathBoss = 10327, // spread on cast targets
    FireBreath = 10814, // Fire Breath, 5y circle
    FlamingRecoilBoss = 10331, // Flaming Recoil, 2.0s base cast, 8y circle
    FlamingRecoil = 11444, // Flaming Recoil, 8y circle

    GarulaRush = 10344, // Garula->Boss, 2.0s cast, width 8 rect charge, stuns boss
    CoeurlAuto = 870, // SteppeCoeurl->player/Boss, no cast, single-target
    MobAutos = 872, // SteppeYamaa1/SteppeYamaa/SteppeSheep/Garula->player/Boss, no cast, single-target
    Lanolin = 10328, // SteppeYamaa1->self, 2.5s cast, single-target
    Lullaby = 10340, // SteppeSheep->self, 3.0s cast, range 3+R circle
    HeadButt = 10341, // SteppeYamaa1->location, 2.5s cast, range 3+R width 3 rect
    Heave = 10343, // Heave, 9y cone + hitbox
    WideBlaster = 10342 // 31y 120° cone
}

sealed class Mangle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MangleVisual, new AOEShapeCone(10f, 60f.Degrees()));

sealed class TailSmash(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(11f, 90f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MangleVisual)
        {
            _aoe = [new(_shape, spell.LocXZ, spell.Rotation + 180f.Degrees(), Module.CastFinishAt(spell, 0.3d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.TailSmash)
        {
            _aoe = [];
        }
    }
}
sealed class GarulaRush(BossModule module) : Components.ChargeAOEs(module, (uint)AID.GarulaRush, 4f);
sealed class Lullaby(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lullaby, 3.7f);
sealed class HeadButt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeadButt, new AOEShapeRect(4.92f, 1.5f));
sealed class WideBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WideBlaster, new AOEShapeCone(31f, 60f.Degrees()));
sealed class Heave(BossModule module) : Components.Cleave(module, (uint)AID.Heave, new AOEShapeCone(13f, 60f.Degrees()), [(uint)OID.Garula]);
sealed class FireBreath(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FireBreathBoss, 5f);

sealed class FlamingRecoil(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FlamingRecoilBoss)
        {
            _aoe = [new(_shape, spell.LocXZ, default, Module.CastFinishAt(spell, 0.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FlamingRecoil)
        {
            _aoe = [];
        }
    }
}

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

sealed class FireballStack1(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FireballBossFirst, 5f);
sealed class FireballStack2(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FireballBossRest, 5f);

sealed class FirePuddle(BossModule module) : Components.VoidzoneAtCastTargetGroup(module, 5f, [(uint)AID.FireballFirst, (uint)AID.FireballRest], GetPuddles, 0.5d)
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

        if (_tail != null && !_tail.IsDead)
        {
            hints.SetPriority(_tail, 1);
            hints.SetPriority(Module.PrimaryActor, AIHints.Enemy.PriorityUndesirable);
        }
    }
}

sealed class Ex5RathalosStates : StateMachineBuilder
{
    public Ex5RathalosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Mangle>()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<GarulaRush>()
            .ActivateOnEnter<Lullaby>()
            .ActivateOnEnter<HeadButt>()
            .ActivateOnEnter<WideBlaster>()
            .ActivateOnEnter<Heave>()
            .ActivateOnEnter<FireBreath>()
            .ActivateOnEnter<FlamingRecoil>()
            .ActivateOnEnter<Rush>()
            .ActivateOnEnter<TailSwing>()
            .ActivateOnEnter<Mangle2>()
            .ActivateOnEnter<FireballStack1>()
            .ActivateOnEnter<FireballStack2>()
            .ActivateOnEnter<FirePuddle>()
            .ActivateOnEnter<KingOfTheSkies>()
            .ActivateOnEnter<SweepingFlames>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<TargetHints>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 475, NameID = 7221)]
public sealed class Ex5Rathalos(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(24.5f));

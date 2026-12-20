namespace BossMod.Shadowbringers.Foray.Skirmish.ARelicUnleashed;

public enum OID : uint
{
    Boss = 0x334A, // R6.480, x1
    Gilbrisbert = 0x33AD, // R0.500, x1
    DarkCurrent = 0x338E, // R4.000, x0 (spawn during fight)
    Archaeodemon = 0x33AE, // R1.950, x0 (spawn during fight)
    Helper = 0x335B // R0.500, x19
}

public enum AID : uint
{
    AutoAttack = 24788, // Boss->player, no cast, single-target
    AutoAttackAdd = 21264, // Archaeodemon->player, no cast, single-target
    Fire = 21587, // Gilbrisbert->player, 1.0s cast, single-target

    TsunamiVisual1 = 24777, // Boss->location, 3.5s cast, single-target
    TsunamiVisual2 = 24778, // Boss->location, 3.5s cast, single-target
    TsunamiVisual3 = 24779, // Boss->location, 3.5s cast, single-target
    TsunamiVisual4 = 24780, // Boss->location, 3.5s cast, single-target
    TsunamiKnockback = 24888, // Helper->self, no cast, range 30 circle, knockback 15, away from source
    TsunamiFirst = 24781, // Helper->self, no cast, range 36 ?-degree cone
    TsunamiRest = 24782, // Helper->self, no cast, range 36 ?-degree cone

    DarkRainVisual = 24829, // Boss->self, 4.0s cast, single-target
    DarkRain = 24830, // Helper->location, 4.0s cast, range 8 circle
    TideShellVisual = 24838, // Boss->self, 5.0s cast, single-target
    TideShell = 24839, // Helper->player, 5.0s cast, range 6 circle
    BrinyTideVisual = 24840, // Boss->self, 5.0s cast, single-target
    BrinyTide = 24841, // Helper->self, 5.0s cast, range 30 circle

    Summon = 24835, // Boss->self, 3.0s cast, single-target
    ProteanWave = 24836, // DarkCurrent->self, 4.0s cast, range 40 30-degree cone
    Burst = 24837, // DarkCurrent->self, 4.0s cast, range 20 circle
    Karma = 24936 // Archaeodemon->self, 5.0s cast, range 30 90-degree cone
}

sealed class ProteanWave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ProteanWave, new AOEShapeCone(40f, 15f.Degrees()));
sealed class Burst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Burst, 20f);
sealed class Karma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Karma, new AOEShapeCone(30f, 45f.Degrees()));
sealed class DarkRain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkRain, 8f);
sealed class TideShell(BossModule module) : Components.BaitAwayCast(module, (uint)AID.TideShell, 6f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class BrinyTide(BossModule module) : Components.RaidwideCast(module, (uint)AID.BrinyTide);

sealed class Tsunami(BossModule module) : Components.GenericKnockback(module, (uint)AID.TsunamiKnockback)
{
    private Knockback[] _kb = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kb.Length != 0 && _kb[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _kb : [];

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => false;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is >= (uint)AID.TsunamiVisual1 and <= (uint)AID.TsunamiVisual4)
        {
            _kb = [new(caster.Position, 15f, Module.CastFinishAt(spell, 2.2d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _kb = [];
        }
    }
}

sealed class TsunamiCone(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone cone = new(36f, 60f.Degrees());
    private AOEInstance[] _aoe = [];
    private int _hits;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _aoe : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is >= (uint)AID.TsunamiVisual1 and <= (uint)AID.TsunamiVisual4)
        {
            _hits = 0;
            _aoe = [new(cone, caster.Position.Quantized(), Angle.FromDirection(spell.LocXZ - caster.Position), Module.CastFinishAt(spell, 8.2d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (_aoe.Length != 0 && spell.Action.ID is (uint)AID.TsunamiFirst or (uint)AID.TsunamiRest)
        {
            ++NumCasts;
            if (++_hits >= 3)
            {
                _aoe = [];
            }
            else
            {
                _aoe[0].Activation = WorldState.FutureTime(1.1d);
            }
        }
    }
}

sealed class ARelicUnleashedStates : StateMachineBuilder
{
    public ARelicUnleashedStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ProteanWave>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<Karma>()
            .ActivateOnEnter<DarkRain>()
            .ActivateOnEnter<TideShell>()
            .ActivateOnEnter<BrinyTide>()
            .ActivateOnEnter<Tsunami>()
            .ActivateOnEnter<TsunamiCone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1737u)]
public sealed class ARelicUnleashed(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Gilbrisbert, (uint)OID.Archaeodemon];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Archaeodemon => 2,
                (uint)OID.Boss or (uint)OID.Gilbrisbert => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}

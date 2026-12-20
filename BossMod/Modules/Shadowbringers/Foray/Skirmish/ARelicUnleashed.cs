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
    Fire = 21587, // Gilbrisbert->player, 1.0s cast, single-target

    TsunamiVisual = 24779, // Boss->location, 3.5s cast, single-target
    TsunamiKnockback = 24888, // Helper->self, no cast, range 30 circle, knockback 15, away from source
    Tsunami1 = 24781, // Helper->self, no cast, range 36 cone
    Tsunami2 = 24782, // Helper->self, no cast, range 36 cone

    Summon = 24835, // Boss->self, 3.0s cast, single-target
    ProteanWave = 24836 // DarkCurrent->self, 4.0s cast, range 40 30-degree cone
}

sealed class ProteanWave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ProteanWave, new AOEShapeCone(40f, 15f.Degrees()));

sealed class Tsunami(BossModule module) : Components.GenericKnockback(module, (uint)AID.TsunamiKnockback)
{
    private Knockback[] _kb = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kb.Length != 0 && _kb[0].Activation.AddSeconds(2d) > WorldState.CurrentTime ? _kb : [];

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) => false;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TsunamiVisual)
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

sealed class ARelicUnleashedStates : StateMachineBuilder
{
    public ARelicUnleashedStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ProteanWave>()
            .ActivateOnEnter<Tsunami>();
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

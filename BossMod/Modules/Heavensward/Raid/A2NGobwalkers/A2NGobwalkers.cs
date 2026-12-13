namespace BossMod.Heavensward.Raid.A2NGobwalkers;

public enum OID : uint
{
    Boss = 0x11AD, // R2.240, x2
    Actor1e9837 = 0x1E9837, // R2.000, x2, EventObj type
    SteamSpoutingContraption = 0x1E99B3, // R2.000, x1, EventObj type
    Actor1e99b4 = 0x1E99B4, // R2.000, x1, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x2, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    Actor1e9c59 = 0x1E9C59, // R2.000, x1, EventObj type
    MagitekGobwalkerGVII = 0x1E9886, // R0.500, x1, EventObj type
    MagitekGobwalkerGVII1 = 0x1E99E2, // R0.500, x1, EventObj type
    Exit = 0x1E9941, // R2.000, x1, EventObj type
    Exit1 = 0x1E850B, // R0.500, x1, EventObj type
    GordianSoldier = 0xF13, // R0.700, x2 (spawn during fight)
    GordianSniper = 0xF12, // R1.050, x0 (spawn during fight)
    GordianHardhelm = 0xF10, // R1.400, x0 (spawn during fight)
    GordianHardmind = 0xF11, // R1.400, x0 (spawn during fight)
    JagdDoll = 0xF16, // R2.000, x0 (spawn during fight)
    Gobwalker = 0xF15, // R2.240, x0 (spawn during fight)
    KingGobtank = 0xF18, // R4.000, x0 (spawn during fight)
    Bomb = 0xF19, // R0.800, x0 (spawn during fight)
    Gobwidow = 0xF17, // R9.600, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack1 = 870, // GordianSoldier/GordianHardhelm/GordianHardmind->player, no cast, single-target
    GoblinRush = 4047, // GordianSoldier->player, no cast, single-target
    SniperShot = 4046, // GordianSniper->player, 1.0s cast, single-target
    Brainshaker = 5071, // GordianHardhelm/GordianHardmind->player, no cast, single-target
    Blitzstrahl = 4911, // JagdDoll->location, 3.0s cast, range 4 circle
    BrainhurtBreakblock = 4903, // GordianHardmind->self, no cast, range 20 ???
    AutoAttack2 = 871, // JagdDoll->player, no cast, single-target
    Kaltstrahl = 4909, // JagdDoll->self, no cast, range 6+R ?-degree cone
    SnapcannonGobwalker = 4049, // Gobwalker->player, no cast, single-target
    Meltyspume = 4908, // Gobwalker->player, no cast, single-target
    CarpetBomb = 4058, // KingGobtank->self, no cast, single-target
    SnapcannonGobwidow = 4055, // Gobwidow->player, no cast, single-target
    Bangyzoom = 4912, // Gobwidow->self, 2.0s cast, range 20 ???
    Explosion = 4060, // Bomb->self, no cast, range 24 circle
    BodyhurtBreakblock = 4902, // GordianHardhelm->self, no cast, range 20 ???
    Heavydoom = 4907, // Gobwalker->player, 2.0s cast, single-target
    Gobbieboom = 4905, // GordianSoldier->self, no cast, range 30+R circle
}
public enum SID : uint
{
    HealingPotencyDown = 933, // GordianHardhelm/GordianHardmind->player, extra=0x0
    MagicVulnerabilityDown = 812, // GordianHardmind->GordianHardmind/GordianSoldier/JagdDoll/GordianHardhelm, extra=0x0
    VulnerabilityUp = 714, // Gobwalker->player, extra=0x1/0x2
    SevereDamage = 713, // none->Gobwalker, extra=0x0
    FireResistanceDown = 670, // Bomb->player, extra=0x1/0x2
    PhysicalVulnerabilityDown = 899, // GordianHardhelm->GordianHardhelm/GordianSoldier/Gobwidow/JagdDoll, extra=0x0
    Heavy = 240, // Gobwalker->player, extra=0x50
    Charge = 710, // Gobwidow->GordianSoldier, extra=0x0
}

sealed class Kaltstrahl(BossModule module) : Components.Cleave(module, (uint)AID.Kaltstrahl, new AOEShapeCone(8f, 45f.Degrees()), [(uint)OID.JagdDoll]);
sealed class Blitzstrahl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Blitzstrahl, 4f);
sealed class Bangyzoom(BossModule module) : Components.CastHint(module, (uint)AID.Bangyzoom, "Buffs nearby soldiers");

sealed class Explosion(BossModule module) : Components.GenericAOEs(module, (uint)AID.Explosion)
{
    private static readonly AOEShapeCircle _shape = new(24f);
    private readonly List<(Actor Bomb, DateTime Activation)> _bombs = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _bombs.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = _bombs[i];
            _aoes.Add(new(_shape, b.Bomb.Position, default, b.Activation));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor.OID == (uint)OID.Bomb && animState1 == 1)
        {
            _bombs.Add((actor, WorldState.FutureTime(4d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Explosion)
        {
            ++NumCasts;
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        for (var i = _bombs.Count - 1; i >= 0; --i)
        {
            if (_bombs[i].Bomb == actor)
            {
                _bombs.RemoveAt(i);
            }
        }
    }
}

sealed class A2NGobwalkersStates : StateMachineBuilder
{
    public A2NGobwalkersStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Kaltstrahl>()
            .ActivateOnEnter<Blitzstrahl>()
            .ActivateOnEnter<Bangyzoom>()
            .ActivateOnEnter<Explosion>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 113, NameID = 3758, SortOrder = 2)]
public sealed class A2NGobwalkers(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-24f, -95f), new(24f, -95f), new(24f, -55f), new(-24f, -55f), new(-29f, -60f), new(-29f, -90f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
    public static readonly uint[] Waves = [(uint)OID.GordianSoldier, (uint)OID.GordianSniper, (uint)OID.GordianHardhelm, (uint)OID.GordianHardmind, (uint)OID.Gobwalker, (uint)OID.JagdDoll, (uint)OID.Gobwidow];

    protected override bool CheckPull() => IsAnyActorInCombat(Waves);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.GordianHardhelm or (uint)OID.GordianHardmind => 4,
                (uint)OID.Gobwalker or (uint)OID.Gobwidow => 3,
                (uint)OID.GordianSniper => 2,
                (uint)OID.GordianSoldier or (uint)OID.JagdDoll => 1,
                (uint)OID.Bomb => AIHints.Enemy.PriorityUndesirable,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(Enemies(Waves));
        Arena.Actors(Enemies((uint)OID.Bomb), Colors.Object);
    }
}

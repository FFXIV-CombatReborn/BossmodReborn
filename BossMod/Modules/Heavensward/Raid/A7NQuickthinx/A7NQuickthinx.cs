namespace BossMod.Heavensward.Raid.A7NQuickthinx;

public enum OID : uint
{
    Boss = 0x1505, // R4.000, x1
    Helper = 0x1B2, // R0.500, x21
    Actor1e9fb8 = 0x1E9FB8, // R2.000, x4, EventObj type
    Actor1e9faa = 0x1E9FAA, // R2.000, x2, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x1, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x1, EventObj type
    Actor1e9fb9 = 0x1E9FB9, // R2.000, x1, EventObj type
    Actor1e9fb4 = 0x1E9FB4, // R2.000, x1 (spawn during fight), EventObj type
    Actor1e9fab = 0x1E9FAB, // R2.000, x1, EventObj type
    Exit = 0x1E850B, // R0.500, x0 (spawn during fight), EventObj type
    Exit1 = 0x1E9941, // R2.000, x0 (spawn during fight), EventObj type
    Actor1e9e53 = 0x1E9E53, // R0.500, x0 (spawn during fight), EventObj type
    PanzerDoll = 0x150A, // R1.000, x0 (spawn during fight)
    Padlock = 0x150D, // R0.500, x0 (spawn during fight)
    Shanoa = 0x1507, // R2.000, x0 (spawn during fight)
    TrueHeart = 0x1508, // R1.000, x0 (spawn during fight)
    WeightOfTheWorld = 0x150C, // R4.800, x0 (spawn during fight)
    Actor1e9e54 = 0x1E9E54, // R0.500, x0 (spawn during fight), EventObj type
    SturmDoll = 0x150B, // R2.500, x0 (spawn during fight)
    Vangob = 0x1506, // R2.100, x0 (spawn during fight)
    Actor1e9fae = 0x1E9FAE, // R0.500, x0 (spawn during fight), EventObj type
    Actor1e9e7a = 0x1E9E7A // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 5565, // Boss->player, no cast, single-target
    Sizzlebeam = 5614, // Boss->self/players, 2.0s cast, range 60+R width 6 rect
    Zoomdoom = 5566, // Boss->self, 3.0s cast, range 6 circle
    Flashthoom = 5567, // Boss->players, no cast, range 6 circle
    GobbieGrab = 5568, // Boss->self, no cast, range 6 circle
    AutoAttackPanzer = 5933, // PanzerDoll->player, no cast, single-target
    Panzerfaust = 5813, // PanzerDoll->player, no cast, single-target
    GobbieLob = 5569, // Boss->self, no cast, range 0 ???
    PerfectLanding = 5570, // Boss->self, no cast, single-target
    UplanderDoomFirst = 3821, // Boss->player, 2.0s cast, single-target
    UplanderDoomRest = 5616, // Boss->player, no cast, single-target
    Sizzlespark = 5615, // Boss->self, 4.0s cast, range 80 circle
    UndyingAffection = 5612, // Shanoa->Boss, 3.0s cast, single-target
    AutoAttackAdd = 871, // SturmDoll/Vangob->player, no cast, single-target
    Kugelblitz = 5815, // SturmDoll->self, 4.0s cast, range 100 circle
    CorporalPunishment = 5613, // Helper->location, 3.0s cast, range 8 circle
    CermetDrill = 5812 // Vangob->self, no cast, range 6+R width 5 rect
}

public enum SID : uint
{
    Electrocution = 666, // Boss->player, extra=0x0
    Prey = 1051, // none->player, extra=0x0
    Stun = 149, // Boss->player, extra=0x0
    Fetters = 1010, // Boss->player, extra=0x18/0xC/0xD/0xE
    Pyretic = 1049, // none->player, extra=0x0
    FleshWound = 624, // none->player, extra=0x0
    VulnerabilityUp = 1054, // none->player, extra=0x0
    PhysicalVulnerabilityUp = 657, // Boss->player, extra=0x1/0x2/0x3/0x4/0x5
    Frostbite = 285, // none->player, extra=0x0
    DirectAttack = 1042, // none->player, extra=0x0
    DeepFreeze = 3479, // none->player, extra=0x1
    ConcentratedPoison = 677 // none->player, extra=0x0
}

public enum IconID : uint
{
    Sizzlebeam = 24, // player->self
    Prey = 41 // player->self
}

sealed class UplanderDoom(BossModule module) : Components.SingleTargetCast(module, (uint)AID.UplanderDoomFirst);
sealed class Zoomdoom(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Zoomdoom, 6f);
sealed class CorporalPunishment(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CorporalPunishment, 8f);
sealed class Sizzlebeam(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(64f, 3f), (uint)IconID.Sizzlebeam, (uint)AID.Sizzlebeam, 5.9d);
sealed class Sizzlespark(BossModule module) : Components.RaidwideCast(module, (uint)AID.Sizzlespark);
sealed class Flashthoom(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Prey, (uint)AID.Flashthoom, 6f, 9.3d);
sealed class CermetDrill(BossModule module) : Components.Cleave(module, (uint)AID.CermetDrill, new AOEShapeRect(8.1f, 2.5f), [(uint)OID.Vangob]);
sealed class Kugelblitz(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Kugelblitz);

sealed class A7NQuickthinxStates : StateMachineBuilder
{
    public A7NQuickthinxStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<UplanderDoom>()
            .ActivateOnEnter<Zoomdoom>()
            .ActivateOnEnter<CorporalPunishment>()
            .ActivateOnEnter<Sizzlebeam>()
            .ActivateOnEnter<Sizzlespark>()
            .ActivateOnEnter<Flashthoom>()
            .ActivateOnEnter<CermetDrill>()
            .ActivateOnEnter<Kugelblitz>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 138, NameID = 3376, SortOrder = 7)]
public sealed class A7NQuickthinx(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(29.5f))
{
    private static readonly uint[] _adds = [(uint)OID.TrueHeart, (uint)OID.Padlock, (uint)OID.SturmDoll, (uint)OID.PanzerDoll, (uint)OID.Vangob];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.TrueHeart => 5,
                (uint)OID.Padlock => 4,
                (uint)OID.SturmDoll => 3,
                (uint)OID.PanzerDoll => 2,
                (uint)OID.Vangob => 1,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_adds));
    }
}

namespace BossMod.Heavensward.Raid.A8NOnslaughter;

public enum OID : uint
{
    Boss = 0x15D4, // R6.400, x1
    Helper = 0x15DF, // R0.500, x30, mixed types
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Actor1e9fc8 = 0x1E9FC8, // R2.000, x1, EventObj type
    Exit1 = 0x1E9941, // R2.000, x1, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e9fcd = 0x1E9FCD, // R2.000, x1, EventObj type
    SteamRegulatorB = 0x15D7, // R1.000, x0 (spawn during fight)
    SteamRegulatorA = 0x15D6, // R1.000, x0 (spawn during fight)
    Brawler = 0x15DC, // R2.250, x0 (spawn during fight)
    Vortexer = 0x15DA, // R2.250, x0 (spawn during fight)
    IceVoidzone = 0x1E958D, // R0.500, x0 (spawn during fight), EventObj type
    SludgeVoidzone = 0x1E958C, // R0.500, x0 (spawn during fight), EventObj type
    Blaster = 0x15D8, // R2.250, x0 (spawn during fight)
    Swindler = 0x15DB, // R2.250, x0 (spawn during fight)
    BlasterMirage = 0x15D9, // R2.250, x0 (spawn during fight)
    BruteJustice = 0x15DD // R=5.400
}

public enum AID : uint
{
    Discharge = 5934, // Boss->player, no cast, single-target
    HydrothermalMissile = 5935, // Boss->player, no cast, range 3 circle
    MegaBeam = 5938, // Boss->self, 4.0s cast, range 70+R width 6 rect
    PerpetualRay = 5936, // Boss->player, 4.0s cast, single-target
    Execution = 5682, // Boss->self, 3.0s cast, single-target
    SeedOfTheSky = 5937, // Helper->self, 3.0s cast, range 5 circle
    Discoid = 5679, // Boss->self, 3.0s cast, single-target
    AutoAttackBrawler = 5946, // Brawler->player, no cast, single-target
    AutoAttackVortexer = 5955, // Vortexer->player, no cast, single-target
    MagickedMarkBrawler = 5947, // Brawler->player, no cast, single-target
    BruteForceVortexer = 5956, // Vortexer->player, no cast, single-target
    BallisticMissile = 5712, // Vortexer->self, no cast, single-target
    IceMissile = 5958, // Helper->player, no cast, range 6 circle
    EarthMissile = 5957, // Helper->location, 3.0s cast, range 5 circle
    Attachment = 5692, // Brawler->self, no cast, single-target
    DoubleBuster = 5949, // Brawler->self, no cast, range 70+R width 16 rect
    SuperCyclone = 5959, // Vortexer->self, 3.0s cast, range 80+R circle
    AutoAttackSwindler = 5950, // Swindler->player, no cast, single-target
    AutoAttackBlaster = 5943, // Blaster->player, no cast, single-target
    BruteForceBlaster = 5944, // Blaster->player, no cast, single-target
    MagickedMarkSwindler = 5951, // Swindler->player, no cast, single-target
    Height = 5952, // Swindler->self, 5.0s cast, single-target
    HeightError = 5953, // Helper->player, no cast, single-target
    MindBlast = 5945, // Blaster->self, no cast, range 80+R circle
    Mirage = 5960, // BlasterMirage->location, no cast, range 5 circle
    Supercharge = 5961, // BlasterMirage->self, 5.0s cast, range 70+R width 5 rect
    Retribution = 5940, // Retribution, 100y circle
}

public enum SID : uint
{
    MagicVulnerabilityUp = 658, // Boss->player, extra=0x1
    Sludge = 287, // none->player, extra=0x0
    Leaden = 67, // none->player, extra=0x1E
    Frostbite = 285, // none->player, extra=0x0
    AlliedArithmeticks = 1020, // none->Swindler, extra=0x0
    MagneticLevitation = 1044, // none->player, extra=0x1E
    LowArithmeticks = 1021, // none->player, extra=0x0
    HighArithmeticks = 1022, // none->player, extra=0x0
    VulnerabilityUp = 202, // Helper->player, extra=0x1
}

public enum IconID : uint
{
    IceMissile = 67, // player->self
    Height = 37, // player->self
    Mirage = 8, // player->self
}

sealed class HydrothermalMissile(BossModule module) : Components.Cleave(module, (uint)AID.HydrothermalMissile, new AOEShapeCircle(3f), originAtTarget: true);
sealed class PerpetualRay(BossModule module) : Components.SingleTargetCast(module, (uint)AID.PerpetualRay);
sealed class SeedOfTheSky(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SeedOfTheSky, 5f);
sealed class MegaBeam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegaBeam, new AOEShapeRect(76.4f, 3f));
sealed class EarthMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthMissile, 5f);
sealed class IceMissile(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.IceMissile, (uint)AID.IceMissile, 6f, 5.2d);
sealed class SuperCyclone(BossModule module) : Components.RaidwideCast(module, (uint)AID.SuperCyclone);
sealed class SuperCycloneKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SuperCyclone, 20f, stopAtWall: true);
sealed class Supercharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Supercharge, new AOEShapeRect(72.3f, 2.5f));

sealed class Mirage(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Mirage, (uint)AID.Mirage, 5f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Mirage)
        {
            Spreads.Clear();
        }
    }
}

sealed class DoubleBuster(BossModule module) : Components.GenericBaitAway(module, (uint)AID.DoubleBuster, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeRect _shape = new(72.3f, 8f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Attachment)
        {
            if (WorldState.Actors.Find(caster.TargetID) is { } target)
            {
                CurrentBaits.Add(new(caster, target, _shape, WorldState.FutureTime(6.2d)));
            }
        }
        else if (spell.Action.ID == (uint)AID.DoubleBuster)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class Height(BossModule module) : Components.CastCounter(module, (uint)AID.Height)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.HighArithmeticks) != null)
        {
            hints.Add("Go to low ground!", false);
        }
        else if (actor.FindStatus((uint)SID.LowArithmeticks) != null)
        {
            hints.Add("Go to high ground!", false);
        }
    }
}

sealed class Sludge(BossModule module) : Components.Voidzone(module, 5f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.SludgeVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class IcePatch(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.IceVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class A8NOnslaughterStates : StateMachineBuilder
{
    private DateTime _primaryGone;

    public A8NOnslaughterStates(BossModule module) : base(module)
    {
        SimplePhase(default, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<HydrothermalMissile>()
            .ActivateOnEnter<PerpetualRay>()
            .ActivateOnEnter<SeedOfTheSky>()
            .ActivateOnEnter<MegaBeam>()
            .ActivateOnEnter<EarthMissile>()
            .ActivateOnEnter<IceMissile>()
            .ActivateOnEnter<SuperCyclone>()
            .ActivateOnEnter<SuperCycloneKnockback>()
            .ActivateOnEnter<Supercharge>()
            .ActivateOnEnter<Mirage>()
            .ActivateOnEnter<DoubleBuster>()
            .ActivateOnEnter<Height>()
            .ActivateOnEnter<Sludge>()
            .ActivateOnEnter<IcePatch>(), "Single phase")
            .Raw.Update = () =>
            {
                if (!module.PrimaryActor.IsDeadOrDestroyed)
                {
                    return false;
                }

                if (module.Enemies((uint)OID.BruteJustice).Count != 0)
                {
                    return true;
                }

                var robots = module.Enemies(A8NOnslaughter.Robots);
                var count = robots.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (!robots[i].IsDestroyed)
                    {
                        _primaryGone = default;
                        return false;
                    }
                }
                if (_primaryGone == default)
                {
                    _primaryGone = module.WorldState.CurrentTime;
                }

                return (module.WorldState.CurrentTime - _primaryGone).TotalSeconds > 5d;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 139, NameID = 4707, SortOrder = 8)]
public sealed class A8NOnslaughter(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(23f))
{
    public static readonly uint[] Robots = [(uint)OID.Blaster, (uint)OID.Vortexer, (uint)OID.Swindler, (uint)OID.Brawler];
    private static readonly uint[] _regulators = [(uint)OID.SteamRegulatorA, (uint)OID.SteamRegulatorB];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.SteamRegulatorA or (uint)OID.SteamRegulatorB => 2,
                (uint)OID.Blaster or (uint)OID.Vortexer or (uint)OID.Swindler or (uint)OID.Brawler => 1,
                _ => e.Priority
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(Robots));
        Arena.Actors(Enemies(_regulators));
    }
}

namespace BossMod.Endwalker.Quest.Hildibrand.GenerationalBonding;

public enum OID : uint
{
    Boss = 0x3D07, // R6.960, x1
    Hildibrand = 0x3D08, // R0.500, x1, ally
    HiredThug1 = 0x3D09, // R1.500, x9
    HiredThug2 = 0x3D0A, // R1.500, x10
    HiredThug3 = 0x3D0B, // R1.500, x11
    TamedHornbill = 0x3E91, // R1.800, x3
    TamedWolf = 0x3E92, // R1.100, x3
    Missile = 0x3D10, // R1.000, x8
    MagitekVanguard = 0x3E93, // R2.800, x3
    MagitekDeathMachine = 0x3E94, // R2.100, x7
    MagitekSlasher = 0x3E95, // R1.500, x6
    MagitekBit = 0x3E96, // R0.600, x8
    BallOfLevin = 0x3D0F, // R1.000, x10
    Helper = 0x233C
}

public enum AID : uint
{
    AutoAttack = 6499, // Boss->player, no cast, single-target
    Gust = 32711, // TamedHornbill->location, 3.5s cast, range 5 circle
    MagitekMissilesVisual = 31404, // Boss->self, no cast, single-target
    MagitekMissiles = 31401, // Helper->self, 1.0s cast, range 4 circle
    Explosion = 31403, // Missile->Hildibrand, 4.0s cast, single-target
    Overcharge = 32631, // MagitekVanguard->self, 4.0s cast, range 8 120-degree cone
    MagitekRay = 32632, // MagitekDeathMachine->self, 7.0s cast, range 40 width 6 rect
    AssaultCannon = 32633, // MagitekBit->self, 6.0s cast, range 40 width 5 rect
    ExplosionLine = 32147, // Helper->self, no cast, range 5 circle
    ExplosionCenter = 32151, // Helper->self, no cast, range 5 circle
    BallisticImpact = 32819, // Helper->self, no cast, range 50 circle
    MagitekShockBoss = 31405, // Boss->self, 5.0s cast, range 25 45-degree cone
    MagitekShockFirst = 32862, // Helper->self, 5.0s cast, range 25 45-degree cone
    MagitekShockCenter = 32619, // Helper->self, 5.0s cast, range 6 circle
    MagitekShockRepeat = 32863, // Helper->self, 0.5s cast, range 25 45-degree cone
    MagitekShockVisual = 31407, // Boss->self, no cast, single-target
    MagitekMeteorVisual = 31409, // Boss->self, 5.0s cast, single-target
    MagitekMeteor = 31410, // Helper->player, 5.0s cast, range 6 circle
    Thundercall = 31411, // Boss->self, 3.0s cast, single-target
    Shock = 31417, // BallOfLevin->self, 9.5s cast, range 8 circle
    LightningBolt = 31418, // Helper->self, 2.0s cast, range 3 circle
    DynamicScraplineBoss = 31412, // Boss->self, 7.0s cast, range 8 circle
    DynamicScrapline = 31414, // Helper->self, 9.0s cast, range 8 circle
    DynamicScraplinePull = 31415, // Helper->Hildibrand, no cast, single-target
    DynamicScraplineKnockback = 31416 // Helper->player, no cast, single-target
}

public enum SID : uint
{
    GlovesOff = 3458, // player->player, extra=0x0
    MandervilleSprint = 3474 // player->player, extra=0x64
}

public enum IconID : uint
{
    MagitekShock = 168, // Boss
    MagitekMeteor = 62, // player
    DynamicScraplinePlayer = 162, // player
    DynamicScraplineHildibrand = 163, // Hildibrand
    DynamicScraplineBoss = 414 // Boss
}

public enum TetherID : uint
{
    Missile = 17, // Missile->Hildibrand
    DynamicScrapline = 28 // player/Hildibrand->Boss
}

sealed class Gust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Gust, 5f);
sealed class MagitekMissiles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekMissiles, 4f);
sealed class Overcharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overcharge, new AOEShapeCone(8f, 60f.Degrees()));
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, new AOEShapeRect(40f, 3f));
sealed class AssaultCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AssaultCannon, new AOEShapeRect(40f, 2.5f));
sealed class MagitekShockFirst(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.MagitekShockBoss, (uint)AID.MagitekShockFirst], new AOEShapeCone(25f, 22.5f.Degrees()));
sealed class MagitekShockCenter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekShockCenter, 6f);
sealed class MagitekMeteor(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.MagitekMeteor, 6f);
sealed class Shock(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shock, 8f);
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 3f);
sealed class DynamicScrapline(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.DynamicScraplineBoss, (uint)AID.DynamicScrapline], new AOEShapeCircle(8f));
sealed class Explosion(BossModule module) : Components.CastHint(module, (uint)AID.Explosion, "Kill the missiles before they reach Hildibrand!");

sealed class MagitekShockRotation(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _cone = new(25f, 22.5f.Degrees());
    private const int TotalSteps = 22;
    private const double StepInterval = 0.8d;
    private readonly List<AOEInstance> _aoes = new(4);
    private Angle _rotation;
    private Angle _increment = 45f.Degrees();
    private DateTime _nextActivation;
    private DateTime _lastAdvance;
    private int _remaining;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var shown = Math.Min(2, _remaining);
        for (var i = 0; i < shown; ++i)
        {
            var rot = _rotation + (i + 1) * _increment;
            var activation = _nextActivation.AddSeconds(i * StepInterval);
            var color = i == 0 ? Colors.Danger : default;
            _aoes.Add(new(_cone, Arena.Center, rot, activation, color, i == 0));
            _aoes.Add(new(_cone, Arena.Center, rot + 180f.Degrees(), activation, color, i == 0));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MagitekShockFirst)
        {
            _rotation = spell.Rotation;
            _increment = 45f.Degrees();
            _remaining = TotalSteps;
            _nextActivation = Module.CastFinishAt(spell, 1.4d);
        }
        else if (spell.Action.ID == (uint)AID.MagitekShockRepeat && _remaining == TotalSteps)
        {
            var delta = (spell.Rotation - _rotation).Normalized().Deg;
            if (Math.Abs(delta + 45f) < 5f || Math.Abs(delta - 135f) < 5f)
            {
                _increment = -45f.Degrees();
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MagitekShockRepeat && _remaining > 0 && WorldState.CurrentTime > _lastAdvance.AddSeconds(0.3d))
        {
            _lastAdvance = WorldState.CurrentTime;
            _rotation += _increment;
            --_remaining;
            _nextActivation = WorldState.FutureTime(StepInterval);
        }
    }
}

sealed class AutoGodbert(WorldState ws) : QuestBattle.UnmanagedRotation(ws, 3f)
{
    protected override void Exec(Actor? primaryTarget)
    {
        if (Player.FindStatus((uint)Roleplay.SID.RolePlaying) == null)
        {
            return;
        }

        if (World.Party.LimitBreakLevel >= 1)
        {
            UseAction(Roleplay.AID.MandervilleLB, Player, 100f);
        }

        if (primaryTarget is not { IsAlly: false })
        {
            return;
        }

        var gcd = ComboAction switch
        {
            Roleplay.AID.GentlemanlySmash => Roleplay.AID.GentlemanlyThrust,
            Roleplay.AID.GentlemanlyThrust => Roleplay.AID.RageOfTheGentleman,
            _ => Roleplay.AID.GentlemanlySmash
        };
        UseAction(gcd, primaryTarget);

        var distance = Player.DistanceToHitbox(primaryTarget);
        if (Player.FindStatus((uint)SID.GlovesOff) != null)
        {
            var lariat = ActionDefinitions.Instance[ActionID.MakeSpell(Roleplay.AID.ManderdoubleLariat)];
            if (distance < 10f && lariat != null && lariat.ReadyIn(World.Client.Cooldowns, World.Client.DutyActions) < 0.6f)
            {
                UseAction(Roleplay.AID.ManderdoubleLariat, Player, -5f);
            }
            else if (distance < 15f)
            {
                UseAction(Roleplay.AID.MandervilleDropkick, primaryTarget, -5f);
            }
        }

        if (distance > 8f && Player.FindStatus((uint)SID.MandervilleSprint) == null)
        {
            UseAction(Roleplay.AID.MandervilleSprint, Player, -10f);
        }
    }
}

sealed class GodbertAI(BossModule module) : QuestBattle.UnmanagedRotationComponent<AutoGodbert>(module);

sealed class Missiles(BossModule module) : Components.Adds(module, (uint)OID.Missile, 2);
sealed class GenerationalBondingAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.HiredThug1, (uint)OID.HiredThug2, (uint)OID.HiredThug3,
(uint)OID.TamedHornbill, (uint)OID.TamedWolf, (uint)OID.MagitekVanguard, (uint)OID.MagitekDeathMachine, (uint)OID.MagitekSlasher, (uint)OID.MagitekBit], 1);

sealed class GenerationalBondingStates : StateMachineBuilder
{
    public GenerationalBondingStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Gust>()
            .ActivateOnEnter<MagitekMissiles>()
            .ActivateOnEnter<Overcharge>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<AssaultCannon>()
            .ActivateOnEnter<MagitekShockFirst>()
            .ActivateOnEnter<MagitekShockCenter>()
            .ActivateOnEnter<MagitekShockRotation>()
            .ActivateOnEnter<MagitekMeteor>()
            .ActivateOnEnter<Shock>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<DynamicScrapline>()
            .ActivateOnEnter<Explosion>()
            .ActivateOnEnter<GodbertAI>()
            .ActivateOnEnter<Missiles>()
            .ActivateOnEnter<GenerationalBondingAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 907, NameID = 12045)]
public sealed class GenerationalBonding(WorldState ws, Actor primary) : BossModule(ws, primary, new(-300f, 71f), new ArenaBoundsCircle(19.5f))
{
    protected override bool CheckPull() => PrimaryActor.InCombat;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (PrimaryActor.IsTargetable)
        {
            Arena.Actor(PrimaryActor);
        }
        Arena.Actors(Enemies((uint)OID.Hildibrand), Colors.Vulnerable);
    }
}

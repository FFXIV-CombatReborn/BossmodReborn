namespace BossMod.RealmReborn.Trial.T10RamuhH;

public enum OID : uint
{
    Boss = 0xBAB, // R=4.200
    Helper = 0xBAC, // R=0.500
    GreyArbiter = 0xBAD, // R=2.000
    LightningOrb = 0x1E948A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 2446, // Boss->players, no cast, range 5 circle
    ShockStrike = 2274, // Boss->players, no cast, range 5 circle
    Thunderspark = 2275, // Boss->self, 3.0s cast, range 3+R circle
    ThunderstormVisual = 2276, // Boss->self, 4.0s cast, single-target
    ThunderstormAOE = 2277, // Helper->location, 4.0s cast, range 5 circle
    ThunderstormSpread = 2278, // Helper->players, 4.0s cast, range 5 circle
    JudgmentBolt = 2279, // Boss->self, 3.0s cast, range 50+R circle
    ChaoticStrike = 2280, // Boss->self, 3.0s cast, single-target, terror on the icon 1 target
    RollingThunder = 2281, // Boss->self, 2.0s cast, single-target, causality tether between two players
    Thunderbolt = 2282, // GreyArbiter->self, 3.0s cast, range 48+R width 4 rect
    IncreasedSentence = 2283 // GreyArbiter->Boss, 3.0s cast, single-target
}

public enum IconID : uint
{
    ChaoticStrike = 1, // player->self
    Thunderstorm = 21 // player->self
}

public enum SID : uint
{
    Terror = 66, // Boss->player, extra=0x0
    Electroconductivity = 512, // none->player, extra=0x1/0x2
    StaticCondensation = 513, // none->player, extra=0x1
    Causality = 514, // none->player, extra=0x0
    SurgeProtection = 517 // none->player, extra=0x0
}

public enum TetherID : uint
{
    RollingThunder = 21, // player->player
}

sealed class ShockStrike(BossModule module) : Components.Cleave(module, (uint)AID.ShockStrike, new AOEShapeCircle(5f), originAtTarget: true);
sealed class Thunderspark(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderspark, 7.2f);
sealed class ThunderstormAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderstormAOE, 5f);
sealed class ThunderstormSpread(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Thunderstorm, (uint)AID.ThunderstormSpread, 5f, 4.1d);
sealed class Thunderbolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderbolt, new AOEShapeRect(50f, 2f));

sealed class JudgmentBolt(BossModule module) : Components.RaidwideCast(module, (uint)AID.JudgmentBolt)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        base.AddGlobalHints(actor, hints);
        var arbiters = Module.Enemies((uint)OID.GreyArbiter);
        for (var i = 0; i < arbiters.Count; ++i)
        {
            var a = arbiters[i];
            if (a.IsTargetable && !a.IsDead)
            {
                hints.Add("Kill the Grey Arbiters before Judgment Bolt!");
                return;
            }
        }
    }
}

sealed class ChaoticStrike(BossModule module) : BossComponent(module)
{
    private BitMask _terror;
    private BitMask _thunderstorm;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Terror)
        {
            _terror.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Terror)
        {
            _terror.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Thunderstorm)
        {
            _thunderstorm.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ThunderstormSpread)
        {
            _thunderstorm.Clear(Raid.FindSlot(spell.MainTargetID));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_terror[slot])
        {
            hints.Add("Wait for a Thunderstorm to free you!", false);
        }
        else if (_terror.Any() && _thunderstorm[slot])
        {
            hints.Add("Free the terrified player with your Thunderstorm!", false);
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _terror[playerSlot] ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;
}

sealed class LightningOrbs(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _orbs = module.Enemies((uint)OID.LightningOrb);

    private static bool NeedsOrbs(Actor actor) => actor.FindStatus((uint)SID.Causality) != null && actor.FindStatus((uint)SID.SurgeProtection) == null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (NeedsOrbs(actor))
        {
            hints.Add("Touch lightning orbs to break the tether!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _orbs.Count;
        if (count == 0)
        {
            return;
        }

        var needsOrbs = NeedsOrbs(actor);
        var isProtected = actor.FindStatus((uint)SID.SurgeProtection) != null;
        if (!needsOrbs && !isProtected)
        {
            return;
        }

        for (var i = 0; i < count; ++i)
        {
            var o = _orbs[i];
            if (o.IsDestroyed || o.EventState == 7)
            {
                continue;
            }

            if (needsOrbs)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(o.Position, 0.5f, 5f));
            }
            else
            {
                hints.AddForbiddenZone(new SDCircle(o.Position, 1.5f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _orbs.Count; ++i)
        {
            var o = _orbs[i];
            if (!o.IsDestroyed && o.EventState != 7)
            {
                Arena.AddCircleUnfilled(o.Position, 1f, NeedsOrbs(pc) ? Colors.Safe : Colors.Object);
            }
        }
    }
}

sealed class T10RamuhHStates : StateMachineBuilder
{
    public T10RamuhHStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ShockStrike>()
            .ActivateOnEnter<Thunderspark>()
            .ActivateOnEnter<ThunderstormAOE>()
            .ActivateOnEnter<ThunderstormSpread>()
            .ActivateOnEnter<Thunderbolt>()
            .ActivateOnEnter<JudgmentBolt>()
            .ActivateOnEnter<ChaoticStrike>()
            .ActivateOnEnter<LightningOrbs>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 77, NameID = 2832)]
public sealed class T10RamuhH(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(21.5f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.GreyArbiter)
            {
                e.Priority = 1;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.GreyArbiter));
    }
}

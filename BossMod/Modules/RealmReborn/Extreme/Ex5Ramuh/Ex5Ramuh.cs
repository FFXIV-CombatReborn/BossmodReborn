namespace BossMod.RealmReborn.Extreme.Ex5Ramuh;

public enum OID : uint
{
    Boss = 0xBAE, // R4.200, x1
    Helper = 0xBAF, // R0.500, x12, Helper type
    GreyArbiter = 0xBB0, // R2.000, x0 (spawn during fight)
    GreyArbiterOuter = 0xBB5, // R2.000, x0 (spawn during fight)
    LightningOrb = 0x1E948A, // R0.500, x0 (spawn during fight), EventObj type
}

public enum AID : uint
{
    AutoAttack = 2446, // Boss->players, no cast, range 5 circle
    ShockStrike = 2284, // Boss->players, no cast, range 5 circle
    Thunderspark = 2285, // Boss->self, 3.0s cast, range 3+R circle
    ThunderstormVisual = 2286, // Boss->self, 4.0s cast, single-target
    ThunderstormAOE = 2287, // Helper->location, 4.0s cast, range 5 circle
    ThunderstormSpread = 2288, // Helper->players, 4.0s cast, range 5 circle
    JudgmentBolt = 2289, // Boss->self, 3.0s cast, range 50+R circle
    ChaoticStrike = 2290, // Boss->self, 3.0s cast, range 0 ???
    RollingThunder = 2291, // Boss->self, 2.0s cast, range 0 ???
    ThunderboltOuter = 2292, // GreyArbiterOuter->self, 3.0s cast, range 25+R width 4 rect
    ThunderboltInner = 2370, // GreyArbiter->self, 3.0s cast, range 48+R width 4 rect
    IncreasedSentence = 2283, // GreyArbiter->Boss, 3.0s cast, single-target
    Conductivity = 2388, // Helper->self, no cast, range 22 circle
    Unknown = 2614, // Helper->Boss, no cast, single-target
}

public enum IconID : uint
{
    ChaoticStrike = 1, // player->self
    Thunderstorm = 21, // player->self
}

public enum TetherID : uint
{
    RollingThunder = 21, // player->player
}

public enum SID : uint
{
    Seduced = 227, // Boss->player, extra=0x0
    Electroconductivity = 512, // none->player, extra=0x1/0x2
    StaticCondensation = 513, // none->player, extra=0x1
    Causality = 514, // none->player, extra=0x0
    Thunderclap = 515, // none->player, extra=0x1
    Chaos = 516, // Boss->player, extra=0x0
    SurgeProtection = 517, // none->player, extra=0x0
    Invincibility = 775, // none->Boss/Helper, extra=0x0
}

sealed class ShockStrike(BossModule module) : Components.Cleave(module, (uint)AID.ShockStrike, new AOEShapeCircle(5f), originAtTarget: true);
sealed class Thunderspark(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderspark, 7.2f);
sealed class ThunderstormAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderstormAOE, 5f);
sealed class ThunderstormSpread(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Thunderstorm, (uint)AID.ThunderstormSpread, 5f, 4d);
sealed class ThunderboltInner(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderboltInner, new AOEShapeRect(50f, 2f));
sealed class ThunderboltOuter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderboltOuter, new AOEShapeRect(27f, 2f));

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
    private BitMask _chaos;
    private BitMask _thunderstorm;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Chaos)
        {
            _chaos.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Chaos)
        {
            _chaos.Clear(Raid.FindSlot(actor.InstanceID));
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
        if (_chaos[slot])
        {
            hints.Add("Wait for a Thunderstorm to free you!", false);
        }
        else if (_chaos.Any() && _thunderstorm[slot])
        {
            hints.Add("Free a player with Chaos using your Thunderstorm!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_thunderstorm[slot] || !_chaos.Any() || _chaos[slot])
        {
            return;
        }
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var p = ref party[i];
            if (_chaos[p.Item1])
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(p.Item2.Position, 4f, 5f));
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _chaos[playerSlot] ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;
}

sealed class Conductivity(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonut donut = new(12.5f, 22f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ThunderstormVisual)
        {
            _aoe = [new(donut, Arena.Center, default, Module.CastFinishAt(spell, 1.3d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Conductivity)
        {
            _aoe = [];
            ++NumCasts;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_aoe.Length != 0 && !actor.Position.InCircle(Arena.Center, 12.5f))
        {
            hints.Add("Get onto the higher ground before the water electrifies!");
        }
    }
}

sealed class LightningOrbs(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _orbs = module.Enemies((uint)OID.LightningOrb);

    private static bool HasCausality(Actor actor) => actor.FindStatus((uint)SID.Causality) != null;
    private static bool HasSurgeProtection(Actor actor) => actor.FindStatus((uint)SID.SurgeProtection) != null;
    private static bool HasStaticCondensation(Actor actor) => actor.FindStatus((uint)SID.StaticCondensation) != null;

    private bool IsUnprotectedTank(Actor actor)
        => actor.Role == Role.Tank && Module.PrimaryActor.TargetID == actor.InstanceID && !HasSurgeProtection(actor) && !HasStaticCondensation(actor);

    private bool NeedsOrbs(Actor actor) => !HasSurgeProtection(actor) && (HasCausality(actor) || IsUnprotectedTank(actor));

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (HasCausality(actor) && !HasSurgeProtection(actor))
        {
            hints.Add("Touch lightning orbs to break the tether!");
        }
        else if (IsUnprotectedTank(actor))
        {
            hints.Add("Touch lightning orbs for Surge Protection before Shock Strike!");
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
        var isProtected = HasSurgeProtection(actor) || HasStaticCondensation(actor) && !HasCausality(actor);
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

sealed class RollingThunder(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor Source, Actor Target)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.RollingThunder && WorldState.Actors.Find(tether.Target) is Actor target)
        {
            _tethers.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.RollingThunder)
        {
            var count = _tethers.Count;
            for (var i = count - 1; i >= 0; --i)
            {
                if (_tethers[i].Source == source)
                {
                    _tethers.RemoveAt(i);
                }
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = _tethers[i];
            if (t.Source == player || t.Target == player)
            {
                return PlayerPriority.Interesting;
            }
        }
        return PlayerPriority.Irrelevant;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = _tethers[i];
            Arena.AddLine(t.Source.Position, t.Target.Position, t.Source == pc || t.Target == pc ? Colors.Danger : default);
        }
    }
}

sealed class Ex5RamuhStates : StateMachineBuilder
{
    public Ex5RamuhStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ShockStrike>()
            .ActivateOnEnter<Thunderspark>()
            .ActivateOnEnter<ThunderstormAOE>()
            .ActivateOnEnter<ThunderstormSpread>()
            .ActivateOnEnter<ThunderboltInner>()
            .ActivateOnEnter<ThunderboltOuter>()
            .ActivateOnEnter<JudgmentBolt>()
            .ActivateOnEnter<ChaoticStrike>()
            .ActivateOnEnter<LightningOrbs>()
            .ActivateOnEnter<Conductivity>()
            .ActivateOnEnter<RollingThunder>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 78u, NameID = 2832u)]
public sealed class Ex5Ramuh(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(21.5f))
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

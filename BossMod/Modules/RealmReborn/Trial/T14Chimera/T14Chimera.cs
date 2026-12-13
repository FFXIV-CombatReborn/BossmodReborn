namespace BossMod.RealmReborn.Trial.T14Chimera;

public enum OID : uint
{
    Boss = 0x6A3, // R3.700, x1
    Cacophony = 0x6A4, // R1.000, orb after a gelid charge, chases its icon target, explodes ~7s after spawning
    CacophonyCharged = 0x8AE // R2.000, orb after a static charge, explodes ~6s after spawning
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    RamsBreath = 1102, // Boss->self, 2.0s cast, range 6+R 120-degree cone, heavy
    DragonsBreath = 1103, // Boss->self, 2.0s cast, range 6+R 120-degree cone, paralysis
    RamsVoice = 1104, // Boss->self, 3.0s cast, range 6+R circle, frostbite
    DragonsVoiceSlow = 1105, // Boss->self, 4.5s cast, range 7-30 donut, paralysis outside melee
    RamsKeeper = 1106, // Boss->location, 3.0s cast, range 6 circle, leaves an ice patch
    Cacophony = 1107, // Boss->self, no cast, single-target, summons the ice orb
    ChaoticChorus = 1108, // CacophonyIce/CacophonyThunder->self, no cast, range 6 circle
    ScorpionsSting = 1282, // Boss->self, 2.0s cast, range 6+R 90-degree cone, behind him, poison
    StaticCharge = 1283, // Boss->self, no cast, single-target, next dragon's breath is instant
    GelidCharge = 1284, // Boss->self, no cast, single-target, next ram's breath is instant
    RamsVoiceCharged = 1285, // Boss->self, 2.5s cast, range 50+R circle, raidwide, frostbite
    RamsBreathInstant = 1336, // Boss->self, no cast, range 6+R 120-degree cone, 6-15s after a gelid charge
    DragonsBreathInstant = 1337, // Boss->self, no cast, range 6+R 120-degree cone, 10-13s after a static charge
    DragonsVoice = 1338, // Boss->self, 2.0s cast, range 7-30 donut, the quick one
    RamsKeeperFast = 1339, // Boss->location, 2.5s cast, range 6 circle, leaves an ice patch
    CacophonyCharged = 1340, // Boss->self, no cast, single-target, summons the thunder orb
    LionsBreath = 1342 // Boss->self, no cast, range 6+R cone, small frontal auto-cleave
}

public enum IconID : uint
{
    Cacophony = 1 // player
}

public enum SID : uint
{
    Heavy = 14, // Movement speed is reduced.
    Paralysis = 17, // Deadened nerves are sometimes preventing the execution of actions.
    Poison = 18, // Toxins are causing damage over time.
    Frostbite = 268, // Sustaining ice damage over time.
    Static = 326, // Boss->Boss, extra=0x0, after static charge, replaced by gelid
    Gelid = 327, // Boss->Boss, extra=0x0, after gelid charge, replaced by static
}

sealed class Breaths(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.RamsBreath, (uint)AID.DragonsBreath], new AOEShapeCone(9.7f, 60f.Degrees()));
sealed class ScorpionsSting(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ScorpionsSting, new AOEShapeCone(9.7f, 45f.Degrees()));
sealed class RamsVoice(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RamsVoice, 9.7f);
sealed class RamsVoiceCharged(BossModule module) : Components.RaidwideCast(module, (uint)AID.RamsVoiceCharged);
sealed class DragonsVoice(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.DragonsVoice, (uint)AID.DragonsVoiceSlow], new AOEShapeDonut(8f, 30f));
sealed class RamsKeeper(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.RamsKeeper, (uint)AID.RamsKeeperFast], 6f);
sealed class LionsBreath(BossModule module) : Components.Cleave(module, (uint)AID.LionsBreath, new AOEShapeCone(9.7f, 60f.Degrees()));

sealed class Cacophony(BossModule module) : Components.GenericAOEs(module, (uint)AID.ChaoticChorus)
{
    private static readonly AOEShapeCircle _circle = new(6f);
    private readonly List<Actor> _orbs = [];
    private readonly List<AOEInstance> _aoes = [];
    private BitMask _targets;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (_targets[slot])
        {
            return [];
        }

        for (var i = 0; i < _orbs.Count; ++i)
        {
            _aoes.Add(new(_circle, _orbs[i].Position.Quantized()));
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Cacophony)
        {
            _targets.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.Cacophony or (uint)OID.CacophonyCharged)
        {
            _orbs.Add(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _orbs.Remove(caster);
            if (_orbs.Count == 0)
            {
                _targets.Reset();
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (_orbs.Remove(actor) && _orbs.Count == 0)
        {
            _targets.Reset();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets[slot] && _orbs.Count != 0)
        {
            hints.Add("Kite the orb away from the party!");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_targets[slot])
        {
            for (var i = 0; i < _orbs.Count; ++i)
            {
                hints.AddForbiddenZone(new SDCircle(_orbs[i].Position, 9f));
            }
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class T14ChimeraStates : StateMachineBuilder
{
    public T14ChimeraStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Breaths>()
            .ActivateOnEnter<ScorpionsSting>()
            .ActivateOnEnter<RamsVoice>()
            .ActivateOnEnter<RamsVoiceCharged>()
            .ActivateOnEnter<DragonsVoice>()
            .ActivateOnEnter<RamsKeeper>()
            .ActivateOnEnter<LionsBreath>()
            .ActivateOnEnter<Cacophony>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 74, NameID = 2162)]
public sealed class T14Chimera(WorldState ws, Actor primary) : BossModule(ws, primary, new(535.5f, -744.3f), new ArenaBoundsCircle(24f));

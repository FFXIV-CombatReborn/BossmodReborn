namespace BossMod.Heavensward.Raid.A5NRatfinxTwinkledinks;

public enum OID : uint
{
    Helper = 0x19A, // R0.500, x12
    Boss = 0x14E9, // R1.400-5.250, x1
    GlupgloopPuddle = 0x1E958B, // R0.500, x0 (spawn during fight), EventObj type
    Smartbomb = 0x14EA, // R1.600, x0 (spawn during fight)
    Gobbledygroper = 0x14ED, // R3.700, x0 (spawn during fight)
}

public enum AID : uint
{
    Guzzle = 5528, // Boss->self, no cast, single-target
    GuzzleHelper = 5529, // Helper->self, no cast, single-target
    AutoAttackGiant = 5530, // Boss->player, no cast, single-target
    Gobjab = 5525, // Boss->player, no cast, single-target
    Gobstraight = 5526, // Boss->self, no cast, range 40+R width 4 rect
    Relaxant = 5531, // Boss->self, no cast, single-target
    RelaxantHelper = 5767, // Helper->self, no cast, single-target
    AutoAttack = 5527, // Boss->player, no cast, single-target
    Glupgloop = 5534, // Boss->location, 3.0s cast, range 8 circle
    BombsAway = 5520, // Boss->self, 2.0s cast, single-target
    BigBurst = 5521, // Smartbomb->self, no cast, range 35 circle
    Boost = 5522, // Boss->self, 6.0s cast, single-target
    Gobswing = 5523, // Boss->self, no cast, range 50 circle
    AutoAttackGobbledygroper = 870, // Gobbledygroper->player, no cast, single-target
    ShockTherapy = 5532, // Boss->self, 3.0s cast, single-target
    ShockTherapyAOE = 5533, // Helper->self, no cast, range 45 circle
}

public enum SID : uint
{
    BigbulgeBiggerbrain = 1003, // Boss->Boss, extra=0x27
    Headache = 995, // Boss->player, extra=0x1/0x2/0x3
    Concussion = 996, // Boss->player, extra=0xF43
    BigbulgeGoblixer = 998, // none->player, extra=0x25
    GoblixerOvergulp = 1001, // none->player, extra=0x1/0x2/0x3
    VulnerabilityUp = 202, // Smartbomb/Boss->player, extra=0x1/0x2/0x3/0x4/0x5
    SwiftkicksGoblixer = 999, // none->player, extra=0x26
}

public enum IconID : uint
{
    Glupgloop = 23, // player->self
}

public enum TetherID : uint
{
    Tether_chn_astral1f = 16, // player->Helper
}

sealed class ShockTherapy(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.ShockTherapy, (uint)AID.ShockTherapyAOE, 1d);
sealed class Boost(BossModule module) : Components.CastHint(module, (uint)AID.Boost, "Become a vulture in the violet west puddle before Gobswing!", true);
sealed class Glupgloop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Glupgloop, 8f);

sealed class GlupgloopBait(BossModule module) : Components.BaitAwayIcon(module, 8f, (uint)IconID.Glupgloop, (uint)AID.Glupgloop, 8.1d)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Glupgloop)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class GlupgloopPuddle(BossModule module) : Components.Voidzone(module, 8f, GetPuddles)
{
    private static List<Actor> GetPuddles(BossModule module)
    {
        var puddles = module.Enemies((uint)OID.GlupgloopPuddle);
        var count = puddles.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var p = puddles[i];
            if (!p.IsDestroyed)
            {
                res.Add(p);
            }
        }
        return res;
    }
}

sealed class Gobstraight(BossModule module) : Components.GenericBaitAway(module, (uint)AID.Gobstraight, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private DateTime _activation;
    private Actor? _concussed;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Concussion)
        {
            _concussed = actor;
            _activation = WorldState.FutureTime(6.5d);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Concussion && actor == _concussed)
        {
            _concussed = null;
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_activation == default)
        {
            return;
        }
        var boss = Module.PrimaryActor;
        if (WorldState.Actors.Find(boss.TargetID) is Actor target)
        {
            CurrentBaits.Add(new(boss, target, new AOEShapeRect(40f + boss.HitboxRadius, 2f), _activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
            CurrentBaits.Clear();
            ++NumCasts;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.Role == Role.Tank)
        {
            if (actor == _concussed && _activation != default)
            {
                hints.Add("Concussion: the other tank has to take Gobstraight!", false);
                return;
            }
            if (_concussed != null && _activation != default && Module.PrimaryActor.TargetID != actor.InstanceID)
            {
                hints.Add("Provoke to take Gobstraight!");
                return;
            }
            if (actor.FindStatus((uint)SID.Headache) is ActorStatus headache && headache.Extra >= 3 && Module.PrimaryActor.TargetID == actor.InstanceID)
            {
                hints.Add("Headache x3: the next Gobjab stuns you, swap tanks!", false);
            }
        }
        base.AddHints(slot, actor, hints);
    }
}

sealed class BigBurst(BossModule module) : Components.GenericAOEs(module)
{
    private const double RiskyWindow = 6d;
    private static readonly AOEShapeCircle circle = new(35f);
    private readonly List<(Actor Bomb, DateTime Activation)> _bombs = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var now = WorldState.CurrentTime;
        var count = _bombs.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = _bombs[i];
            if (!b.Bomb.IsDeadOrDestroyed)
            {
                var risky = (b.Activation - now).TotalSeconds <= RiskyWindow;
                _aoes.Add(new(circle, b.Bomb.Position, default, b.Activation, risky ? Colors.Danger : default, risky));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Smartbomb)
        {
            _bombs.Add((actor, WorldState.FutureTime(15.8d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BigBurst)
        {
            var count = _bombs.Count;
            for (var i = count - 1; i >= 0; --i)
            {
                if (_bombs[i].Bomb == caster)
                {
                    _bombs.RemoveAt(i);
                }
            }
            ++NumCasts;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var count = _bombs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_bombs[i].Bomb.IsDeadOrDestroyed)
            {
                hints.Add("Sasquatch from the red east puddle: knock the bombs into the far corner!");
                return;
            }
        }
    }
}

sealed class A5NRatfinxTwinkledinksStates : StateMachineBuilder
{
    public A5NRatfinxTwinkledinksStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ShockTherapy>()
            .ActivateOnEnter<Boost>()
            .ActivateOnEnter<Glupgloop>()
            .ActivateOnEnter<GlupgloopBait>()
            .ActivateOnEnter<GlupgloopPuddle>()
            .ActivateOnEnter<Gobstraight>()
            .ActivateOnEnter<BigBurst>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 136u, NameID = 4687u)]
public sealed class A5NRatfinxTwinkledinks(WorldState ws, Actor primary) : BossModule(ws, primary, new(default, -195.5f), new ArenaBoundsRect(18.5f, 14.5f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Gobbledygroper => 1,
                (uint)OID.Smartbomb => AIHints.Enemy.PriorityPointless,
                _ => 0
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Gobbledygroper));
        Arena.Actors(Enemies((uint)OID.Smartbomb), Colors.Object);
    }
}

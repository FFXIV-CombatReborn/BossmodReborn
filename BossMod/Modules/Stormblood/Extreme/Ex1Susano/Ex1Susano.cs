namespace BossMod.Stormblood.Extreme.Ex1Susano;

sealed class RasenKaikyo(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RasenKaikyo, 6f);
sealed class Ukehi(BossModule module) : Components.RaidwideCast(module, (uint)AID.Ukehi);
sealed class Brightstorm(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Brightstorm, (uint)AID.Brightstorm, 6f, 5.1d, 8);
sealed class ThePartingClouds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThePartingClouds, new AOEShapeRect(65f, 5f));
sealed class AmeNoMurakumoRectAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AmeNoMurakumoRectAOE, new AOEShapeRect(65f, 3f));
sealed class Stormsplitter(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Stormsplitter, new AOEShapeRect(23.5f, 2f), tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);
sealed class TheSealedGate(BossModule module) : Components.CastHint(module, (uint)AID.TheSealedGate, "Free the trapped player: break the gaol lowest on the enmity list!", true);
sealed class AmeNoMurakumoWipe(BossModule module) : Components.CastHint(module, (uint)AID.AmeNoMurakumoWipe, "Clash: deflect Ame-no-Murakumo!", true);

sealed class YataNoKagami(BossModule module) : Components.GenericKnockback(module, (uint)AID.YataNoKagami, stopAtWall: true)
{
    private readonly Knockback[] _kb = new Knockback[1];
    private Actor? _target;
    private DateTime _activation;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (actor != _target)
        {
            return [];
        }

        _kb[0] = new(Module.PrimaryActor.Position, 20f, _activation);
        return _kb;
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.YataNoKagami)
        {
            _target = actor;
            _activation = WorldState.FutureTime(5.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _target = null;
        }
    }
}

sealed class Seasplitter(BossModule module) : Components.GenericAOEs(module, (uint)AID.Seasplitter)
{
    private static readonly AOEShapeRect _shape = new(42f, 20f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoes.Add(new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Seasplitter3)
        {
            ++NumCasts;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].ActorID == caster.InstanceID)
                {
                    _aoes.RemoveAt(i);
                }
            }
        }
    }
}

sealed class Churn(BossModule module) : Components.StayMove(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Churning)
        {
            var state = new PlayerState(Requirement.Stay, status.ExpireAt.AddSeconds(-3.2d), finish: status.ExpireAt.AddSeconds(0.3d));
            SetState(Raid.FindSlot(actor.InstanceID), in state);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Churning)
        {
            ClearState(Raid.FindSlot(actor.InstanceID));
        }
    }
}

sealed class DarkLevin(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(7f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (actor.Role == Role.Tank && Module.PrimaryActor.TargetID != actor.InstanceID)
        {
            return [];
        }

        var orbs = Module.Enemies((uint)OID.DarkLevin);
        for (var i = 0; i < orbs.Count; ++i)
        {
            if (!orbs[i].IsDead)
            {
                _aoes.Add(new(_shape, orbs[i].Position));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.Enemies((uint)OID.DarkLevin).Exists(static o => !o.IsDead))
        {
            hints.Add("Off-tank bursts the Dark Levin orbs (NE, SE, SW, NW)");
        }
    }
}

sealed class RaidwideDamage(BossModule module) : Components.CastCounterMulti(module, [(uint)AID.SheerForce, (uint)AID.UkehiRepeat, (uint)AID.AmeNoMurakumoRaidwide])
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.FindComponent<AmeNoMurakumoWipe>()?.Active ?? false)
        {
            hints.Add("Raidwide damage every 5s during the clash");
        }
    }
}

sealed class Ex1SusanoStates : StateMachineBuilder
{
    public Ex1SusanoStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RasenKaikyo>()
            .ActivateOnEnter<Ukehi>()
            .ActivateOnEnter<Brightstorm>()
            .ActivateOnEnter<ThePartingClouds>()
            .ActivateOnEnter<AmeNoMurakumoRectAOE>()
            .ActivateOnEnter<Stormsplitter>()
            .ActivateOnEnter<TheSealedGate>()
            .ActivateOnEnter<AmeNoMurakumoWipe>()
            .ActivateOnEnter<YataNoKagami>()
            .ActivateOnEnter<Seasplitter>()
            .ActivateOnEnter<Churn>()
            .ActivateOnEnter<DarkLevin>()
            .ActivateOnEnter<RaidwideDamage>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 244u, NameID = 6221u)]
public sealed class Ex1Susano(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.AmeNoMurakumo));
        Arena.Actors(Enemies((uint)OID.DarkLevin), Colors.Object);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.AmeNoMurakumo)
            {
                e.Priority = 2;
            }
        }
    }
}

namespace BossMod.RealmReborn.Trial.T18UrthsFount;

public enum OID : uint
{
    Boss = 0xD35, // R4.200, x1
    Gungnir = 0xD36, // R1.200, x0 (spawn during fight)
    GungnirSpear = 0xD37, // R1.200, x5
    Helper = 0xD38, // R0.500, x10, Helper type
}

public enum AID : uint
{
    AutoAttack = 3162, // Boss->player, no cast, single-target
    SanngetallVisual = 3141, // Boss->self, 3.0s cast, single-target
    Sanngetall = 3142, // Boss->player, no cast, single-target
    HallOfSorrow = 3143, // Boss->location, no cast, range 40 circle
    Einherjar = 3144, // Boss->self, 2.5s cast, range 40+R circle
    Valknut = 3145, // Boss->self, 3.0s cast, range 6+R circle
    HallOfStoneVisual = 3147, // Boss->self, 3.0s cast, single-target
    HallOfStone = 3148, // Helper->location, 3.0s cast, range 6 circle
    HallOfLeadVisual = 3149, // Boss->self, no cast, single-target
    HallOfLead = 3150, // Helper->player, no cast, range 6 circle
    GungnirVisual = 3151, // Boss->self, no cast, single-target
    Gagnrath = 3152, // GungnirSpear->self, 2.5s cast, range 40+R width 8 rect
    Gungnir = 3153, // Gungnir->self, no cast, range 10 circle
    ShinZantetsuken = 3155, // Boss->self, 30.0s cast, range 40 circle
}

public enum SID : uint
{
    Bleeding = 273, // Boss->player, extra=0x0
    GungnirBleeding = 320, // none->player, extra=0x0
    Slow = 561, // Helper->player, extra=0x0
}

public enum IconID : uint
{
    Gungnir = 38, // player->self
}

sealed class Sanngetall(BossModule module) : Components.SingleTargetCastDelay(module, (uint)AID.SanngetallVisual, (uint)AID.Sanngetall, 0.25d);
sealed class Einherjar(BossModule module) : Components.RaidwideCast(module, (uint)AID.Einherjar, "Raidwide + Cleansable Bleed");
sealed class Bleeding(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Bleeding, "Bleeding", "bleeding");
sealed class Slow(BossModule module) : Components.CleansableDebuff(module, (uint)SID.Slow, "Slow", "slowed");
sealed class Valknut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Valknut, 10.2f);
sealed class HallOfStone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HallOfStone, 6f);

sealed class Gagnrath(BossModule module) : Components.GenericAOEs(module, (uint)AID.Gagnrath)
{
    private static readonly AOEShapeRect rect = new(41.2f, 4f);
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<AOEInstance> _active = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var earliest = _aoes[0].Activation;
        for (var i = 1; i < count; ++i)
        {
            if (_aoes[i].Activation < earliest)
            {
                earliest = _aoes[i].Activation;
            }
        }

        var hasLaterWave = false;
        for (var i = 0; i < count; ++i)
        {
            if ((_aoes[i].Activation - earliest).TotalSeconds > 1.0d)
            {
                hasLaterWave = true;
                break;
            }
        }

        _active.Clear();
        for (var i = 0; i < count; ++i)
        {
            var aoe = _aoes[i];
            if ((aoe.Activation - earliest).TotalSeconds > 1.0d)
            {
                aoe.Risky = false;
                aoe.Color = default;
                _active.Add(aoe);
            }
        }
        for (var i = 0; i < count; ++i)
        {
            var aoe = _aoes[i];
            if ((aoe.Activation - earliest).TotalSeconds <= 1.0d)
            {
                aoe.Risky = true;
                aoe.Color = hasLaterWave ? Colors.Danger : default;
                _active.Add(aoe);
            }
        }

        return CollectionsMarshal.AsSpan(_active);
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor.OID == (uint)OID.GungnirSpear && id == 0x008D)
        {
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].ActorID == actor.InstanceID)
                {
                    return;
                }
            }
            _aoes.Add(new(rect, actor.Position.Quantized(), actor.Rotation, WorldState.FutureTime(5.5d), actorID: actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var pos = caster.Position.Quantized();
            var rot = spell.Rotation;
            var act = Module.CastFinishAt(spell);
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].ActorID == caster.InstanceID)
                {
                    _aoes[i] = new(rect, pos, rot, act, actorID: caster.InstanceID);
                    return;
                }
            }
            _aoes.Add(new(rect, pos, rot, act, actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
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

sealed class GungnirSpread(BossModule module) : Components.UniformStackSpread(module, default, 10f)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Gungnir)
        {
            AddSpread(actor, WorldState.FutureTime(5d));
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Gungnir)
        {
            RemoveClosestSpread(actor.Position);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Gungnir)
        {
            RemoveClosestSpread(caster.Position);
        }
    }

    public override void Update()
    {
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            var s = Spreads[i];
            if (s.Target.IsDead || WorldState.CurrentTime > s.Activation.AddSeconds(1d))
            {
                Spreads.RemoveAt(i);
            }
        }
    }

    private void RemoveClosestSpread(WPos pos)
    {
        var count = Spreads.Count;
        if (count == 0)
        {
            return;
        }
        var bestIdx = 0;
        var bestDistSq = (Spreads[0].Target.Position - pos).LengthSq();
        for (var i = 1; i < count; ++i)
        {
            var distSq = (Spreads[i].Target.Position - pos).LengthSq();
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestIdx = i;
            }
        }
        Spreads.RemoveAt(bestIdx);
    }
}

sealed class GungnirAOE(BossModule module) : Components.GenericAOEs(module, (uint)AID.Gungnir)
{
    private static readonly AOEShapeCircle circle = new(10f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Gungnir)
        {
            _aoes.Add(new(circle, actor.Position.Quantized(), default, WorldState.FutureTime(0.8d), actorID: actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            RemoveByActor(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => RemoveByActor(actor.InstanceID);

    private void RemoveByActor(ulong instanceID)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == instanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class GungnirAdds(BossModule module) : Components.Adds(module, (uint)OID.Gungnir, 1)
{
    private bool IsEnraging => Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.ShinZantetsuken;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!IsEnraging)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (!IsEnraging && ActiveActorsCount > 0)
        {
            hints.Add("Kill Gungnir!");
        }
    }
}

sealed class ShinZantetsuken(BossModule module) : Components.CastHint(module, (uint)AID.ShinZantetsuken, "Enrage!", true);

sealed class T18UrthsFountStates : StateMachineBuilder
{
    public T18UrthsFountStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Sanngetall>()
            .ActivateOnEnter<Einherjar>()
            .ActivateOnEnter<Bleeding>()
            .ActivateOnEnter<Slow>()
            .ActivateOnEnter<Valknut>()
            .ActivateOnEnter<HallOfStone>()
            .ActivateOnEnter<Gagnrath>()
            .ActivateOnEnter<GungnirSpread>()
            .ActivateOnEnter<GungnirAOE>()
            .ActivateOnEnter<GungnirAdds>()
            .ActivateOnEnter<ShinZantetsuken>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 82u, NameID = 887u)]
public sealed class T18UrthsFount(WorldState ws, Actor primary) : BossModule(ws, primary, new(623f, 79.25f), new ArenaBoundsCircle(19.5f));

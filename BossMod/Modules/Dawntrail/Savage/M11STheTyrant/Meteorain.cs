namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class MeteorainComets(BossModule module) : BossComponent(module)
{
    public readonly List<Actor> Comets = [with(6)];
    public bool DrawTrigger = true;
    public const float TriggerRadius = 3f;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.CosmicKiss:
                if (!Comets.Contains(caster))
                {
                    Comets.Add(caster);
                }
                break;
            case (uint)AID.Comet_Explosion:
            case (uint)AID.Comet_Destroyed:
                Comets.Remove(caster);
                break;
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (animState2 == 1)
        {
            Comets.Remove(actor);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Comets.Remove(actor);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = Comets.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.Actor(Comets[i], Colors.Object, true);
            if (DrawTrigger)
            {
                Arena.ZoneCircleOutline(Comets[i].Position, TriggerRadius, Colors.Object);
            }
        }
    }
}

sealed class CosmicKiss(BossModule module) : Components.BaitAwayIcon(module, 4f, (uint)IconID.CosmicKissIcon, (uint)AID.CosmicKiss, 8.1d)
{
    private readonly MeteorainComets _comets = module.FindComponent<MeteorainComets>()!;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (!IsBaitTarget(actor))
        {
            return;
        }

        var comets = _comets.Comets;
        var count = comets.Count;
        for (var i = 0; i < count; ++i)
        {
            if (actor.Position.InCircle(comets[i].Position, 2f * MeteorainComets.TriggerRadius))
            {
                hints.Add("Drop your meteor away from the others!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (CurrentBaits.Count == 0 || !IsBaitTarget(actor))
        {
            return;
        }

        var comets = _comets.Comets;
        var count = comets.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(comets[i].Position, 2f * MeteorainComets.TriggerRadius), CurrentBaits.Ref(0).Activation);
        }
    }
}

abstract class FearsomeFireball(BossModule module) : Components.GenericWildCharge(module, 3f, (uint)AID.FearsomeFireball1, 60f)
{
    private BitMask _meteors;

    protected abstract PlayerRole RoleOf(Actor player, bool target, bool meteor);

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.CosmicKissIcon)
        {
            _meteors.Set(Raid.FindSlot(actor.InstanceID));
        }
        else if (iconID == (uint)IconID.FearsomeFireballIcon)
        {
            Source = actor;
            Activation = WorldState.FutureTime(5.1d);
            var party = Raid.WithSlot();
            var len = party.Length;
            for (var i = 0; i < len; ++i)
            {
                var (slot, p) = party[i];
                PlayerRoles[slot] = RoleOf(p, p.InstanceID == targetID, _meteors[slot]);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Source = null;
            _meteors = default;
            Array.Clear(PlayerRoles);
        }
    }
}

sealed class FearsomeFireballFirst(BossModule module) : FearsomeFireball(module)
{
    protected override PlayerRole RoleOf(Actor player, bool target, bool meteor)
        => target ? PlayerRole.TargetNotFirst : meteor ? PlayerRole.Avoid : player.Role == Role.Tank ? PlayerRole.Share : PlayerRole.ShareNotFirst;
}

sealed class FearsomeFireballRest(BossModule module) : FearsomeFireball(module)
{
    private readonly MeteorainComets _comets = module.FindComponent<MeteorainComets>()!;

    protected override PlayerRole RoleOf(Actor player, bool target, bool meteor)
        => target ? PlayerRole.Target : meteor || player.Role == Role.Tank ? PlayerRole.Avoid : PlayerRole.Share;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (Source == null || PlayerRoles[slot] is PlayerRole.Ignore or PlayerRole.Avoid)
        {
            return;
        }

        foreach (var aoe in EnumerateAOEs())
        {
            if (Blocker(aoe) is not { } blocker || (actor.Position - aoe.origin).Dot(aoe.dir) < (blocker.Position - aoe.origin).Dot(aoe.dir))
            {
                hints.Add("Hide behind meteor!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Source == null || PlayerRoles[slot] is PlayerRole.Ignore or PlayerRole.Avoid)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }

        var origin = Source.Position;
        if (PlayerRoles[slot] == PlayerRole.Target)
        {
            var comets = _comets.Comets;
            var count = comets.Count;
            if (count != 0)
            {
                var zones = new ShapeDistance[count];
                for (var i = 0; i < count; ++i)
                {
                    var offset = comets[i].Position - origin;
                    var distance = offset.Length();
                    zones[i] = new SDUnion([new SDInvertedCone(origin, 60f, offset.ToAngle(), Angle.Asin(Math.Min(HalfWidth / distance, 1f))), new SDCircle(origin, distance)]);
                }
                hints.AddForbiddenZone(count == 1 ? zones[0] : new SDIntersection(zones), Activation);
            }
        }
        else
        {
            foreach (var aoe in EnumerateAOEs())
            {
                hints.AddForbiddenZone(new SDInvertedRect(aoe.origin, aoe.dir, aoe.length, 0f, HalfWidth), Activation);
                if (Blocker(aoe) is { } blocker)
                {
                    hints.AddForbiddenZone(new SDCircle(aoe.origin, (blocker.Position - aoe.origin).Dot(aoe.dir)), Activation);
                }
            }
        }

        BitMask share = default;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (PlayerRoles[i] is PlayerRole.Target or PlayerRole.Share)
            {
                share.Set(i);
            }
        }
        hints.AddPredictedDamage(share, Activation, AIHints.PredictedDamageType.Shared);
    }

    private Actor? Blocker((WPos origin, WDir dir, float length) aoe)
    {
        Actor? closest = null;
        var minDistance = float.MaxValue;
        var comets = _comets.Comets;
        var count = comets.Count;
        for (var i = 0; i < count; ++i)
        {
            var distance = (comets[i].Position - aoe.origin).Dot(aoe.dir);
            if (distance < minDistance && InAOE(aoe, comets[i]))
            {
                minDistance = distance;
                closest = comets[i];
            }
        }
        return closest;
    }
}

sealed class CometExplosion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Comet_Explosion, 8f);

sealed class CometTethers(BossModule module) : Components.TankbusterTether(module, (uint)AID.ForegoneFatality, (uint)TetherID.CometTether, 0f, 7d)
{
    public readonly List<(Actor Source, Actor Target)> Tethers = [with(2)];

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (!Active && Tethers.Count != 0 && actor.Role == Role.Tank)
        {
            hints.Add("Grab the tether!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = Tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            Arena.AddLine(Tethers[i].Source.Position, Tethers[i].Target.Position, Tethers[i].Target == pc ? Colors.Safe : Colors.Danger);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != TID || WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }
        Tethers.Add((source, target));
        if (target.OID != (uint)OID.Comet)
        {
            base.OnTethered(source, tether);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != TID)
        {
            return;
        }
        for (var i = Tethers.Count - 1; i >= 0; --i)
        {
            if (Tethers[i].Source == source)
            {
                Tethers.RemoveAt(i);
            }
        }
        if (WorldState.Actors.Find(tether.Target) is { } target && target.OID != (uint)OID.Comet)
        {
            base.OnUntethered(source, tether);
        }
    }
}

sealed class TripleTyrannhilation(BossModule module) : Components.GenericLineOfSightAOE(module, (uint)AID.Shockwave, 60f)
{
    private readonly MeteorainComets _comets = module.FindComponent<MeteorainComets>()!;
    private int _numBlockers = -1;

    public WPos? Best { get; private set; }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TripleTyrannhilation2)
        {
            Origin = caster.Position;
            NextExplosion = Module.CastFinishAt(spell, 1.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            NextExplosion = WorldState.FutureTime(1.6d);
            _numBlockers = -1;
            if (++NumCasts >= 3)
            {
                Origin = null;
                Best = null;
                Safezones.Clear();
            }
        }
    }

    public override void Update()
    {
        var comets = _comets.Comets;
        var count = comets.Count;
        if (Origin is not { } origin || count == _numBlockers)
        {
            return;
        }
        _numBlockers = count;

        var bestDepth = -1;
        var bestDistance = 0f;
        List<(WPos, float)> blockers = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var position = comets[i].Position;
            var distance = (position - origin).Length();
            var depth = 0;
            for (var j = 0; j < count; ++j)
            {
                var front = comets[j].Position - origin;
                if (i != j && front.Length() < distance && Math.Abs((position - origin).Normalized().Dot(front.OrthoL())) < comets[j].HitboxRadius && front.Dot(position - origin) > 0f)
                {
                    ++depth;
                }
            }
            depth = Math.Min(depth, 2 - NumCasts);
            if (depth > bestDepth)
            {
                bestDepth = depth;
                bestDistance = 0f;
                blockers.Clear();
            }
            if (depth == bestDepth)
            {
                blockers.Add((position, comets[i].HitboxRadius));
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    Best = position + 3.5f * (position - origin).Normalized();
                }
            }
        }
        Safezones.Clear();
        Modify(origin, blockers, NextExplosion);
        AddSafezone(NextExplosion);
    }
}

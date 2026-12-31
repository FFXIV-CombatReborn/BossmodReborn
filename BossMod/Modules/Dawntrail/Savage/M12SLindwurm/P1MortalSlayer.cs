namespace BossMod.Dawntrail.Savage.M12SLindwurm;

using static PartyRolesConfig;

sealed class MortalSlayer(BossModule module) : Components.GenericStackSpread(module, false)
{
    public readonly record struct Orb(Actor Actor, bool Tank, bool West);

    private static readonly Assignment[] _conga = [Assignment.H1, Assignment.M1, Assignment.R1, Assignment.R2, Assignment.M2, Assignment.H2];
    private static readonly Assignment[] _healers = [Assignment.H1, Assignment.H2];
    private static readonly Assignment[] _dps = [Assignment.M1, Assignment.M2, Assignment.R1, Assignment.R2];

    public readonly List<Orb> Orbs = [with(8)];
    public int NumCasts;
    private readonly DateTime[] _poisoned = new DateTime[PartyState.MaxPartySize];
    private DateTime _firstHit;
    private BitMask _tankTargets;

    public int CurrentPair => NumCasts / 2;
    public DateTime NextHit => _firstHit.AddSeconds(3d * CurrentPair);

    public float PurpleSide
    {
        get
        {
            var westGreen = 0;
            var eastGreen = 0;
            var count = Orbs.Count;
            for (var i = 0; i < count; ++i)
            {
                var orb = Orbs[i];
                if (orb.Tank)
                {
                    return orb.West ? -1f : 1f;
                }
                if (orb.West)
                {
                    ++westGreen;
                }
                else
                {
                    ++eastGreen;
                }
            }
            return westGreen > 2 ? 1f : eastGreen > 2 ? -1f : 0f;
        }
    }

    public Assignment Soaker(int index, bool conga)
    {
        var orb = Orbs[index];
        var earlier = 0;
        for (var i = 0; i < index; ++i)
        {
            var other = Orbs[i];
            if (other.Tank == orb.Tank && (orb.Tank || other.West == orb.West))
            {
                ++earlier;
            }
        }
        if (orb.Tank)
        {
            return earlier == 0 ? Assignment.MT : Assignment.OT;
        }
        if (conga)
        {
            return earlier < _conga.Length ? _conga[orb.West ? earlier : _conga.Length - 1 - earlier] : Assignment.Unassigned;
        }
        var order = PurpleSide switch
        {
            0f => [],
            < 0f => orb.West ? _healers : _dps,
            _ => orb.West ? _dps : _healers
        };
        return earlier < order.Length ? order[earlier] : Assignment.Unassigned;
    }

    public override void Update()
    {
        Spreads.Clear();
        _tankTargets = default;
        var pair = CurrentPair * 2;
        if (pair + 1 >= Orbs.Count || NextHit > WorldState.FutureTime(5d))
        {
            return;
        }
        AddTargets(pair, true);
        AddTargets(pair, false);
    }

    private void AddTargets(int pair, bool west)
    {
        BitMask taken = default;
        for (var i = pair; i < pair + 2; ++i)
        {
            var orb = Orbs[i];
            if (orb.West != west)
            {
                continue;
            }
            var best = -1;
            var bestDist = float.MaxValue;
            var party = Raid.WithSlot(false, true, true);
            var len = party.Length;
            for (var j = 0; j < len; ++j)
            {
                var (slot, player) = party[j];
                var dist = (player.Position - Module.PrimaryActor.Position).LengthSq();
                if (!taken[slot] && player.Position.X < Arena.Center.X == west && dist < bestDist)
                {
                    bestDist = dist;
                    best = slot;
                }
            }
            if (best < 0)
            {
                return;
            }
            taken.Set(best);
            _tankTargets[best] = orb.Tank;
            Spreads.Add(new(Raid[best]!, 6f, NextHit));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var pair = CurrentPair * 2;
        for (var i = pair; i < pair + 4 && i + 1 < Orbs.Count; i += 2)
        {
            hints.Add($"{(i == pair ? "Next" : "Then")}: {Describe(Orbs[i])}, {Describe(Orbs[i + 1])}");
        }
    }

    private static string Describe(Orb orb) => $"{(orb.West ? "west" : "east")} {(orb.Tank ? "tank" : "spread")}";

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsSpreadTarget(actor))
        {
            if (_poisoned[slot] > NextHit)
            {
                hints.Add("Avoid baiting!");
                return;
            }
            if (_tankTargets[slot] != (actor.Role == Role.Tank))
            {
                hints.Add(_tankTargets[slot] ? "You are baiting a tank orb!" : "Leave the green orb!");
                return;
            }
        }
        base.AddHints(slot, actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        BitMask spread = default;
        var spreads = CollectionsMarshal.AsSpan(Spreads);
        var len = spreads.Length;
        for (var i = 0; i < len; ++i)
        {
            var target = Raid.FindSlot(spreads[i].Target.InstanceID);
            if (!_tankTargets[target])
            {
                spread.Set(target);
            }
        }
        if (spread != default)
        {
            hints.AddPredictedDamage(spread, NextHit, AIHints.PredictedDamageType.Raidwide);
        }
        if (_tankTargets != default)
        {
            hints.AddPredictedDamage(_tankTargets, NextHit, AIHints.PredictedDamageType.Tankbuster);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var pair = CurrentPair * 2;
        for (var i = pair; i < pair + 2 && i < Orbs.Count; ++i)
        {
            var orb = Orbs[i];
            Arena.ActorInsideBounds(Arena.ClampToBounds(orb.Actor.Position), orb.Actor.Rotation, orb.Tank ? Colors.Vulnerable : Colors.Safe);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        var tank = actor.OID == (uint)OID.RedOrb;
        if (!tank && actor.OID != (uint)OID.GreenOrb)
        {
            return;
        }

        var count = Orbs.Count;
        if (count == 0)
        {
            _firstHit = WorldState.FutureTime(10.7d);
        }
        Orbs.Add(new(actor, tank, actor.Position.X < Arena.Center.X));
        if ((count & 1) != 0 && Orbs[count - 1] is var first && first.West == Orbs[count].West && Math.Abs(first.Actor.Position.X - Arena.Center.X) < Math.Abs(actor.Position.X - Arena.Center.X))
        {
            (Orbs[count - 1], Orbs[count]) = (Orbs[count], Orbs[count - 1]);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.PoisonResistanceDownII && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _poisoned[slot] = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.MortalSlayerSpread or (uint)AID.MortalSlayerTank)
        {
            ++NumCasts;
        }
    }
}

sealed class MortalSlayerRoleHints(BossModule module) : BossComponent(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly MortalSlayer _slayer = module.FindComponent<MortalSlayer>()!;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_config.UseWTFDIG || slot is < 0 or >= PartyState.MaxPartySize || _slayer.PurpleSide is var purple && purple == 0f)
        {
            return;
        }

        var assignment = _roles[Raid.Members[slot].ContentId];
        var support = assignment != Assignment.Unassigned ? assignment <= Assignment.H2 : actor.Class.IsSupport();
        var side = support ? purple : -purple;
        if (side * (actor.Position.X - Arena.Center.X) < 0f)
        {
            hints.Add($"Go {(side < 0f ? "west" : "east")}!");
        }

        var tank = assignment != Assignment.Unassigned ? assignment <= Assignment.OT : actor.Role == Role.Tank;
        var order = "";
        var count = _slayer.Orbs.Count;
        for (var i = _slayer.NumCasts; i < count; ++i)
        {
            var orb = _slayer.Orbs[i];
            if (orb.Tank == tank && (tank || orb.West == side < 0f))
            {
                order += $"{(order.Length != 0 ? " > " : "")}{_slayer.Soaker(i, false)}";
            }
        }
        if (order.Length != 0)
        {
            hints.Add($"Order: {order}", false);
        }
    }
}
